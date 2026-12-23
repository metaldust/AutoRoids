using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.Numbers
{
    internal static class clsNumbers
    {
        // Each list is an independent stroke in a 4-by-6 unit digit cell.
        internal static List<List<Point2d>> GetPoints(int number)
        {
            switch (number)
            {
                case 0:
                    return new List<List<Point2d>> { Stroke(0, 0, 0, 6, 4, 6, 4, 0, 0, 0) };
                case 1:
                    return new List<List<Point2d>> { Stroke(1, 5, 2, 6, 2, 0), Stroke(0, 0, 4, 0) };
                case 2:
                    return new List<List<Point2d>> { Stroke(0, 6, 4, 6, 4, 3, 0, 3, 0, 0, 4, 0) };
                case 3:
                    return new List<List<Point2d>> { Stroke(0, 6, 4, 6, 4, 0, 0, 0), Stroke(0, 3, 4, 3) };
                case 4:
                    return new List<List<Point2d>> { Stroke(0, 6, 0, 3, 4, 3), Stroke(4, 6, 4, 0) };
                case 5:
                    return new List<List<Point2d>> { Stroke(4, 6, 0, 6, 0, 3, 4, 3, 4, 0, 0, 0) };
                case 6:
                    return new List<List<Point2d>> { Stroke(4, 6, 0, 6, 0, 0, 4, 0, 4, 3, 0, 3) };
                case 7:
                    return new List<List<Point2d>> { Stroke(0, 6, 4, 6, 4, 0) };
                case 8:
                    return new List<List<Point2d>> { Stroke(0, 0, 0, 6, 4, 6, 4, 0, 0, 0), Stroke(0, 3, 4, 3) };
                case 9:
                    return new List<List<Point2d>> { Stroke(4, 3, 0, 3, 0, 6, 4, 6, 4, 0, 0, 0) };
                default:
                    throw new ArgumentOutOfRangeException(nameof(number), number, "The number must be a digit from 0 through 9.");
            }
        }

        // The width is in block units; the caller owns the transaction and positions or scales the reference.
        internal static BlockReference GetNumber(int number, Transaction acTrans, Database acDb, double strokeWidth)
        {
            List<List<Point2d>> strokes = GetPoints(number);
            ArgumentNullException.ThrowIfNull(acTrans);
            ArgumentNullException.ThrowIfNull(acDb);
            if (!double.IsFinite(strokeWidth) || strokeWidth <= 0)
                throw new ArgumentOutOfRangeException(nameof(strokeWidth));

            BlockTable acBlkTbl = (BlockTable)acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead);
            string blockName = "AutoRoids_ScoreDigit_v2_" + number + "_" + BitConverter.DoubleToInt64Bits(strokeWidth).ToString("X16");
            ObjectId blockId;

            if (acBlkTbl.Has(blockName))
            {
                blockId = acBlkTbl[blockName];
            }
            else
            {
                if (!acBlkTbl.IsWriteEnabled)
                    acBlkTbl.UpgradeOpen();

                using BlockTableRecord definition = new BlockTableRecord { Name = blockName };
                blockId = acBlkTbl.Add(definition);
                acTrans.AddNewlyCreatedDBObject(definition, true);

                foreach (List<Point2d> stroke in strokes)
                {
                    using (Polyline polyline = new Polyline())
                    {
                        polyline.SetDatabaseDefaults(acDb);
                        polyline.Layer = "0";
                        polyline.ColorIndex = 0;
                        for (int i = 0; i < stroke.Count; i++)
                            polyline.AddVertexAt(i, stroke[i], 0, strokeWidth, strokeWidth);

                        definition.AppendEntity(polyline);
                        acTrans.AddNewlyCreatedDBObject(polyline, true);
                    }
                }
            }

            BlockTableRecord modelSpace = (BlockTableRecord)acTrans.GetObject(acBlkTbl[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
            BlockReference reference = new BlockReference(Point3d.Origin, blockId);
            reference.SetDatabaseDefaults(acDb);
            modelSpace.AppendEntity(reference);
            acTrans.AddNewlyCreatedDBObject(reference, true);
            return reference;
        }

        private static List<Point2d> Stroke(params double[] coordinates)
        {
            List<Point2d> points = new List<Point2d>(coordinates.Length / 2);
            for (int i = 0; i < coordinates.Length; i += 2)
                points.Add(new Point2d(coordinates[i], coordinates[i + 1]));
            return points;
        }
    }
}
