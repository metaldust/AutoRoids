using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.Common.Static;
using System;
using System.Collections.Generic;

namespace AutoRoids.CustomClass.Engine
{
    internal class EngineScore
    {
        internal List<BlockReference> lstBlkRefShip;
        internal List<ObjectId> scoreDigits;
        internal List<ObjectId> overflowDigits = new List<ObjectId>();
        internal long score;
        internal long lives;
        internal readonly double displayScale;
        internal int extraLifeScore;
        internal Boolean bolReset = false;

        // Initializes score state with the ship and score block references.
        internal EngineScore(List<BlockReference> lstBlkRefShip, List<ObjectId> scoreDigits, double displayScale,
                             long lives, int extraLifeScore)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(extraLifeScore);
            this.lstBlkRefShip = lstBlkRefShip;
            this.scoreDigits = scoreDigits;
            this.displayScale = displayScale;
            this.lives = lives;
            this.extraLifeScore = extraLifeScore;
        }

        internal int GetDisplayedBonusLives(long extraLives, bool lostLife)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(extraLives);
            long remainingLives = lives - (lostLife ? 1 : 0);
            _ = checked(remainingLives + extraLives);
            int displayedLives = lstBlkRefShip.Count - (lostLife && lives <= StaticRock.intMaxDisplayedShips ? 1 : 0);
            return (int)Math.Min(extraLives, Math.Max(0, StaticRock.intMaxDisplayedShips - displayedLives));
        }
    }
}