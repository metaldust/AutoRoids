using Autodesk.AutoCAD.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Navigation
{
    // Converts obstacle polygons into blocked cells on a NavigationGrid.
    // Keeps obstacle geometry independent from the grid representation.
    internal class ObstacleRasterizer
    {
        // Full rasterization entry point:
        // - clears previous blocked state,
        // - blocks outer boundary cells,
        // - marks interior/near-edge cells for each polygon using clearance.
        internal void Rasterize(NavigationGrid grid, List<List<Point2d>> polygons, double clearance)
        {
            grid.ClearBlocked();
            MarkBoundary(grid);

            if (polygons == null || polygons.Count == 0)
                return;

            double expandedClearance = Math.Max(0.0, clearance);

            for (int i = 0; i < polygons.Count; i++)
                RasterizePolygon(grid, polygons[i], expandedClearance);
        }

        // Forces the outer ring of cells to blocked so entities stay inside bounds.
        private void MarkBoundary(NavigationGrid grid)
        {
            for (int x = 0; x < grid.Width; x++)
            {
                grid.SetBlocked(x, 0, true);
                grid.SetBlocked(x, grid.Height - 1, true);
            }

            for (int y = 0; y < grid.Height; y++)
            {
                grid.SetBlocked(0, y, true);
                grid.SetBlocked(grid.Width - 1, y, true);
            }
        }

        // Rasterizes a single polygon into the grid.
        // Any cell center inside polygon or within clearance distance of polygon edges
        // is marked blocked.
        private void RasterizePolygon(NavigationGrid grid, List<Point2d> polygon, double clearance)
        {
            if (polygon == null || polygon.Count < 3)
                return;

            GetBounds(polygon, out double minX, out double maxX, out double minY, out double maxY);
            minX -= clearance;
            minY -= clearance;
            maxX += clearance;
            maxY += clearance;

            int minCellX = Math.Max(0, (int)Math.Floor((minX - grid.MinX) / grid.CellSize));
            int maxCellX = Math.Min(grid.Width - 1, (int)Math.Floor((maxX - grid.MinX) / grid.CellSize));
            int minCellY = Math.Max(0, (int)Math.Floor((minY - grid.MinY) / grid.CellSize));
            int maxCellY = Math.Min(grid.Height - 1, (int)Math.Floor((maxY - grid.MinY) / grid.CellSize));

            for (int y = minCellY; y <= maxCellY; y++)
            {
                for (int x = minCellX; x <= maxCellX; x++)
                {
                    if (grid.IsBoundaryCell(x, y))
                    {
                        grid.SetBlocked(x, y, true);
                        continue;
                    }

                    Point2d center = grid.CellToWorldCenter(x, y);
                    if (PointInPolygon(center, polygon) ||
                        DistanceToPolygon(center, polygon) <= clearance)
                    {
                        grid.SetBlocked(x, y, true);
                    }
                }
            }
        }

        // Computes axis-aligned bounds for one polygon.
        private void GetBounds(List<Point2d> polygon, out double minX, out double maxX, out double minY, out double maxY)
        {
            minX = polygon[0].X;
            maxX = polygon[0].X;
            minY = polygon[0].Y;
            maxY = polygon[0].Y;

            for (int i = 1; i < polygon.Count; i++)
            {
                Point2d pt = polygon[i];
                if (pt.X < minX) minX = pt.X;
                if (pt.X > maxX) maxX = pt.X;
                if (pt.Y < minY) minY = pt.Y;
                if (pt.Y > maxY) maxY = pt.Y;
            }
        }

        // Standard odd-even point-in-polygon test.
        private bool PointInPolygon(Point2d point, List<Point2d> polygon)
        {
            bool inside = false;
            int count = polygon.Count;

            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                Point2d pi = polygon[i];
                Point2d pj = polygon[j];

                bool intersect = ((pi.Y > point.Y) != (pj.Y > point.Y)) &&
                                 (point.X < ((pj.X - pi.X) * (point.Y - pi.Y) / ((pj.Y - pi.Y) + 0.0000001)) + pi.X);

                if (intersect)
                    inside = !inside;
            }

            return inside;
        }

        // Returns shortest distance from a point to polygon edges.
        // Uses squared distances internally for efficiency.
        private double DistanceToPolygon(Point2d point, List<Point2d> polygon)
        {
            double minDistanceSq = double.MaxValue;
            int last = polygon.Count - 1;

            for (int i = 0; i < last; i++)
            {
                Point2d a = polygon[i];
                Point2d b = polygon[i + 1];
                double distanceSq = DistanceToSegmentSq(point, a, b);
                if (distanceSq < minDistanceSq)
                    minDistanceSq = distanceSq;
            }

            if (minDistanceSq == double.MaxValue)
                return double.MaxValue;

            return Math.Sqrt(minDistanceSq);
        }

        // Returns squared distance from point P to line segment AB.
        // Projects onto AB and clamps projection to segment extents.
        private double DistanceToSegmentSq(Point2d p, Point2d a, Point2d b)
        {
            double abx = b.X - a.X;
            double aby = b.Y - a.Y;
            double apx = p.X - a.X;
            double apy = p.Y - a.Y;
            double abLenSq = (abx * abx) + (aby * aby);

            if (abLenSq <= 0.0000001)
            {
                double dx = p.X - a.X;
                double dy = p.Y - a.Y;
                return (dx * dx) + (dy * dy);
            }

            double t = ((apx * abx) + (apy * aby)) / abLenSq;
            if (t < 0.0) t = 0.0;
            else if (t > 1.0) t = 1.0;

            double cx = a.X + (abx * t);
            double cy = a.Y + (aby * t);
            double ddx = p.X - cx;
            double ddy = p.Y - cy;
            return (ddx * ddx) + (ddy * ddy);
        }
    }
}
