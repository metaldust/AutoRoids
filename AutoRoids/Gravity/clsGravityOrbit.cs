using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.GetPoints;
using System;
using System.Collections.Generic;

namespace AutoRoids.Gravity
{
    // Computes gravity-influenced rock motion with border-aware steering suppression,
    // profile-based responsiveness, and optional debug influence boundaries.
    internal class clsGravityOrbit
    {
        private const double dblGravityDisableThreshold = 100.0;
        private const double dblGravityBlendWidth = 160.0;

        private bool _bolBorderCacheReady;
        private double _dblBorderLeft;
        private double _dblBorderRight;
        private double _dblBorderBottom;
        private double _dblBorderTop;
        private List<Point2d> _lstBorder;

        private enum enumGravityProfile
        {
            Arcade,
            Balanced,
            HeavyGravity
        }

        // Captures frame-level border bounds once for all rock updates.
        internal void BeginFrameContext()
        {
            _bolBorderCacheReady = false;
            _lstBorder = null;

            clsGetPointsBorder clsGetPointsBorder = new clsGetPointsBorder();
            List<Point2d> lstBorder = clsGetPointsBorder.GetBorder(1, true);

            if (lstBorder.Count < 4)
                return;

            _lstBorder = lstBorder;
            _dblBorderLeft = lstBorder[0].X;
            _dblBorderRight = lstBorder[1].X;
            _dblBorderBottom = lstBorder[0].Y;
            _dblBorderTop = lstBorder[3].Y;
            _bolBorderCacheReady = true;
        }

        internal EngineRock UpdateRockOrbit(EngineRock engineRock)
        {
            Point2d ptLinearOrigin = engineRock.ptBlockOrigin.CalculatePoint(engineRock.dblVector, engineRock.dblDistance);

            if (engineRock.enumType == enumType.Solid)
            {
                engineRock.dblGravityBlend = 0.0;
                engineRock.ptBlockOrigin = ptLinearOrigin;
                return engineRock;
            }

            if (StaticRock.engineShip == null)
            {
                engineRock.bolSuspendGravityUntilWrap = false;
                engineRock.dblGravityBlend = 0.0;
                engineRock.ptBlockOrigin = ptLinearOrigin;
                return engineRock;
            }

            Point2d ptShipOrigin = StaticRock.engineShip.ptBlockOrigin;

            if (StaticRock.engineShip.bolExplode)
            {
                engineRock.bolSuspendGravityUntilWrap = false;
                engineRock.dblGravityBlend = 0.0;
                double dblExplodeRepelStrength = Math.Max(0.0, StaticRock.dblExplodeRepelStrength);

                if (StaticRock.bolExplodeRepelRocks && dblExplodeRepelStrength > 0.0)
                {
                    ApplyExplodeRepulsion(engineRock, ptShipOrigin, dblExplodeRepelStrength);
                    double dblExplodeSpeedBoost = 1.0 + (0.35 * dblExplodeRepelStrength);
                    engineRock.ptBlockOrigin =
                        engineRock.ptBlockOrigin.CalculatePoint(engineRock.dblVector,
                                                                engineRock.dblDistance * dblExplodeSpeedBoost);
                }
                else
                {
                    engineRock.ptBlockOrigin = ptLinearOrigin;
                }

                return engineRock;
            }

            bool bolNearBorderOutbound = IsRockNearBorderOutbound(engineRock);

            // unlatch suspension automatically once no longer near-border outbound
            if (engineRock.bolSuspendGravityUntilWrap && !bolNearBorderOutbound)
                engineRock.bolSuspendGravityUntilWrap = false;

            if (engineRock.bolSuspendGravityUntilWrap)
            {
                engineRock.dblGravityBlend = 0.0;
                engineRock.ptBlockOrigin = ptLinearOrigin;
                return engineRock;
            }

            if (bolNearBorderOutbound)
            {
                engineRock.bolSuspendGravityUntilWrap = true;
                engineRock.dblGravityBlend = 0.0;
                engineRock.ptBlockOrigin = ptLinearOrigin;
                return engineRock;
            }

            ApplyGravitySteering(engineRock, ptShipOrigin);
            engineRock.ptBlockOrigin = engineRock.ptBlockOrigin.CalculatePoint(engineRock.dblVector, engineRock.dblDistance);

            return engineRock;
        }
                
        // Blend-steers away from ship while preserving motion continuity.
        // Pushes a rock's heading away from the ship while the ship is exploding.
        private void ApplyExplodeRepulsion(EngineRock engineRock, Point2d ptShipOrigin, double dblRepelStrength)
        {
            double dblAwayX = engineRock.ptBlockOrigin.X - ptShipOrigin.X;
            double dblAwayY = engineRock.ptBlockOrigin.Y - ptShipOrigin.Y;
            double dblLen = Math.Sqrt((dblAwayX * dblAwayX) + (dblAwayY * dblAwayY));

            if (dblLen <= 0.0001)
                return;

            dblAwayX /= dblLen;
            dblAwayY /= dblLen;

            double dblAwayAngle = Math.Atan2(dblAwayY, dblAwayX) * 180.0 / Math.PI;
            double dblBaseBlend = Math.Max(0.15, Math.Min(0.75, StaticRock.dblGravityTurnStrength / 20.0));
            double dblBlend = Math.Max(0.0, Math.Min(1.0, dblBaseBlend * dblRepelStrength));

            engineRock.dblVector = BlendAngle(engineRock.dblVector, dblAwayAngle.NormalizeAngle(), dblBlend);
        }

        // Main gravity steering path for non-mine entities.
        // Gradually steers a rock using inward pull + tangential orbit bias based on distance, mass, and speed.
        private void ApplyGravitySteering(EngineRock engineRock, Point2d ptShipOrigin)
        {
            if (engineRock.enumType == enumType.Solid && !StaticRock.bolSolidGravity)
            {
                engineRock.dblGravityBlend = 0.0;
                return;
            }

            if (engineRock.dblDistance == 0)
                return;

            if (engineRock.enumType == enumType.Mine)
            {
                ApplyMineGravitySteering(engineRock, ptShipOrigin);
                return;
            }

            double dblToShipX = ptShipOrigin.X - engineRock.ptBlockOrigin.X;
            double dblToShipY = ptShipOrigin.Y - engineRock.ptBlockOrigin.Y;
            double dblShipDistance = Math.Sqrt((dblToShipX * dblToShipX) + (dblToShipY * dblToShipY));

            if (dblShipDistance <= 0.0001)
                return;

            double dblInwardX = dblToShipX / dblShipDistance;
            double dblInwardY = dblToShipY / dblShipDistance;

            double dblHeadingX = Math.Cos(engineRock.dblVector.ToRadians());
            double dblHeadingY = Math.Sin(engineRock.dblVector.ToRadians());

            double dblTangentAX = -dblInwardY;
            double dblTangentAY = dblInwardX;
            double dblTangentBX = -dblTangentAX;
            double dblTangentBY = -dblTangentAY;

            double dblDotA = (dblHeadingX * dblTangentAX) + (dblHeadingY * dblTangentAY);
            double dblTangentX = dblDotA >= 0 ? dblTangentAX : dblTangentBX;
            double dblTangentY = dblDotA >= 0 ? dblTangentAY : dblTangentBY;

            double dblBorderInfluence = GetGravityInfluence(engineRock);
            double dblDistanceInfluence = GetShipGravityFactor(engineRock, dblShipDistance);
            double dblSpeedGravityFactor = GetSpeedGravityFactor(engineRock);
            double dblWeightFactor = GetRockWeightFactor(engineRock);
            double dblMaxInfluence = Math.Max(0.0, Math.Min(1.0, StaticRock.dblGravityMaxInfluence));

            double dblTargetBlend = ((dblBorderInfluence * dblDistanceInfluence * dblSpeedGravityFactor) / dblWeightFactor) * dblMaxInfluence;
            engineRock.dblGravityBlend = UpdateGravityBlend(engineRock.dblGravityBlend, dblTargetBlend, engineRock, dblWeightFactor);

            if (engineRock.dblGravityBlend <= 0.001)
                return;

            double dblInwardDot = (dblHeadingX * dblInwardX) + (dblHeadingY * dblInwardY);
            dblInwardDot = Math.Max(-1.0, Math.Min(1.0, dblInwardDot));

            double dblInboundFactor = Math.Max(0.0, dblInwardDot);
            double dblOrbitFactor = engineRock.dblGravityBlend * (1.0 - (dblInboundFactor * 0.85));
            bool bolUseMineGravitySettings = engineRock.enumType == enumType.Mine ||
                                             (engineRock.enumType == enumType.Solid && StaticRock.bolSolidGravity);

            double dblInwardPull = bolUseMineGravitySettings
                ? Math.Max(0.0, StaticRock.dblMineGravityInwardPull)
                : Math.Max(0.0, StaticRock.dblGravityInwardPull);
            double dblCoreAssist = StaticRock.bolGravityAssist ? GetCoreInwardAssist(engineRock, dblShipDistance) : 0.0;
            double dblEffectiveInwardPull = Math.Max(dblInwardPull, dblCoreAssist * 0.55);
            double dblInwardFactor = engineRock.dblGravityBlend * (0.35 + (dblInboundFactor * 0.75)) * dblEffectiveInwardPull;

            double dblDesiredX = dblHeadingX + (dblInwardX * dblInwardFactor) + (dblTangentX * dblOrbitFactor * 0.80);
            double dblDesiredY = dblHeadingY + (dblInwardY * dblInwardFactor) + (dblTangentY * dblOrbitFactor * 0.80);
            double dblDesiredLength = Math.Sqrt((dblDesiredX * dblDesiredX) + (dblDesiredY * dblDesiredY));

            if (dblDesiredLength <= 0.0001)
                return;

            dblDesiredX /= dblDesiredLength;
            dblDesiredY /= dblDesiredLength;

            double dblDesiredAngle = Math.Atan2(dblDesiredY, dblDesiredX) * 180.0 / Math.PI;
            double dblDelta = NormalizeAngleDelta(dblDesiredAngle - engineRock.dblVector);

            double dblTurnCap = (2.0 + (engineRock.dblGravityBlend * Math.Max(1.0, StaticRock.dblGravityTurnStrength))) / dblWeightFactor;
            double dblTurnAmount = Math.Min(Math.Abs(dblDelta), dblTurnCap);

            if (dblTurnAmount > 0.0)
            {
                engineRock.dblVector = (engineRock.dblVector + (Math.Sign(dblDelta) * dblTurnAmount)).NormalizeAngle();
            }
        }

        // Specialized steering for mine entities combining ship and solid influence sources.
        private void ApplyMineGravitySteering(EngineRock engineRock, Point2d ptShipOrigin)
        {
            double dblHeadingX = Math.Cos(engineRock.dblVector.ToRadians());
            double dblHeadingY = Math.Sin(engineRock.dblVector.ToRadians());

            double dblSourceX = 0.0;
            double dblSourceY = 0.0;
            double dblCombinedSourceInfluence = 0.0;
            double dblNearestSourceDistance = double.MaxValue;
            double dblAssistReach = 0.0;

            // Ship -> Mine influence (uses Mine Gravity Reach)
            double dblShipReach = Math.Max(0.0, StaticRock.dblMineGravityReach);
            bool bolShipGravityActive = StaticRock.engineShip != null &&
                                        !StaticRock.engineShip.bolExplode;
            bool bolShipPriorityOverride = false;

            if (StaticRock.bolShipGravity && bolShipGravityActive && dblShipReach > 0.0)
            {
                double dxShip = ptShipOrigin.X - engineRock.ptBlockOrigin.X;
                double dyShip = ptShipOrigin.Y - engineRock.ptBlockOrigin.Y;
                double dblShipDistance = Math.Sqrt((dxShip * dxShip) + (dyShip * dyShip));

                bolShipPriorityOverride = dblShipDistance <= dblShipReach;

                if (dblShipDistance > 0.0001)
                {
                    double dblShipInfluence = GetDistanceBlend(dblShipDistance,
                                                               Math.Max(300.0, dblShipReach),
                                                               Math.Max(100.0, dblShipReach * GetNearRadiusRatio()));

                    if (dblShipInfluence > 0.0)
                    {
                        dblSourceX += (dxShip / dblShipDistance) * dblShipInfluence;
                        dblSourceY += (dyShip / dblShipDistance) * dblShipInfluence;
                        dblCombinedSourceInfluence += dblShipInfluence;
                        dblNearestSourceDistance = Math.Min(dblNearestSourceDistance, dblShipDistance);
                        dblAssistReach = Math.Max(dblAssistReach, dblShipReach);
                    }
                }
            }

            // Solid -> Mine influence (uses Solid Gravity Reach)
            double dblSolidReach = Math.Max(0.0, StaticRock.dblSolidGravityReach);
            if (!bolShipPriorityOverride &&
                TryGetSolidGravitySource(engineRock, dblSolidReach, out Point2d ptSolidOrigin, out double dblSolidDistance))
            {
                double dxSolid = ptSolidOrigin.X - engineRock.ptBlockOrigin.X;
                double dySolid = ptSolidOrigin.Y - engineRock.ptBlockOrigin.Y;

                if (dblSolidDistance > 0.0001)
                {
                    double dblSolidInfluence = GetDistanceBlend(dblSolidDistance,
                                                                Math.Max(300.0, dblSolidReach),
                                                                Math.Max(100.0, dblSolidReach * GetNearRadiusRatio()));

                    if (dblSolidInfluence > 0.0)
                    {
                        dblSourceX += (dxSolid / dblSolidDistance) * dblSolidInfluence;
                        dblSourceY += (dySolid / dblSolidDistance) * dblSolidInfluence;
                        dblCombinedSourceInfluence += dblSolidInfluence;
                        dblNearestSourceDistance = Math.Min(dblNearestSourceDistance, dblSolidDistance);
                        dblAssistReach = Math.Max(dblAssistReach, dblSolidReach);
                    }
                }
            }

            double dblSourceLen = Math.Sqrt((dblSourceX * dblSourceX) + (dblSourceY * dblSourceY));
            if (dblSourceLen <= 0.0001)
            {
                engineRock.dblGravityBlend = UpdateGravityBlend(engineRock.dblGravityBlend, 0.0, engineRock, GetRockWeightFactor(engineRock));
                return;
            }

            double dblInwardX = dblSourceX / dblSourceLen;
            double dblInwardY = dblSourceY / dblSourceLen;

            double dblTangentAX = -dblInwardY;
            double dblTangentAY = dblInwardX;
            double dblTangentBX = -dblTangentAX;
            double dblTangentBY = -dblTangentAY;

            double dblDotA = (dblHeadingX * dblTangentAX) + (dblHeadingY * dblTangentAY);
            double dblTangentX = dblDotA >= 0 ? dblTangentAX : dblTangentBX;
            double dblTangentY = dblDotA >= 0 ? dblTangentAY : dblTangentBY;

            double dblBorderInfluence = GetGravityInfluence(engineRock);
            double dblDistanceInfluence = Math.Min(1.0, dblCombinedSourceInfluence);
            double dblSpeedGravityFactor = GetSpeedGravityFactor(engineRock);
            double dblWeightFactor = GetRockWeightFactor(engineRock);
            double dblMaxInfluence = Math.Max(0.0, Math.Min(1.0, StaticRock.dblGravityMaxInfluence));

            double dblTargetBlend = ((dblBorderInfluence * dblDistanceInfluence * dblSpeedGravityFactor) / dblWeightFactor) * dblMaxInfluence;
            engineRock.dblGravityBlend = UpdateGravityBlend(engineRock.dblGravityBlend, dblTargetBlend, engineRock, dblWeightFactor);

            if (engineRock.dblGravityBlend <= 0.001)
                return;

            double dblInwardDot = (dblHeadingX * dblInwardX) + (dblHeadingY * dblInwardY);
            dblInwardDot = Math.Max(-1.0, Math.Min(1.0, dblInwardDot));

            double dblInboundFactor = Math.Max(0.0, dblInwardDot);
            double dblOrbitFactor = engineRock.dblGravityBlend * (1.0 - (dblInboundFactor * 0.85));
            double dblInwardPull = Math.Max(0.0, StaticRock.dblMineGravityInwardPull);
            double dblCoreAssist = (StaticRock.bolGravityAssist && dblAssistReach > 0.0 && dblNearestSourceDistance < double.MaxValue)
                ? GetCoreInwardAssistForReach(dblNearestSourceDistance, dblAssistReach)
                : 0.0;
            double dblEffectiveInwardPull = Math.Max(dblInwardPull, dblCoreAssist * 0.55);
            double dblInwardFactor = engineRock.dblGravityBlend * (0.35 + (dblInboundFactor * 0.75)) * dblEffectiveInwardPull;

            double dblDesiredX = dblHeadingX + (dblInwardX * dblInwardFactor) + (dblTangentX * dblOrbitFactor * 0.80);
            double dblDesiredY = dblHeadingY + (dblInwardY * dblInwardFactor) + (dblTangentY * dblOrbitFactor * 0.80);
            double dblDesiredLength = Math.Sqrt((dblDesiredX * dblDesiredX) + (dblDesiredY * dblDesiredY));

            if (dblDesiredLength <= 0.0001)
                return;

            dblDesiredX /= dblDesiredLength;
            dblDesiredY /= dblDesiredLength;

            double dblDesiredAngle = Math.Atan2(dblDesiredY, dblDesiredX) * 180.0 / Math.PI;
            double dblDelta = NormalizeAngleDelta(dblDesiredAngle - engineRock.dblVector);

            double dblTurnCap = (2.0 + (engineRock.dblGravityBlend * Math.Max(1.0, StaticRock.dblGravityTurnStrength))) / dblWeightFactor;
            double dblTurnAmount = Math.Min(Math.Abs(dblDelta), dblTurnCap);

            if (dblTurnAmount > 0.0)
                engineRock.dblVector = (engineRock.dblVector + (Math.Sign(dblDelta) * dblTurnAmount)).NormalizeAngle();
        }

        private bool TryGetSolidGravitySource(EngineRock mineRock, double dblSolidReach, out Point2d ptSolidOrigin, out double dblSolidDistance)
        {
            ptSolidOrigin = new Point2d();
            dblSolidDistance = double.MaxValue;

            if (!StaticRock.bolSolidGravity || dblSolidReach <= 0.0 || StaticRock.lstEngineRock == null)
            {
                mineRock.objSolidGravityLock = ObjectId.Null;
                return false;
            }

            // Keep lock while still in range.
            if (!mineRock.objSolidGravityLock.IsNull)
            {
                EngineRock lockedSolid = FindSolidByObjectId(mineRock.objSolidGravityLock);
                if (lockedSolid != null)
                {
                    double dxLocked = lockedSolid.ptBlockOrigin.X - mineRock.ptBlockOrigin.X;
                    double dyLocked = lockedSolid.ptBlockOrigin.Y - mineRock.ptBlockOrigin.Y;
                    double dblLockedDistance = Math.Sqrt((dxLocked * dxLocked) + (dyLocked * dyLocked));

                    if (dblLockedDistance <= dblSolidReach)
                    {
                        ptSolidOrigin = lockedSolid.ptBlockOrigin;
                        dblSolidDistance = dblLockedDistance;
                        return true;
                    }
                }

                mineRock.objSolidGravityLock = ObjectId.Null;
            }

            // Acquire nearest in range when no active lock.
            EngineRock nearestSolid = null;
            double dblMinDistanceSq = double.MaxValue;
            double dblMaxDistanceSq = dblSolidReach * dblSolidReach;

            for (int i = 0; i < StaticRock.lstEngineRock.Count; i++)
            {
                EngineRock candidate = StaticRock.lstEngineRock[i];

                if (candidate == null || candidate.bolExploded || candidate.enumType != enumType.Solid)
                    continue;

                double dx = candidate.ptBlockOrigin.X - mineRock.ptBlockOrigin.X;
                double dy = candidate.ptBlockOrigin.Y - mineRock.ptBlockOrigin.Y;
                double dblDistanceSq = (dx * dx) + (dy * dy);

                if (dblDistanceSq <= dblMaxDistanceSq && dblDistanceSq < dblMinDistanceSq)
                {
                    dblMinDistanceSq = dblDistanceSq;
                    nearestSolid = candidate;
                }
            }

            if (nearestSolid == null)
                return false;

            mineRock.objSolidGravityLock = nearestSolid.acBlkRef.ObjectId;
            ptSolidOrigin = nearestSolid.ptBlockOrigin;
            dblSolidDistance = Math.Sqrt(dblMinDistanceSq);
            return true;
        }

        private EngineRock FindSolidByObjectId(ObjectId objId)
        {
            if (objId.IsNull || StaticRock.lstEngineRock == null)
                return null;

            for (int i = 0; i < StaticRock.lstEngineRock.Count; i++)
            {
                EngineRock candidate = StaticRock.lstEngineRock[i];
                if (candidate == null || candidate.bolExploded || candidate.enumType != enumType.Solid)
                    continue;

                if (candidate.acBlkRef != null && candidate.acBlkRef.ObjectId == objId)
                    return candidate;
            }

            return null;
        }

        // Draws debug boundary polylines for gravity disable and blend regions.
        internal void AddInfluenceBoundaryPolyline()
        {
            if (!StaticRock.bolBoundingBox)
                return;

            if (!_bolBorderCacheReady || _lstBorder == null)
                BeginFrameContext();

            if (_lstBorder == null || _lstBorder.Count < 4)
                return;

            AddInsetBoundaryPolyline(_lstBorder, dblGravityDisableThreshold, 2);
            AddInsetBoundaryPolyline(_lstBorder, dblGravityDisableThreshold + dblGravityBlendWidth, 4);
        }

        // Draws one inset rectangle used as a visual influence boundary.
        private void AddInsetBoundaryPolyline(List<Point2d> lstBorder, double dblInset, int intColor)
        {
            if (lstBorder.Count < 4)
                return;

            double dblLeft = lstBorder[0].X + dblInset;
            double dblRight = lstBorder[1].X - dblInset;
            double dblBottom = lstBorder[0].Y + dblInset;
            double dblTop = lstBorder[3].Y - dblInset;

            if (dblLeft >= dblRight || dblBottom >= dblTop)
                return;

            List<Point2d> lstInfluenceBorder = new List<Point2d>
            {
                new Point2d(dblLeft, dblBottom),
                new Point2d(dblRight, dblBottom),
                new Point2d(dblRight, dblTop),
                new Point2d(dblLeft, dblTop),
                new Point2d(dblLeft, dblBottom)
            };

            clsGetBoundingBox clsGetBoundingBox = new clsGetBoundingBox();
            clsGetBoundingBox.AddBoundingBox(lstInfluenceBorder, intColor);
        }

        // Returns border-based gravity influence factor (0..1) using smooth interpolation.
        private double GetGravityInfluence(EngineRock engineRock)
        {
            if (!TryGetBorderBounds(out double dblLeft, out double dblRight, out double dblBottom, out double dblTop))
                return 1.0;

            Point2d ptRockOrigin = engineRock.ptBlockOrigin;

            double dblDistanceLeft = ptRockOrigin.X - dblLeft;
            double dblDistanceRight = dblRight - ptRockOrigin.X;
            double dblDistanceBottom = ptRockOrigin.Y - dblBottom;
            double dblDistanceTop = dblTop - ptRockOrigin.Y;

            double dblMinBorderDistance = Math.Min(Math.Min(dblDistanceLeft, dblDistanceRight),
                                                   Math.Min(dblDistanceBottom, dblDistanceTop));

            if (dblMinBorderDistance <= dblGravityDisableThreshold)
                return 0.0;

            if (dblMinBorderDistance >= dblGravityDisableThreshold + dblGravityBlendWidth)
                return 1.0;

            double dblT = (dblMinBorderDistance - dblGravityDisableThreshold) / dblGravityBlendWidth;
            return dblT * dblT * (3.0 - (2.0 * dblT));
        }

        // Interpolates angles using shortest-path delta handling.
        private double BlendAngle(double dblFromAngle, double dblToAngle, double dblBlend)
        {
            double dblDelta = NormalizeAngleDelta(dblToAngle - dblFromAngle);
            return (dblFromAngle + (dblDelta * dblBlend)).NormalizeAngle();
        }

        // Detects when a rock near the border is moving outward.
        private bool IsRockNearBorderOutbound(EngineRock engineRock)
        {
            if (!TryGetNearestBorderData(engineRock.ptBlockOrigin, out Point2d ptInwardNormal, out double dblMinBorderDistance))
                return false;

            if (dblMinBorderDistance > dblGravityDisableThreshold)
                return false;

            double dblHeadingX = Math.Cos(engineRock.dblVector.ToRadians());
            double dblHeadingY = Math.Sin(engineRock.dblVector.ToRadians());
            double dblDotInward = (dblHeadingX * ptInwardNormal.X) + (dblHeadingY * ptInwardNormal.Y);

            return dblDotInward < 0.0;
        }

        // Computes speed-based gravity reduction factor.
        private double GetSpeedGravityFactor(EngineRock engineRock)
        {
            double dblSpeedNorm = GetSpeedNorm(engineRock);
            dblSpeedNorm = Math.Pow(dblSpeedNorm, GetSpeedCurvePower());

            return 1.0 - (dblSpeedNorm * GetSpeedGravityReductionMax());
        }

        // Smoothly moves current gravity blend toward target with mass/speed-sensitive rates.
        private double UpdateGravityBlend(double dblCurrentBlend, double dblTargetBlend, EngineRock engineRock, double dblWeightFactor)
        {
            double dblSpeedNorm = GetSpeedNorm(engineRock);

            double dblBlendRiseRateMin = GetBlendRiseRateMin();
            double dblBlendRiseRateMax = GetBlendRiseRateMax();
            double dblRiseRate = dblBlendRiseRateMin + ((1.0 - dblSpeedNorm) * (dblBlendRiseRateMax - dblBlendRiseRateMin));
            double dblFallRate = GetBlendFallRate();
            dblRiseRate /= dblWeightFactor;
            dblFallRate /= Math.Max(1.0, dblWeightFactor * 0.85);
            double dblRate = dblTargetBlend > dblCurrentBlend ? dblRiseRate : dblFallRate;

            if (dblCurrentBlend < dblTargetBlend)
                return Math.Min(dblCurrentBlend + dblRate, dblTargetBlend);

            return Math.Max(dblCurrentBlend - dblRate, dblTargetBlend);
        }

        // Combined resistance to steering from velocity and size-derived mass.
        private double GetRockWeightFactor(EngineRock engineRock)
        {
            double dblSpeedNorm = GetSpeedNorm(engineRock);
            double dblVelocityWeight = 1.0 + (dblSpeedNorm * GetSpeedWeightMax());
            double dblMassWeight = GetRockMassWeight(engineRock);

            return dblVelocityWeight * dblMassWeight;
        }

        // Returns size-based mass multiplier (Large > Medium > Small).
        private double GetRockMassWeight(EngineRock engineRock)
        {
            int intSize = (int)engineRock.enumSize;

            if (intSize == 2) // Large
                return 1.50;

            if (intSize == 1) // Medium
                return 1.00;

            return 0.75; // Small
        }

        // Normalizes rock speed to a 0..1 range from configured min/max speed values.
        private double GetSpeedNorm(EngineRock engineRock)
        {
            double dblMinSpeed = Math.Max(0.01, StaticRock.dblRockMinDistance);
            double dblMaxSpeed = Math.Max(dblMinSpeed + 0.01, StaticRock.dblRockMaxDistance);

            double dblSpeedNorm = (engineRock.dblDistance - dblMinSpeed) / (dblMaxSpeed - dblMinSpeed);
            return Math.Max(0.0, Math.Min(1.0, dblSpeedNorm));
        }

        // Profile-tuned maximum reduction in gravity from speed.
        private double GetSpeedGravityReductionMax()
        {
            switch (GetActiveGravityProfile())
            {
                case enumGravityProfile.Arcade:
                    return 0.55;

                case enumGravityProfile.HeavyGravity:
                    return 0.80;

                default:
                    return 0.70;
            }
        }

        // Profile-tuned minimum rise rate for gravity blending.
        private double GetBlendRiseRateMin()
        {
            switch (GetActiveGravityProfile())
            {
                case enumGravityProfile.Arcade:
                    return 0.08;

                case enumGravityProfile.HeavyGravity:
                    return 0.04;

                default:
                    return 0.05;
            }
        }

        // Profile-tuned maximum rise rate for gravity blending.
        private double GetBlendRiseRateMax()
        {
            switch (GetActiveGravityProfile())
            {
                case enumGravityProfile.Arcade:
                    return 0.22;

                case enumGravityProfile.HeavyGravity:
                    return 0.14;

                default:
                    return 0.17;
            }
        }

        // Profile-tuned fall rate for gravity blending.
        private double GetBlendFallRate()
        {
            switch (GetActiveGravityProfile())
            {
                case enumGravityProfile.Arcade:
                    return 0.25;

                case enumGravityProfile.HeavyGravity:
                    return 0.16;

                default:
                    return 0.20;
            }
        }

        // Profile curve exponent used when mapping speed to gravity resistance.
        private double GetSpeedCurvePower()
        {
            switch (GetActiveGravityProfile())
            {
                case enumGravityProfile.Arcade:
                    return 1.10;

                case enumGravityProfile.HeavyGravity:
                    return 1.60;

                default:
                    return 1.35;
            }
        }

        // Profile-tuned maximum extra weight contribution from speed.
        private double GetSpeedWeightMax()
        {
            switch (GetActiveGravityProfile())
            {
                case enumGravityProfile.Arcade:
                    return 0.60;

                case enumGravityProfile.HeavyGravity:
                    return 1.30;

                default:
                    return 0.95;
            }
        }

        // Distance-based gravity factor from ship reach settings.
        private double GetShipGravityFactor(EngineRock engineRock, double dblShipDistance)
        {
            double dblGravityReach = GetGravityReach(engineRock);

            if (dblGravityReach > 0)
            {
                double dblFar = Math.Max(300.0, GetGravityReach(engineRock));
                double dblNear = Math.Max(100.0, dblFar * GetNearRadiusRatio());
                return GetDistanceBlend(dblShipDistance, dblFar, dblNear);
            }
            else
                return 0;
        }

        // Smoothstep blend between far and near distance bounds.
        private double GetDistanceBlend(double dblDistance, double dblFar, double dblNear)
        {
            if (dblDistance >= dblFar)
                return 0.0;

            if (dblDistance <= dblNear)
                return 1.0;

            double dblT = (dblFar - dblDistance) / (dblFar - dblNear);
            return dblT * dblT * (3.0 - (2.0 * dblT));
        }

        // Profile-tuned ratio that defines near-radius from far reach.
        private double GetNearRadiusRatio()
        {
            switch (GetActiveGravityProfile())
            {
                case enumGravityProfile.Arcade:
                    return 0.30;

                case enumGravityProfile.HeavyGravity:
                    return 0.34;

                default:
                    return 0.32;
            }
        }

        // Returns additional inward assist near ship center so low pull values still allow gravity capture.
        private double GetCoreInwardAssist(EngineRock engineRock, double dblShipDistance)
        {
            double dblFar = Math.Max(300.0, GetGravityReach(engineRock));
            double dblNear = Math.Max(100.0, dblFar * GetNearRadiusRatio());

            if (dblShipDistance >= dblNear)
                return 0.0;

            double dblCore = Math.Max(40.0, dblNear * 0.35);
            if (dblShipDistance <= dblCore)
                return 1.0;

            double dblT = (dblNear - dblShipDistance) / (dblNear - dblCore);
            return dblT * dblT * (3.0 - (2.0 * dblT));
        }

        private double GetCoreInwardAssistForReach(double dblDistance, double dblReach)
        {
            double dblFar = Math.Max(300.0, dblReach);
            double dblNear = Math.Max(100.0, dblFar * GetNearRadiusRatio());

            if (dblDistance >= dblNear)
                return 0.0;

            double dblCore = Math.Max(40.0, dblNear * 0.35);
            if (dblDistance <= dblCore)
                return 1.0;

            double dblT = (dblNear - dblDistance) / (dblNear - dblCore);
            return dblT * dblT * (3.0 - (2.0 * dblT));
        }

        private double GetGravityReach(EngineRock engineRock)
        {
            return engineRock.enumType == enumType.Mine
                ? StaticRock.dblMineGravityReach
                : StaticRock.dblGravityReach;
        }

        // Maps current UI-selected profile string to internal profile enum.
        private enumGravityProfile GetActiveGravityProfile()
        {
            if (string.Equals(StaticRock.strGravityProfile, "Arcade", StringComparison.OrdinalIgnoreCase))
                return enumGravityProfile.Arcade;

            if (string.Equals(StaticRock.strGravityProfile, "HeavyGravity", StringComparison.OrdinalIgnoreCase))
                return enumGravityProfile.HeavyGravity;

            return enumGravityProfile.Balanced;
        }

        // Gets closest border edge data and its inward normal.
        private bool TryGetNearestBorderData(Point2d ptRockOrigin, out Point2d ptInwardNormal, out double dblMinBorderDistance)
        {
            ptInwardNormal = new Point2d(0.0, 0.0);
            dblMinBorderDistance = double.MaxValue;

            if (!TryGetBorderBounds(out double dblLeft, out double dblRight, out double dblBottom, out double dblTop))
                return false;

            double dblDistanceLeft = ptRockOrigin.X - dblLeft;
            double dblDistanceRight = dblRight - ptRockOrigin.X;
            double dblDistanceBottom = ptRockOrigin.Y - dblBottom;
            double dblDistanceTop = dblTop - ptRockOrigin.Y;

            dblMinBorderDistance = dblDistanceLeft;
            ptInwardNormal = new Point2d(1.0, 0.0);

            if (dblDistanceRight < dblMinBorderDistance)
            {
                dblMinBorderDistance = dblDistanceRight;
                ptInwardNormal = new Point2d(-1.0, 0.0);
            }

            if (dblDistanceBottom < dblMinBorderDistance)
            {
                dblMinBorderDistance = dblDistanceBottom;
                ptInwardNormal = new Point2d(0.0, 1.0);
            }

            if (dblDistanceTop < dblMinBorderDistance)
            {
                dblMinBorderDistance = dblDistanceTop;
                ptInwardNormal = new Point2d(0.0, -1.0);
            }

            return true;
        }

        // Returns cached border bounds, building the cache if needed.
        private bool TryGetBorderBounds(out double dblLeft, out double dblRight, out double dblBottom, out double dblTop)
        {
            if (!_bolBorderCacheReady)
                BeginFrameContext();

            if (!_bolBorderCacheReady)
            {
                dblLeft = 0.0;
                dblRight = 0.0;
                dblBottom = 0.0;
                dblTop = 0.0;
                return false;
            }

            dblLeft = _dblBorderLeft;
            dblRight = _dblBorderRight;
            dblBottom = _dblBorderBottom;
            dblTop = _dblBorderTop;
            return true;
        }

        // Normalizes angle delta to [-180, 180].
        private double NormalizeAngleDelta(double dblAngleDelta)
        {
            while (dblAngleDelta > 180)
                dblAngleDelta -= 360;

            while (dblAngleDelta < -180)
                dblAngleDelta += 360;

            return dblAngleDelta;
        }
    }
}