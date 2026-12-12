using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameLoop.Navigation;
using AutoRoids.GameLoop.Movement;
using AutoRoids.Gravity;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace AutoRoids.Engine.EngineUpdate
{
    // Updates rock simulation state and renders all cached scene geometry each frame.
    internal class clsUpdateRock
    {
        private sealed class BlockShadowState
        {
            internal bool HasTransform;
            internal Point3d Position;
            internal double Rotation;
            internal bool HasVisible;
            internal bool Visible;
        }

        private readonly clsWrap _clsWrap = new clsWrap();
        private readonly clsGravityOrbit _clsGravityOrbit = new clsGravityOrbit();
        private readonly NavigationManager _navigationManager = new NavigationManager();
        private readonly MineSteeringController _mineSteeringController = new MineSteeringController();
        private readonly List<int> _mineIndices = new List<int>(128);
        private readonly Dictionary<ObjectId, BlockShadowState> _lstBlockShadow = new Dictionary<ObjectId, BlockShadowState>();
        private long _lastMineUpdateTicks;

        private readonly clsCacheGetBullet _clsCacheGetBullet = new clsCacheGetBullet();
        private readonly clsCacheGetExplode _clsCacheGetExplode = new clsCacheGetExplode();
        private readonly clsCacheGetDebris _clsCacheGetDebris = new clsCacheGetDebris();
        private readonly clsCacheGetBoundingBox _clsCacheGetBoundingBox = new clsCacheGetBoundingBox();
        private readonly clsCacheGetVector _clsCacheGetVector = new clsCacheGetVector();
        private readonly clsUpdateArrow _clsUpdateArrow = new clsUpdateArrow();
        private readonly clsUpdateBlocked _clsUpdateBlocked = new clsUpdateBlocked();
        private readonly List<Point2d> _lstVectorPoints = new List<Point2d>(2);
        private const double dblTransformTolerance = 0.0001;

        // Applies gravity-orbit and border-rule motion updates for every rock-like entity.
        internal void UpdateRockDataFrame()
        {
            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;

            long nowTicks = Stopwatch.GetTimestamp();
            double dtSeconds = 1.0 / 60.0;
            if (_lastMineUpdateTicks > 0)
            {
                dtSeconds = (nowTicks - _lastMineUpdateTicks) / (double)Stopwatch.Frequency;
                if (dtSeconds < 0.0001)
                    dtSeconds = 0.0001;
                else if (dtSeconds > 0.25)
                    dtSeconds = 0.25;
            }
            _lastMineUpdateTicks = nowTicks;

            _clsGravityOrbit.BeginFrameContext();
            _clsGravityOrbit.AddInfluenceBoundaryPolyline();

            bool bolUseMineNavigation = StaticRock.bolMineFlowFieldNavigation &&
                                        StaticRock.engineShip != null &&
                                        !StaticRock.engineShip.bolExplode;

            if (bolUseMineNavigation)
            {
                _mineIndices.Clear();

                if (lstEngineRock != null)
                {
                    for (int i = 0; i < lstEngineRock.Count; i++)
                    {
                        EngineRock mine = lstEngineRock[i];
                        if (mine != null && !mine.bolExploded && mine.enumType == Common.Enum.enumType.Mine)
                            _mineIndices.Add(i);
                    }
                }

                _mineSteeringController.BeginFrame(lstEngineRock, _mineIndices);
                _navigationManager.Update(StaticRock.engineShip.ptBlockOrigin, lstEngineRock);
            }

            if (lstEngineRock != null)
            {
                for (int i = 0; i < lstEngineRock.Count; i++)
                {
                    EngineRock engineRock = lstEngineRock[i];
                    engineRock.Physics.Advance(StaticRock.bolRockPhysics &&
                        engineRock.enumType == Common.Enum.enumType.Rock, StaticRock.dblBallSquish, dtSeconds);

                    bool bolMineSteering = bolUseMineNavigation &&
                                           engineRock.enumType == Common.Enum.enumType.Mine &&
                                           !IsMineGravityAffecting(engineRock, lstEngineRock);
                    if (bolMineSteering)
                    {
                        _mineSteeringController.UpdateMine(ref engineRock, _navigationManager, lstEngineRock, dtSeconds);
                        engineRock.dblCurrentRotation =
                            (engineRock.dblCurrentRotation + engineRock.dblNextRotation).NormalizeAngle();
                    }
                    else
                    {
                        engineRock = _clsGravityOrbit.UpdateRockOrbit(engineRock);
                        engineRock.dblCurrentRotation =
                            (engineRock.dblCurrentRotation += engineRock.dblNextRotation).NormalizeAngle();
                    }

                    bool bolBorderHandled = false;

                    if (engineRock.enumType == Common.Enum.enumType.Rock)
                    {
                        if (StaticRock.bolRockBorderBounce)
                            bolBorderHandled = _clsWrap.BounceRock(ref engineRock);
                        else
                            bolBorderHandled = _clsWrap.WrapRock(ref engineRock);
                    }
                    else if (engineRock.enumType == Common.Enum.enumType.Base ||
                             engineRock.enumType == Common.Enum.enumType.Mine ||
                             engineRock.enumType == Common.Enum.enumType.Solid)
                    {
                        bolBorderHandled = _clsWrap.BounceRock(ref engineRock);
                    }

                    if (bolBorderHandled)
                        engineRock.bolSuspendGravityUntilWrap = false;

                    Bounce.clsGenerateBall.UpdateBallContact(ref engineRock);
                    lstEngineRock[i] = engineRock;
                }
            }
        }

        private bool IsMineGravityAffecting(EngineRock mine, List<EngineRock> lstEngineRock)
        {
            if (mine.enumType != Common.Enum.enumType.Mine || StaticRock.engineShip == null)
                return false;

            bool bolShipGravityActive = StaticRock.bolShipGravity && !StaticRock.engineShip.bolExplode;
            if (bolShipGravityActive)
            {
                double dblShipReach = Math.Max(0.0, StaticRock.dblMineGravityReach);
                if (dblShipReach > 0.0)
                {
                    if (mine.ptBlockOrigin.GetDistance(StaticRock.engineShip.ptBlockOrigin) <= dblShipReach)
                        return true;
                }
            }

            if (!StaticRock.bolSolidGravity || lstEngineRock == null)
                return false;

            double dblSolidReach = Math.Max(0.0, StaticRock.dblSolidGravityReach);
            if (dblSolidReach <= 0.0)
                return false;

            double dblSolidReachSq = dblSolidReach * dblSolidReach;
            for (int i = 0; i < lstEngineRock.Count; i++)
            {
                EngineRock candidate = lstEngineRock[i];
                if (candidate == null || candidate.bolExploded || candidate.enumType != Common.Enum.enumType.Solid)
                    continue;

                double dx = candidate.ptBlockOrigin.X - mine.ptBlockOrigin.X;
                double dy = candidate.ptBlockOrigin.Y - mine.ptBlockOrigin.Y;
                double distSq = (dx * dx) + (dy * dy);
                if (distSq <= dblSolidReachSq)
                    return true;
            }

            return false;
        }

        // Updates all renderable objects in deterministic draw/update order.
        internal void UpdateGraphics(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            ProcessRock(acTrans, acDb);

            ProcessShip(acTrans);

            ProcessShield(acTrans);

            ProcessBullet(acTrans, acDb, acBlkTbl);

            ProcessExplode(acTrans, acDb, acBlkTbl);

            ProcessDebris(acTrans, acDb);

            ProcessBoundingBox(acTrans, acDb);

            _clsUpdateArrow.ProcessMineDirectionDebug(acTrans, acDb, acBlkTbl);

            _clsUpdateBlocked.ProcessMineBlockedDebug(acTrans, acDb, acBlkTbl);
        }

        // Synchronizes rock block references + vector lines, and removes exploded entities.
        internal void ProcessRock(Transaction acTrans, Database acDb)
        {
            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;

            if (lstEngineRock != null)
            {
                for (int i = lstEngineRock.Count - 1; i >= 0; i--)
                {
                    EngineRock engineRock = lstEngineRock[i];

                    ProcessVector(acTrans, acDb, engineRock);
                    ProcessPhysicsOutline(acTrans, acDb, engineRock);

                    if (engineRock.acBlkRef.IsValid(acTrans))
                    {
                        if (!engineRock.bolExploded)
                        {
                            Point3d ptTarget = engineRock.ptBlockOrigin.ToPoint3d();
                            double dblTargetRotation = engineRock.dblCurrentRotation.ToRadians();
                            BlockShadowState shadow = GetOrCreateShadow(engineRock.acBlkRef.ObjectId);

                            bool bolNeedsPosition = !shadow.HasTransform || !ArePointsEqual(shadow.Position, ptTarget);
                            bool bolNeedsRotation = !shadow.HasTransform || !AreClose(shadow.Rotation, dblTargetRotation);

                            if (bolNeedsPosition || bolNeedsRotation)
                            {
                                BlockReference acBlkRef = acTrans.GetObject(engineRock.acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
                                if (acBlkRef != null)
                                {
                                    if (bolNeedsPosition)
                                        acBlkRef.Position = ptTarget;

                                    if (bolNeedsRotation)
                                        acBlkRef.Rotation = dblTargetRotation;
                                }
                            }

                            shadow.HasTransform = true;
                            shadow.Position = ptTarget;
                            shadow.Rotation = dblTargetRotation;
                        }
                        else
                        {
                            BlockReference acBlkRef = acTrans.GetObject(engineRock.acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
                            acBlkRef.Erase();
                            RemoveShadow(engineRock.acBlkRef.ObjectId);

                            Polyline acPline = acTrans.GetObject(engineRock.acPline.ObjectId, OpenMode.ForWrite) as Polyline;
                            acPline.Erase();

                            lstEngineRock.RemoveAt(i);
                        }
                    }
                }
            }
        }

        private void ProcessPhysicsOutline(Transaction transaction, Database database, EngineRock rock)
        {
            bool enabled = StaticRock.bolRockPhysics && !rock.bolExploded &&
                rock.enumType == Common.Enum.enumType.Rock;
            if (!enabled)
            {
                if (!rock.objPhysicsOutline.IsNull && rock.objPhysicsOutline.IsValid && !rock.objPhysicsOutline.IsErased)
                    transaction.GetObject(rock.objPhysicsOutline, OpenMode.ForWrite).Erase();
                rock.objPhysicsOutline = ObjectId.Null;
                if (rock.bolPhysicsBlockVisible.HasValue && rock.acBlkRef.IsValid(transaction))
                {
                    var block = (BlockReference)transaction.GetObject(rock.acBlkRef.ObjectId, OpenMode.ForWrite);
                    block.Visible = rock.bolPhysicsBlockVisible.Value;
                }
                rock.bolPhysicsBlockVisible = null;
                return;
            }

            if (!rock.acBlkRef.IsValid(transaction))
                return;
            var original = (BlockReference)transaction.GetObject(rock.acBlkRef.ObjectId, OpenMode.ForWrite);
            if (!rock.bolPhysicsBlockVisible.HasValue)
                rock.bolPhysicsBlockVisible = original.Visible;
            original.Visible = false;

            Polyline outline;
            if (rock.objPhysicsOutline.IsNull || !rock.objPhysicsOutline.IsValid || rock.objPhysicsOutline.IsErased)
            {
                outline = new Polyline(rock.lstMatrix3d.Count) { Closed = true };
                outline.SetDatabaseDefaults(database);
                outline.LayerId = original.LayerId;
                outline.ColorIndex = rock.intColorIndex;
                for (int i = 0; i < rock.lstMatrix3d.Count; i++)
                    outline.AddVertexAt(i, rock.lstMatrix3d[i], 0.0, 0.0, 0.0);
                var modelSpace = (BlockTableRecord)transaction.GetObject(
                    SymbolUtilityServices.GetBlockModelSpaceId(database), OpenMode.ForWrite);
                rock.objPhysicsOutline = modelSpace.AppendEntity(outline);
                transaction.AddNewlyCreatedDBObject(outline, true);
            }
            else
            {
                outline = (Polyline)transaction.GetObject(rock.objPhysicsOutline, OpenMode.ForWrite);
                while (outline.NumberOfVertices > rock.lstMatrix3d.Count)
                    outline.RemoveVertexAt(outline.NumberOfVertices - 1);
                for (int i = 0; i < rock.lstMatrix3d.Count; i++)
                {
                    if (i < outline.NumberOfVertices)
                        outline.SetPointAt(i, rock.lstMatrix3d[i]);
                    else
                        outline.AddVertexAt(i, rock.lstMatrix3d[i], 0.0, 0.0, 0.0);
                }
                outline.Closed = true;
            }
            outline.Visible = rock.bolPhysicsBlockVisible.Value;
        }

        // Draws/updates per-rock gravity line vectors when enabled.
        private void ProcessVector(Transaction acTrans, Database acDb, EngineRock engineRock)
        {
            if (!StaticRock.bolGravityLines)
            {
                Polyline acPlineHidden = acTrans.GetObject(engineRock.acPline.ObjectId, OpenMode.ForWrite) as Polyline;
                if (acPlineHidden.Visible)
                    acPlineHidden.Visible = false;
                return;
            }

            if (TryGetGravityLineSource(engineRock, out Point2d ptSource, out bool bolMineTrackingLine))
            {
                Point2d ptRock = engineRock.ptBlockOrigin;
                Point2d pt1;
                Point2d pt2;
                double dblGapLength;

                if (bolMineTrackingLine)
                {
                    pt1 = ptSource;
                    pt2 = ptRock;
                    dblGapLength = GetLength(pt1, pt2);
                }
                else
                {
                    const double dblSourceOffset = 100.0;
                    double dblRockOffset = 150.0;

                    if (engineRock.enumSize == Common.Enum.enumSize.Medium)
                        dblRockOffset = 100.0;

                    if (engineRock.enumSize == Common.Enum.enumSize.Small)
                        dblRockOffset = 65.0;

                    pt1 = GetPointAlongLine(ptSource, ptRock, dblSourceOffset);
                    pt2 = GetPointAlongLine(ptRock, ptSource, dblRockOffset);
                    dblGapLength = GetLength(ptSource, ptRock) - (dblSourceOffset + dblRockOffset);
                }

                Polyline acPline = acTrans.GetObject(engineRock.acPline.ObjectId, OpenMode.ForWrite) as Polyline;

                if (dblGapLength < 1)
                {
                    if (acPline.Visible)
                        acPline.Visible = false;
                }
                else
                {
                    _lstVectorPoints.Clear();
                    _lstVectorPoints.Add(pt1);
                    _lstVectorPoints.Add(pt2);
                    _clsCacheGetVector.ModifyPolyline(acTrans, acPline, _lstVectorPoints, engineRock.intColorIndex, 1);
                    if (!acPline.Visible)
                        acPline.Visible = true;
                }
            }
            else
            {
                Polyline acPline = acTrans.GetObject(engineRock.acPline.ObjectId, OpenMode.ForWrite) as Polyline;
                if (acPline.Visible)
                    acPline.Visible = false;
            }
        }

        // Resolves gravity-line source for rock or mine types.
        // Mines can target ship or nearest solid, while regular rocks target ship blend.
        private bool TryGetGravityLineSource(EngineRock engineRock, out Point2d ptSource, out bool bolMineTrackingLine)
        {
            bolMineTrackingLine = false;
            ptSource = new Point2d();

            if (StaticRock.engineShip == null)
                return false;

            Point2d ptShip = StaticRock.engineShip.ptBlockOrigin;

            if (engineRock.enumType == Common.Enum.enumType.Mine)
            {
                if (ShouldShowShipGravityLine(engineRock))
                {
                    ptSource = ptShip;
                    bolMineTrackingLine = true;
                    return true;
                }

                if (StaticRock.bolSolidGravity && TryGetNearestSolidOrigin(engineRock, out Point2d ptSolid))
                {
                    ptSource = ptSolid;
                    bolMineTrackingLine = true;
                    return true;
                }

                return false;
            }

            if (engineRock.dblGravityBlend > 0)
            {
                ptSource = ptShip;
                return true;
            }

            return false;
        }

        // Finds nearest valid solid origin for mine gravity targeting with lock reuse.
        private bool TryGetNearestSolidOrigin(EngineRock mineRock, out Point2d ptSolidOrigin)
        {
            ptSolidOrigin = new Point2d();

            if (StaticRock.lstEngineRock == null || StaticRock.lstEngineRock.Count == 0)
                return false;

            double dblSolidReach = Math.Max(0.0, StaticRock.dblSolidGravityReach);
            if (dblSolidReach <= 0.0)
                return false;

            double dblMaxDistSq = dblSolidReach * dblSolidReach;

            if (!mineRock.objSolidGravityLock.IsNull)
            {
                for (int i = 0; i < StaticRock.lstEngineRock.Count; i++)
                {
                    EngineRock locked = StaticRock.lstEngineRock[i];

                    if (locked == null || locked.bolExploded || locked.enumType != Common.Enum.enumType.Solid)
                        continue;

                    if (locked.acBlkRef == null || locked.acBlkRef.ObjectId != mineRock.objSolidGravityLock)
                        continue;

                    double dxLocked = locked.ptBlockOrigin.X - mineRock.ptBlockOrigin.X;
                    double dyLocked = locked.ptBlockOrigin.Y - mineRock.ptBlockOrigin.Y;
                    double dblLockedDistSq = (dxLocked * dxLocked) + (dyLocked * dyLocked);

                    if (dblLockedDistSq <= dblMaxDistSq)
                    {
                        ptSolidOrigin = locked.ptBlockOrigin;
                        return true;
                    }

                    break;
                }
            }

            bool bolFound = false;
            double dblMinDistSq = double.MaxValue;

            for (int i = 0; i < StaticRock.lstEngineRock.Count; i++)
            {
                EngineRock candidate = StaticRock.lstEngineRock[i];

                if (candidate == null || candidate.bolExploded || candidate.enumType != Common.Enum.enumType.Solid)
                    continue;

                double dx = candidate.ptBlockOrigin.X - mineRock.ptBlockOrigin.X;
                double dy = candidate.ptBlockOrigin.Y - mineRock.ptBlockOrigin.Y;
                double dblDistSq = (dx * dx) + (dy * dy);

                if (dblDistSq <= dblMaxDistSq && dblDistSq < dblMinDistSq)
                {
                    dblMinDistSq = dblDistSq;
                    ptSolidOrigin = candidate.ptBlockOrigin;
                    bolFound = true;
                }
            }

            return bolFound;
        }

        // Determines whether ship->mine tracking line should be visible under current rules.
        private bool ShouldShowShipGravityLine(EngineRock engineRock)
        {
            if (!StaticRock.bolShipGravity || StaticRock.engineShip == null)
                return false;

            if (StaticRock.engineShip.bolExplode)
                return false;

            if (engineRock.enumType != Common.Enum.enumType.Mine)
                return false;

            double dblReach = Math.Max(0.0, StaticRock.dblMineGravityReach);
            if (dblReach <= 0.0)
                return false;

            Point2d ptShip = StaticRock.engineShip.ptBlockOrigin;
            return GetLength(ptShip, engineRock.ptBlockOrigin) <= dblReach;
        }

        // Tolerance-based transform checks prevent redundant AutoCAD property writes.
        private static bool ArePointsEqual(Point3d pt1, Point3d pt2)
        {
            return AreClose(pt1.X, pt2.X) &&
                   AreClose(pt1.Y, pt2.Y) &&
                   AreClose(pt1.Z, pt2.Z);
        }

        private static bool AreClose(double x, double y)
        {
            return Math.Abs(x - y) <= dblTransformTolerance;
        }

        // Basic 2D length helper used by vector line gap calculations.
        internal double GetLength(Point2d pt1, Point2d pt2)
        {
            double dx = pt2.X - pt1.X;
            double dy = pt2.Y - pt1.Y;
            return Math.Sqrt((dx * dx) + (dy * dy));
        }

        // Returns a point shifted from ptA toward ptB by fixed linear distance.
        private Point2d GetPointAlongLine(Point2d ptA, Point2d ptB, double distanceAlong = 100.0)
        {
            double dx = ptB.X - ptA.X;
            double dy = ptB.Y - ptA.Y;
            double len = Math.Sqrt((dx * dx) + (dy * dy));

            if (len < 0.0001)
                return ptA; // same point / invalid line length

            double ux = dx / len;
            double uy = dy / len;

            return new Point2d(
                ptA.X + (ux * distanceAlong),
                ptA.Y + (uy * distanceAlong));
        }

        internal void ProcessShield(Transaction acTrans)
        {
            EngineShip EngineShip = StaticRock.engineShip;
            for (int i = 0; i < EngineShip.lstBlkRefShield.Count; i++)
            {
                BlockReference acBlkRef = EngineShip.lstBlkRefShield[i];
                if (acBlkRef.IsValid(acTrans))
                {
                    BlockShadowState shadow = GetOrCreateShadow(acBlkRef.ObjectId);
                    if (EngineShip.bolVisibleShield)
                    {
                        double dblTargetRotation = EngineShip.lstRotationShield[i].ToRadians();
                        Point3d ptTarget = EngineShip.ptBlockOrigin.ToPoint3d();
                        bool bolNeedsVisible = !shadow.HasVisible || !shadow.Visible;
                        bool bolNeedsPosition = !shadow.HasTransform || !ArePointsEqual(shadow.Position, ptTarget);
                        bool bolNeedsRotation = !shadow.HasTransform || !AreClose(shadow.Rotation, dblTargetRotation);

                        if (bolNeedsVisible || bolNeedsPosition || bolNeedsRotation)
                        {
                            BlockReference acShieldRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
                            if (acShieldRef != null)
                            {
                                if (bolNeedsVisible)
                                    acShieldRef.Visible = true;

                                if (bolNeedsRotation)
                                    acShieldRef.Rotation = dblTargetRotation;

                                if (bolNeedsPosition)
                                    acShieldRef.Position = ptTarget;
                            }
                        }

                        shadow.HasVisible = true;
                        shadow.Visible = true;
                        shadow.HasTransform = true;
                        shadow.Position = ptTarget;
                        shadow.Rotation = dblTargetRotation;
                    }
                    else
                    {
                        bool bolNeedsVisible = !shadow.HasVisible || shadow.Visible;
                        if (bolNeedsVisible)
                        {
                            BlockReference acShieldRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
                            if (acShieldRef != null)
                                acShieldRef.Visible = false;
                        }

                        shadow.HasVisible = true;
                        shadow.Visible = false;
                    }
                }
                else
                    RemoveShadow(acBlkRef.ObjectId);
            }
        }

        internal void ProcessShip(Transaction acTrans)
        {
            EngineShip EngineShip = StaticRock.engineShip;
            for (int i = 0; i < EngineShip.lstBlkRefShip.Count; i++)
            {
                BlockReference acBlkRef = EngineShip.lstBlkRefShip[i];
                if (acBlkRef.IsValid(acTrans))
                {
                    Point3d ptTarget = EngineShip.ptBlockOrigin.ToPoint3d();
                    double dblTargetRotation = EngineShip.dblCurrentRotation.ToRadians();
                    bool bolVisible;

                    if (i == 1)
                    {
                        if (!EngineShip.bolExplode)
                            bolVisible = EngineShip.bolVisibleThrust;
                        else
                            bolVisible = false;
                    }
                    else
                    {
                        if (!EngineShip.bolExplode)
                            bolVisible = true;
                        else
                            bolVisible = false;
                    }

                    BlockShadowState shadow = GetOrCreateShadow(acBlkRef.ObjectId);
                    bool bolNeedsPosition = !shadow.HasTransform || !ArePointsEqual(shadow.Position, ptTarget);
                    bool bolNeedsRotation = !shadow.HasTransform || !AreClose(shadow.Rotation, dblTargetRotation);
                    bool bolNeedsVisible = !shadow.HasVisible || shadow.Visible != bolVisible;

                    if (bolNeedsPosition || bolNeedsRotation || bolNeedsVisible)
                    {
                        BlockReference acShipRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
                        if (acShipRef != null)
                        {
                            if (bolNeedsPosition)
                                acShipRef.Position = ptTarget;

                            if (bolNeedsRotation)
                                acShipRef.Rotation = dblTargetRotation;

                            if (bolNeedsVisible)
                                acShipRef.Visible = bolVisible;
                        }
                    }

                    shadow.HasTransform = true;
                    shadow.Position = ptTarget;
                    shadow.Rotation = dblTargetRotation;
                    shadow.HasVisible = true;
                    shadow.Visible = bolVisible;
                }
                else
                    RemoveShadow(acBlkRef.ObjectId);
            }
        }

        private BlockShadowState GetOrCreateShadow(ObjectId objId)
        {
            if (!_lstBlockShadow.TryGetValue(objId, out BlockShadowState state))
            {
                state = new BlockShadowState();
                _lstBlockShadow[objId] = state;
            }

            return state;
        }

        private void RemoveShadow(ObjectId objId)
        {
            if (objId.IsNull)
                return;

            _lstBlockShadow.Remove(objId);
        }

        internal void ProcessBullet(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            _clsCacheGetBullet.HideBullet(acTrans);

            if (StaticRock.lstBullets != null)
            {
                for (int i = 0; i < StaticRock.lstBullets.Count; i++)
                {
                    EngineBullet engineBullet = StaticRock.lstBullets[i];

                    _clsCacheGetBullet.GetBullet(acTrans, acDb, acBlkTbl, engineBullet.ptOrigin, engineBullet.intColor);
                }
            }
        }

        internal void ProcessExplode(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            if (StaticRock.lstExplode != null)
            {
                _clsCacheGetExplode.HideExplode(acTrans);

                for (int i = 0; i < StaticRock.lstExplode.Count; i++)
                {
                    EngineExplode engineExplode = StaticRock.lstExplode[i];

                    _clsCacheGetExplode.GetExplode(acTrans, acDb, acBlkTbl, engineExplode.ptOrigin, engineExplode.intColor);
                }
            }
        }

        internal void ProcessDebris(Transaction acTrans, Database acDb)
        {
            if (StaticRock.lstShipDebris != null)
            {
                if (StaticRock.lstShipDebris.Count > 0)
                {
                    List<Point2d> lstPoints = new List<Point2d>(2) { new Point2d(), new Point2d() };

                    for (int i = 0; i < StaticRock.lstShipDebris.Count; i++)
                    {
                        EngineShipDebris ShipDebris = StaticRock.lstShipDebris[i];

                        for (int j = 0; j < ShipDebris.lstLine.Count; j++)
                        {
                            lstPoints[0] = ShipDebris.lstLine[j].ptStart;
                            lstPoints[1] = ShipDebris.lstLine[j].ptEnd;
                            _clsCacheGetDebris.GetDebris(acTrans, acDb, lstPoints, ShipDebris.intColor, ShipDebris.dblLineWidth);
                        }
                    }
                }
                else
                    _clsCacheGetDebris.HideDebris(acTrans);
            }
        }

        internal void ProcessBoundingBox(Transaction acTrans, Database acDb)
        {
            if (StaticRock.lstBoundingBox != null)
            {
                if (StaticRock.lstBoundingBox.Count > 0)
                {
                    _clsCacheGetBoundingBox.HideRemaining(acTrans);

                    for (int i = 0; i < StaticRock.lstBoundingBox.Count; i++)
                    {
                        EngineBoundingBox shipDebris = StaticRock.lstBoundingBox[i];
                        List<Point2d> lstPoints = shipDebris.lstLine.LineToPoint();
                        _clsCacheGetBoundingBox.GetPolyline(acTrans, acDb, lstPoints, shipDebris.intColor, 1, "Continuous");
                    }
                }
                else
                    _clsCacheGetBoundingBox.HidePolyline(acTrans);
            }
        }

        //internal void ProcessVector(Transaction acTrans, Database acDb)
        //{
        //    if (StaticRock.lstVector != null)
        //    {
        //        if (StaticRock.lstVector.Count > 0)
        //        {
        //            _clsCacheGetVector.HideRemaining(acTrans);

        //            List<Point2d> lstPoints = new List<Point2d>(2) { new Point2d(), new Point2d() };

        //            for (int i = 0; i < StaticRock.lstVector.Count; i++)
        //            {
        //                EngineVector ShipDebris = StaticRock.lstVector[i];

        //                for (int j = 0; j < ShipDebris.lstLine.Count; j++)
        //                {
        //                    lstPoints[0] = ShipDebris.lstLine[j].ptStart;
        //                    lstPoints[1] = ShipDebris.lstLine[j].ptEnd;
        //                    _clsCacheGetVector.GetPolyline(acTrans, acDb, lstPoints, ShipDebris.intColor, 1);
        //                }
        //            }
        //        }
        //        else
        //            _clsCacheGetVector.HidePolyline(acTrans);
        //    }
        //}
    }

  
}
