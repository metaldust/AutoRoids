using AutoRoids.CustomClass.Game;
using System.Collections.Generic;

namespace AutoRoids.CustomClass.Engine
{
    internal class EngineVector
    {
        internal List<GameLine> lstLine;
        internal int intColor;
        internal double dblLineWidth;

        internal EngineVector(List<GameLine> lstLine, int intColor, double dblLineWidth)
        {
            this.lstLine = lstLine;
            this.intColor = intColor;
            this.dblLineWidth = dblLineWidth;
        }
    }
}