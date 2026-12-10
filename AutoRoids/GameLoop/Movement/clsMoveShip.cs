using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace AutoRoids.GameLoop.Movement
{
    // Owns ship motion update for one frame: rotation, thrust physics,
    // gravity assist, world wrap/bounce, and optional camera follow.
    internal class clsMoveShip
    {
        private readonly clsWrap _clsWrap = new clsWrap();
        private readonly clsZoom _clsZoom = new clsZoom();

        // Main per-frame ship movement pipeline.
        internal void ProcessShipMovement(ref EngineShip EngineShip, List<enumDirection> lstDirection)
        {
            Point2d pt = EngineShip.ptBlockOrigin;
            double dblAngleLocal = EngineShip.dblCurrentRotation;

            Point2d ptStart = new Point2d(pt.X, pt.Y);

            GetRotate(lstDirection, ref dblAngleLocal);

            EngineShip.dblCurrentRotation = dblAngleLocal;

            ShipPhysics(lstDirection.Contains(enumDirection.Up), dblAngleLocal, ref pt);

            if (StaticRock.bolShipGravity)
                ApplyShipGravity(ref pt);

            EngineShip.ptBlockOrigin = pt;

            double dblDeltaX = pt.X - ptStart.X;
            double dblDeltaY = pt.Y - ptStart.Y;
            if (StaticRock.bolShipBounce)
                _clsWrap.BoundShip(ref EngineShip, dblDeltaX, dblDeltaY);
            else
                _clsWrap.WrapShip(ref EngineShip, dblDeltaX, dblDeltaY);

            if (StaticRock.bolZoomToShip)
            {
                _clsZoom.ZoomToPoint(pt.ToPoint3d());
            }
        }

        // Applies mine-driven pull on the ship using reach + smooth falloff,
        // then clamps total per-frame gravity step for stability.
        private void ApplyShipGravity(ref Point2d ptShip)
        {
            if (StaticRock.lstEngineRock == null || StaticRock.lstEngineRock.Count == 0)
                return;

            double dblTotalX = 0.0;
            double dblTotalY = 0.0;
            double dblMineReach = System.Math.Max(0.0, StaticRock.dblMineGravityReach);
            double dblPullStrength = System.Math.Max(0.0, StaticRock.dblMineGravityInwardPull);

            if (dblMineReach <= 0.0 || dblPullStrength <= 0.0)
                return;

            for (int i = 0; i < StaticRock.lstEngineRock.Count; i++)
            {
                EngineRock engineRock = StaticRock.lstEngineRock[i];

                if (engineRock == null || engineRock.bolExploded)
                    continue;

                bool bolAffectsShip = engineRock.enumType == enumType.Mine;

                if (!bolAffectsShip)
                    continue;

                double dx = engineRock.ptBlockOrigin.X - ptShip.X;
                double dy = engineRock.ptBlockOrigin.Y - ptShip.Y;
                double dblDistance = System.Math.Sqrt((dx * dx) + (dy * dy));

                if (dblDistance <= 0.0001 || dblDistance >= dblMineReach)
                    continue;

                double ux = dx / dblDistance;
                double uy = dy / dblDistance;
                double dblT = (dblMineReach - dblDistance) / dblMineReach;
                double dblSmooth = dblT * dblT * (3.0 - (2.0 * dblT));
                double dblStep = dblPullStrength * 0.02 * dblSmooth;

                dblTotalX += ux * dblStep;
                dblTotalY += uy * dblStep;
            }

            const double dblMaxGravityStep = 2.5;
            double dblTotalLength = System.Math.Sqrt((dblTotalX * dblTotalX) + (dblTotalY * dblTotalY));

            if (dblTotalLength > dblMaxGravityStep && dblTotalLength > 0.0001)
            {
                double dblScale = dblMaxGravityStep / dblTotalLength;
                dblTotalX *= dblScale;
                dblTotalY *= dblScale;
            }

            ptShip = new Point2d(ptShip.X + dblTotalX, ptShip.Y + dblTotalY);
        }

        // Applies left/right input to ship rotation angle.
        internal void GetRotate(List<enumDirection> lstDirection, ref double dblAngle)
        {
            for (int i = 0; i < lstDirection.Count; i++)
            {
                enumDirection dir = lstDirection[i];

                if (dir == enumDirection.Right)
                    dblAngle -= StaticRock.dblShipAngle;

                if (dir == enumDirection.Left)
                    dblAngle += StaticRock.dblShipAngle;

                //if (dir == enumDirection.DeathBlossom)
                //    dblAngle -= 7.5;
            }
        }

        public static double dblLocalAngle = 0.0;
        public static double dblAccelerationAngle = 0.0;
        public static double dblVelocity = 0.0;

        // Integrates thrust/drag and heading change using vector composition,
        // then applies final position delta.
        private void ShipPhysics(Boolean m_bAccelerating, double dblAngleLocal, ref Point2d position)
        {
            dblAccelerationAngle = (dblAngleLocal + 90.0).ToRadians();

            double ACCELERATIONSPEED = 0.015;
            double DECELERATIONSPEED = 0.0002;
            double dblThrust = StaticRock.dblShipMaxSpeed;

            // Step 1: Calculate the new acceleration, no change in trajectory cases
            if (!m_bAccelerating)
            {
                if (dblVelocity > 0.0)
                    dblVelocity -= DECELERATIONSPEED;
                else
                    dblVelocity = 0.0;
            }
            // Step 2: Calculate acceleration changes, positive acceleration...
            // Increase velocity from full stop...
            else if (dblVelocity == 0.0)
            {
                dblVelocity += ACCELERATIONSPEED;
                dblLocalAngle = dblAccelerationAngle;
            }
            // Constant Increase in Velocity, Same Direction.
            else if (((dblVelocity + ACCELERATIONSPEED) < dblThrust)
                      && (dblLocalAngle == dblAccelerationAngle))
            {
                dblVelocity += ACCELERATIONSPEED;
            }
            else /// Increase velocity, mid flight, could include trajectory change....
            {
                // Calculate existing expected offsets from current position
                double vfCX = dblVelocity * Math.Cos(dblLocalAngle);
                double vfCY = dblVelocity * Math.Sin(dblLocalAngle);
                // Calculate the change in position based on the thrust direction
                double vfNX = ACCELERATIONSPEED * Math.Cos(dblAccelerationAngle);
                double vfNY = ACCELERATIONSPEED * Math.Sin(dblAccelerationAngle);
                // Make sure the accelertaion adjustment does not exceed maximum acceleration, and then set it if it won't.
                if ((Math.Sqrt(Math.Pow(vfCX + vfNX, 2) + Math.Pow(vfCY + vfNY, 2)) < dblThrust))
                    dblVelocity = Math.Sqrt(Math.Pow(vfCX + vfNX, 2) + Math.Pow(vfCY + vfNY, 2));

                // calculate the new angle...
                // I was using ATAN at first, which was causing glitchiness, changing it to ATAN2 resolves that glitch.
                // This StackOverflow question details the different in quadrant calculations that each returns
                // https://stackoverflow.com/questions/283406/what-is-the-difference-between-atan-and-atan2-in-c
                dblLocalAngle = (float)Math.Atan2((vfCY + vfNY), (vfCX + vfNX));
                // Reference this wonderful fuckin video for how this was obtained!
                // From: Michel van Biezen  https://www.youtube.com/watch?v=l53G_Y1kLc4
            }

            double dblOffset = dblVelocity * dblThrust;

            if (dblOffset > dblThrust)
                dblOffset = dblThrust;

            if (dblVelocity > 1)
                dblVelocity = 1;

            double sa = Math.Sin(dblLocalAngle);
            double ca = Math.Cos(dblLocalAngle);

            Point2d ptNew = new Point2d(position.X + (sa * dblOffset),
                                        position.Y - (ca * dblOffset));

            // ShowDebug(position, ptNew);

            position = ptNew;
        }

        // Optional physics debug output for local tuning.
        private void ShowDebug(Point2d position, Point2d ptNew)
        {
            double dblLength = ptNew.GetDistance(position);

            Debug.Print("V:" + dblVelocity + " L:" + dblLength);
        }
    }
}