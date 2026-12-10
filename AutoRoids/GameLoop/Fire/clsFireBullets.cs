using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.CreateLevel;
using AutoRoids.GameBuild.Geometry;
using AutoRoids.GameBuild.GetPoints;
using AutoRoids.GameLoop.Movement;
using AutoRoids.GameLoop.Timers;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Fire
{
    // Handles bullet creation, lifecycle movement, boundary behavior,
    // and solid-object bounce/ejection safeguards.
    internal class clsFireBullets
    {
        private readonly clsGetInsideBoundary _clsGetInsideBoundary = new clsGetInsideBoundary();

        // Counts active gameplay targets (Rock/Mine/Base) that are not exploded.
        internal int CountEngine()
        {
            int intTotal = 0;

            if (StaticRock.lstEngineRock == null && StaticRock.lstBullets == null)
                return 0;

            if (StaticRock.lstEngineRock != null)
            {
                for (int i = 0; i < StaticRock.lstEngineRock.Count; i++)
                {
                    EngineRock engineRock = StaticRock.lstEngineRock[i];
                    if (engineRock.bolExploded)
                        continue;

                    if (engineRock.enumType == enumType.Rock ||
                        engineRock.enumType == enumType.Mine ||
                        engineRock.enumType == enumType.Base)
                        intTotal++;
                }
            }

            return intTotal;
        }

        // Counts active bullets currently in flight.
        internal int CountBullet()
        {
            int intTotal = 0;

            if (StaticRock.lstEngineRock == null && StaticRock.lstBullets == null)
                return 0;

            if (StaticRock.lstBullets != null)
                intTotal += StaticRock.lstBullets.Count;

            return intTotal;
        }

        // Routes fire input per frame.
        // - Normal fire when Fire is pressed and Shield is not held.
        // - Death blossom when its input is active and Shield is not held.
        internal void FireBullet(List<enumDirection> lstDirection)
        {
            if (CountEngine() == 0)
                return;

            if (lstDirection.Contains(enumDirection.DeathBlossom) &&
                !lstDirection.Contains(enumDirection.Shield))
            {
                AddDeathBlossom();
                return;
            }

            if (lstDirection.Contains(enumDirection.Fire) &&
                !lstDirection.Contains(enumDirection.Shield))
            {
                AddBullet();
            }
        }

        // Advances bullets, tracks traveled distance, and removes expired rounds.
        internal void OffsetBullets()
        {
            double dblOffset = StaticRock.dblBulletOffset;

            double dblMaxTraveled = StaticRock.dblBulletMaxTravel;

            if (StaticRock.lstBullets == null)
                StaticRock.lstBullets = new List<EngineBullet>();

            List<EngineBullet> lstBullets = StaticRock.lstBullets;

            for (int i = lstBullets.Count - 1; i >= 0; i--)
            {
                EngineBullet GameBullets = lstBullets[i];

                if (GameBullets.dblTraveled < dblMaxTraveled)
                {
                    GameBullets.ptPrevious = GameBullets.ptOrigin;

                    Point2d ptOrigin = GameBullets.ptOrigin;
                    double dblAngle = GameBullets.dblAngle;

                    ptOrigin = ptOrigin.CalculatePoint(dblAngle, dblOffset);
                    GameBullets.dblTraveled += dblOffset + clsMoveShip.dblVelocity;

                    GameBullets.ptOrigin = ptOrigin;
                    lstBullets[i] = GameBullets;
                }
                else
                {
                    StaticRock.lstBullets.RemoveAt(i);

                    //List<EngineBoundingBox>  lstBoundingBox = StaticRock.lstBoundingBox;
                    //StaticRock.lstBoundingBox.RemoveAt(i);
                }
            }
        }

        // Spawns one ship bullet if fire delay cooldown permits.
        internal void AddBullet()
        {
            if (CountEngine() == 0)
                return;

            if (CanFire(StaticRock.intBulletDelay))
            {
                // Update Values
                Point2d ptOrigin = GetStartPoint(out double dblAngle);

                EngineBullet EngineBullets = new EngineBullet(ptOrigin, dblAngle);

                if (StaticRock.lstBullets == null)
                    StaticRock.lstBullets = new List<EngineBullet>();

                // Save back
                StaticRock.lstBullets.Add(EngineBullets);
            }
            ;
        }

        // Triggers radial explosion-shot pattern with independent cooldown.
        internal void AddDeathBlossom()
        {
            if (CountEngine() == 0)
                return;

            if (CanFire(StaticRock.intDeathBlossomDelay))
            {
                Point2d ptCenter = StaticRock.engineShip.ptBlockOrigin;
                clsCreateExplode clsCreateExplode = new clsCreateExplode();
                clsCreateExplode.AddDeathBlossom(ptCenter);
            }
        }

        // Computes muzzle point from ship heading and scale-adjusted nose offset.
        internal Point2d GetStartPoint(out double dblAngle)
        {
            dblAngle = StaticRock.engineShip.dblCurrentRotation;

            // Distance from the insertion point to top of ship
            double dblOffset = 44.149 * StaticRock.dblGameScale;

            Point2d ptOrigin = StaticRock.engineShip.ptBlockOrigin;
            return ptOrigin.CalculatePoint(StaticRock.engineShip.dblCurrentRotation, dblOffset);
        }

        // Generic cooldown gate used by normal fire and death-blossom fire paths.
        internal Boolean CanFire(int intDelay)
        {
            Boolean rtnValue = false;
            clsCreatePoints clsGeneratePoints = new clsCreatePoints();

            if (clsTimers.GameStopWatch.StopWatchBullet.IsRunning)
            {
                int intElapsed = Convert.ToInt32(clsTimers.GameStopWatch.StopWatchBullet.ElapsedMilliseconds);

                if (intElapsed > intDelay)
                {
                    rtnValue = true;
                    clsTimers.GameStopWatch.StopWatchBullet.Restart();
                }
            }
            else
            {
                clsTimers.GameStopWatch.StopWatchBullet.Restart();
                rtnValue = true;
            }

            return rtnValue;
        }

        // Applies world boundary behavior to bullets:
        // - Wrap mode (teleport across border), or
        // - Bounce mode (reflect from border/solids)
        internal void WrapBullet()
        {
            clsGetPointsBorder clsGetPointsBorder = new clsGetPointsBorder();
            List<Point2d> lstBorder = clsGetPointsBorder.GetBorder(1, true);

            for (int i = 0; i < StaticRock.lstBullets.Count; i++)
            {
                EngineBullet EngineBullets = StaticRock.lstBullets[i];

                Point2d pt = EngineBullets.ptOrigin;
                Point2d ptPrevious = EngineBullets.ptPrevious;
                double dblAngle = EngineBullets.dblAngle;

                WrapBullet(StaticRock.engineShip.dblScale, ref pt, ref dblAngle, lstBorder);

                if (StaticRock.bolBulletBounce)
                {
                    BounceBulletOffSolid(ref ptPrevious, ref pt, ref dblAngle);
                    EjectBulletFromAnySolid(ref pt, ref dblAngle);
                }

                EngineBullets.ptPrevious = pt;
                EngineBullets.ptOrigin = pt;
                EngineBullets.dblAngle = dblAngle;

                StaticRock.lstBullets[i] = EngineBullets;
            }
        }

        // Performs one bullet border interaction step using current configuration.
        internal void WrapBullet(double dblScale, ref Point2d pt, ref double dblAngle, List<Point2d> lstBorder)
        {
            clsWrap clsWrap = new clsWrap();

            List<Point2d> lstBox = pt.CreateBoundingBoxFromPoint(dblScale);
            Point2d ptNext = pt.CalculatePoint(dblAngle, StaticRock.dblBulletOffset);
            double dblDeltaX = ptNext.X - pt.X;
            double dblDeltaY = ptNext.Y - pt.Y;

            if (StaticRock.bolBulletBounce)
            {
                if (clsWrap.BoundPosition(lstBox, lstBorder, 3, false, dblDeltaX, dblDeltaY, ref pt,
                                          out bool bolBounceX, out bool bolBounceY))
                {
                    double dblReflectedDeltaX = dblDeltaX;
                    double dblReflectedDeltaY = dblDeltaY;

                    if (bolBounceX)
                        dblReflectedDeltaX = -dblReflectedDeltaX;

                    if (bolBounceY)
                        dblReflectedDeltaY = -dblReflectedDeltaY;

                    if (Math.Abs(dblReflectedDeltaX) > 0.0000001 || Math.Abs(dblReflectedDeltaY) > 0.0000001)
                        dblAngle = Math.Atan2(dblReflectedDeltaY, dblReflectedDeltaX).ToDegrees().NormalizeAngle();
                }
            }
            else
            {
                clsWrap.WrapPosition(lstBox, lstBorder, 3, false, dblDeltaX, dblDeltaY, ref pt);
            }
        }

        // Validates a rectangle-style box list contains enough points.
        private static bool HasBox(List<Point2d> lstBox)
        {
            return lstBox != null && lstBox.Count >= 4;
        }

        // Fast point-vs-AABB pre-check before expensive polygon operations.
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

        // Fast segment-vs-AABB overlap pre-check used for swept bullet tests.
        private static bool SegmentMayIntersectBoundingBox(Point2d pt1, Point2d pt2, List<Point2d> lstBox)
        {
            if (!HasBox(lstBox))
                return true;

            double left = lstBox[0].X;
            double right = lstBox[1].X;
            double bottom = lstBox[0].Y;
            double top = lstBox[3].Y;

            double segLeft = Math.Min(pt1.X, pt2.X);
            double segRight = Math.Max(pt1.X, pt2.X);
            double segBottom = Math.Min(pt1.Y, pt2.Y);
            double segTop = Math.Max(pt1.Y, pt2.Y);

            if (segRight < left || segLeft > right)
                return false;

            if (segTop < bottom || segBottom > top)
                return false;

            return true;
        }

        private static int GetEdgeCount(List<Point2d> lstPolygon)
        {
            if (lstPolygon == null)
                return 0;

            int count = lstPolygon.Count;
            if (count < 2)
                return 0;

            Point2d first = lstPolygon[0];
            Point2d last = lstPolygon[count - 1];
            double dx = last.X - first.X;
            double dy = last.Y - first.Y;
            bool closed = (dx * dx) + (dy * dy) <= 0.0000001;

            return closed ? count - 1 : count;
        }

        private static void EnsureOutwardNormalComponent(ref double vx, ref double vy, double nx, double ny)
        {
            double speed = Math.Sqrt((vx * vx) + (vy * vy));
            if (speed <= 0.0000001)
                return;

            double dotOut = (vx * nx) + (vy * ny);
            double minNormal = speed * 0.55;

            if (dotOut < minNormal)
            {
                double add = minNormal - dotOut;
                vx += nx * add;
                vy += ny * add;

                double newSpeed = Math.Sqrt((vx * vx) + (vy * vy));
                if (newSpeed > 0.0000001)
                {
                    double scale = speed / newSpeed;
                    vx *= scale;
                    vy *= scale;
                }
            }
        }

        private bool TryEjectPointOutsidePolygon(List<Point2d> lstPolygon, Point2d ptHit,
                                                 double nx, double ny, double dblStartPush,
                                                 out Point2d ptEject, out double dblUsedPush)
        {
            double dblPush = Math.Max(1.0, dblStartPush);

            for (int i = 0; i < 14; i++)
            {
                ptEject = new Point2d(ptHit.X + (nx * dblPush), ptHit.Y + (ny * dblPush));
                if (!_clsGetInsideBoundary.IsInside(ptEject, lstPolygon))
                {
                    dblUsedPush = dblPush;
                    return true;
                }

                dblPush += 4.0;
            }

            ptEject = new Point2d(ptHit.X + (nx * dblPush), ptHit.Y + (ny * dblPush));
            dblUsedPush = dblPush;
            return !_clsGetInsideBoundary.IsInside(ptEject, lstPolygon);
        }

        private Point2d EjectPointOutsidePolygon(List<Point2d> lstPolygon, Point2d ptHit, double nx, double ny, double dblStartPush)
        {
            if (TryEjectPointOutsidePolygon(lstPolygon, ptHit, nx, ny, dblStartPush,
                                            out Point2d ptEject, out double dblUsedPush))
                return ptEject;

            return new Point2d(ptHit.X + (nx * dblUsedPush), ptHit.Y + (ny * dblUsedPush));
        }

        private void EjectBulletFromAnySolid(ref Point2d pt, ref double dblAngle)
        {
            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;
            if (lstEngineRock == null || lstEngineRock.Count == 0)
                return;

            for (int pass = 0; pass < 4; pass++)
            {
                bool bolEjected = false;

                for (int i = 0; i < lstEngineRock.Count; i++)
                {
                    EngineRock engineRock = lstEngineRock[i];
                    if (engineRock.bolExploded || engineRock.enumType != enumType.Solid)
                        continue;

                    List<Point2d> lstMatrix = engineRock.lstMatrix3d;
                    if (lstMatrix == null || lstMatrix.Count < 2)
                        continue;

                    if (!IsPointInBoundingBox(pt, engineRock.lstBoundingBox))
                        continue;

                    if (!_clsGetInsideBoundary.IsInside(pt, lstMatrix))
                        continue;

                    Point2d ptEdgeStart = new Point2d();
                    Point2d ptEdgeEnd = new Point2d();
                    double dblClosestDistSq = double.MaxValue;

                    int edgeCount = GetEdgeCount(lstMatrix);
                    for (int k = 0; k < edgeCount; k++)
                    {
                        Point2d a = lstMatrix[k];
                        Point2d b = lstMatrix[(k + 1) % edgeCount];

                        double ex = b.X - a.X;
                        double ey = b.Y - a.Y;
                        double lenSq = (ex * ex) + (ey * ey);
                        if (lenSq <= 0.0000001)
                            continue;

                        double t = (((pt.X - a.X) * ex) + ((pt.Y - a.Y) * ey)) / lenSq;
                        t = Math.Max(0.0, Math.Min(1.0, t));

                        Point2d c = new Point2d(a.X + (ex * t), a.Y + (ey * t));
                        double dx = pt.X - c.X;
                        double dy = pt.Y - c.Y;
                        double distSq = (dx * dx) + (dy * dy);

                        if (distSq < dblClosestDistSq)
                        {
                            dblClosestDistSq = distSq;
                            ptEdgeStart = a;
                            ptEdgeEnd = b;
                        }
                    }

                    double edgeX = ptEdgeEnd.X - ptEdgeStart.X;
                    double edgeY = ptEdgeEnd.Y - ptEdgeStart.Y;
                    double edgeLen = Math.Sqrt((edgeX * edgeX) + (edgeY * edgeY));
                    if (edgeLen <= 0.0000001)
                        continue;

                    double tx = edgeX / edgeLen;
                    double ty = edgeY / edgeLen;

                    double n1x = -ty;
                    double n1y = tx;
                    double n2x = ty;
                    double n2y = -tx;

                    bool bolEject1 = TryEjectPointOutsidePolygon(lstMatrix, pt, n1x, n1y, 8.0,
                                                                 out Point2d ptEject1, out double dblPush1);
                    bool bolEject2 = TryEjectPointOutsidePolygon(lstMatrix, pt, n2x, n2y, 8.0,
                                                                 out Point2d ptEject2, out double dblPush2);

                    double nx;
                    double ny;
                    Point2d ptEjected;

                    if (bolEject1 && bolEject2)
                    {
                        Point2d ptNextByAngle1 = ptEject1.CalculatePoint(dblAngle, StaticRock.dblBulletOffset);
                        Point2d ptNextByAngle2 = ptEject2.CalculatePoint(dblAngle, StaticRock.dblBulletOffset);

                        double vx1 = ptNextByAngle1.X - ptEject1.X;
                        double vy1 = ptNextByAngle1.Y - ptEject1.Y;
                        double vx2 = ptNextByAngle2.X - ptEject2.X;
                        double vy2 = ptNextByAngle2.Y - ptEject2.Y;

                        double dot1 = (vx1 * n1x) + (vy1 * n1y);
                        double dot2 = (vx2 * n2x) + (vy2 * n2y);

                        if (dot1 >= dot2)
                        {
                            nx = n1x;
                            ny = n1y;
                            ptEjected = ptEject1;
                        }
                        else
                        {
                            nx = n2x;
                            ny = n2y;
                            ptEjected = ptEject2;
                        }
                    }
                    else if (bolEject1)
                    {
                        nx = n1x;
                        ny = n1y;
                        ptEjected = ptEject1;
                    }
                    else if (bolEject2)
                    {
                        nx = n2x;
                        ny = n2y;
                        ptEjected = ptEject2;
                    }
                    else
                    {
                        if (dblPush1 <= dblPush2)
                        {
                            nx = n1x;
                            ny = n1y;
                        }
                        else
                        {
                            nx = n2x;
                            ny = n2y;
                        }

                        ptEjected = EjectPointOutsidePolygon(lstMatrix, pt, nx, ny, 14.0);
                    }

                    Point2d ptNextByAngle = ptEjected.CalculatePoint(dblAngle, StaticRock.dblBulletOffset);
                    double vx = ptNextByAngle.X - ptEjected.X;
                    double vy = ptNextByAngle.Y - ptEjected.Y;
                    double dot = (vx * nx) + (vy * ny);

                    if (dot < 0.0)
                    {
                        vx = vx - (2.0 * dot * nx);
                        vy = vy - (2.0 * dot * ny);
                    }

                    EnsureOutwardNormalComponent(ref vx, ref vy, nx, ny);
                    dblAngle = Math.Atan2(vy, vx).ToDegrees().NormalizeAngle();

                    pt = new Point2d(ptEjected.X + (nx * 2.0), ptEjected.Y + (ny * 2.0));
                    bolEjected = true;
                }

                if (!bolEjected)
                    break;
            }
        }

        private void BounceBulletOffSolid(ref Point2d ptPrevious, ref Point2d pt, ref double dblAngle)
        {
            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;
            if (lstEngineRock == null || lstEngineRock.Count == 0)
            {
                EjectBulletFromAnySolid(ref pt, ref dblAngle);
                return;
            }

            Point2d ptStepStart = ptPrevious;
            Point2d ptStepEnd = pt;

            clsGetIntersection clsGetIntersection = new clsGetIntersection();
            bool bolAnyBounce = false;

            for (int bounce = 0; bounce < 3; bounce++)
            {
                double vxIn = ptStepEnd.X - ptStepStart.X;
                double vyIn = ptStepEnd.Y - ptStepStart.Y;
                double stepLen = Math.Sqrt((vxIn * vxIn) + (vyIn * vyIn));

                if (stepLen <= 0.0000001)
                    break;

                bool bolHasIntersection = false;
                Point2d ptHit = new Point2d();
                Point2d ptEdgeStart = new Point2d();
                Point2d ptEdgeEnd = new Point2d();
                List<Point2d> lstHitMatrix = null;
                double dblBestDistSq = double.MaxValue;

                Vector p1 = new Vector(ptStepStart.X, ptStepStart.Y);
                Vector p2 = new Vector(ptStepEnd.X, ptStepEnd.Y);

                for (int i = 0; i < lstEngineRock.Count; i++)
                {
                    EngineRock engineRock = lstEngineRock[i];
                    if (engineRock.bolExploded || engineRock.enumType != enumType.Solid)
                        continue;

                    List<Point2d> lstMatrix = engineRock.lstMatrix3d;
                    if (lstMatrix == null || lstMatrix.Count < 2)
                        continue;

                    if (!SegmentMayIntersectBoundingBox(ptStepStart, ptStepEnd, engineRock.lstBoundingBox))
                        continue;

                    int edgeCount = GetEdgeCount(lstMatrix);
                    for (int k = 0; k < edgeCount; k++)
                    {
                        Point2d a = lstMatrix[k];
                        Point2d b = lstMatrix[(k + 1) % edgeCount];

                        if (clsGetIntersection.LineSegmentsIntersect(p1, p2,
                            new Vector(a.X, a.Y), new Vector(b.X, b.Y), out Vector vHit))
                        {
                            Point2d ptCandidate = new Point2d(vHit.X, vHit.Y);
                            double dx = ptCandidate.X - ptStepStart.X;
                            double dy = ptCandidate.Y - ptStepStart.Y;
                            double distSq = (dx * dx) + (dy * dy);

                            if (distSq < dblBestDistSq)
                            {
                                dblBestDistSq = distSq;
                                bolHasIntersection = true;
                                ptHit = ptCandidate;
                                ptEdgeStart = a;
                                ptEdgeEnd = b;
                                lstHitMatrix = lstMatrix;
                            }
                        }
                    }
                }

                if (!bolHasIntersection || lstHitMatrix == null)
                    break;

                double edgeX = ptEdgeEnd.X - ptEdgeStart.X;
                double edgeY = ptEdgeEnd.Y - ptEdgeStart.Y;
                double edgeLen = Math.Sqrt((edgeX * edgeX) + (edgeY * edgeY));
                if (edgeLen <= 0.0000001)
                    break;

                double tx = edgeX / edgeLen;
                double ty = edgeY / edgeLen;

                double n1x = -ty;
                double n1y = tx;
                double n2x = ty;
                double n2y = -tx;

                double dotT = (vxIn * tx) + (vyIn * ty);
                double vxOut = (2.0 * dotT * tx) - vxIn;
                double vyOut = (2.0 * dotT * ty) - vyIn;

                double outLen = Math.Sqrt((vxOut * vxOut) + (vyOut * vyOut));
                if (outLen > 0.0000001)
                {
                    vxOut /= outLen;
                    vyOut /= outLen;
                }

                const double dblPush = 3.0;
                const double dblNormalKick = 2.5;

                bool bolEject1 = TryEjectPointOutsidePolygon(lstHitMatrix, ptHit, n1x, n1y, dblPush,
                                                             out Point2d ptEject1, out double dblPush1);
                bool bolEject2 = TryEjectPointOutsidePolygon(lstHitMatrix, ptHit, n2x, n2y, dblPush,
                                                             out Point2d ptEject2, out double dblPush2);

                double nx;
                double ny;
                Point2d ptEjected;

                if (bolEject1 && bolEject2)
                {
                    double dotOut1 = (vxOut * n1x) + (vyOut * n1y);
                    double dotOut2 = (vxOut * n2x) + (vyOut * n2y);

                    if (dotOut1 >= dotOut2)
                    {
                        nx = n1x;
                        ny = n1y;
                        ptEjected = ptEject1;
                    }
                    else
                    {
                        nx = n2x;
                        ny = n2y;
                        ptEjected = ptEject2;
                    }
                }
                else if (bolEject1)
                {
                    nx = n1x;
                    ny = n1y;
                    ptEjected = ptEject1;
                }
                else if (bolEject2)
                {
                    nx = n2x;
                    ny = n2y;
                    ptEjected = ptEject2;
                }
                else
                {
                    if (dblPush1 <= dblPush2)
                    {
                        nx = n1x;
                        ny = n1y;
                    }
                    else
                    {
                        nx = n2x;
                        ny = n2y;
                    }

                    ptEjected = EjectPointOutsidePolygon(lstHitMatrix, ptHit, nx, ny, dblPush + 8.0);
                }

                EnsureOutwardNormalComponent(ref vxOut, ref vyOut, nx, ny);

                double distToHit = Math.Sqrt(dblBestDistSq);
                double remaining = Math.Max(1.0, stepLen - distToHit);

                Point2d ptBounceStart = new Point2d(ptEjected.X + (nx * dblNormalKick),
                                                    ptEjected.Y + (ny * dblNormalKick));
                Point2d ptBounceEnd = new Point2d(ptBounceStart.X + (vxOut * remaining),
                                                  ptBounceStart.Y + (vyOut * remaining));

                dblAngle = Math.Atan2(vyOut, vxOut).ToDegrees().NormalizeAngle();

                ptStepStart = ptBounceStart;
                ptStepEnd = ptBounceEnd;
                bolAnyBounce = true;
            }

            pt = ptStepEnd;
            EjectBulletFromAnySolid(ref pt, ref dblAngle);
        }
    }
}