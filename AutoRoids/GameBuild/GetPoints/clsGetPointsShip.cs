using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.GetPoints
{
    internal class clsGetPointsShip
    {
        // Returns a ship-related outline transformed by the supplied 3D matrix.
        internal List<Point2d> GetShip(int intPos, Matrix3d matrix3D)
        {
            List<Point2d> lstPoint = GetShip(intPos);

            for (int i = 0; i < lstPoint.Count; i++)
            {
                Point3d pt = lstPoint[i].ToPoint3d();
                pt = pt.TransformBy(matrix3D);
                lstPoint[i] = pt.ToPoint2d();
            }

            return lstPoint;
        }

        // Selects the ship hull, thrust, shield-inner, or shield-outer outline.
        internal List<Point2d> GetShip(int intPos)
        {
            switch (intPos)
            {
                case 0:
                    return GetShip();

                case 1:
                    return GetThrust();

                case 2:
                    return GetInside();

                default:
                    return GetOutside();
            }
        }

        // Builds and rotates the centered ship hull outline to its game orientation.
        internal List<Point2d> GetShip()
        {
            List<Point2d> lstShip = new List<Point2d>()
            {
               new Point2d(-1, -1.5),
               new Point2d(0, 1.5),
               new Point2d(1,-1.5),
               new Point2d(0.5,-1),
               new Point2d(-0.5,-1),
               new Point2d(-1, -1.5)
            };

            //  lstShip = AddMidPoint(lstShip);

            // Adjust Center Point to be in the middle of circle.
            double dblOffset = 0.166;

            for (int i = 0; i < lstShip.Count; i++)
                lstShip[i] = new Point2d(lstShip[i].X, lstShip[i].Y + dblOffset);

            clsGetRotation clsGetRotation = new clsGetRotation();
            // Rotate Ship to align to Zero
            for (int i = 0; i < lstShip.Count; i++)
                lstShip[i] = clsGetRotation.RotatePoint(lstShip[i].ToPoint3d(), new Point3d(), -90).ToPoint2d();

            return lstShip;
        }

        // Inserts midpoint vertices between adjacent ship outline points.
        internal List<Point2d> AddMidPoint(List<Point2d> lstPoints)
        {
            List<Point2d> lstNewPoints = new List<Point2d>();
            for (int i = 0; i < lstPoints.Count - 1; i++)
            {
                Point2d pt1 = lstPoints[i];
                Point2d pt2 = lstPoints[i + 1];
                lstNewPoints.Add(pt1);
                double dblMidX = (pt1.X + pt2.X) / 2;
                double dblMidY = (pt1.Y + pt2.Y) / 2;
                Point2d ptMid = new Point2d(dblMidX, dblMidY);
                lstNewPoints.Add(ptMid);
            }
            return lstNewPoints;
        }

        // Builds and rotates the centered ship thrust flame outline.
        internal List<Point2d> GetThrust()
        {
            List<Point2d> lstThrust = new List<Point2d>()
            {
               new Point2d(-0.5,-1),
               new Point2d(0,-2.0),
               new Point2d(0.5,-1),
            };

            double dblOffset = 0.166;
            // Adjust Center Point to be in the middle of circle.
            for (int i = 0; i < lstThrust.Count; i++)
                lstThrust[i] = new Point2d(lstThrust[i].X, lstThrust[i].Y + dblOffset);

            clsGetRotation clsGetRotation = new clsGetRotation();
            // Rotate Thrust to align to Zero
            for (int i = 0; i < lstThrust.Count; i++)
                lstThrust[i] = clsGetRotation.RotatePoint(lstThrust[i].ToPoint3d(), new Point3d(), -90).ToPoint2d();

            return lstThrust;
        }

        // Returns the smaller, inner shield polygon around the ship.
        internal List<Point2d> GetInside()
        {
            clsGetPointsShield clsGetPointsShield = new clsGetPointsShield();

            return clsGetPointsShield.GetShield(6, 4.0);
        }

        // Returns the outer shield polygon around the ship.
        internal List<Point2d> GetOutside()
        {
            clsGetPointsShield clsGetPointsShield = new clsGetPointsShield();

            return clsGetPointsShield.GetShield(6, 4.0);
        }
    }
}