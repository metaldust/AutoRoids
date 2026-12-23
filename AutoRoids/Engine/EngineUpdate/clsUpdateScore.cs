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
        internal static long GetExtraLives(long previousScore, long newScore)
        {
            if (previousScore < 0 || newScore < previousScore)
                throw new ArgumentOutOfRangeException(nameof(newScore), "Scores must be nonnegative and cannot decrease.");

            return newScore / 10000 - previousScore / 10000;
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

        // Draws the current score and removes the previous digit entities.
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
            List<ObjectId> digits = new List<ObjectId>(text.Length);

            foreach (ObjectId id in previousDigits)
            {
                if (id.IsValid && !id.IsErased && id.Database == acDb)
                    ((BlockReference)acTrans.GetObject(id, OpenMode.ForWrite)).Erase();
            }

            for (int i = 0; i < text.Length; i++)
            {
                double strokeWidth = StaticRock.dblBorderLineWidth * StaticRock.dblBorderScale / digitScale;
                BlockReference digit = clsNumbers.GetNumber(text[i] - '0', acTrans, acDb, strokeWidth);
                digit.Position = new Point3d(right - 4 * digitScale - (text.Length - 1 - i) * digitAdvance, bottom, 0);
                digit.ScaleFactors = new Scale3d(digitScale);
                digit.ColorIndex = 3;
                digits.Add(digit.ObjectId);
            }

            return digits;
        }
    }
}
