using AutoRoids.CustomClass.Game;
using System.Collections.Generic;

namespace AutoRoids.CustomClass.Engine
{
    internal class EngineShipDebris
    {
        internal readonly List<GameLine> lstLine;
        internal readonly int intColor;
        internal readonly double dblLineWidth;

        // Initializes debris with its line segments, color, and width.
        internal EngineShipDebris(List<GameLine> lstLine, int intColor, double dblLineWidth)
        {
            this.lstLine = lstLine;
            this.intColor = intColor;
            this.dblLineWidth = dblLineWidth;
        }
    }
}