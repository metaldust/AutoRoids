using Autodesk.AutoCAD.DatabaseServices;
using System;
using System.Collections.Generic;

namespace AutoRoids.CustomClass.Engine
{
    internal class EngineScore
    {
        internal List<BlockReference> lstBlkRefShip;
        internal List<ObjectId> scoreDigits;
        internal long score;
        internal readonly double displayScale;
        internal Boolean bolReset = false;

        // Initializes score state with the ship and score block references.
        internal EngineScore(List<BlockReference> lstBlkRefShip, List<ObjectId> scoreDigits, double displayScale)
        {
            this.lstBlkRefShip = lstBlkRefShip;
            this.scoreDigits = scoreDigits;
            this.displayScale = displayScale;
        }
    }
}