using Autodesk.AutoCAD.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.GetPoints
{
    internal class clsGetMine
    {
        internal void GetMine(double dblRotation, out List<double> lstCircle, out List<List<Point2d>> lstLstLine)
        {
            lstCircle = new List<double>();
            lstLstLine = new List<List<Point2d>>();

            lstCircle.Add(2.0);

            lstLstLine = GetRadialLines(6, new Point2d(), 2.0, 2.5);

            if (dblRotation < 0)
            {
                for (int i = 0; i < lstLstLine.Count; i++)
                {
                    lstLstLine[i].Reverse();
                }
            }

            List<Point2d> lstEdge = new List<Point2d>();

            for (int i = 0; i < lstLstLine.Count; i++)
            {
                List<Point2d> lstLine = lstLstLine[i];
                for (int j = 0; j < lstLine.Count; j++)
                {
                    lstEdge.Add(lstLine[j]);
                }
            }

            if (dblRotation < 0)
                lstEdge.Reverse();

            lstLstLine = new List<List<Point2d>> { lstEdge };
        }

        internal void GetBaseOrigin(out List<double> lstCircle)
        {
            lstCircle = new List<double> { 5.0 };
        }

        internal List<List<Point2d>> GetRadialLines(int intLineCount, Point2d center, double circleRadius, double lineLength)
        {
            double angleStep = 360.0 / intLineCount;

            List<List<Point2d>> lines = new List<List<Point2d>>();

            for (int i = 0; i < intLineCount; i++)
            {
                double angleDeg = i * angleStep; // first is 0°, then 60°, 120°...

                double rad = angleDeg * Math.PI / 180.0;
                double ux = Math.Cos(rad);
                double uy = Math.Sin(rad);

                Point2d p1 = new Point2d(
                    center.X + (ux * circleRadius),
                    center.Y + (uy * circleRadius));

                Point2d p2 = new Point2d(
                    center.X + (ux * (circleRadius + lineLength)),
                    center.Y + (uy * (circleRadius + lineLength)));

                lines.Add(new List<Point2d> { p1, p2 });
            }

            return lines;
        }
    }
}