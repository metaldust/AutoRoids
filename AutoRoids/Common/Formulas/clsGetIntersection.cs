using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using System;
using System.Collections.Generic;

namespace AutoRoids.Common.Formulas
{
    internal class clsGetIntersection
    {
        // Tests polygon edges and containment for an overlap or collision.
        internal bool PolygonsOverlap(List<Point2d> lstFirst, List<Point2d> lstSecond)
        {
            for (int i = 0; i < lstFirst.Count; i++)
            {
                Point2d ptFirstStart = lstFirst[i];
                Point2d ptFirstEnd = lstFirst[(i + 1) % lstFirst.Count];
                if (ptFirstStart.Equals(ptFirstEnd))
                    continue;

                Vector firstStart = new Vector(ptFirstStart.X, ptFirstStart.Y);
                Vector firstEnd = new Vector(ptFirstEnd.X, ptFirstEnd.Y);

                for (int j = 0; j < lstSecond.Count; j++)
                {
                    Point2d ptSecondStart = lstSecond[j];
                    Point2d ptSecondEnd = lstSecond[(j + 1) % lstSecond.Count];
                    if (ptSecondStart.Equals(ptSecondEnd))
                        continue;

                    if (LineSegmentsIntersect(firstStart, firstEnd,
                                              new Vector(ptSecondStart.X, ptSecondStart.Y),
                                              new Vector(ptSecondEnd.X, ptSecondEnd.Y),
                                              out Vector intersection, true))
                        return true;
                }
            }

            // Containment has no edge crossings, but is still a collision.
            clsGetInsideBoundary clsGetInsideBoundary = new clsGetInsideBoundary();
            return clsGetInsideBoundary.IsInside(lstFirst[0], lstSecond) ||
                   clsGetInsideBoundary.IsInside(lstSecond[0], lstFirst);
        }

        // Tests whether two polygons overlap at either endpoint or during their movement.
        internal bool SweptPolygonsOverlap(List<Point2d> firstStart, List<Point2d> firstEnd,
                                           List<Point2d> secondStart, List<Point2d> secondEnd)
        {
            if (PolygonsOverlap(firstStart, secondStart) || PolygonsOverlap(firstEnd, secondEnd))
                return true;

            return VerticesCrossEdges(firstStart, firstEnd, secondStart, secondEnd) ||
                   VerticesCrossEdges(secondStart, secondEnd, firstStart, firstEnd);
        }

        private static bool VerticesCrossEdges(List<Point2d> verticesStart, List<Point2d> verticesEnd,
                                                List<Point2d> edgesStart, List<Point2d> edgesEnd)
        {
            for (int i = 0; i < verticesStart.Count; i++)
            {
                Point2d p = verticesStart[i];
                double px = verticesEnd[i].X - p.X;
                double py = verticesEnd[i].Y - p.Y;
                for (int j = 0; j < edgesStart.Count; j++)
                {
                    int next = (j + 1) % edgesStart.Count;
                    Point2d a = edgesStart[j];
                    Point2d b = edgesStart[next];
                    double ax = edgesEnd[j].X - a.X;
                    double ay = edgesEnd[j].Y - a.Y;
                    double bx = edgesEnd[next].X - b.X;
                    double by = edgesEnd[next].Y - b.Y;
                    double rx = p.X - a.X;
                    double ry = p.Y - a.Y;
                    double rvx = px - ax;
                    double rvy = py - ay;
                    double ex = b.X - a.X;
                    double ey = b.Y - a.Y;
                    double evx = bx - ax;
                    double evy = by - ay;
                    // A moving vertex crosses a moving edge when their relative cross product is zero.
                    double quadratic = Cross(rvx, rvy, evx, evy);
                    double linear = Cross(rvx, rvy, ex, ey) + Cross(rx, ry, evx, evy);
                    double constant = Cross(rx, ry, ex, ey);
                    double tolerance = 1e-10 * Math.Max(1, Math.Abs(quadratic) + Math.Abs(linear) + Math.Abs(constant));

                    if (Math.Abs(quadratic) <= tolerance)
                    {
                        if (Math.Abs(linear) > tolerance)
                        {
                            if (PointOnMovingEdge(-constant / linear, rx, ry, rvx, rvy, ex, ey, evx, evy))
                                return true;
                        }
                        else if (Math.Abs(constant) <= tolerance &&
                                 CollinearMotionOverlaps(rx, ry, rvx, rvy, ex, ey, evx, evy))
                            return true;
                    }
                    else
                    {
                        double discriminant = linear * linear - 4 * quadratic * constant;
                        if (discriminant < 0)
                            continue;
                        double root = Math.Sqrt(discriminant);
                        if (PointOnMovingEdge((-linear - root) / (2 * quadratic), rx, ry, rvx, rvy, ex, ey, evx, evy) ||
                            PointOnMovingEdge((-linear + root) / (2 * quadratic), rx, ry, rvx, rvy, ex, ey, evx, evy))
                            return true;
                    }
                }
            }
            return false;
        }

        private static bool CollinearMotionOverlaps(double rx, double ry, double rvx, double rvy,
                                                     double ex, double ey, double evx, double evy)
        {
            if (PointOnMovingEdge(0, rx, ry, rvx, rvy, ex, ey, evx, evy) ||
                PointOnMovingEdge(1, rx, ry, rvx, rvy, ex, ey, evx, evy))
                return true;
            double[] positions = { rx, ry, rx - ex, ry - ey };
            double[] velocities = { rvx, rvy, rvx - evx, rvy - evy };
            for (int i = 0; i < positions.Length; i++)
            {
                if (Math.Abs(velocities[i]) > 1e-12 &&
                    PointOnMovingEdge(-positions[i] / velocities[i], rx, ry, rvx, rvy, ex, ey, evx, evy))
                    return true;
            }
            return false;
        }

        private static bool PointOnMovingEdge(double t, double rx, double ry, double rvx, double rvy,
                                               double ex, double ey, double evx, double evy)
        {
            if (t < 0 || t > 1)
                return false;
            double x = rx + t * rvx;
            double y = ry + t * rvy;
            double edgeX = ex + t * evx;
            double edgeY = ey + t * evy;
            double lengthSquared = edgeX * edgeX + edgeY * edgeY;
            double tolerance = 1e-9 * Math.Max(1, lengthSquared);
            if (Math.Abs(Cross(x, y, edgeX, edgeY)) > tolerance)
                return false;
            double projection = x * edgeX + y * edgeY;
            if (lengthSquared <= 1e-20)
                return x * x + y * y <= 1e-18;
            return projection >= -tolerance && projection <= lengthSquared + tolerance;
        }

        private static double Cross(double ax, double ay, double bx, double by)
        {
            return ax * by - ay * bx;
        }

        // Finds whether and where two finite line segments intersect.
        internal bool LineSegmentsIntersect(Vector p, Vector p2, Vector q, Vector q2,
                                             out Vector intersection,
                                             bool considerCollinearOverlapAsIntersect = false)
        {
            intersection = new Vector();

            Vector r = p2 - p;
            Vector s = q2 - q;
            double rxs = r.Cross(s);
            double qpxr = (q - p).Cross(r);

            // If r x s = 0 and (q - p) x r = 0, then the two lines are collinear.
            if (rxs.IsZero() && qpxr.IsZero())
            {
                // 1. If either  0 <= (q - p) * r <= r * r or 0 <= (p - q) * s <= * s
                // then the two lines are overlapping,
                if (considerCollinearOverlapAsIntersect)
                    if ((0 <= (q - p) * r && (q - p) * r <= r * r) || (0 <= (p - q) * s && (p - q) * s <= s * s))
                        return true;

                // 2. If neither 0 <= (q - p) * r = r * r nor 0 <= (p - q) * s <= s * s
                // then the two lines are collinear but disjoint.
                // No need to implement this expression, as it follows from the expression above.
                return false;
            }

            // 3. If r x s = 0 and (q - p) x r != 0, then the two lines are parallel and non-intersecting.
            if (rxs.IsZero() && !qpxr.IsZero())
                return false;

            // t = (q - p) x s / (r x s)
            double t = (q - p).Cross(s) / rxs;

            // u = (q - p) x r / (r x s)

            double u = (q - p).Cross(r) / rxs;

            // 4. If r x s != 0 and 0 <= t <= 1 and 0 <= u <= 1
            // the two line segments meet at the point p + t r = q + u s.
            if (!rxs.IsZero() && (0 <= t && t <= 1) && (0 <= u && u <= 1))
            {
                // We can calculate the intersection point using either t or u.
                intersection = p + t * r;

                // An intersection was found.
                return true;
            }

            // 5. Otherwise, the two line segments are not parallel but do not intersect.
            return false;
        }
    }

    public class Vector
    {
        public readonly double X;
        public readonly double Y;

        // Initializes a vector with the supplied coordinates.
        public Vector(double x, double y)
        { X = x; Y = y; }

        // Initializes an undefined vector using NaN coordinates.
        public Vector() : this(double.NaN, double.NaN)
        {
        }

        // Subtracts two vectors component by component.
        public static Vector operator -(Vector v, Vector w)
        {
            return new Vector(v.X - w.X, v.Y - w.Y);
        }

        // Adds two vectors component by component.
        public static Vector operator +(Vector v, Vector w)
        {
            return new Vector(v.X + w.X, v.Y + w.Y);
        }

        // Returns the dot product of two vectors.
        public static double operator *(Vector v, Vector w)
        {
            return v.X * w.X + v.Y * w.Y;
        }

        // Multiplies a vector by a scalar on the right.
        public static Vector operator *(Vector v, double mult)
        {
            return new Vector(v.X * mult, v.Y * mult);
        }

        // Multiplies a vector by a scalar on the left.
        public static Vector operator *(double mult, Vector v)
        {
            return new Vector(v.X * mult, v.Y * mult);
        }

        // Calculates the 2D cross product with another vector.
        public double Cross(Vector v)
        {
            return X * v.Y - Y * v.X;
        }

        // Compares vectors using the shared floating-point zero tolerance.
        public override bool Equals(object obj)
        {
            return obj is Vector v && (X - v.X).IsZero() && (Y - v.Y).IsZero();
        }

        // Supplies a constant hash because vector equality is approximate.
        public override int GetHashCode()
        {
            // Approximate equality cannot produce a consistent coordinate-based hash.
            return 0;
        }
    }
}