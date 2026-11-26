using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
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
    internal class clsFireBullets
    {
        internal void FireBullet(List<enumDirection> lstDirection)
        {
            if (StaticRock.lstEngineRock == null || StaticRock.lstEngineRock.Count == 0)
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
                    Point2d ptOrigin = GameBullets.ptOrigin;
                    double dblAngle = GameBullets.dblAngle;

                    ptOrigin = ptOrigin.CalculatePoint(dblAngle, dblOffset);
                    GameBullets.dblTraveled += dblOffset + clsMoveShip.dblVelocity;

                    GameBullets.ptOrigin = ptOrigin;
                    lstBullets[i] = GameBullets;
                }
                else
                {
                    clsDeleteEntity clsDeleteEntity = new clsDeleteEntity();
                    StaticRock.lstBullets.RemoveAt(i);

                    //List<EngineBoundingBox>  lstBoundingBox = StaticRock.lstBoundingBox;
                    //StaticRock.lstBoundingBox.RemoveAt(i);
                }
            }
        }

        internal void AddBullet()
        {
            if (StaticRock.lstEngineRock == null || StaticRock.lstEngineRock.Count == 0)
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

        internal void AddDeathBlossom()
        {
            if (StaticRock.lstEngineRock == null || StaticRock.lstEngineRock.Count == 0)
                return;

            if (CanFire(StaticRock.intDeathBlossomDelay))
            {
                Point2d ptCenter = StaticRock.engineShip.ptBlockOrigin;
                clsCreateExplode clsCreateExplode = new clsCreateExplode();
                clsCreateExplode.AddDeathBlossom(ptCenter);
            }
        }

        internal Point2d GetStartPoint(out double dblAngle)
        {
            dblAngle = StaticRock.engineShip.dblCurrentRotation;

            // Distance from the insertion point to top of ship
            double dblOffset = 44.149 * StaticRock.dblGameScale;

            Point2d ptOrigin = StaticRock.engineShip.ptBlockOrigin;
            return ptOrigin.CalculatePoint(StaticRock.engineShip.dblCurrentRotation, dblOffset);
        }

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

        internal void WrapBullet()
        {
            clsGetPointsBorder clsGetPointsBorder = new clsGetPointsBorder();
            List<Point2d> lstBorder = clsGetPointsBorder.GetBorder(1, true);

            for (int i = 0; i < StaticRock.lstBullets.Count; i++)
            {
                EngineBullet EngineBullets = StaticRock.lstBullets[i];

                Point2d pt = EngineBullets.ptOrigin;
                double dblAngle = EngineBullets.dblAngle;

                WrapBullet(StaticRock.engineShip.dblScale, ref pt, ref dblAngle, lstBorder);

                EngineBullets.ptOrigin = pt;
                EngineBullets.dblAngle = dblAngle;

                StaticRock.lstBullets[i] = EngineBullets;
            }
        }

        internal void WrapBullet(double dblScale, ref Point2d pt, ref double dblAngle, List<Point2d> lstBorder)
        {
            clsWrap clsWrap = new clsWrap();
            //clsWrap.CalculateRiseOverRun(dblAngle, 10.0,
            //                     out double dblRise, out double dblRun);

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
    }
}