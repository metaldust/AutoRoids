using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.GetPoints;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Movement
{
    // Centralizes border interaction for rocks, ship, and generic point/box motion:
    // wrap, bounce, and boundary clamp calculations.
    internal class clsWrap
    {
        private readonly clsUpdateMatrix _clsUpdateMatrix = new clsUpdateMatrix();
        private readonly clsGetPointsBorder _clsGetPointsBorder = new clsGetPointsBorder();
        private readonly clsGetBoundingBox _clsGetBoundingBox = new clsGetBoundingBox();

        // Wrap-mode update for rocks; returns true when a wrap occurred.
        internal bool WrapRock(ref EngineRock engineRock)
        {
            _clsUpdateMatrix.UpdateMatrix(ref engineRock);

            //clsWrap.CalculateRiseOverRun(engineRock.dblVector, 10.0, out double dblRise, out double dblRun);

            List<Point2d> lstBorder = _clsGetPointsBorder.GetBorder(1, true);

            engineRock.lstBoundingBox = _clsGetBoundingBox.GetBoundingBox(engineRock.lstMatrix3d);

            Point2d ptNext = engineRock.ptBlockOrigin.CalculatePoint(engineRock.dblVector, engineRock.dblDistance);
            double dblDeltaX = ptNext.X - engineRock.ptBlockOrigin.X;
            double dblDeltaY = ptNext.Y - engineRock.ptBlockOrigin.Y;
            bool bolWrapped = WrapPosition(engineRock.lstBoundingBox, lstBorder, engineRock.intColorIndex, true,
                                           dblDeltaX, dblDeltaY, ref engineRock.ptBlockOrigin);

            if (bolWrapped)
                _clsUpdateMatrix.UpdateMatrix(ref engineRock);

            return bolWrapped;
        }

        // Bounce-mode update for rocks; returns true when a bounce occurred.
        internal bool BounceRock(ref EngineRock engineRock)
        {
            _clsUpdateMatrix.UpdateMatrix(ref engineRock);

            List<Point2d> lstBorder = _clsGetPointsBorder.GetBorder(1, true);

            engineRock.lstBoundingBox = _clsGetBoundingBox.GetBoundingBox(engineRock.lstMatrix3d);

            Point2d ptNext = engineRock.ptBlockOrigin.CalculatePoint(engineRock.dblVector, engineRock.dblDistance);
            double dblDeltaX = ptNext.X - engineRock.ptBlockOrigin.X;
            double dblDeltaY = ptNext.Y - engineRock.ptBlockOrigin.Y;

            bool bolBounced = BouncePosition(engineRock.lstBoundingBox, lstBorder, engineRock.intColorIndex, true,
                                             dblDeltaX, dblDeltaY,
                                             ref engineRock.ptBlockOrigin,
                                             ref engineRock.dblVector);

            if (bolBounced)
                _clsUpdateMatrix.UpdateMatrix(ref engineRock);

            return bolBounced;
        }

        // Wrap-mode update for the ship using current delta motion.
        internal void WrapShip(ref EngineShip EngineShip, double dblDeltaX, double dblDeltaY)
        {
            _clsUpdateMatrix.UpdateMatrix(ref EngineShip);
            //clsWrap.CalculateRiseOverRun(dblVector, 10.0, out double dblRise, out double dblRun);

            List<Point2d> lstBorder = _clsGetPointsBorder.GetBorder(1, true);

            EngineShip.lstLstBoundingBoxShip = new List<List<Point2d>>();
            for (int i = 0; i < EngineShip.lstLstMatrix3dShip.Count; i++)
                EngineShip.lstLstBoundingBoxShip.Add(_clsGetBoundingBox.GetBoundingBox(EngineShip.lstLstMatrix3dShip[i]));

            if (WrapPosition(EngineShip.lstLstBoundingBoxShip[0], lstBorder, 3, true,
                             dblDeltaX, dblDeltaY, ref EngineShip.ptBlockOrigin))
                _clsUpdateMatrix.UpdateMatrix(ref EngineShip);
        }

        // Clamp/bounce-mode update for the ship; updates travel heading on bounce.
        internal bool BoundShip(ref EngineShip EngineShip, double dblDeltaX, double dblDeltaY)
        {
            _clsUpdateMatrix.UpdateMatrix(ref EngineShip);

            List<Point2d> lstBorder = _clsGetPointsBorder.GetBorder(1, true);

            EngineShip.lstLstBoundingBoxShip = new List<List<Point2d>>();
            for (int i = 0; i < EngineShip.lstLstMatrix3dShip.Count; i++)
                EngineShip.lstLstBoundingBoxShip.Add(_clsGetBoundingBox.GetBoundingBox(EngineShip.lstLstMatrix3dShip[i]));

            bool bolBounded = BoundPosition(EngineShip.lstLstBoundingBoxShip[0], lstBorder, 3, true,
                                            dblDeltaX, dblDeltaY,
                                            ref EngineShip.ptBlockOrigin,
                                            out bool bolBounceX,
                                            out bool bolBounceY);

            if (bolBounded)
            {
                double dblReflectedDeltaX = dblDeltaX;
                double dblReflectedDeltaY = dblDeltaY;

                if (bolBounceX)
                    dblReflectedDeltaX = -dblReflectedDeltaX;

                if (bolBounceY)
                    dblReflectedDeltaY = -dblReflectedDeltaY;

                // ShipPhysics uses: X += sin(a)*speed, Y -= cos(a)*speed
                // so invert with atan2(dx, -dy)
                if (Math.Abs(dblReflectedDeltaX) > 0.0000001 || Math.Abs(dblReflectedDeltaY) > 0.0000001)
                    clsMoveShip.dblLocalAngle = Math.Atan2(dblReflectedDeltaX, -dblReflectedDeltaY);

                if (StaticRock.bolShipRedirect)
                    EngineShip.dblCurrentRotation = (clsMoveShip.dblLocalAngle.ToDegrees() - 90.0).NormalizeAngle();

                _clsUpdateMatrix.UpdateMatrix(ref EngineShip);
            }

            return bolBounded;
        }

        // Utility helper used for geometric debug/math derivation.
        internal void CalculateRiseOverRun(double angleInDegrees, double distance, out double rise, out double run)
        {
            // Convert angle to radians (Math.Sin and Math.Cos functions in C# use radians)
            double angleInRadians = angleInDegrees * Math.PI / 180.0;

            // Calculate rise and run
            rise = distance * Math.Sin(angleInRadians);
            run = distance * Math.Cos(angleInRadians);
        }

        // Generic AABB wrap behavior against border AABB.
        // Returns true if position was wrapped.
        internal Boolean WrapPosition(List<Point2d> lstBox, List<Point2d> lstBorder,
                                      int intColorIndex, Boolean bolAddBounding,
                                      double dblDeltaX, double dblDeltaY, ref Point2d ptPosition)
        {
            if (bolAddBounding)
                _clsGetBoundingBox.AddBoundingBox(lstBox, intColorIndex);

            Boolean rtnValue = false;
            if (lstBox.Count == 5 && lstBorder.Count == 5)
            {
                double dblHeight = lstBox[3].Y - lstBox[0].Y;
                double dblWidth = lstBox[1].X - lstBox[0].X;
                double dblHalfHeight = dblHeight / 2;
                double dblHalfWidth = dblWidth / 2;
                const double dblWrapEpsilon = 0.001;

                double dblLeft = lstBox[0].X;
                double dblRight = lstBox[1].X;
                double dblBottom = lstBox[0].Y;
                double dblTop = lstBox[3].Y;

                double dblBorderLeft = lstBorder[0].X;
                double dblBorderRight = lstBorder[1].X;
                double dblBorderBottom = lstBorder[0].Y;
                double dblBorderTop = lstBorder[3].Y;

                // Wrap X when completely beyond right edge.
                if (dblBorderRight < dblLeft && dblDeltaX > 0)
                {
                    ptPosition = new Point2d(dblBorderLeft - dblHalfWidth - dblWrapEpsilon, ptPosition.Y);
                    rtnValue = true;
                }

                // Wrap X when completely beyond left edge.
                else if (dblBorderLeft > dblRight && dblDeltaX < 0)
                {
                    ptPosition = new Point2d(dblBorderRight + dblHalfWidth + dblWrapEpsilon, ptPosition.Y);
                    rtnValue = true;
                }

                // Wrap Y when completely below bottom edge.
                if (dblBorderBottom > dblTop && dblDeltaY < 0)
                {
                    ptPosition = new Point2d(ptPosition.X, dblBorderTop + dblHalfHeight + dblWrapEpsilon);
                    rtnValue = true;
                }

                // Wrap Y when completely above top edge.
                else if (dblBorderTop < dblBottom && dblDeltaY > 0)
                {
                    ptPosition = new Point2d(ptPosition.X, dblBorderBottom - dblHalfHeight - dblWrapEpsilon);
                    rtnValue = true;
                }
            }

            return rtnValue;
        }

        // Generic AABB bounce behavior for reflected trajectory objects.
        // Returns true when border collision occurs and vector is reflected.
        internal Boolean BouncePosition(List<Point2d> lstBox, List<Point2d> lstBorder,
                                        int intColorIndex, Boolean bolAddBounding,
                                        double dblDeltaX, double dblDeltaY,
                                        ref Point2d ptPosition, ref double dblVector)
        {
            if (bolAddBounding)
                _clsGetBoundingBox.AddBoundingBox(lstBox, intColorIndex);

            Boolean rtnValue = false;
            bool bolBounceX = false;
            bool bolBounceY = false;

            if (lstBox.Count == 5 && lstBorder.Count == 5)
            {
                double dblHeight = lstBox[3].Y - lstBox[0].Y;
                double dblWidth = lstBox[1].X - lstBox[0].X;
                double dblHalfHeight = dblHeight / 2;
                double dblHalfWidth = dblWidth / 2;
                const double dblBounceEpsilon = 0.001;

                double dblLeft = lstBox[0].X;
                double dblRight = lstBox[1].X;
                double dblBottom = lstBox[0].Y;
                double dblTop = lstBox[3].Y;

                double dblBorderLeft = lstBorder[0].X;
                double dblBorderRight = lstBorder[1].X;
                double dblBorderBottom = lstBorder[0].Y;
                double dblBorderTop = lstBorder[3].Y;

                if (dblRight > dblBorderRight && dblDeltaX > 0)
                {
                    ptPosition = new Point2d(dblBorderRight - dblHalfWidth - dblBounceEpsilon, ptPosition.Y);
                    bolBounceX = true;
                    rtnValue = true;
                }
                else if (dblLeft < dblBorderLeft && dblDeltaX < 0)
                {
                    ptPosition = new Point2d(dblBorderLeft + dblHalfWidth + dblBounceEpsilon, ptPosition.Y);
                    bolBounceX = true;
                    rtnValue = true;
                }

                if (dblTop > dblBorderTop && dblDeltaY > 0)
                {
                    ptPosition = new Point2d(ptPosition.X, dblBorderTop - dblHalfHeight - dblBounceEpsilon);
                    bolBounceY = true;
                    rtnValue = true;
                }
                else if (dblBottom < dblBorderBottom && dblDeltaY < 0)
                {
                    ptPosition = new Point2d(ptPosition.X, dblBorderBottom + dblHalfHeight + dblBounceEpsilon);
                    bolBounceY = true;
                    rtnValue = true;
                }

                if (bolBounceX && bolBounceY)
                    dblVector = (dblVector + 180.0).NormalizeAngle();
                else if (bolBounceX)
                    dblVector = (180.0 - dblVector).NormalizeAngle();
                else if (bolBounceY)
                    dblVector = (-dblVector).NormalizeAngle();
            }

            return rtnValue;
        }

        // Generic AABB clamp behavior that reports axis bounce flags
        // without modifying an angle/vector itself.
        internal Boolean BoundPosition(List<Point2d> lstBox, List<Point2d> lstBorder,
                                       int intColorIndex, Boolean bolAddBounding,
                                       double dblDeltaX, double dblDeltaY,
                                       ref Point2d ptPosition,
                                       out bool bolBounceX,
                                       out bool bolBounceY)
        {
            if (bolAddBounding)
                _clsGetBoundingBox.AddBoundingBox(lstBox, intColorIndex);

            bolBounceX = false;
            bolBounceY = false;

            Boolean rtnValue = false;
            if (lstBox.Count == 5 && lstBorder.Count == 5)
            {
                double dblHeight = lstBox[3].Y - lstBox[0].Y;
                double dblWidth = lstBox[1].X - lstBox[0].X;
                double dblHalfHeight = dblHeight / 2;
                double dblHalfWidth = dblWidth / 2;
                const double dblBoundEpsilon = 0.001;

                double dblLeft = lstBox[0].X;
                double dblRight = lstBox[1].X;
                double dblBottom = lstBox[0].Y;
                double dblTop = lstBox[3].Y;

                double dblBorderLeft = lstBorder[0].X;
                double dblBorderRight = lstBorder[1].X;
                double dblBorderBottom = lstBorder[0].Y;
                double dblBorderTop = lstBorder[3].Y;

                if (dblRight > dblBorderRight && dblDeltaX > 0)
                {
                    ptPosition = new Point2d(dblBorderRight - dblHalfWidth - dblBoundEpsilon, ptPosition.Y);
                    bolBounceX = true;
                    rtnValue = true;
                }
                else if (dblLeft < dblBorderLeft && dblDeltaX < 0)
                {
                    ptPosition = new Point2d(dblBorderLeft + dblHalfWidth + dblBoundEpsilon, ptPosition.Y);
                    bolBounceX = true;
                    rtnValue = true;
                }

                if (dblTop > dblBorderTop && dblDeltaY > 0)
                {
                    ptPosition = new Point2d(ptPosition.X, dblBorderTop - dblHalfHeight - dblBoundEpsilon);
                    bolBounceY = true;
                    rtnValue = true;
                }
                else if (dblBottom < dblBorderBottom && dblDeltaY < 0)
                {
                    ptPosition = new Point2d(ptPosition.X, dblBorderBottom + dblHalfHeight + dblBoundEpsilon);
                    bolBounceY = true;
                    rtnValue = true;
                }
            }

            return rtnValue;
        }
    }
}