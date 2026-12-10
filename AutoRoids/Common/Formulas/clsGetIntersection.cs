using AutoRoids.Common.Static;

namespace AutoRoids.Common.Formulas
{
    // Segment/segment intersection utilities based on 2D vector cross products.
    internal class clsGetIntersection
    {
        // Finds segment intersection point using vector cross-product math.
        internal bool LineSegmentsIntersect(Vector p, Vector p2, Vector q, Vector q2,
                                             out Vector intersection,
                                             bool considerCollinearOverlapAsIntersect = false)
        {
            intersection = new Vector();

            var r = p2 - p;
            var s = q2 - q;
            var rxs = r.Cross(s);
            var qpxr = (q - p).Cross(r);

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
            var t = (q - p).Cross(s) / rxs;

            // u = (q - p) x r / (r x s)

            var u = (q - p).Cross(r) / rxs;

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

    /// <summary>
    /// Lightweight immutable 2D vector type used by intersection math.
    /// </summary>
    public class Vector
    {
        /// <summary>
        /// X component.
        /// </summary>
        public readonly double X;

        /// <summary>
        /// Y component.
        /// </summary>
        public readonly double Y;

        /// <summary>
        /// Initializes a vector with explicit components.
        /// </summary>
        /// <param name="x">X component.</param>
        /// <param name="y">Y component.</param>
        public Vector(double x, double y)
        { X = x; Y = y; }

        /// <summary>
        /// Initializes an invalid/empty vector (NaN components).
        /// </summary>
        public Vector() : this(double.NaN, double.NaN)
        {
        }

        /// <summary>
        /// Subtracts two vectors.
        /// </summary>
        public static Vector operator -(Vector v, Vector w)
        {
            return new Vector(v.X - w.X, v.Y - w.Y);
        }

        /// <summary>
        /// Adds two vectors.
        /// </summary>
        public static Vector operator +(Vector v, Vector w)
        {
            return new Vector(v.X + w.X, v.Y + w.Y);
        }

        /// <summary>
        /// Computes dot product.
        /// </summary>
        public static double operator *(Vector v, Vector w)
        {
            return v.X * w.X + v.Y * w.Y;
        }

        /// <summary>
        /// Multiplies a vector by a scalar.
        /// </summary>
        public static Vector operator *(Vector v, double mult)
        {
            return new Vector(v.X * mult, v.Y * mult);
        }

        /// <summary>
        /// Multiplies a vector by a scalar.
        /// </summary>
        public static Vector operator *(double mult, Vector v)
        {
            return new Vector(v.X * mult, v.Y * mult);
        }

        // 2D cross product magnitude.
        public double Cross(Vector v)
        {
            return X * v.Y - Y * v.X;
        }

        /// <summary>
        /// Compares vectors using tolerance-based component checks.
        /// </summary>
        /// <param name="obj">Object to compare.</param>
        /// <returns>True when both components match within tolerance.</returns>
        public override bool Equals(object obj)
        {
            var v = (Vector)obj;
            return v != null && (X - v.X).IsZero() && (Y - v.Y).IsZero();
        }
    }
}