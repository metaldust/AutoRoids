using AutoRoids.CustomClass.Game;
using System.Collections.Generic;

namespace AutoRoids.CustomClass.Engine
{
    internal class EngineShipDebris
    {
        internal List<GameLine> lstLine;
        internal int intColor;
        internal double dblLineWidth;

        internal EngineShipDebris(List<GameLine> lstLine, int intColor, double dblLineWidth)
        {
            this.lstLine = lstLine;
            this.intColor = intColor;
            this.dblLineWidth = dblLineWidth;
        }
    }
}