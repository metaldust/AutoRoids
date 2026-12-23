using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.GetPoints;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Collision
{
    internal class clsTrim
    {
        private static readonly List<Point2d> border = new clsGetPointsBorder().GetBorder(1, true);

        // Reports whether a bounding box is fully inside the play border.
        internal bool IsInsideBorder(List<Point2d> boundingBox)
        {
            return boundingBox[0].X >= border[0].X && boundingBox[0].Y >= border[0].Y &&
                   boundingBox[2].X <= border[2].X && boundingBox[2].Y <= border[2].Y;
        }

        // Clips and draws a rock outline inside the play border.
        internal void DrawRock(EngineRock rock, clsCacheGetTrim cache, clsBlockDisplayCache displayCache)
        {
            DrawOutline(rock.lstMatrix3d, true, rock.intColorIndex,
                        StaticRock.dblLineWidth * Math.Abs(rock.dblScale), cache, displayCache);
        }

        // Clips an outline or open line to the play border and draws it through the cache.
        internal void DrawOutline(List<Point2d> points, bool closed, int color, double width,
                                  clsCacheGetTrim cache, clsBlockDisplayCache displayCache)
        {
            int segmentCount = closed ? points.Count : points.Count - 1;
            for (int i = 0; i < segmentCount; i++)
            {
                if (ClipSegment(points[i], points[(i + 1) % points.Count], border[0], border[2],
                                out Point2d start, out Point2d end))
                    cache.GetSegment(start, end, color, width, displayCache);
            }
        }

        // Clip the outline, not the filled polygon: never add edges along the border.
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
