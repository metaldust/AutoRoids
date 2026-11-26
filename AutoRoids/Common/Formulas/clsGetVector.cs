using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.CustomClass.Game;
using System.Collections.Generic;
using System.Linq;

namespace AutoRoids.Common.Formulas
{
    internal class clsGetVector
    {
        // Adds a polyline-style bounding box into debug cache state when bounding box display is enabled.
        internal void AddVector(List<Point2d> lstLine, int intIndexColor)
        {
            if (StaticRock.bolBoundingBox)
            {
                List<List<Point2d>> lstLstMyLine = lstLine.GroupIntoLines();

                List<GameLine> lstGameLine = new List<GameLine>();
                for (int i = 0; i < lstLstMyLine.Count; i++)
                    lstGameLine.Add(new GameLine(lstLstMyLine[i][0], lstLstMyLine[i][1]));

                if (StaticRock.lstBoundingBox == null)
                    StaticRock.lstBoundingBox = new List<EngineBoundingBox>();

                StaticRock.lstVector.Add(new EngineVector(lstGameLine, intIndexColor, 1));
            }
        }

        // Builds an axis-aligned rectangle from a point set.
        internal List<Point2d> GetVector(List<Point2d> lstPoint)
        {
            if (lstPoint.Count > 0)
            {
                GetVector(lstPoint, out Point2d pt1, out Point2d pt3);

                Point2d pt2 = new Point2d(pt3.X, pt1.Y);
                Point2d pt4 = new Point2d(pt1.X, pt3.Y);

                return new List<Point2d> { pt1, pt2, pt3, pt4, pt1 };
            }
            else
                return new List<Point2d>();
        }

        // Returns min/max corners for a point set.
        private void GetVector(List<Point2d> lstPoint,
                               out Point2d ptMin, out Point2d ptMax)
        {
            double X = 0;
            double Y = 0;

            ptMin = new Point2d
              (
                  X = lstPoint.Min(p => p.X),
                  Y = lstPoint.Min(p => p.Y)
              );

            ptMax = new Point2d
             (
                 X = lstPoint.Max(p => p.X),
                 Y = lstPoint.Max(p => p.Y)
             );
        }
    }
}