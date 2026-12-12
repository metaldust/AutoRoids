using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.CreateLevel;
using AutoRoids.GameLoop.CellTracking;
using AutoRoids.GameLoop.Movement;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace AutoRoids.GameLoop.Fire
{
    internal class clsFireCollision
    {
        private const double dblPairBounceCooldownMs = 45.0;
        private const double dblForceReflectOverlap = 0.06;
        private const double dblMinSeparatingNormalSpeed = 0.05;
        private const int intMaxPairCooldownEntries = 5000;

        private readonly clsGetInsideBoundary _clsGetInsideBoundary = new clsGetInsideBoundary();
        private readonly clsCreateExplode _clsCreateExplode = new clsCreateExplode();
        private readonly clsCellTracking _clsCellTracking = new clsCellTracking();
        private readonly Dictionary<long, long> _pairBounceCooldownTicks = new Dictionary<long, long>();
        private readonly List<SoftContact> _softContacts = new List<SoftContact>();
        private readonly clsUpdateMatrix _softContactMatrix = new clsUpdateMatrix();
        private readonly clsGetBoundingBox _softContactBounds = new clsGetBoundingBox();

        private sealed class SoftContact
        {
            internal EngineRock First;
            internal EngineRock Second;
            internal double NormalX;
            internal double NormalY;
            internal double InitialSeparation;
            internal double Extent;
            internal bool Released;
        }

        internal static double GetGridCellSize()
        {
            return clsCellTracking.GetGridCellSize();
        }

        private static long MakePairKey(int i, int j)
        {
            if (i < j)
                return ((long)i << 32) | (uint)j;

            return ((long)j << 32) | (uint)i;
        }

        private static List<enumType> GetTransferSpeedExcludedTypes()
        {
            return new List<enumType>
            {
                enumType.Base,
                enumType.Mine
            };
        }

        private static bool TryGetRockBounds(EngineRock rock, out double left, out double right, out double bottom, out double top)
        {
            left = 0;
            right = 0;
            bottom = 0;
            top = 0;

            List<Point2d> lstBox = rock.lstBoundingBox;
            if (HasBox(lstBox))
            {
                left = lstBox[0].X;
                right = lstBox[1].X;
                bottom = lstBox[0].Y;
                top = lstBox[3].Y;
                return true;
            }

            List<Point2d> lstMatrix = rock.lstMatrix3d;
            if (lstMatrix == null || lstMatrix.Count == 0)
                return false;

            left = lstMatrix[0].X;
            right = left;
            bottom = lstMatrix[0].Y;
            top = bottom;

            for (int i = 1; i < lstMatrix.Count; i++)
            {
                Point2d pt = lstMatrix[i];

                if (pt.X < left) left = pt.X;
                if (pt.X > right) right = pt.X;
                if (pt.Y < bottom) bottom = pt.Y;
                if (pt.Y > top) top = pt.Y;
            }

            return true;
        }

        private static bool HasBox(List<Point2d> lstBox)
        {
            return lstBox != null && lstBox.Count >= 4;
        }

        private bool HasSoftContact(EngineRock first, EngineRock second)
        {
            foreach (SoftContact contact in _softContacts)
                if ((contact.First == first && contact.Second == second) ||
                    (contact.First == second && contact.Second == first))
                    return true;
            return false;
        }

        private static bool IsStatic(EngineRock rock)
        {
            return rock.enumType == enumType.Base || rock.enumType == enumType.Solid;
        }

        private static double ContactExtent(EngineRock rock, double nx, double ny)
        {
            List<Point2d> box = rock.lstBoundingBox;
            return Math.Max(Math.Abs(box[0].X - rock.ptBlockOrigin.X), Math.Abs(box[1].X - rock.ptBlockOrigin.X)) * Math.Abs(nx) +
                   Math.Max(Math.Abs(box[0].Y - rock.ptBlockOrigin.Y), Math.Abs(box[3].Y - rock.ptBlockOrigin.Y)) * Math.Abs(ny);
        }

        private bool TryBeginSoftContact(EngineRock first, EngineRock second, bool allowReflection)
        {
            if (!allowReflection || !StaticRock.bolRockPhysics || StaticRock.dblBallSquish <= 0.0 ||
                (first.enumType != enumType.Rock && second.enumType != enumType.Rock) ||
                (first.enumType != enumType.Rock && !IsStatic(first)) ||
                (second.enumType != enumType.Rock && !IsStatic(second)) ||
                first.Physics.ConstrainingPair || second.Physics.ConstrainingPair ||
                first.Physics.ConstrainingBorder || second.Physics.ConstrainingBorder ||
                !HasBox(first.lstBoundingBox) || !HasBox(second.lstBoundingBox))
                return false;

            bool firstStatic = IsStatic(first), secondStatic = IsStatic(second);
            if (firstStatic && secondStatic)
                return false;
            double dx = second.ptBlockOrigin.X - first.ptBlockOrigin.X;
            double dy = second.ptBlockOrigin.Y - first.ptBlockOrigin.Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            if (distance <= 1e-9)
                return false;
            double nx = dx / distance, ny = dy / distance;
            if (firstStatic || secondStatic)
            {
                List<Point2d> a = first.lstBoundingBox, b = second.lstBoundingBox;
                double overlapX = Math.Min(a[1].X, b[1].X) - Math.Max(a[0].X, b[0].X);
                double overlapY = Math.Min(a[3].Y, b[3].Y) - Math.Max(a[0].Y, b[0].Y);
                nx = overlapX <= overlapY ? (dx >= 0.0 ? 1.0 : -1.0) : 0.0;
                ny = overlapX <= overlapY ? 0.0 : (dy >= 0.0 ? 1.0 : -1.0);
            }
            double v1x = first.dblDistance * Math.Cos(first.dblVector.ToRadians());
            double v1y = first.dblDistance * Math.Sin(first.dblVector.ToRadians());
            double v2x = second.dblDistance * Math.Cos(second.dblVector.ToRadians());
            double v2y = second.dblDistance * Math.Sin(second.dblVector.ToRadians());
            if ((v1x - v2x) * nx + (v1y - v2y) * ny <= 1e-9)
                return false;

            double extent = (first.enumType == enumType.Rock ? ContactExtent(first, nx, ny) : 0.0) +
                            (second.enumType == enumType.Rock ? ContactExtent(second, nx, ny) : 0.0);
            if (extent <= 1e-9)
                return false;
            var contact = new SoftContact
            {
                First = first, Second = second, NormalX = nx, NormalY = ny,
                InitialSeparation = dx * nx + dy * ny, Extent = extent
            };
            if (first.enumType == enumType.Rock) first.Physics.BeginPair(nx, ny);
            if (second.enumType == enumType.Rock) second.Physics.BeginPair(-nx, -ny);
            _softContacts.Add(contact);
            UpdateSoftPairGeometry(contact);
            return true;
        }

        private void UpdateSoftGeometry(EngineRock rock)
        {
            if (rock.enumType != enumType.Rock || rock.bolExploded)
                return;
            _softContactMatrix.UpdateMatrix(ref rock);
            rock.lstBoundingBox = _softContactBounds.GetBoundingBox(rock.lstMatrix3d);
        }

        private double UpdateSoftPairGeometry(SoftContact contact)
        {
            EngineRock first = contact.First, second = contact.Second;
            _softContactMatrix.UpdateMatrix(ref first, false);
            _softContactMatrix.UpdateMatrix(ref second, false);
            List<Point2d> firstPoints = first.lstMatrix3d;
            List<Point2d> secondPoints = second.lstMatrix3d;
            bool touching = IsMineBaseShapeContact(first, second);
            double firstSupport = double.NegativeInfinity, secondSupport = double.PositiveInfinity;
            foreach (Point2d point in firstPoints)
                firstSupport = Math.Max(firstSupport, point.X * contact.NormalX + point.Y * contact.NormalY);
            foreach (Point2d point in secondPoints)
                secondSupport = Math.Min(secondSupport, point.X * contact.NormalX + point.Y * contact.NormalY);
            if (first.enumType == enumType.Rock)
                first.Physics.SetPairSurface(secondPoints, IsStatic(second) ? 1.0 : 0.5);
            if (second.enumType == enumType.Rock)
                second.Physics.SetPairSurface(firstPoints, IsStatic(first) ? 1.0 : 0.5);
            UpdateSoftGeometry(first);
            UpdateSoftGeometry(second);
            if (touching && IsMineBaseShapeContact(first, second))
            {
                double depth = Bounce.clsGenerateBall.RockSquash.PairPenetration(
                    first.lstMatrix3d, second.lstMatrix3d, contact.NormalX, contact.NormalY);
                if (depth > 1e-6)
                {
                    double firstShare = IsStatic(first) ? 0.0 : IsStatic(second) ? 1.0 : 0.5;
                    double secondShare = 1.0 - firstShare;
                    TranslateSoftGeometry(first, -contact.NormalX * depth * firstShare, -contact.NormalY * depth * firstShare);
                    TranslateSoftGeometry(second, contact.NormalX * depth * secondShare, contact.NormalY * depth * secondShare);
                    // Positional correction must not erase the compression already loaded by incoming motion.
                    contact.InitialSeparation += depth;
                }
            }
            return touching ? firstSupport - secondSupport : 0.0;
        }

        private void TranslateSoftGeometry(EngineRock rock, double dx, double dy)
        {
            if (dx == 0.0 && dy == 0.0)
                return;
            rock.ptBlockOrigin = new Point2d(rock.ptBlockOrigin.X + dx, rock.ptBlockOrigin.Y + dy);
            for (int i = 0; i < rock.lstMatrix3d.Count; i++)
                rock.lstMatrix3d[i] = new Point2d(rock.lstMatrix3d[i].X + dx, rock.lstMatrix3d[i].Y + dy);
            rock.lstBoundingBox = _softContactBounds.GetBoundingBox(rock.lstMatrix3d);
        }

        private void FinishSoftContact(SoftContact contact)
        {
            if (contact.First.enumType == enumType.Rock) contact.First.Physics.FinishPair();
            if (contact.Second.enumType == enumType.Rock) contact.Second.Physics.FinishPair();
            UpdateSoftGeometry(contact.First);
            UpdateSoftGeometry(contact.Second);
        }

        private void ReleaseSoftContact(SoftContact contact)
        {
            if (!contact.Released)
            {
                if (contact.First.enumType == enumType.Rock) contact.First.Physics.EndPair();
                if (contact.Second.enumType == enumType.Rock) contact.Second.Physics.EndPair();
                contact.Released = true;
            }
        }

        internal void ClearSoftContacts()
        {
            foreach (SoftContact contact in _softContacts)
                FinishSoftContact(contact);
            _softContacts.Clear();
        }

        private void UpdateSoftContacts(List<EngineRock> rocks, long nowTicks)
        {
            for (int i = _softContacts.Count - 1; i >= 0; i--)
            {
                SoftContact contact = _softContacts[i];
                EngineRock first = contact.First, second = contact.Second;
                if (rocks == null || !rocks.Contains(first) || !rocks.Contains(second) ||
                    first.bolExploded || second.bolExploded || !StaticRock.bolRockPhysics ||
                    StaticRock.dblBallSquish <= 0.0 || !IsPairCollisionEnabled(first, second) ||
                    first.Physics.ConstrainingBorder || second.Physics.ConstrainingBorder)
                {
                    FinishSoftContact(contact);
                    _softContacts.RemoveAt(i);
                    continue;
                }
                double overlap = UpdateSoftPairGeometry(contact);
                if (overlap <= 0.0)
                {
                    FinishSoftContact(contact);
                    _softContacts.RemoveAt(i);
                    continue;
                }
                if (contact.Released)
                    continue;

                double nx = contact.NormalX, ny = contact.NormalY;
                double v1x = first.dblDistance * Math.Cos(first.dblVector.ToRadians());
                double v1y = first.dblDistance * Math.Sin(first.dblVector.ToRadians());
                double v2x = second.dblDistance * Math.Cos(second.dblVector.ToRadians());
                double v2y = second.dblDistance * Math.Sin(second.dblVector.ToRadians());
                double relativeSpeed = (v1x - v2x) * nx + (v1y - v2y) * ny;
                if (relativeSpeed <= 0.0)
                {
                    ReleaseSoftContact(contact);
                    continue;
                }
                double separation = (second.ptBlockOrigin.X - first.ptBlockOrigin.X) * nx +
                                    (second.ptBlockOrigin.Y - first.ptBlockOrigin.Y) * ny;
                double compression = Math.Max(0.0, contact.InitialSeparation - separation) / contact.Extent;
                if (first.enumType == enumType.Rock) first.Physics.SetPairCompression(compression, StaticRock.dblBallSquish);
                if (second.enumType == enumType.Rock) second.Physics.SetPairCompression(compression, StaticRock.dblBallSquish);
                if (compression < Bounce.clsGenerateBall.RockSquash.BounceCompression(StaticRock.dblBallSquish))
                    continue;

                if (!IsStatic(first))
                {
                    double dot = v1x * nx + v1y * ny;
                    v1x -= 2.0 * dot * nx;
                    v1y -= 2.0 * dot * ny;
                }
                if (!IsStatic(second))
                {
                    double dot = v2x * nx + v2y * ny;
                    v2x -= 2.0 * dot * nx;
                    v2y -= 2.0 * dot * ny;
                }
                if (StaticRock.bolRockCollisionTransferSpeed &&
                    !GetTransferSpeedExcludedTypes().Contains(first.enumType) &&
                    !GetTransferSpeedExcludedTypes().Contains(second.enumType) &&
                    first.dblDistance > 1e-6 && second.dblDistance > 1e-6)
                {
                    double ratio = second.dblDistance / first.dblDistance;
                    v1x *= ratio; v1y *= ratio;
                    v2x /= ratio; v2y /= ratio;
                }
                if (!IsStatic(first))
                {
                    first.dblDistance = Math.Sqrt(v1x * v1x + v1y * v1y);
                    if (first.dblDistance > 1e-6) first.dblVector = Math.Atan2(v1y, v1x).ToDegrees().NormalizeAngle();
                }
                if (!IsStatic(second))
                {
                    second.dblDistance = Math.Sqrt(v2x * v2x + v2y * v2y);
                    if (second.dblDistance > 1e-6) second.dblVector = Math.Atan2(v2y, v2x).ToDegrees().NormalizeAngle();
                }
                MarkPairCooldown(MakePairKey(rocks.IndexOf(first), rocks.IndexOf(second)), nowTicks);
                ReleaseSoftContact(contact);
            }
        }

        private static bool IsMineCollisionDisabled(EngineRock engineRock)
        {
            return !StaticRock.bolMineCollision && engineRock.enumType == enumType.Mine;
        }

        private static bool IsPairCollisionEnabled(EngineRock rock1, EngineRock rock2)
        {
            bool bolMine1 = rock1.enumType == enumType.Mine;
            bool bolMine2 = rock2.enumType == enumType.Mine;
            bool bolSolid1 = rock1.enumType == enumType.Solid;
            bool bolSolid2 = rock2.enumType == enumType.Solid;

            // Mines always bounce off solids regardless of mine collision toggle.
            if ((bolMine1 && bolSolid2) || (bolMine2 && bolSolid1))
                return true;

            if (bolMine1 && bolMine2)
                return StaticRock.bolMineCollision;

            if (bolMine1 || bolMine2)
                return StaticRock.bolRockSolidBounce && StaticRock.bolMineCollision;

            return StaticRock.bolRockSolidBounce;
        }

        private void BounceShipFromObstacle(EngineShip engineShip, EngineRock engineRock)
        {
            Point2d ptShip = engineShip.ptBlockOrigin;

            double nx = 0.0;
            double ny = 0.0;

            if (TryGetRockBounds(engineRock, out double left, out double right, out double bottom, out double top) &&
                engineShip.lstLstBoundingBoxShip != null &&
                engineShip.lstLstBoundingBoxShip.Count > 0 &&
                HasBox(engineShip.lstLstBoundingBoxShip[0]))
            {
                List<Point2d> lstShipBox = engineShip.lstLstBoundingBoxShip[0];

                double shipLeft = lstShipBox[0].X;
                double shipRight = lstShipBox[1].X;
                double shipBottom = lstShipBox[0].Y;
                double shipTop = lstShipBox[3].Y;

                double overlapX = Math.Min(shipRight - left, right - shipLeft);
                double overlapY = Math.Min(shipTop - bottom, top - shipBottom);

                double rockCenterX = (left + right) * 0.5;
                double rockCenterY = (bottom + top) * 0.5;

                double shipHalfWidth = Math.Max(1.0, (shipRight - shipLeft) * 0.5);
                double shipHalfHeight = Math.Max(1.0, (shipTop - shipBottom) * 0.5);

                const double dblPushPadding = 14.0;

                if (overlapX <= overlapY)
                {
                    if (ptShip.X < rockCenterX)
                    {
                        nx = -1.0;
                        ny = 0.0;
                        ptShip = new Point2d(left - shipHalfWidth - dblPushPadding, ptShip.Y);
                    }
                    else
                    {
                        nx = 1.0;
                        ny = 0.0;
                        ptShip = new Point2d(right + shipHalfWidth + dblPushPadding, ptShip.Y);
                    }
                }
                else
                {
                    if (ptShip.Y < rockCenterY)
                    {
                        nx = 0.0;
                        ny = -1.0;
                        ptShip = new Point2d(ptShip.X, bottom - shipHalfHeight - dblPushPadding);
                    }
                    else
                    {
                        nx = 0.0;
                        ny = 1.0;
                        ptShip = new Point2d(ptShip.X, top + shipHalfHeight + dblPushPadding);
                    }
                }
            }
            else
            {
                double dblAngleAway = engineRock.ptBlockOrigin.GetAngle(ptShip);
                nx = Math.Cos(dblAngleAway.ToRadians());
                ny = Math.Sin(dblAngleAway.ToRadians());
            }

            double vx = Math.Sin(clsMoveShip.dblLocalAngle);
            double vy = -Math.Cos(clsMoveShip.dblLocalAngle);
            double dot = (vx * nx) + (vy * ny);

            if (engineRock.enumType == enumType.Solid && dot < 0.0 && Math.Abs(dot) < 0.30)
            {
                // For shallow solid hits, keep tangential motion and just remove inward normal
                // component so we do not snap to 90-degree outbound motion.
                vx = vx - (dot * nx);
                vy = vy - (dot * ny);

                const double dblOutwardBias = 0.08;
                vx += nx * dblOutwardBias;
                vy += ny * dblOutwardBias;
            }
            else if (dot < 0.0)
            {
                vx = vx - (2.0 * dot * nx);
                vy = vy - (2.0 * dot * ny);
            }

            clsMoveShip.dblLocalAngle = Math.Atan2(vx, -vy);
            clsMoveShip.dblVelocity = Math.Max(clsMoveShip.dblVelocity, 0.05);
            engineShip.ptBlockOrigin = ptShip;

            if (StaticRock.bolShipRedirect)
                engineShip.dblCurrentRotation = (clsMoveShip.dblLocalAngle.ToDegrees() - 90.0).NormalizeAngle();
        }

        private static bool IsPointInBoundingBox(Point2d pt, List<Point2d> lstBox)
        {
            if (!HasBox(lstBox))
                return true;

            double left = lstBox[0].X;
            double right = lstBox[1].X;
            double bottom = lstBox[0].Y;
            double top = lstBox[3].Y;

            return pt.X >= left && pt.X <= right && pt.Y >= bottom && pt.Y <= top;
        }

        private static bool BoundingBoxesOverlap(List<Point2d> lstBox1, List<Point2d> lstBox2)
        {
            if (!HasBox(lstBox1) || !HasBox(lstBox2))
                return true;

            double left1 = lstBox1[0].X;
            double right1 = lstBox1[1].X;
            double bottom1 = lstBox1[0].Y;
            double top1 = lstBox1[3].Y;

            double left2 = lstBox2[0].X;
            double right2 = lstBox2[1].X;
            double bottom2 = lstBox2[0].Y;
            double top2 = lstBox2[3].Y;

            if (right1 < left2 || right2 < left1)
                return false;

            if (top1 < bottom2 || top2 < bottom1)
                return false;

            return true;
        }

        internal void OffsetExplode()
        {
            List<EngineExplode> lstExplode = StaticRock.lstExplode;

            if (lstExplode != null)
            {
                double dblOffset = StaticRock.dblExplodeSpeed;

                for (int i = lstExplode.Count - 1; i >= 0; i--)
                {
                    EngineExplode GameExplode = lstExplode[i];

                    if (GameExplode.dblTraveled < GameExplode.dblMaxTraveled * 4.5)
                    {
                        Point2d ptOrigin = GameExplode.ptOrigin;
                        double dblAngle = GameExplode.dblAngle;

                        ptOrigin = ptOrigin.CalculatePoint(dblAngle, dblOffset);
                        // Create larger explosion when ship is moving
                        GameExplode.dblTraveled += (dblOffset - (clsMoveShip.dblVelocity / 2));

                        GameExplode.ptOrigin = ptOrigin;
                        lstExplode[i] = GameExplode;
                    }
                    else
                        lstExplode.RemoveAt(i);
                }
            }
        }

        internal Boolean RockCollision(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;

            _clsCellTracking.BuildRockCandidatePairs(lstEngineRock);

            foreach (long pair in _clsCellTracking.CandidatePairs)
            {
                int k = (int)(pair >> 32);
                int j = (int)(pair & uint.MaxValue);

                EngineRock rock1 = lstEngineRock[k];
                if (rock1.bolExploded)
                    continue;

                EngineRock rock2 = lstEngineRock[j];
                if (rock2.bolExploded)
                    continue;

                if (!IsPairCollisionEnabled(rock1, rock2))
                    continue;

                if (!BoundingBoxesOverlap(rock1.lstBoundingBox, rock2.lstBoundingBox))
                    continue;

                List<Point2d> lstRock1 = rock1.lstMatrix3d;
                List<Point2d> lstRock2 = rock2.lstMatrix3d;

                if (CheckInside(acTrans, acDb, acBlkTbl, rock1, rock2, lstRock1, lstRock2, j) ||
                    CheckInside(acTrans, acDb, acBlkTbl, rock2, rock1, lstRock2, lstRock1, k))
                    return true;
            }
            return false;
        }

        internal bool BounceRockSolidCollision(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;
            long nowTicks = Stopwatch.GetTimestamp();
            UpdateSoftContacts(lstEngineRock, nowTicks);
            if (lstEngineRock == null || lstEngineRock.Count < 2)
                return false;

            _clsCellTracking.BuildRockCandidatePairs(lstEngineRock);

            bool bolAnyBounce = false;

            foreach (long pair in _clsCellTracking.CandidatePairs)
            {
                int i = (int)(pair >> 32);
                int j = (int)(pair & uint.MaxValue);

                EngineRock rock1 = lstEngineRock[i];
                EngineRock rock2 = lstEngineRock[j];

                if (rock1.bolExploded || rock2.bolExploded)
                    continue;

                bool bolMineBasePair = IsMineBasePair(rock1, rock2);

                if (StaticRock.bolMineExplodeBase && bolMineBasePair)
                {
                    if (BoundingBoxesOverlap(rock1.lstBoundingBox, rock2.lstBoundingBox) &&
                        TryExplodeBaseOnMineContact(acTrans, acDb, acBlkTbl, ref rock1, ref rock2, i, j))
                    {
                        lstEngineRock[i] = rock1;
                        lstEngineRock[j] = rock2;
                        bolAnyBounce = true;
                    }

                    // When mine->base destruction mode is enabled, never bounce this pair.
                    continue;
                }

                if (!IsPairCollisionEnabled(rock1, rock2))
                    continue;

                if (HasSoftContact(rock1, rock2))
                    continue;

                if (!BoundingBoxesOverlap(rock1.lstBoundingBox, rock2.lstBoundingBox))
                    continue;

                if (rock1.enumType == enumType.Rock &&
                    rock2.enumType == enumType.Rock &&
                    !IsRockShapeInsideContact(rock1, rock2))
                    continue;

                bool bolInCooldown = IsPairOnCooldown(pair, nowTicks);
                if (TryBeginSoftContact(rock1, rock2, !bolInCooldown))
                {
                    bolAnyBounce = true;
                    continue;
                }
                if (ResolveSolidBounce(ref rock1, ref rock2, !bolInCooldown, out bool bolReflected))
                {
                    lstEngineRock[i] = rock1;
                    lstEngineRock[j] = rock2;
                    bolAnyBounce = true;

                    if (bolReflected)
                        MarkPairCooldown(pair, nowTicks);
                }
            }

            if (_pairBounceCooldownTicks.Count > intMaxPairCooldownEntries)
                _pairBounceCooldownTicks.Clear();

            return bolAnyBounce;
        }

        private bool IsRockShapeInsideContact(EngineRock rock1, EngineRock rock2)
        {
            List<Point2d> lstRock1 = rock1.lstMatrix3d;
            List<Point2d> lstRock2 = rock2.lstMatrix3d;

            if (lstRock1 == null || lstRock2 == null)
                return false;

            for (int p = 0; p < lstRock1.Count; p++)
            {
                if (_clsGetInsideBoundary.IsInside(lstRock1[p], lstRock2))
                    return true;
            }

            for (int p = 0; p < lstRock2.Count; p++)
            {
                if (_clsGetInsideBoundary.IsInside(lstRock2[p], lstRock1))
                    return true;
            }

            return false;
        }

        private bool IsMineBasePair(EngineRock rock1, EngineRock rock2)
        {
            bool bolRock1Mine = rock1.enumType == enumType.Mine;
            bool bolRock2Mine = rock2.enumType == enumType.Mine;
            bool bolRock1Base = rock1.enumType == enumType.Base;
            bool bolRock2Base = rock2.enumType == enumType.Base;

            return (bolRock1Mine && bolRock2Base) || (bolRock2Mine && bolRock1Base);
        }

        private bool TryExplodeBaseOnMineContact(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                                 ref EngineRock rock1, ref EngineRock rock2, int i, int j)
        {
            if (!StaticRock.bolMineExplodeBase)
                return false;

            bool bolRock1Mine = rock1.enumType == enumType.Mine;
            bool bolRock2Mine = rock2.enumType == enumType.Mine;
            bool bolRock1Base = rock1.enumType == enumType.Base;
            bool bolRock2Base = rock2.enumType == enumType.Base;

            if (!((bolRock1Mine && bolRock2Base) || (bolRock2Mine && bolRock1Base)))
                return false;

            if (!IsMineBaseShapeContact(rock1, rock2))
                return false;

            int intBaseIndex = bolRock1Base ? i : j;
            int intMineIndex = bolRock1Mine ? i : j;

            EngineRock baseRock = bolRock1Base ? rock1 : rock2;
            EngineRock mineRock = bolRock1Mine ? rock1 : rock2;

            if (baseRock.enumSize != enumSize.Small)
            {
                List<EngineRock> lstSpawnedMines =
                    _clsCreateExplode.CreateNewExplodedRock(acTrans, acDb, acBlkTbl,
                                                            baseRock.strBlockName,
                                                            baseRock.enumSize,
                                                            baseRock.enumType,
                                                            baseRock.ptBlockOrigin,
                                                            mineRock.dblVector,
                                                            baseRock.intColorIndex);

                for (int n = 0; n < lstSpawnedMines.Count; n++)
                    StaticRock.lstEngineRock.Add(lstSpawnedMines[n]);
            }

            _clsCreateExplode.AddExplode(baseRock.ptBlockOrigin,
                                         baseRock.dblScale,
                                         baseRock.intColorIndex,
                                         mineRock.dblVector);

            _clsCreateExplode.AddExplode(mineRock.ptBlockOrigin,
                                         mineRock.dblScale,
                                         mineRock.intColorIndex,
                                         mineRock.dblVector);

            StaticRock.lstEngineRock[intBaseIndex].bolExploded = true;
            StaticRock.lstEngineRock[intMineIndex].bolExploded = true;

            if (bolRock1Base)
                rock1.bolExploded = true;
            else
                rock2.bolExploded = true;

            if (bolRock1Mine)
                rock1.bolExploded = true;
            else
                rock2.bolExploded = true;

            return true;
        }

        private bool IsMineBaseShapeContact(EngineRock rock1, EngineRock rock2)
        {
            List<Point2d> lstRock1 = GetClosedPolygon(rock1.lstMatrix3d);
            List<Point2d> lstRock2 = GetClosedPolygon(rock2.lstMatrix3d);

            if (lstRock1 == null || lstRock2 == null || lstRock1.Count < 3 || lstRock2.Count < 3)
                return false;

            for (int p = 0; p < lstRock1.Count; p++)
            {
                if (_clsGetInsideBoundary.IsInside(lstRock1[p], lstRock2))
                    return true;
            }

            for (int p = 0; p < lstRock2.Count; p++)
            {
                if (_clsGetInsideBoundary.IsInside(lstRock2[p], lstRock1))
                    return true;
            }

            // Edge-touch / edge-cross contact (without full containment) should still count.
            List<List<Point2d>> lstLines1 = lstRock1.GroupIntoLines();
            List<List<Point2d>> lstLines2 = lstRock2.GroupIntoLines();
            clsGetIntersection clsGetIntersection = new clsGetIntersection();

            for (int i = 0; i < lstLines1.Count; i++)
            {
                Point2d p1 = lstLines1[i][0];
                Point2d p2 = lstLines1[i][1];

                for (int j = 0; j < lstLines2.Count; j++)
                {
                    Point2d q1 = lstLines2[j][0];
                    Point2d q2 = lstLines2[j][1];

                    if (clsGetIntersection.LineSegmentsIntersect(new Vector(p1.X, p1.Y),
                                                                 new Vector(p2.X, p2.Y),
                                                                 new Vector(q1.X, q1.Y),
                                                                 new Vector(q2.X, q2.Y),
                                                                 out Vector _,
                                                                 true))
                        return true;
                }
            }

            return false;
        }

        private List<Point2d> GetClosedPolygon(List<Point2d> lstPoints)
        {
            if (lstPoints == null || lstPoints.Count == 0)
                return null;

            List<Point2d> lstClosed = new List<Point2d>(lstPoints);

            Point2d ptFirst = lstClosed[0];
            Point2d ptLast = lstClosed[lstClosed.Count - 1];

            if (Math.Abs(ptFirst.X - ptLast.X) > 0.000001 || Math.Abs(ptFirst.Y - ptLast.Y) > 0.000001)
                lstClosed.Add(ptFirst);

            return lstClosed;
        }

        private bool IsPairOnCooldown(long pairKey, long nowTicks)
        {
            if (!_pairBounceCooldownTicks.TryGetValue(pairKey, out long lastTicks))
                return false;

            long elapsedTicks = nowTicks - lastTicks;
            long cooldownTicks = (long)(Stopwatch.Frequency * (dblPairBounceCooldownMs / 1000.0));
            return elapsedTicks >= 0 && elapsedTicks < cooldownTicks;
        }

        private void MarkPairCooldown(long pairKey, long nowTicks)
        {
            _pairBounceCooldownTicks[pairKey] = nowTicks;
        }

        internal void DrawCellDebugIfEnabled()
        {
            _clsCellTracking.DrawCellDebugIfEnabled(StaticRock.lstEngineRock);
        }

        private bool ResolveSolidBounce(ref EngineRock rock1, ref EngineRock rock2,
                                        bool bolAllowReflection,
                                        out bool bolReflected)
        {
            bolReflected = false;

            if (!TryGetRockBounds(rock1, out double left1, out double right1, out double bottom1, out double top1))
                return false;

            if (!TryGetRockBounds(rock2, out double left2, out double right2, out double bottom2, out double top2))
                return false;

            Point2d pt1 = rock1.ptBlockOrigin;
            Point2d pt2 = rock2.ptBlockOrigin;
            bool bolRock1Static = rock1.enumType == enumType.Base || rock1.enumType == enumType.Solid;
            bool bolRock2Static = rock2.enumType == enumType.Base || rock2.enumType == enumType.Solid;

            double overlapX = Math.Min(right1, right2) - Math.Max(left1, left2);
            double overlapY = Math.Min(top1, top2) - Math.Max(bottom1, bottom2);

            if (overlapX <= 0.0 || overlapY <= 0.0)
                return false;

            double dblRadius1 = Math.Max(right1 - left1, top1 - bottom1) * 0.5;
            double dblRadius2 = Math.Max(right2 - left2, top2 - bottom2) * 0.5;
            double dblMinDistance = dblRadius1 + dblRadius2;

            double dx = pt2.X - pt1.X;
            double dy = pt2.Y - pt1.Y;
            double distSq = (dx * dx) + (dy * dy);

            double dist = Math.Sqrt(distSq);
            double nx;
            double ny;

            if ((bolRock1Static || bolRock2Static) && dist > 0.0001)
            {
                // For static-vs-dynamic contacts, resolve along the minimum AABB overlap axis
                // to avoid delayed response and deep penetration before separation.
                if (overlapX <= overlapY)
                {
                    nx = dx >= 0.0 ? 1.0 : -1.0;
                    ny = 0.0;
                }
                else
                {
                    nx = 0.0;
                    ny = dy >= 0.0 ? 1.0 : -1.0;
                }
            }
            else if (dist > 0.0001)
            {
                nx = dx / dist;
                ny = dy / dist;
            }
            else
            {
                double dblFallback = rock1.dblVector.ToRadians();
                nx = Math.Cos(dblFallback);
                ny = Math.Sin(dblFallback);
                dist = 0.0;
            }

            double v1x = rock1.dblDistance * Math.Cos(rock1.dblVector.ToRadians());
            double v1y = rock1.dblDistance * Math.Sin(rock1.dblVector.ToRadians());
            double v2x = rock2.dblDistance * Math.Cos(rock2.dblVector.ToRadians());
            double v2y = rock2.dblDistance * Math.Sin(rock2.dblVector.ToRadians());

            double dblPreSpeed1 = rock1.dblDistance;
            double dblPreSpeed2 = rock2.dblDistance;

            double overlap = dblMinDistance - dist;

            // Bounce only when the rocks are moving into each other along collision normal.
            double relNx = (v1x - v2x) * nx + (v1y - v2y) * ny;
            bool bolCanReflect = bolAllowReflection || overlap > dblForceReflectOverlap;
            if (bolCanReflect && relNx > 0.0)
            {
                if (bolRock1Static && !bolRock2Static)
                {
                    double dot2 = (v2x * nx) + (v2y * ny);
                    v2x = v2x - (2.0 * dot2 * nx);
                    v2y = v2y - (2.0 * dot2 * ny);
                    bolReflected = true;
                }
                else if (bolRock2Static && !bolRock1Static)
                {
                    double dot1 = (v1x * nx) + (v1y * ny);
                    v1x = v1x - (2.0 * dot1 * nx);
                    v1y = v1y - (2.0 * dot1 * ny);
                    bolReflected = true;
                }
                else if (!bolRock1Static && !bolRock2Static)
                {
                    // Wall-style reflection for each rock around the collision normal.
                    double dot1 = (v1x * nx) + (v1y * ny);
                    double dot2 = (v2x * nx) + (v2y * ny);

                    v1x = v1x - (2.0 * dot1 * nx);
                    v1y = v1y - (2.0 * dot1 * ny);

                    v2x = v2x - (2.0 * dot2 * nx);
                    v2y = v2y - (2.0 * dot2 * ny);
                    bolReflected = true;
                }
            }

            if (overlap > 0)
            {
                const double dblSeparationPadding = 0.02;

                if (bolRock1Static && !bolRock2Static)
                {
                    // Use AABB overlap for static-vs-dynamic resolution to avoid oversized circle-based jumps.
                    if (overlapX > 0 && overlapY > 0)
                    {
                        if (overlapX <= overlapY)
                        {
                            double dir = pt2.X >= pt1.X ? 1.0 : -1.0;
                            rock2.ptBlockOrigin = new Point2d(pt2.X + (dir * (overlapX + dblSeparationPadding)), pt2.Y);
                        }
                        else
                        {
                            double dir = pt2.Y >= pt1.Y ? 1.0 : -1.0;
                            rock2.ptBlockOrigin = new Point2d(pt2.X, pt2.Y + (dir * (overlapY + dblSeparationPadding)));
                        }
                    }
                    else
                    {
                        double separation = overlap + dblSeparationPadding;
                        rock2.ptBlockOrigin = new Point2d(pt2.X + (nx * separation), pt2.Y + (ny * separation));
                    }
                }
                else if (bolRock2Static && !bolRock1Static)
                {
                    // Use AABB overlap for static-vs-dynamic resolution to avoid oversized circle-based jumps.
                    if (overlapX > 0 && overlapY > 0)
                    {
                        if (overlapX <= overlapY)
                        {
                            double dir = pt1.X >= pt2.X ? 1.0 : -1.0;
                            rock1.ptBlockOrigin = new Point2d(pt1.X + (dir * (overlapX + dblSeparationPadding)), pt1.Y);
                        }
                        else
                        {
                            double dir = pt1.Y >= pt2.Y ? 1.0 : -1.0;
                            rock1.ptBlockOrigin = new Point2d(pt1.X, pt1.Y + (dir * (overlapY + dblSeparationPadding)));
                        }
                    }
                    else
                    {
                        double separation = overlap + dblSeparationPadding;
                        rock1.ptBlockOrigin = new Point2d(pt1.X - (nx * separation), pt1.Y - (ny * separation));
                    }
                }
                else if (!bolRock1Static && !bolRock2Static)
                {
                    double separation = (overlap * 0.5) + dblSeparationPadding;
                    rock1.ptBlockOrigin = new Point2d(pt1.X - (nx * separation), pt1.Y - (ny * separation));
                    rock2.ptBlockOrigin = new Point2d(pt2.X + (nx * separation), pt2.Y + (ny * separation));
                }
            }

            rock1.dblDistance = Math.Sqrt((v1x * v1x) + (v1y * v1y));
            rock2.dblDistance = Math.Sqrt((v2x * v2x) + (v2y * v2y));

            const double dblMinTransferSpeed = 0.000001;
            List<enumType> lstExcludedTransferTypes = GetTransferSpeedExcludedTypes();
            bool bolExcludeTransfer = lstExcludedTransferTypes.Contains(rock1.enumType) ||
                                      lstExcludedTransferTypes.Contains(rock2.enumType);

            if (StaticRock.bolRockCollisionTransferSpeed &&
                !bolExcludeTransfer &&
                bolReflected &&
                dblPreSpeed1 > dblMinTransferSpeed &&
                dblPreSpeed2 > dblMinTransferSpeed)
            {
                double dblSpeed1 = dblPreSpeed1;
                double dblSpeed2 = dblPreSpeed2;

                double dblLen1 = dblSpeed1;
                double dblLen2 = dblSpeed2;

                if (dblLen1 > 0.000001)
                {
                    double ux1 = v1x / dblLen1;
                    double uy1 = v1y / dblLen1;
                    v1x = ux1 * dblSpeed2;
                    v1y = uy1 * dblSpeed2;
                }

                if (dblLen2 > 0.000001)
                {
                    double ux2 = v2x / dblLen2;
                    double uy2 = v2y / dblLen2;
                    v2x = ux2 * dblSpeed1;
                    v2y = uy2 * dblSpeed1;
                }

                rock1.dblDistance = Math.Sqrt((v1x * v1x) + (v1y * v1y));
                rock2.dblDistance = Math.Sqrt((v2x * v2x) + (v2y * v2y));
            }

            // Ensure rocks separate after response to avoid repeated clamp/re-collide behavior.
            if (overlap > 0)
            {
                double relAfter = (v1x - v2x) * nx + (v1y - v2y) * ny;
                if (relAfter > -dblMinSeparatingNormalSpeed)
                {
                    double adjust = (relAfter + dblMinSeparatingNormalSpeed) * 0.5;
                    if (bolRock1Static && !bolRock2Static)
                    {
                        v2x += nx * (adjust * 2.0);
                        v2y += ny * (adjust * 2.0);
                    }
                    else if (bolRock2Static && !bolRock1Static)
                    {
                        v1x -= nx * (adjust * 2.0);
                        v1y -= ny * (adjust * 2.0);
                    }
                    else if (!bolRock1Static && !bolRock2Static)
                    {
                        v1x -= nx * adjust;
                        v1y -= ny * adjust;
                        v2x += nx * adjust;
                        v2y += ny * adjust;
                    }
                }
            }

            rock1.dblDistance = Math.Sqrt((v1x * v1x) + (v1y * v1y));
            rock2.dblDistance = Math.Sqrt((v2x * v2x) + (v2y * v2y));

            if (bolRock1Static)
                rock1.dblDistance = 0;

            if (bolRock2Static)
                rock2.dblDistance = 0;

            if (rock1.dblDistance > 0.000001)
                rock1.dblVector = Math.Atan2(v1y, v1x).ToDegrees().NormalizeAngle();

            if (rock2.dblDistance > 0.000001)
                rock2.dblVector = Math.Atan2(v2y, v2x).ToDegrees().NormalizeAngle();

            if (StaticRock.bolRockPhysics && bolReflected)
            {
                Bounce.clsGenerateBall.SquashRock(rock1, nx, ny);
                Bounce.clsGenerateBall.SquashRock(rock2, -nx, -ny);
                var matrix = new clsUpdateMatrix();
                var bounds = new clsGetBoundingBox();
                matrix.UpdateMatrix(ref rock1);
                matrix.UpdateMatrix(ref rock2);
                rock1.lstBoundingBox = bounds.GetBoundingBox(rock1.lstMatrix3d);
                rock2.lstBoundingBox = bounds.GetBoundingBox(rock2.lstMatrix3d);
            }

            return true;
        }

        internal Boolean CheckInside(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                     EngineRock rock1, EngineRock rock2,
                                     List<Point2d> lstRock1, List<Point2d> lstRock2, int j)
        {
            if (lstRock1 == null || lstRock2 == null)
                return false;

            for (int p = 0; p < lstRock1.Count; p++)
            {
                if (_clsGetInsideBoundary.IsInside(lstRock1[p], lstRock2))
                {
                    double dblVector = rock1.ptBlockOrigin.GetAngle(rock2.ptBlockOrigin);
                    ExplodeRock(acTrans, acDb, acBlkTbl, rock2, j, dblVector);
                    StaticRock.lstEngineRock[j].bolExploded = true;
                    return true;
                }
            }

            return false;
        }

        internal Boolean ShipCollision(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            EngineShip engineShip = StaticRock.engineShip;

            // Matrix is Set at Wrap
            List<Point2d> lstShip = engineShip.lstLstMatrix3dShip[0];
            List<Point2d> lstShipBounding =
                (engineShip.lstLstBoundingBoxShip != null && engineShip.lstLstBoundingBoxShip.Count > 0)
                ? engineShip.lstLstBoundingBoxShip[0]
                : null;

            for (int k = StaticRock.lstEngineRock.Count - 1; k >= 0; k--)
            {
                EngineRock engineRock = StaticRock.lstEngineRock[k];

                if (!engineRock.bolExploded)
                {
                    if (!StaticRock.bolShipCollision &&
                        (engineRock.enumType == enumType.Mine || engineRock.enumType == enumType.Rock))
                        continue;

                    List<Point2d> lstRock = engineRock.lstMatrix3d;
                    if (lstShip == null || lstRock == null)
                        continue;

                    if (!BoundingBoxesOverlap(lstShipBounding, engineRock.lstBoundingBox))
                        continue;

                    for (int p = 0; p < lstShip.Count; p++)
                    {
                        if (_clsGetInsideBoundary.IsInside(lstShip[p], lstRock))
                        {
                            if (engineRock.enumType == enumType.Base ||
                                engineRock.enumType == enumType.Solid)
                            {
                                BounceShipFromObstacle(engineShip, engineRock);
                                return false;
                            }

                            double dblAngle = engineShip.ptBlockOrigin.GetAngle(engineRock.ptBlockOrigin);
                            ExplodeRock(acTrans, acDb, acBlkTbl, engineRock, k, dblAngle);
                            StaticRock.lstEngineRock[k].bolExploded = true;
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        internal void FireCollision(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            for (int i = StaticRock.lstBullets.Count - 1; i >= 0; i--)
            {
                EngineBullet engineBullets = StaticRock.lstBullets[i];

                Point2d pt = engineBullets.ptOrigin;
                double dblAngle = engineBullets.dblAngle;

                if (FireCollision(acTrans, acDb, acBlkTbl, pt, dblAngle))
                    StaticRock.lstBullets[i].dblTraveled = StaticRock.dblBulletMaxTravel;
            }
        }

        internal Boolean FireCollision(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                       Point2d pt, double dblVector)
        {
            Boolean rtnValue = false;
            List<String> lstBlockName = null;
            List<Point2d> lstOrigin = null;
            List<Double> lstVector = null;
            List<enumSize> lstEnumSize = null;
            List<enumType> lstEnumType = null;
            List<int> lstIndexColor = null;
            List<Double> lstScale = null;
            List<int> lstColor = null;

            if (lstOrigin == null)
            {
                lstBlockName = new List<string>();
                lstOrigin = new List<Point2d>();
                lstVector = new List<Double>();
                lstEnumSize = new List<enumSize>();
                lstEnumType = new List<enumType>();
                lstIndexColor = new List<int>();
                lstScale = new List<Double>();
                lstColor = new List<int>();
            }

            for (int k = StaticRock.lstEngineRock.Count - 1; k >= 0; k--)
            {
                EngineRock engineRock = StaticRock.lstEngineRock[k];

                if (!engineRock.bolExploded)
                {
                    List<Point2d> lstMatrix3d = engineRock.lstMatrix3d;
                    if (!IsPointInBoundingBox(pt, engineRock.lstBoundingBox))
                        continue;

                    if (_clsGetInsideBoundary.IsInside(pt, lstMatrix3d))
                    {
                        if (engineRock.enumType == enumType.Solid && StaticRock.bolBulletBounce)
                            continue;

                        // Delete Bullet
                        rtnValue = true;

                        if (engineRock.enumType == enumType.Solid)
                            continue;

                        lstBlockName.Add(engineRock.strBlockName);
                        lstOrigin.Add(engineRock.ptBlockOrigin);
                        lstVector.Add(dblVector);
                        lstEnumSize.Add(StaticRock.lstEngineRock[k].enumSize);
                        lstEnumType.Add(StaticRock.lstEngineRock[k].enumType);
                        lstIndexColor.Add(engineRock.intColorIndex);
                        //lstDistance.Add(StaticRock.lstEngineRock[k].dblDistance * 2);
                        lstScale.Add(engineRock.dblScale);
                        lstColor.Add(engineRock.intColorIndex);

                        // Delete Rock
                        StaticRock.lstEngineRock[k].bolExploded = true;
                    }
                }
            }

            if (lstOrigin != null && lstOrigin.Count > 0)
            {
                AddNewRock(acTrans, acDb, acBlkTbl,
                           lstBlockName,
                           lstOrigin,
                           lstVector,
                           lstEnumSize,
                           lstEnumType,
                           lstIndexColor);

                AddExplode(lstOrigin,
                           lstScale,
                           lstColor,
                           lstVector);
            }

            return rtnValue;
        }

        internal void ExplodeRock(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                  EngineRock engineRock, int k, double dblVector)
        {
            if (StaticRock.lstEngineRock[k].enumType == enumType.Solid)
                return;

            if (StaticRock.lstEngineRock[k].enumType == enumType.Base)
                return;

            if (StaticRock.lstEngineRock[k].enumSize != enumSize.Small)
            {
                List<EngineRock> lstGameRock =
                    _clsCreateExplode.
                    CreateNewExplodedRock(acTrans, acDb, acBlkTbl,
                                          StaticRock.lstEngineRock[k].strBlockName,
                                          StaticRock.lstEngineRock[k].enumSize,
                                          StaticRock.lstEngineRock[k].enumType,
                                          engineRock.ptBlockOrigin,
                                          dblVector,
                                          engineRock.intColorIndex);

                for (int i = 0; i < lstGameRock.Count; i++)
                    StaticRock.lstEngineRock.Add(lstGameRock[i]);
            }

            _clsCreateExplode.AddExplode(engineRock.ptBlockOrigin,
                                         engineRock.dblScale,
                                         engineRock.intColorIndex,
                                         dblVector);
        }

        internal void AddExplode(List<Point2d> lstOrigin,
                                 List<double> lstScale,
                                 List<int> lstColor,
                                 List<double> lstVector)
        {
            for (int i = 0; i < lstOrigin.Count; i++)
            {
                _clsCreateExplode.AddExplode(lstOrigin[i], lstScale[i], lstColor[i], lstVector[i]);
            }
        }

        internal void AddNewRock(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                 List<String> lstBlockName,
                                 List<Point2d> lstOrigin,
                                 List<Double> lstVector,
                                 List<enumSize> lstEnumSize,
                                 List<enumType> lstEnumType,
                                 List<int> lstColorIndex)

        {
            for (int i = 0; i < lstEnumSize.Count; i++)
            {
                if (lstEnumSize[i] != enumSize.Small)
                {
                    List<EngineRock> lstGameRock =
                        _clsCreateExplode.CreateNewExplodedRock(acTrans, acDb, acBlkTbl, lstBlockName[i],
                                                                lstEnumSize[i],
                                                                lstEnumType[i],
                                                                lstOrigin[i],
                                                                lstVector[i],
                                                                lstColorIndex[i]);

                    for (int k = 0; k < lstGameRock.Count; k++)
                        StaticRock.lstEngineRock.Add(lstGameRock[k]);
                }
            }
        }
    }
}