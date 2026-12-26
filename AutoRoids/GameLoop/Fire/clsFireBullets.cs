using Autodesk.AutoCAD.Geometry;
using AutoRoids.AI;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.CreateLevel;
using AutoRoids.GameBuild.Geometry;
using AutoRoids.GameBuild.GetPoints;
using AutoRoids.GameLoop.Movement;
using AutoRoids.GameLoop.Timers;
using AutoRoids.Sound;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Fire
{
    internal class clsFireBullets
    {
        // Dispatches death-blossom or standard bullet creation from input commands.
        internal void FireBullet(List<enumDirection> lstDirection)
        {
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

        // Advances active bullets and removes them after reaching maximum travel.
        internal void OffsetBullets()
        {
            double dblOffset = StaticRock.dblBulletOffset;

            if (StaticRock.lstBullets == null)
                StaticRock.lstBullets = new List<EngineBullet>();

            List<EngineBullet> lstBullets = StaticRock.lstBullets;

            for (int i = lstBullets.Count - 1; i >= 0; i--)
            {
                EngineBullet GameBullets = lstBullets[i];

                if (GameBullets.dblTraveled < GameBullets.dblMaxTravel)
                {
                    Point2d ptOrigin = GameBullets.ptOrigin;
                    double dblAngle = GameBullets.dblAngle;

                    GameBullets.previousPosition = ptOrigin;
                    ptOrigin = ptOrigin.CalculatePoint(dblAngle, dblOffset);
                    GameBullets.unwrappedPosition = ptOrigin;
                    GameBullets.dblTraveled += dblOffset;

                    GameBullets.ptOrigin = ptOrigin;
                    lstBullets[i] = GameBullets;
                }
                else
                {        
                    StaticRock.lstBullets.RemoveAt(i); 
                }
            }
        }

        // Creates a bullet at the ship's firing point when the delay permits.
        internal void AddBullet()
        {
            Point2d ptOrigin = GetStartPoint(out double dblAngle);
            if (!AsteroidsAIController.CanFireAt(ptOrigin, dblAngle))
                return;

            if (CanFire(StaticRock.intBulletDelay))
            {
                EngineBullet EngineBullets = new EngineBullet(ptOrigin, dblAngle);

                if (StaticRock.lstBullets == null)
                    StaticRock.lstBullets = new List<EngineBullet>();

                // Save back
                StaticRock.lstBullets.Add(EngineBullets);
                if (OperatingSystem.IsWindows())
                    clsBulletSound.PlayBullet();
            }
            ;
        }

        // Creates a death-blossom explosion when its firing delay permits.
        internal void AddDeathBlossom()
        {
            if (CanFire(StaticRock.intDeathBlossomDelay))
            {
                Point2d ptCenter = StaticRock.engineShip.ptBlockOrigin;
                clsCreateExplode clsCreateExplode = new clsCreateExplode();
                clsCreateExplode.AddDeathBlossom(ptCenter);
                if (OperatingSystem.IsWindows())
                    clsBulletSound.PlayDeathBlossom();
            }
        }

        // Calculates the bullet's initial position and firing angle from the ship.
        internal Point2d GetStartPoint(out double dblAngle)
        {
            dblAngle = StaticRock.engineShip.dblBlockRotation;

            // Distance from the insertion point to top of ship
            double dblOffset = 44.149 * StaticRock.dblGameScale;

            Point2d ptOrigin = StaticRock.engineShip.ptBlockOrigin;
            return ptOrigin.CalculatePoint(StaticRock.engineShip.dblBlockRotation, dblOffset);
        }

        // Checks a weapon timer and starts or restarts it based on the configured delay.
        internal Boolean CanFire(int intDelay)
        {
            Boolean rtnValue = false;       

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

        // Wraps every active bullet across the play-area border.
        internal void WrapBullet()
        {
            clsGetPointsBorder clsGetPointsBorder = new clsGetPointsBorder();
            List<Point2d> lstBorder = clsGetPointsBorder.GetBorder(1, true);

            for (int i = 0; i < StaticRock.lstBullets.Count; i++)
            {
                EngineBullet EngineBullets = StaticRock.lstBullets[i];

                Point2d pt = EngineBullets.ptOrigin;

                if (EngineBullets.isEnemy)
                    pt = WrapEnemyBullet(pt, lstBorder);
                else
                    WrapBullet(StaticRock.engineShip.dblScale, ref pt, EngineBullets.dblAngle, lstBorder);

                EngineBullets.ptOrigin = pt;

                StaticRock.lstBullets[i] = EngineBullets;
            }
        }

        // Wraps an enemy bullet to the opposite side of the play border.
        internal static Point2d WrapEnemyBullet(Point2d point, List<Point2d> border)
        {
            double width = border[2].X - border[0].X;
            double height = border[2].Y - border[0].Y;
            double x = point.X - border[0].X;
            double y = point.Y - border[0].Y;
            x -= Math.Floor(x / width) * width;
            y -= Math.Floor(y / height) * height;
            return new Point2d(border[0].X + x, border[0].Y + y);
        }

        // Wraps one bullet position across the supplied border.
        internal void WrapBullet(double dblScale, ref Point2d pt, Double dblAngle, List<Point2d> lstBorder)
        {
            clsWrap clsWrap = new clsWrap();
            clsWrap.CalculateRiseOverRun(dblAngle, 10.0,
                                 out double dblRise, out double dblRun);

            List<Point2d> lstBox = pt.CreateBoundingBoxFromPoint(dblScale);

            clsWrap.WrapPosition(lstBox, lstBorder, dblRise, dblRun, 3, false, ref pt); ;
        }
    }
}