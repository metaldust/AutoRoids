using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.CustomClass.Engine;
using AutoRoids.CustomClass.Game;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Security;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoRoids.Common.Static
{
    /// <summary>
    /// Shared extension methods for geometry, IDs, numeric helpers, and AutoCAD entities.
    /// </summary>
    public static class clsExtension
    {
        // Returns random double in [lowerBound, upperBound).
        internal static double GetDouble(this Random random, double lowerBound, double upperBound)
        {
            var rDouble = random.NextDouble();
            var rRangeDouble = rDouble * (upperBound - lowerBound) + lowerBound;
            return rRangeDouble;
        }

        internal static int GetInt(this Random random, double lowerBound, double upperBound)
        {
            var rDouble = random.NextDouble();
            var rRangeDouble = rDouble * (upperBound - lowerBound) + lowerBound;
            return (int)Math.Round(rRangeDouble); // or Floor/Ceiling/cast
        }



        // Erases each valid block reference in a list.
        internal static void DeleteBlockReference(this List<BlockReference> lstBlkRef, Transaction acTrans)
        {
            for (int i = 0; i < lstBlkRef.Count; i++)
            {
                BlockReference acBlkRef = lstBlkRef[i];

                if (acBlkRef.IsValid(acTrans))
                {
                    acBlkRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;

                    if (acBlkRef != null) acBlkRef.Erase();
                }
            }
        }

        // Erases each valid block reference in a list.
        internal static void DeletePolyline(this List<Polyline> lstPolyline, Transaction acTrans)
        {
            for (int i = 0; i < lstPolyline.Count; i++)
            {
                Polyline acBlkRef = lstPolyline[i];

                acBlkRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as Polyline;

                if (acBlkRef != null) acBlkRef.Erase();
            }
        }

        // Parses numeric suffix from block name format "name-index".
        internal static Boolean GetPosition(this string strBlockName, out int intPos)
        {
            intPos = 0;
            List<String> lstLine = strBlockName.Split('-').ToList();

            if (lstLine.Count == 2)
            {
                string strNum = lstLine[1];
                if (int.TryParse(strNum, out int x))
                {
                    intPos = x;
                    return true;
                }
            }
            return false;
        }

        // Builds a small square bounding box around a point.
        internal static List<Point2d> CreateBoundingBoxFromPoint(this Point2d pt, double dblScale)
        {
            double d = dblScale / 6;

            Point2d pt1 = new Point2d(pt.X - d, pt.Y - d);
            Point2d pt2 = new Point2d(pt.X + d, pt.Y - d);
            Point2d pt3 = new Point2d(pt.X + d, pt.Y + d);
            Point2d pt4 = new Point2d(pt.X - d, pt.Y + d);

            return new List<Point2d> { pt1, pt2, pt3, pt4, pt1 };
        }

        /// <summary>
        /// Returns the midpoint between two 2D points.
        /// </summary>
        public static Point2d GetMidPoint(this Point2d pt1, Point2d pt3)
        {
            return new Point2d((pt1.X + pt3.X) / 2, (pt1.Y + pt3.Y) / 2);
        }

        // Returns Euclidean distance between two points.
        internal static double GetDistance(this Point2d pt1, Point2d pt2)
        {
            double x1 = pt1.X;
            double y1 = pt1.Y;
            double x2 = pt2.X;
            double y2 = pt2.Y;

            double dblValue = Math.Sqrt(Math.Pow((x2 - x1), 2) + Math.Pow((y2 - y1), 2));

            if (double.NaN.Equals(dblValue))
                dblValue = 0;

            return dblValue;
        }

        // Checks if there is an active AutoCAD drawing context.
        internal static Boolean IsDrawingValid()
        {
            if (Application.DocumentManager.Count > 0 &&
                Application.DocumentManager.MdiActiveDocument != null)
            {
                return true;
            }
            return false;
        }

        /// <summary>
        /// Validates that a block reference exists, is not erased, and belongs to the active document database.
        /// </summary>
        [HandleProcessCorruptedStateExceptions, SecurityCritical]
        public static Boolean IsValid(this BlockReference acBlkRef, Transaction acTrans)
        {
            if (acBlkRef == null)
                return false;

            try
            {
                if (acTrans.GetObject(acBlkRef.BlockTableRecord, OpenMode.ForRead) is object acObject)
                {
                    BlockTableRecord acBTR = acObject as BlockTableRecord;
                    if (acBTR != null)
                    {
                        Database blockDatabase = acBTR.Database;

                        Document acDoc = Application.DocumentManager.MdiActiveDocument;

                        if (acDoc.Database == blockDatabase)
                        {
                            if (acBlkRef.ObjectId.IsValid && !acBlkRef.ObjectId.IsErased)
                                return true;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // ignored
            }

            return false;
        }

        /// <summary>
        /// Validates that an object id exists, is not erased, and belongs to the active document database.
        /// </summary>
        public static Boolean IsValid(this ObjectId objId, Transaction acTrans)
        {
            try
            {
                if (objId.IsValid && !objId.IsErased)
                {
                    if (acTrans.GetObject(objId, OpenMode.ForRead) is Object acObject)
                    {
                        BlockTableRecord acBTR = acObject as BlockTableRecord;
                        if (acBTR != null)
                        {
                            Database blockDatabase = acBTR.Database;

                            Document acDoc = Application.DocumentManager.MdiActiveDocument;

                            if (acDoc.Database == blockDatabase)
                            {
                                return true;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
                // ignored
            }

            return false;
        }

        /// <summary>
        /// Returns whether an integer value is even.
        /// </summary>
        public static bool IsEven(this int value)
        {
            return value % 2 == 0;
        }

        internal static int CountEngine(this List<EngineRock> lstEngineRock)
        {
            if (lstEngineRock == null || lstEngineRock.Count == 0)
                return 0;

            int intCount = 0;

            for (int i = 0; i < lstEngineRock.Count; i++)
            {
                EngineRock engineRock = lstEngineRock[i];
                if (engineRock == null || engineRock.bolExploded)
                    continue;

                if (engineRock.enumType == enumType.Rock ||
                    engineRock.enumType == enumType.Mine ||
                    engineRock.enumType == enumType.Base)
                {
                    intCount++;
                }
            }

            return intCount;
        }

        /// <summary>
        /// Returns heading angle in degrees from <paramref name="pt1"/> to <paramref name="pt2"/>.
        /// </summary>
        public static double GetAngle(this Point2d pt1, Point2d pt2)
        {
            double xDiff = pt2.X - pt1.X;
            double yDiff = pt2.Y - pt1.Y;
            return Math.Atan2(yDiff, xDiff) * 180.0 / Math.PI;
        }

        /// <summary>
        /// Normalizes an angle into the range [0, 360).
        /// </summary>
        public static double NormalizeAngle(this double angle)
        {
            // Use modulo to ensure the angle is in the range [0, 360)
            double normalizedAngle = angle % 360.0;

            // Handle negative angles
            if (normalizedAngle < 0)
                normalizedAngle += 360.0;

            return normalizedAngle;
        }

        /// <summary>
        /// Parses a string to <see cref="double"/>; returns 0 when parsing fails.
        /// </summary>
        public static double ToDouble(this String strValue)
        {
            double.TryParse(strValue, out double dblValue);

            return dblValue;
        }

        // Converts line list to ordered points, closing the loop.
        internal static List<Point2d> LineToPoint(this List<GameLine> lstLine)
        {
            List<Point2d> rtnValue = new List<Point2d>();

            if (lstLine.Count > 0)
            {
                if (lstLine.Count == 1)
                {
                    rtnValue.Add(lstLine[0].ptStart);
                    rtnValue.Add(lstLine[0].ptEnd);
                    return rtnValue;
                }

                for (int i = 0; i < lstLine.Count; i++)
                    rtnValue.Add(lstLine[i].ptStart);
                rtnValue.Add(lstLine[0].ptStart);
            }
            return rtnValue;
        }

        // Returns a new point offset from source by angle/distance.
        internal static Point2d CalculatePoint(this Point2d pt, double angleDegrees, double distance)
        {
            angleDegrees += 180;
            // Convert angle to radians
            double angleRadians = angleDegrees * Math.PI / 180.0;

            double newX = pt.X - distance * Math.Cos(angleRadians);
            double newY = pt.Y - distance * Math.Sin(angleRadians);

            // Create and return the new point
            return new Point2d(newX, newY);
        }

        // Returns vector offset from origin using angle/distance.
        internal static Point2d GetOffset(this double angleDegrees, double distance)
        {
            angleDegrees += 180;
            // Convert angle to radians
            double angleRadians = angleDegrees * Math.PI / 180.0;

            double newX = distance * Math.Cos(angleRadians);
            double newY = distance * Math.Sin(angleRadians);

            // Create and return the new point
            return new Point2d(newX, newY);
        }

        /// <summary>
        /// Converts a <see cref="Point3dCollection"/> to a list of <see cref="Point2d"/>.
        /// </summary>
        public static List<Point2d> ToPoint2d(this Point3dCollection ptCol)
        {
            List<Point2d> rtnValue = new List<Point2d>();

            for (int i = 0; i < ptCol.Count; i++)
            {
                rtnValue.Add(ptCol[i].ToPoint2d());
            }
            return rtnValue;
        }

        /// <summary>
        /// Converts a 3D point to a 2D point by dropping Z.
        /// </summary>
        public static Point2d ToPoint2d(this Point3d pt3)
        {
            return new Point2d(pt3.X, pt3.Y);
        }

        /// <summary>
        /// Converts a 2D point to a 3D point with Z set to 0.
        /// </summary>
        public static Point3d ToPoint3d(this Point2d pt2)
        {
            return new Point3d(pt2.X, pt2.Y, 0);
        }

        private const double Epsilon = 1e-10;

        /// <summary>
        /// Returns true when the value is near zero using epsilon tolerance.
        /// </summary>
        public static bool IsZero(this double d)
        {
            return Math.Abs(d) < Epsilon;
        }

        /// <summary>
        /// Validates an object id against a specific database.
        /// </summary>
        public static Boolean IsObjectIdValid(this ObjectId objId, Database acDb)
        {
            try
            {
                if (objId.Database == acDb)
                {
                    if (objId.IsValid)
                    {
                        if (!objId.IsErased)
                            return true;
                    }
                }
            }
            catch (Exception)
            {
                return false;
            }

            return false;
        }

        /// <summary>
        /// Validates an entity object id against a specific database.
        /// </summary>
        public static Boolean IsObjectIdValid(this Entity acEntity, Database acDb)
        {
            if (acEntity.Database == acDb)
            {
                if (acEntity != null)
                {
                    ObjectId objId = acEntity.ObjectId;

                    if (objId.IsValid)
                    {
                        if (!objId.IsErased)
                        {
                            if (objId.Database == acDb)
                                return true;
                        }
                    }
                }
            }

            return false;
        }

        // Increments counter and wraps to min when it exceeds max.
        internal static int GetCounter(this int intPos, int intMin, int intMax)
        {
            intPos++;
            if (intPos > intMax)
                intPos = intMin;

            return intPos;
        }

        // Increments counter until it hits an allowed value, with wrap support.
        internal static int GetCounter(this int intPos, int intMin, int intMax, List<int> lstExclude)
        {
            intPos++;

            while (!lstExclude.Contains(intPos))
                intPos++;

            if (intPos > intMax)
                intPos = intMin;

            return intPos;
        }

        /// <summary>
        /// Converts degrees to radians.
        /// </summary>
        public static double ToRadians(this double val)
        {
            return (Math.PI / 180) * val;
        }

        /// <summary>
        /// Converts radians to degrees.
        /// </summary>
        public static double ToDegrees(this double val)
        {
            return val * (180.0 / Math.PI);
        }

        internal static List<double> RoundTo(this List<double> lstValue, int intPercision)
        {
            for (int i = 0; i < lstValue.Count; i++)
                lstValue[i] = Math.Round(lstValue[i], intPercision);

            return lstValue;
        }
    }
}