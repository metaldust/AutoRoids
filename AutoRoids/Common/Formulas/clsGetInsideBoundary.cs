using Autodesk.AutoCAD.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.Common.Formulas
{
    internal class clsGetInsideBoundary
    {
        // Returns true if a point is inside or on the edge of a polygon.
        internal Boolean IsInside(Point2d pt, List<Point2d> lstPt)
        {
            if (lstPt == null || lstPt.Count == 0)
                return false;

            return IsInside(lstPt, pt);
        }

        // Ray-casting point-in-polygon test with edge/vertex checks.
        private bool IsInside(List<Point2d> lstPoints, Point2d point)
        {
            bool result = false;
            Point2d a = lstPoints[lstPoints.Count - 1];
            foreach (Point2d b in lstPoints)
            {
                if ((b.X == point.X) && (b.Y == point.Y))
                    return true;

                if ((b.Y == a.Y) && (point.Y == a.Y))
                {
                    if ((a.X <= point.X) && (point.X <= b.X))
                        return true;

                    if ((b.X <= point.X) && (point.X <= a.X))
                        return true;
                }

                if ((b.Y < point.Y) && (a.Y >= point.Y) || (a.Y < point.Y) && (b.Y >= point.Y))
                {
                    if (b.X + (point.Y - b.Y) / (a.Y - b.Y) * (a.X - b.X) <= point.X)
                        result = !result;
                }
                a = b;
            }
            return result;
        }
    }
}