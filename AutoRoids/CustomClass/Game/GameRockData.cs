using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;

namespace AutoRoids.CustomClass.Game
{
    internal class GameRockData
    {
        internal enumSize enumSize;
        internal enumType enumType;
        internal Point2d ptBlockOrigin;
        internal double dblCurrentRotation;
        internal int intColorIndex;
        internal int intTypeIndex;
        internal double dblVector;
        internal double dblNextRotation;
        internal double dblDistance;

        internal double dblScale;
        internal double dblPolylineWidth;

        internal GameRockData(enumSize enumSize,
                              enumType enumType,
                              Point2d ptBlockOrigin,
                              double dblCurrentRotation,
                              int intColorIndex,
                              int intTypeIndex,
                              double dblVector,
                              double dblNextRotation,
                              double dblDistance,
                              double dblScale,
                              double dblPolylineWidth)

        {
            this.ptBlockOrigin = ptBlockOrigin;
            this.dblCurrentRotation = dblCurrentRotation;
            this.intColorIndex = intColorIndex;
            this.intTypeIndex = intTypeIndex;
            this.dblVector = dblVector;
            this.dblNextRotation = dblNextRotation;
            this.dblDistance = dblDistance;
            this.dblScale = dblScale;
            this.dblPolylineWidth = dblPolylineWidth;
            this.enumSize = enumSize;
            this.enumType = enumType;
        }

        internal GameRockData()
        {
            this.ptBlockOrigin = new Point2d(); 
            this.dblCurrentRotation = 0;
            this.intColorIndex = 0;
            this.intTypeIndex = 0;
            this.dblVector = 0;
            this.dblNextRotation = 0;
            this.dblDistance = 0;
            this.dblScale = 0;
            this.dblPolylineWidth = 0;
            this.enumSize = enumSize.Large;
            this.enumType = enumType.Base;

        }
    }
}