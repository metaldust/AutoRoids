using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Formulas;
using AutoRoids.CustomClass.Game;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AutoRoids.GameLoop.Collision
{
    internal class clsTrimCommon
    {
        // Finds intersections between rock segments and border segments.
        internal void GetRockIntersection(List<GameLine> lstBorder,
                                          List<GameLine> lstRock,
                                          ref List<Point2d> lstIntersection,
                                          ref List<double> lstDistance,
                                          ref List<int> lstRockRow)
        {
            for (int i = 0; i < lstRock.Count; i++)
            {
                for (int b = 0; b < lstBorder.Count; b++)
                {
                    GameLine LineRock = lstRock[i];
                    GameLine LineBorder = lstBorder[b];

                    {
                        clsGetIntersection clsGetIntersection = new clsGetIntersection();
                        Boolean bolIntersect = clsGetIntersection.LineSegmentsIntersect(
                             new Vector(LineRock.ptStart.X, LineRock.ptStart.Y),
                             new Vector(LineRock.ptEnd.X, LineRock.ptEnd.Y),
                             new Vector(LineBorder.ptStart.X, LineBorder.ptStart.Y),
                             new Vector(LineBorder.ptEnd.X, LineBorder.ptEnd.Y),
                             out Vector intersection);

                        if (bolIntersect && (!(intersection.X.Equals(double.NaN) ||
                                               intersection.Y.Equals(double.NaN))))

                        {
                            Point2d pt = new Point2d(intersection.X, intersection.Y);
                            lstIntersection.Add(pt);
                            lstDistance.Add(LineRock.ptStart.GetDistanceTo(pt));
                            lstRockRow.Add(i);
                        }
                    }
                }
            }
        }

        // Groups intersection points and distances by their source rock segment.
        internal void OrderByRow(List<Point2d> _lstIntersection,
                               List<double> _lstDistance,
                               List<int> _lstRow,
                               out List<int> lstRow,
                               out List<List<Point2d>> lstLstIntersection,
                               out List<List<double>> lstLstDistance)
        {
            lstRow = _lstRow.Distinct().ToList();
            lstRow.Sort();

            lstLstIntersection = new List<List<Point2d>>();
            lstLstDistance = new List<List<double>>();

            for (int i = 0; i < lstRow.Count; i++)
            {
                List<Point2d> lstIntersection = new List<Point2d>();
                List<double> lstDistance = new List<double>();

                for (int r = 0; r < _lstRow.Count; r++)
                {
                    if (lstRow[i] == _lstRow[r])
                    {
                        lstIntersection.Add(_lstIntersection[r]);
                        lstDistance.Add(_lstDistance[r]);
                    }
                }

                lstLstIntersection.Add(new List<Point2d>(lstIntersection));
                lstLstDistance.Add(new List<double>(lstDistance));
            }
        }

        // Sorts intersection groups consistently and removes duplicate distances.
        internal void OrderByDistance(ref List<List<Point2d>> lstLstIntersection, ref List<List<double>> lstLstDistance)
        {
            for (int i = 0; i < lstLstIntersection.Count; i++)
            {
                List<Point2d> lstIntersection = lstLstIntersection[i];
                List<Double> lstDistance = lstLstDistance[i];

                List<Tuple<double, Point2d>> lstTuple = new List<Tuple<double, Point2d>>();

                for (int k = 0; k < lstIntersection.Count; k++)
                    lstTuple.Add(new Tuple<double, Point2d>(lstDistance[k], lstIntersection[k]));

                lstTuple = lstTuple.Distinct().ToList();

                List<double> lstValue = new List<double>();
                for (int k = lstTuple.Count - 1; k >= 0; k--)
                {
                    if (lstValue.Contains(lstTuple[k].Item1))
                        lstTuple.RemoveAt(k);
                    else
                        lstValue.Add((lstTuple[k].Item1));
                }

                if (lstTuple.Count > 1)
                    lstTuple.Sort();

                for (int k = 0; k < lstTuple.Count; k++)
                {
                    lstDistance[k] = lstTuple[k].Item1;
                    lstIntersection[k] = lstTuple[k].Item2;
                }

                lstLstIntersection[i] = new List<Point2d>(lstIntersection);
                lstLstDistance[i] = new List<double>(lstDistance);
            }
        }

        // Inserts intersection points and builds the resulting rock line segments.
        internal List<GameLine> BuildLineGroup(Transaction acTrans, Database acDb,
                                             List<GameLine> lstRockLine, List<int> lstRow, List<List<Point2d>> lstLstIntersection)
        {
            clsTrimCommon clsTrimCommon = new clsTrimCommon();
            List<GameLine> rtnValue = new List<GameLine>();

            lstLstIntersection = AddStartAndEndPoints(lstRow, lstRockLine, lstLstIntersection);

            for (int i = 0; i < lstLstIntersection.Count; i++)
            {
                List<GameLine> lstLine = PointsToMyLine(lstLstIntersection[i]);

                for (int k = 0; k < lstLine.Count; k++)
                {
                    List<Point2d> lstNewPoint = LineToMyPoint(lstLine[k]);

                    rtnValue.Add(new GameLine(lstNewPoint[0], lstNewPoint[1]));
                }
            }

            return rtnValue;
        }

        // Adds segment endpoints and matching intersections to each rock line.
        internal List<List<Point2d>> AddStartAndEndPoints(List<int> lstRow, List<GameLine> lstLine, List<List<Point2d>> lstLstPoint)
        {
            List<List<Point2d>> rtnValue = new List<List<Point2d>>();

            for (int i = 0; i < lstLine.Count; i++)
            {
                List<Point2d> lstPoint = new List<Point2d> { lstLine[i].ptStart };

                for (int k = 0; k < lstRow.Count; k++)
                {
                    if (lstRow[k] == i)
                    {
                        for (int j = 0; j < lstLstPoint[k].Count; j++)
                            lstPoint.Add(lstLstPoint[k][j]);
                    }
                }

                lstPoint.Add(lstLine[i].ptEnd);

                rtnValue.Add(lstPoint);
            }

            return rtnValue;
        }

        // Returns a line's start and end points as a two-point list.
        internal List<Point2d> LineToMyPoint(GameLine MyLine)
        {
            return new List<Point2d>() { MyLine.ptStart, MyLine.ptEnd };
        }

        // Converts consecutive point pairs into rock line segments.
        internal List<GameLine> PointsToMyLine(List<Point2d> lstPoint)
        {
            List<GameLine> lstLine = new List<GameLine>();
            for (int i = 1; i < lstPoint.Count; i++)
            {
                Point2d ptStart = lstPoint[i - 1];
                Point2d ptEnd = lstPoint[i];
                lstLine.Add(new GameLine(ptStart, ptEnd));
            }
            return lstLine;
        }
    }

    internal static class clsRockOcclusion
    {
        internal static List<GameLine> GetVisibleSegments(Point2d start, Point2d end, List<List<Point2d>> occluders,
                                                          HashSet<List<Point2d>> preferred = null, List<Point2d> contour = null)
        {
            List<GameLine> visible = new List<GameLine>();
            double dx = end.X - start.X, dy = end.Y - start.Y;
            double lengthSquared = dx * dx + dy * dy;
            double tolerance = Tolerance.Global.EqualPoint;
            if (lengthSquared <= tolerance * tolerance)
                return visible;

            double length = Math.Sqrt(lengthSquared);
            List<double> cuts = new List<double> { 0, 1 };
            foreach (List<Point2d> polygon in occluders)
            {
                for (int i = 0; i < polygon.Count; i++)
                {
                    Point2d a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                    double ex = b.X - a.X, ey = b.Y - a.Y;
                    double ax = a.X - start.X, ay = a.Y - start.Y;
                    double edgeLength = Math.Sqrt(ex * ex + ey * ey);
                    double cross = dx * ey - dy * ex;
                    if (Math.Abs(cross) <= tolerance * Math.Max(length, edgeLength))
                    {
                        if (Math.Abs(ax * dy - ay * dx) <= tolerance * length)
                        {
                            AddCut(cuts, (ax * dx + ay * dy) / lengthSquared);
                            AddCut(cuts, ((b.X - start.X) * dx + (b.Y - start.Y) * dy) / lengthSquared);
                        }
                    }
                    else
                    {
                        double t = (ax * ey - ay * ex) / cross;
                        double u = (ax * dy - ay * dx) / cross;
                        if (t >= 0 && t <= 1 && u >= 0 && u <= 1)
                            cuts.Add(t);
                    }
                }
            }
            cuts.Sort();
            for (int i = 1; i < cuts.Count; i++)
            {
                double first = cuts[i - 1], last = cuts[i];
                if ((last - first) * length <= tolerance)
                    continue;
                double middle = (first + last) * 0.5;
                Point2d midpoint = new Point2d(start.X + middle * dx, start.Y + middle * dy);
                bool covered = false;
                foreach (List<Point2d> polygon in occluders)
                {
                    if (!Contains(polygon, midpoint, tolerance)) continue;
                    // Opposite interior sides make a shared seam; matching sides keep one exterior edge.
                    if (preferred == null || !TryBoundaryDirection(polygon, midpoint, tolerance, out double edgeX, out double edgeY) ||
                        (dx * edgeX + dy * edgeY) * SignedArea(contour) * SignedArea(polygon) < 0 || preferred.Contains(polygon))
                    {
                        covered = true;
                        break;
                    }
                }
                if (!covered)
                    visible.Add(new GameLine(new Point2d(start.X + first * dx, start.Y + first * dy),
                                             new Point2d(start.X + last * dx, start.Y + last * dy)));
            }
            return visible;
        }

        private static void AddCut(List<double> cuts, double value)
        {
            if (value >= 0 && value <= 1)
                cuts.Add(value);
        }

        private static double SignedArea(List<Point2d> polygon)
        {
            double area = 0;
            for (int i = 0; i < polygon.Count; i++)
            {
                Point2d a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                area += a.X * b.Y - b.X * a.Y;
            }
            return area;
        }

        private static bool TryBoundaryDirection(List<Point2d> polygon, Point2d point, double tolerance,
                                                 out double edgeX, out double edgeY)
        {
            for (int i = 0; i < polygon.Count; i++)
            {
                Point2d a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                double dx = b.X - a.X, dy = b.Y - a.Y;
                double lengthSquared = dx * dx + dy * dy;
                if (lengthSquared <= tolerance * tolerance) continue;
                double t = ((point.X - a.X) * dx + (point.Y - a.Y) * dy) / lengthSquared;
                if (t < 0 || t > 1) continue;
                double x = a.X + t * dx - point.X, y = a.Y + t * dy - point.Y;
                if (x * x + y * y <= tolerance * tolerance)
                {
                    edgeX = dx; edgeY = dy;
                    return true;
                }
            }
            edgeX = edgeY = 0;
            return false;
        }

        internal static bool Contains(List<Point2d> polygon, Point2d point, double tolerance)
        {
            bool inside = false;
            for (int i = 0; i < polygon.Count; i++)
            {
                Point2d a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                double dx = b.X - a.X, dy = b.Y - a.Y;
                double lengthSquared = dx * dx + dy * dy;
                if (lengthSquared > 0)
                {
                    double t = ((point.X - a.X) * dx + (point.Y - a.Y) * dy) / lengthSquared;
                    t = Math.Max(0, Math.Min(1, t));
                    double x = a.X + t * dx - point.X, y = a.Y + t * dy - point.Y;
                    if (x * x + y * y <= tolerance * tolerance)
                        return true;
                }
                if ((a.Y > point.Y) != (b.Y > point.Y) &&
                    point.X < a.X + (point.Y - a.Y) * dx / dy)
                    inside = !inside;
            }
            return inside;
        }
    }
}