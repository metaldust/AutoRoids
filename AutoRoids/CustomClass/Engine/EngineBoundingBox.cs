using AutoRoids.CustomClass.Game;
using System.Collections.Generic;

namespace AutoRoids.CustomClass.Engine
{
    internal class EngineBoundingBox
    {
        internal List<GameLine> lstLine;
        internal int intColor;

        // Initializes a bounding box with its line segments and display color.
        internal EngineBoundingBox(List<GameLine> lstLine, int intColor)
        {
            this.lstLine = lstLine;
            this.intColor = intColor;
        }
    }
}