using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Static;
using AutoRoids.Numbers;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoRoids.Engine.EngineUpdate
{
    internal static class clsUpdateScore
    {
        // Calculates the number of extra-life thresholds crossed between two scores.
        internal static long GetExtraLives(long previousScore, long newScore, int extraLifeScore)
        {
            if (previousScore < 0 || newScore < previousScore)
                throw new ArgumentOutOfRangeException(nameof(newScore), "Scores must be nonnegative and cannot decrease.");
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(extraLifeScore);

            return newScore / extraLifeScore - previousScore / extraLifeScore;
        }

        // Returns the score awarded for an asteroid of the specified size.
        internal static int GetRockPoints(enumSize size)
        {
            switch (size)
            {
                case enumSize.Large: return 20;
                case enumSize.Medium: return 50;
                case enumSize.Small: return 100;
                default: throw new ArgumentOutOfRangeException(nameof(size), size, "Unknown asteroid size.");
            }
        }

        // Slots run right to left; surplus references remain hidden for later reuse.
        // The caller must publish the returned list only after committing the transaction.
        internal static List<ObjectId> DrawScore(Transaction acTrans, Database acDb, long score,
                                                  IEnumerable<ObjectId> previousDigits, double gameScale)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(score);
            if (!double.IsFinite(gameScale) || gameScale <= 0)
                throw new ArgumentOutOfRangeException(nameof(gameScale), "The game scale must be finite and positive.");

            string text = score.ToString("D2", CultureInfo.InvariantCulture);
            double right = Math.Min(1790, 1700 + 24 * gameScale);
            double digitScale = Math.Min(12 * gameScale, (right - 100) / (5 * text.Length - 1));
            double digitAdvance = 5 * digitScale;
            double centerY = 1130 - 40.165 * gameScale;
            double bottom = Math.Clamp(centerY - 3 * digitScale, -1190, 1190 - 6 * digitScale);
            double strokeWidth = StaticRock.dblBorderLineWidth * StaticRock.dblBorderScale / digitScale;
            List<ObjectId> digits = new List<ObjectId>();
            foreach (ObjectId id in previousDigits)
            {
                if (id.IsValid && !id.IsErased && id.Database == acDb)
                    digits.Add(id);
            }

            for (int i = 0; i < text.Length; i++)
            {
                ObjectId definition = clsNumbers.GetNumberDefinition(text[text.Length - 1 - i] - '0', acTrans, acDb, strokeWidth);
                BlockReference digit = null;
                if (i < digits.Count)
                    digit = (BlockReference)acTrans.GetObject(digits[i], OpenMode.ForWrite);

                if (digit == null)
                {
                    digit = clsNumbers.CreateNumberReference(definition, acTrans, acDb);
                    if (i < digits.Count)
                        digits[i] = digit.ObjectId;
                    else
                        digits.Add(digit.ObjectId);
                }
                else if (digit.BlockTableRecord != definition)
                {
                    digit.BlockTableRecord = definition;
                }

                digit.Position = new Point3d(right - 4 * digitScale - i * digitAdvance, bottom, 0);
                digit.ScaleFactors = new Scale3d(digitScale);
                digit.ColorIndex = 3;
                digit.Visible = true;
            }

            for (int i = text.Length; i < digits.Count; i++)
            {
                BlockReference digit = (BlockReference)acTrans.GetObject(digits[i], OpenMode.ForWrite);
                digit.Visible = false;
            }

            return digits;
        }
    }
}
