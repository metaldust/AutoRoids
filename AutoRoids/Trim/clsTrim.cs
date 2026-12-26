using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.CustomClass.Game;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.GetPoints;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Collision
{
    internal class clsTrim
    {
        private static readonly List<Point2d> border = new clsGetPointsBorder().GetBorder(1, true);
        private readonly List<GameLine> borderGaps = new List<GameLine>();

        // A shape touching the border also needs clipping to expose its color there.
        internal bool IsInsideBorder(List<Point2d> boundingBox)
        {
            return boundingBox[0].X > border[0].X && boundingBox[0].Y > border[0].Y &&
                   boundingBox[2].X < border[2].X && boundingBox[2].Y < border[2].Y;
        }

        internal bool IsInsideBorder(Point2d point)
        {
            return point.X >= border[0].X && point.Y >= border[0].Y &&
                   point.X <= border[2].X && point.Y <= border[2].Y;
        }

        // Clips and draws a rock outline inside the play border.
        internal void DrawRock(EngineRock rock, clsCacheGetTrim cache, clsBlockDisplayCache displayCache)
        {
            DrawOutline(rock.lstMatrix3d, true, rock.intColorIndex,
                        StaticRock.dblLineWidth * Math.Abs(rock.dblScale), cache, displayCache);
        }

        internal void DrawOccludedRock(EngineRock rock, List<EngineRock> foreground, clsCacheGetTrim cache, bool merge)
        {
            List<ClippedContour> contours = GetClippedContours(rock.lstMatrix3d, border[0], border[2], out List<GameLine> gaps);
            borderGaps.AddRange(gaps);
            double width = StaticRock.dblLineWidth * Math.Abs(rock.dblScale);
            List<List<Point2d>> occluders = new List<List<Point2d>>(foreground.Count);
            HashSet<List<Point2d>> preferred = merge ? new HashSet<List<Point2d>>() : null;
            foreach (EngineRock other in foreground)
            {
                if (!merge)
                    occluders.Add(other.lstMatrix3d);
                else
                {
                    foreach (ClippedContour otherContour in GetClippedContours(other.lstMatrix3d, border[0], border[2], out _))
                    {
                        if (!otherContour.Closed) continue;
                        occluders.Add(otherContour.Points);
                        if (other.depth > rock.depth) preferred.Add(otherContour.Points);
                    }
                }
            }
            foreach (ClippedContour contour in contours)
                foreach (List<Point2d> path in GetVisibleRockPaths(contour, occluders, preferred))
                    cache.GetPolyline(path, false, rock.intColorIndex, width);
        }

        internal static List<List<Point2d>> GetVisibleRockPaths(ClippedContour contour, List<List<Point2d>> occluders,
                                                               HashSet<List<Point2d>> preferred = null)
        {
            List<List<Point2d>> paths = new List<List<Point2d>>();
            double tolerance = Tolerance.Global.EqualPoint;
            int count = contour.Closed ? contour.Points.Count : contour.Points.Count - 1;
            for (int i = 0; i < count; i++)
            {
                Point2d start = contour.Points[i];
                Point2d end = contour.Points[(i + 1) % contour.Points.Count];
                foreach (GameLine segment in clsRockOcclusion.GetVisibleSegments(start, end, occluders, preferred, contour.Points))
                {
                    List<Point2d> path = paths.Count > 0 ? paths[paths.Count - 1] : null;
                    if (path == null || path[path.Count - 1].GetDistanceTo(segment.ptStart) > tolerance)
                    {
                        path = new List<Point2d> { segment.ptStart };
                        paths.Add(path);
                    }
                    path.Add(segment.ptEnd);
                }
            }

            if (contour.Closed && paths.Count > 1)
            {
                List<Point2d> first = paths[0], last = paths[paths.Count - 1];
                if (last[last.Count - 1].GetDistanceTo(first[0]) <= tolerance)
                {
                    for (int i = 1; i < first.Count; i++)
                        last.Add(first[i]);
                    paths.RemoveAt(0);
                }
            }
            return paths;
        }

        // Clips an outline or open line to the play border and draws it through the cache.
        internal void DrawOutline(List<Point2d> points, bool closed, int color, double width,
                                  clsCacheGetTrim cache, clsBlockDisplayCache displayCache)
        {
            if (closed && points.Count >= 3)
            {
                List<ClippedContour> contours = GetClippedContours(points, border[0], border[2], out List<GameLine> gaps);
                foreach (ClippedContour contour in contours)
                    cache.GetPolyline(contour.Points, contour.Closed, color, width);
                borderGaps.AddRange(gaps);
                return;
            }

            for (int i = 1; i < points.Count; i++)
            {
                if (ClipSegment(points[i - 1], points[i], border[0], border[2],
                                out Point2d start, out Point2d end))
                    cache.GetSegment(start, end, color, width, displayCache);
            }
        }

        internal sealed class ClippedContour
        {
            internal readonly List<Point2d> Points;
            internal readonly bool Closed;

            internal ClippedContour(List<Point2d> points, bool closed)
            {
                Points = points;
                Closed = closed;
            }
        }

        private sealed class ContourEdge
        {
            internal int Start;
            internal int End;
            internal bool Used;
        }

        internal static List<ClippedContour> GetClippedContours(List<Point2d> points, Point2d minimum,
                                                                 Point2d maximum, out List<GameLine> gaps)
        {
            gaps = new List<GameLine>();
            List<Point2d> vertices = new List<Point2d>();
            List<ContourEdge> edges = new List<ContourEdge>();
            double area = 0;
            for (int i = 0; i < points.Count; i++)
            {
                Point2d start = points[i];
                Point2d end = points[(i + 1) % points.Count];
                area += start.X * end.Y - end.X * start.Y;
                if (ClipSegment(start, end, minimum, maximum, out Point2d clippedStart, out Point2d clippedEnd))
                {
                    AddContourEdge(vertices, edges, clippedStart, clippedEnd);
                    if (IsOnBorder(clippedStart, clippedEnd, minimum, maximum))
                        gaps.Add(new GameLine(clippedStart, clippedEnd));
                }
            }

            bool counterclockwise = area >= 0;
            foreach (GameLine edge in GetBorderEdges(points, minimum, maximum))
            {
                gaps.Add(edge);
                bool forward = edge.ptStart.X == edge.ptEnd.X
                    ? edge.ptStart.X == maximum.X
                    : edge.ptStart.Y == minimum.Y;
                if (forward == counterclockwise)
                    AddContourEdge(vertices, edges, edge.ptStart, edge.ptEnd);
                else
                    AddContourEdge(vertices, edges, edge.ptEnd, edge.ptStart);
            }

            List<ClippedContour> contours = new List<ClippedContour>();
            foreach (ContourEdge first in edges)
            {
                if (first.Used) continue;
                List<int> path = new List<int> { first.Start };
                ContourEdge current = first;
                while (current != null)
                {
                    current.Used = true;
                    int endIndex = current.End;
                    int repeat = path.IndexOf(endIndex);
                    if (repeat >= 0)
                    {
                        if (repeat > 0)
                        {
                            List<Point2d> prefix = new List<Point2d>();
                            for (int i = 0; i <= repeat; i++)
                                prefix.Add(vertices[path[i]]);
                            contours.Add(new ClippedContour(prefix, false));
                        }
                        List<Point2d> loop = new List<Point2d>();
                        for (int i = repeat; i < path.Count; i++)
                            loop.Add(vertices[path[i]]);
                        if (loop.Count >= 3)
                            contours.Add(new ClippedContour(loop, true));
                        else
                        {
                            loop.Add(vertices[endIndex]);
                            contours.Add(new ClippedContour(loop, false));
                        }
                        break;
                    }
                    path.Add(endIndex);
                    current = FindNextEdge(vertices, edges, current, counterclockwise);
                    if (current == null && path.Count >= 2)
                    {
                        List<Point2d> open = new List<Point2d>();
                        foreach (int index in path)
                            open.Add(vertices[index]);
                        contours.Add(new ClippedContour(open, false));
                    }
                }
            }
            return contours;
        }

        private static void AddContourEdge(List<Point2d> vertices, List<ContourEdge> edges, Point2d start, Point2d end)
        {
            int startIndex = GetContourVertex(vertices, start);
            int endIndex = GetContourVertex(vertices, end);
            if (startIndex != endIndex)
                edges.Add(new ContourEdge { Start = startIndex, End = endIndex });
        }

        private static int GetContourVertex(List<Point2d> vertices, Point2d point)
        {
            for (int i = 0; i < vertices.Count; i++)
                if (vertices[i].GetDistanceTo(point) <= Tolerance.Global.EqualPoint)
                    return i;
            vertices.Add(point);
            return vertices.Count - 1;
        }

        // At a touching vertex, follow the boundary of the interior face rather than joining separate pieces.
        private static ContourEdge FindNextEdge(List<Point2d> vertices, List<ContourEdge> edges,
                                                ContourEdge incoming, bool counterclockwise)
        {
            Point2d vertex = vertices[incoming.End];
            Point2d previous = vertices[incoming.Start];
            double reverse = Math.Atan2(previous.Y - vertex.Y, previous.X - vertex.X);
            double bestTurn = double.PositiveInfinity;
            ContourEdge best = null;
            foreach (ContourEdge candidate in edges)
            {
                if (candidate.Used || candidate.Start != incoming.End) continue;
                Point2d next = vertices[candidate.End];
                double angle = Math.Atan2(next.Y - vertex.Y, next.X - vertex.X);
                double turn = counterclockwise ? reverse - angle : angle - reverse;
                turn %= 2 * Math.PI;
                if (turn < 0) turn += 2 * Math.PI;
                if (turn < bestTurn)
                {
                    bestTurn = turn;
                    best = candidate;
                }
            }
            return best;
        }

        private static bool IsOnBorder(Point2d start, Point2d end, Point2d minimum, Point2d maximum)
        {
            double tolerance = Tolerance.Global.EqualPoint;
            return (Math.Abs(start.X - minimum.X) <= tolerance && Math.Abs(end.X - minimum.X) <= tolerance) ||
                   (Math.Abs(start.X - maximum.X) <= tolerance && Math.Abs(end.X - maximum.X) <= tolerance) ||
                   (Math.Abs(start.Y - minimum.Y) <= tolerance && Math.Abs(end.Y - minimum.Y) <= tolerance) ||
                   (Math.Abs(start.Y - maximum.Y) <= tolerance && Math.Abs(end.Y - maximum.Y) <= tolerance);
        }

        internal void DrawBorder(Transaction transaction, Database database, clsBlockDisplayCache displayCache)
        {
            ObjectId id = StaticRock.engineBackGround.insideBorderId;
            if (!id.IsValid || id.IsErased || id.Database != database)
                throw new InvalidOperationException("The inside border is not available in the active drawing.");

            BlockReference block = (BlockReference)transaction.GetObject(id, OpenMode.ForRead);
            bool visible = borderGaps.Count == 0;
            if (block.Visible != visible)
            {
                if (!block.IsWriteEnabled)
                    block.UpgradeOpen();
                block.Visible = visible;
            }

            clsCacheGetTrim cache = new clsCacheGetTrim(transaction, database, "Border", "Continuous");
            if (!visible)
            {
                double width = StaticRock.dblBorderLineWidth * Math.Abs(block.ScaleFactors.X);
                foreach (GameLine edge in GetVisibleBorderEdges(borderGaps, border[0], border[2]))
                    cache.GetSegment(edge.ptStart, edge.ptEnd, block.ColorIndex, width, displayCache);
            }
            cache.HideRemaining();
        }

        internal static List<GameLine> GetVisibleBorderEdges(List<GameLine> gaps, Point2d minimum, Point2d maximum)
        {
            List<GameLine> edges = new List<GameLine>();
            AddVisibleBorderEdges(gaps, true, minimum.X, minimum.Y, maximum.Y, edges);
            AddVisibleBorderEdges(gaps, true, maximum.X, minimum.Y, maximum.Y, edges);
            AddVisibleBorderEdges(gaps, false, minimum.Y, minimum.X, maximum.X, edges);
            AddVisibleBorderEdges(gaps, false, maximum.Y, minimum.X, maximum.X, edges);
            return edges;
        }

        private static void AddVisibleBorderEdges(List<GameLine> gaps, bool vertical, double fixedCoordinate,
                                                  double minimum, double maximum, List<GameLine> edges)
        {
            List<Tuple<double, double>> intervals = new List<Tuple<double, double>>();
            double tolerance = Tolerance.Global.EqualPoint;
            foreach (GameLine gap in gaps)
            {
                double fixedStart = vertical ? gap.ptStart.X : gap.ptStart.Y;
                double fixedEnd = vertical ? gap.ptEnd.X : gap.ptEnd.Y;
                if (Math.Abs(fixedStart - fixedCoordinate) > tolerance || Math.Abs(fixedEnd - fixedCoordinate) > tolerance)
                    continue;
                double start = vertical ? gap.ptStart.Y : gap.ptStart.X;
                double end = vertical ? gap.ptEnd.Y : gap.ptEnd.X;
                intervals.Add(Tuple.Create(Math.Max(minimum, Math.Min(start, end)),
                                           Math.Min(maximum, Math.Max(start, end))));
            }
            intervals.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            double position = minimum;
            foreach (Tuple<double, double> interval in intervals)
            {
                if (interval.Item1 > position + tolerance)
                    AddVisibleBorderEdge(vertical, fixedCoordinate, position, interval.Item1, edges);
                position = Math.Max(position, interval.Item2);
            }
            if (maximum > position + tolerance)
                AddVisibleBorderEdge(vertical, fixedCoordinate, position, maximum, edges);
        }

        private static void AddVisibleBorderEdge(bool vertical, double fixedCoordinate, double start, double end,
                                                 List<GameLine> edges)
        {
            Point2d first = vertical ? new Point2d(fixedCoordinate, start) : new Point2d(start, fixedCoordinate);
            Point2d last = vertical ? new Point2d(fixedCoordinate, end) : new Point2d(end, fixedCoordinate);
            edges.Add(new GameLine(first, last));
        }

        // Partition each border side at every polygon crossing, including tangencies and overlaps.
        internal static List<GameLine> GetBorderEdges(List<Point2d> points, Point2d minimum, Point2d maximum)
        {
            List<GameLine> edges = new List<GameLine>();
            AddBorderEdges(points, true, minimum.X, minimum.Y, maximum.Y, edges);
            AddBorderEdges(points, true, maximum.X, minimum.Y, maximum.Y, edges);
            AddBorderEdges(points, false, minimum.Y, minimum.X, maximum.X, edges);
            AddBorderEdges(points, false, maximum.Y, minimum.X, maximum.X, edges);
            return edges;
        }

        private static void AddBorderEdges(List<Point2d> points, bool vertical, double fixedCoordinate,
                                           double minimum, double maximum, List<GameLine> edges)
        {
            List<double> cuts = new List<double> { minimum, maximum };
            for (int i = 0; i < points.Count; i++)
            {
                Point2d a = points[i];
                Point2d b = points[(i + 1) % points.Count];
                double fixedA = vertical ? a.X : a.Y;
                double fixedB = vertical ? b.X : b.Y;
                double alongA = vertical ? a.Y : a.X;
                double alongB = vertical ? b.Y : b.X;
                if (fixedA == fixedB)
                {
                    if (fixedA == fixedCoordinate)
                    {
                        cuts.Add(Math.Max(minimum, Math.Min(maximum, alongA)));
                        cuts.Add(Math.Max(minimum, Math.Min(maximum, alongB)));
                    }
                }
                else
                {
                    double t = (fixedCoordinate - fixedA) / (fixedB - fixedA);
                    if (t >= 0 && t <= 1)
                    {
                        double along = alongA + t * (alongB - alongA);
                        if (along >= minimum && along <= maximum)
                            cuts.Add(along);
                    }
                }
            }

            cuts.Sort();
            for (int i = 1; i < cuts.Count; i++)
            {
                double start = cuts[i - 1];
                double end = cuts[i];
                if (end - start <= Tolerance.Global.EqualPoint)
                    continue;
                double middle = start + (end - start) / 2;
                Point2d midpoint = vertical ? new Point2d(fixedCoordinate, middle) : new Point2d(middle, fixedCoordinate);
                if (IsStrictlyInside(points, midpoint))
                {
                    Point2d first = vertical ? new Point2d(fixedCoordinate, start) : new Point2d(start, fixedCoordinate);
                    Point2d last = vertical ? new Point2d(fixedCoordinate, end) : new Point2d(end, fixedCoordinate);
                    edges.Add(new GameLine(first, last));
                }
            }
        }

        // Existing coincident outline segments already draw the boundary, so exclude them here.
        private static bool IsStrictlyInside(List<Point2d> points, Point2d point)
        {
            bool inside = false;
            double tolerance = Tolerance.Global.EqualPoint;
            for (int i = 0; i < points.Count; i++)
            {
                Point2d a = points[i];
                Point2d b = points[(i + 1) % points.Count];
                double dx = b.X - a.X;
                double dy = b.Y - a.Y;
                double lengthSquared = dx * dx + dy * dy;
                if (lengthSquared > 0)
                {
                    double t = ((point.X - a.X) * dx + (point.Y - a.Y) * dy) / lengthSquared;
                    if (t >= 0 && t <= 1 &&
                        point.GetDistanceTo(new Point2d(a.X + t * dx, a.Y + t * dy)) <= tolerance)
                        return false;
                }

                if ((a.Y > point.Y) != (b.Y > point.Y) &&
                    point.X < a.X + (point.Y - a.Y) * dx / dy)
                    inside = !inside;
            }
            return inside;
        }

        internal static bool ClipSegment(Point2d start, Point2d end, Point2d minimum, Point2d maximum,
                                         out Point2d clippedStart, out Point2d clippedEnd)
        {
            clippedStart = start;
            clippedEnd = end;
            double dx = end.X - start.X;
            double dy = end.Y - start.Y;
            double enter = 0;
            double leave = 1;
            if (!ClipBoundary(-dx, start.X - minimum.X, ref enter, ref leave) ||
                !ClipBoundary(dx, maximum.X - start.X, ref enter, ref leave) ||
                !ClipBoundary(-dy, start.Y - minimum.Y, ref enter, ref leave) ||
                !ClipBoundary(dy, maximum.Y - start.Y, ref enter, ref leave) || enter >= leave)
                return false;

            clippedStart = new Point2d(Math.Max(minimum.X, Math.Min(maximum.X, start.X + enter * dx)),
                                       Math.Max(minimum.Y, Math.Min(maximum.Y, start.Y + enter * dy)));
            clippedEnd = new Point2d(Math.Max(minimum.X, Math.Min(maximum.X, start.X + leave * dx)),
                                     Math.Max(minimum.Y, Math.Min(maximum.Y, start.Y + leave * dy)));
            return clippedStart.GetDistanceTo(clippedEnd) > Tolerance.Global.EqualPoint;
        }

        private static bool ClipBoundary(double direction, double distance, ref double enter, ref double leave)
        {
            if (direction == 0)
                return distance >= 0;

            double ratio = distance / direction;
            if (direction < 0)
            {
                if (ratio > leave)
                    return false;
                enter = Math.Max(enter, ratio);
            }
            else
            {
                if (ratio < enter)
                    return false;
                leave = Math.Min(leave, ratio);
            }
            return true;
        }
    }
}
