using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.GetPoints
{
    internal class clsGetPointsRock
    {
        //internal List<Point2d> GetRock(int intPos, Matrix3d matrix3D)
        //{
        //    List<Point2d> lstPoint = GetRock(intPos);

        //    for (int i = 0; i < lstPoint.Count; i++)
        //    {
        //        Point3d pt = lstPoint[i].ToPoint3d();
        //        pt = pt.TransformBy(matrix3D);
        //        lstPoint[i] = pt.ToPoint2d();
        //    }

        //    return lstPoint;
        //}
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

        internal static List<Point2d> SubdivideRock(List<Point2d> points, int subdivisions)
        {
            if (subdivisions < 1 || subdivisions > Common.Storage.clsReg.MaxRockSubdivisions)
                throw new System.ArgumentOutOfRangeException(nameof(subdivisions));
            if (points == null || points.Count < 3)
                throw new System.ArgumentException("A rock must have at least three vertices.", nameof(points));

            int count = points.Count;
            if (points[0].Equals(points[count - 1]))
                count--;
            var result = new List<Point2d>(count * subdivisions);
            for (int i = 0; i < count; i++)
            {
                Point2d start = points[i];
                Point2d end = points[(i + 1) % count];
                for (int segment = 0; segment < subdivisions; segment++)
                {
                    double fraction = segment / (double)subdivisions;
                    result.Add(new Point2d(start.X + (end.X - start.X) * fraction,
                                           start.Y + (end.Y - start.Y) * fraction));
                }
            }
            return result;
        }

        internal List<Point2d> GetRock(int intPos)
        {
            List<Point2d> lstRock0 = new List<Point2d>()
            {
               new Point2d(2,0),
               new Point2d(5,0),
               new Point2d(8,2),
               new Point2d(7,4),
               new Point2d(8,6),
               new Point2d(6,8),
               new Point2d(4,6),
               new Point2d(2,8),
               new Point2d(0,6),
               new Point2d(0,2),
               new Point2d(2,0)
            };

            List<Point2d> lstRock1 = new List<Point2d>()
            {
               new Point2d(0,3),
               new Point2d(2,4),
               new Point2d(0,5),
               new Point2d(3,8),
               new Point2d(6,8),
               new Point2d(8,5),
               new Point2d(8,3),
               new Point2d(6,0),
               new Point2d(4,0),
               new Point2d(4,3),
               new Point2d(2,0),
               new Point2d(0,3)
            };

            List<Point2d> lstRock2 = new List<Point2d>()
            {
               new Point2d(2,0),
               new Point2d(5,1),
               new Point2d(6,0),
               new Point2d(8,2),
               new Point2d(5,4),
               new Point2d(8,5),
               new Point2d(8,6),
               new Point2d(5,8),
               new Point2d(2,8),
               new Point2d(3,6),
               new Point2d(0,6),
               new Point2d(0,3),
               new Point2d(2,0),
            };

            List<Point2d> lstRock3 = new List<Point2d>()
            {
               new Point2d(2,0),
               new Point2d(3,1),
               new Point2d(6,0),
               new Point2d(8,3),
               new Point2d(6,5),
               new Point2d(8,6),
               new Point2d(6,8),
               new Point2d(4,7),
               new Point2d(2,8),
               new Point2d(0,6),
               new Point2d(1,4),
               new Point2d(0,2),
               new Point2d(2,0)
            };

            switch (intPos)
            {
                case 0:
                    return lstRock0.AdjustToMiddle();

                case 1:
                    return lstRock1.AdjustToMiddle();

                case 2:
                    return lstRock2.AdjustToMiddle();

                default:
                    return lstRock3.AdjustToMiddle();
            }
        }
    }
}