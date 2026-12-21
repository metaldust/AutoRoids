using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.CustomClass.Game;
using System.Collections.Generic;

namespace AutoRoids.Common.Formulas
{
    internal class clsGetBoundingBox
    {
        // Adds transformed corner geometry to the bounding-box registry.
        internal void AddBoundingBox(List<Point2d> lstBox, int intIndexColor)
        {
            if (StaticRock.bolBoundingBox)
            {
                List<List<Point2d>> lstLstMyLine = lstBox.GroupIntoLines();

                List<GameLine> lstGameLine = new List<GameLine>();
                for (int i = 0; i < lstLstMyLine.Count; i++)
                    lstGameLine.Add(new GameLine(lstLstMyLine[i][0], lstLstMyLine[i][1]));

                if (StaticRock.lstBoundingBox == null)
                    StaticRock.lstBoundingBox = new List<EngineBoundingBox>();

                StaticRock.lstBoundingBox.Add(new EngineBoundingBox(lstGameLine, intIndexColor));
            }

            //if (StaticRock.bolBoundingBox)
            //{
            //    // if (intIndexColor == 3)
            //    {
            //        List<List<Point2d>> lstLstMyLine = lstBox.GroupIntoLines();

            //        for (int i = 0; i < lstLstMyLine.Count; i++)
            //            // clsCacheGetShip.GetPolyline(acTrans, acDb, lstLstMyLine[i], 3, 1 * StaticRock.dblGameScale);

            //            clsCacheGetShip.GetPolyline(acTrans, acDb, lstLstMyLine[i], 3, 1);

            //        List<GameLine> lstGameLine = new List<GameLine>();

            //        for (int i = 0; i < lstMyLine.Count; i++)
            //            lstGameLine.Add(new GameLine(lstMyLine[i][0], lstMyLine[i][1]));

            //        StaticRock.lstBoundingBox.Add(new EngineBoundingBox(lstGameLine, intIndexColor));
            //    }
            //}
        }

        // Reserved entry point for drawing stored bounding boxes.
        internal void DrawingBoundingBox(Transaction acTrans, Database acDb)
        {
            //List<EngineBoundingBox> lstBoundingBox = StaticRock.lstBoundingBox;

            //clsCacheGetBoundingBox clsCacheGetBoundingBox = new clsCacheGetBoundingBox();

            //for (int i = 0; i < lstBoundingBox.Count; i++)
            //{
            //    for (int k = 0; k < lstBoundingBox[i].lstLine.Count; k++)
            //    {
            //        List<Point2d> lstLine = new List<Point2d> {
            //            lstBoundingBox[i].lstLine[k].ptStart,
            //            lstBoundingBox[i].lstLine[k].ptEnd };

            //        clsCacheGetBoundingBox.GetPolyline(acTrans, acDb, lstLine, lstBoundingBox[i].intColor, 1);
            //    }
            //}
        }

        // Calculates and returns the four corners and closing point of a point set.
        internal List<Point2d> GetBoundingBox(List<Point2d> lstPoint)
        {
            if (lstPoint.Count > 0)
            {
                GetBoundingBox(lstPoint, out Point2d pt1, out Point2d pt3);

                Point2d pt2 = new Point2d(pt3.X, pt1.Y);
                Point2d pt4 = new Point2d(pt1.X, pt3.Y);

                return new List<Point2d> { pt1, pt2, pt3, pt4, pt1 };
            }
            else
                return new List<Point2d>();
        }

        // Checks whether two axis-aligned bounding boxes intersect.
        internal bool BoundingBoxesOverlap(List<Point2d> first, List<Point2d> second)
        {
            return first[0].X <= second[2].X && first[2].X >= second[0].X &&
                   first[0].Y <= second[2].Y && first[2].Y >= second[0].Y;
        }

        // Finds the minimum and maximum coordinates of a point set.
        private void GetBoundingBox(List<Point2d> lstPoint,
                                     out Point2d ptMin, out Point2d ptMax)
        {
            double minX = lstPoint[0].X;
            double minY = lstPoint[0].Y;
            double maxX = minX;
            double maxY = minY;
            for (int i = 1; i < lstPoint.Count; i++)
            {
                Point2d point = lstPoint[i];
                minX = System.Math.Min(minX, point.X);
                minY = System.Math.Min(minY, point.Y);
                maxX = System.Math.Max(maxX, point.X);
                maxY = System.Math.Max(maxY, point.Y);
            }
            ptMin = new Point2d(minX, minY);
            ptMax = new Point2d(maxX, maxY);
        }
    }
}