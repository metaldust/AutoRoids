using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.Numbers;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoRoids.Engine.EngineUpdate
{
    internal static class clsLifeOverflowDisplay
    {
        // Publish the returned list only after committing the transaction.
        internal static List<ObjectId> Draw(Transaction transaction, Database database, long overflow,
                                            int visibleIcons, double displayScale, IEnumerable<ObjectId> previousIds)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            ArgumentNullException.ThrowIfNull(database);
            ArgumentOutOfRangeException.ThrowIfNegative(overflow);
            ArgumentOutOfRangeException.ThrowIfNegative(visibleIcons);
            double halfStroke = StaticRock.dblBorderLineWidth * StaticRock.dblBorderScale / 2;
            double digitScale = Math.Min(4 * Math.Min(displayScale, 100), (1600 - 2 * halfStroke) / 4);
            double strokeWidth = 2 * halfStroke / digitScale;
            if (!double.IsFinite(displayScale) || displayScale <= 0 || digitScale <= 0 ||
                !double.IsFinite(strokeWidth) || !double.IsFinite(90 * displayScale * (visibleIcons + 21.0)))
                throw new ArgumentOutOfRangeException(nameof(displayScale));

            List<ObjectId> ids = new List<ObjectId>();
            HashSet<ObjectId> seen = new HashSet<ObjectId>();
            if (previousIds != null)
            {
                foreach (ObjectId id in previousIds)
                {
                    if (id.IsValid && !id.IsErased && id.Database == database && seen.Add(id) &&
                        transaction.GetObject(id, OpenMode.ForRead) is BlockReference)
                        ids.Add(id);
                }
            }

            string text = overflow == 0 ? string.Empty : "+" + overflow.ToString(CultureInfo.InvariantCulture);
            int columns = (int)Math.Min(int.MaxValue, Math.Max(1, Math.Floor((1600 - 24 * displayScale) / (60 * displayScale)) + 1));
            long row = visibleIcons / columns;
            int column = visibleIcons % columns;
            double x = -1700 + 60 * column * displayScale;
            if (column > 0)
                x += 2 * displayScale + halfStroke;
            else
                x += halfStroke;
            double top = 1130 - 44.149 * displayScale;

            for (int i = 0; i < text.Length; i++)
            {
                if (x + 4 * digitScale + halfStroke > -100)
                {
                    row++;
                    x = -1700 + halfStroke;
                }

                ObjectId definition = text[i] == '+'
                    ? clsNumbers.GetPlusDefinition(transaction, database, strokeWidth)
                    : clsNumbers.GetNumberDefinition(text[i] - '0', transaction, database, strokeWidth);
                BlockReference reference;
                if (i < ids.Count)
                {
                    reference = (BlockReference)transaction.GetObject(ids[i], OpenMode.ForWrite);
                    if (reference.BlockTableRecord != definition)
                        reference.BlockTableRecord = definition;
                }
                else
                {
                    reference = clsNumbers.CreateNumberReference(definition, transaction, database);
                    ids.Add(reference.ObjectId);
                }

                reference.Position = new Point3d(x, top - 90 * row * displayScale - 3 * digitScale, 0);
                reference.ScaleFactors = new Scale3d(digitScale);
                reference.Rotation = 0;
                reference.ColorIndex = 3;
                reference.Visible = true;
                x += 5 * digitScale;
            }

            for (int i = text.Length; i < ids.Count; i++)
                ((BlockReference)transaction.GetObject(ids[i], OpenMode.ForWrite)).Visible = false;

            return ids;
        }
    }
}
