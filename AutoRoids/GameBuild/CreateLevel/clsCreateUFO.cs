using Autodesk.AutoCAD.Geometry;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.CreateLevel
{
    internal class clsCreateUFO
    {
        // Returns the outline points of the UFO shape in local coordinates.
        internal List<Point2d> GetUFO()
        {
            List<Point2d> lstPoints = new List<Point2d>()
            {   new Point2d(-40, -8),
                new Point2d(-16, -24),
                new Point2d(16, -24),
                new Point2d(40, -8),
                new Point2d(16, 8),
                new Point2d(8, 24),
                new Point2d(-8, 24),
                new Point2d(-16, 8),
                new Point2d(-40, - 8)
            };

            return lstPoints;
        }
    }
}