using Autodesk.AutoCAD.Geometry;

namespace AutoRoids.CustomClass.Game
{
    internal class GameLine
    {
        internal Point2d ptStart;
        internal Point2d ptEnd;

        // Initializes a game line with its start and end points.
        internal GameLine(Point2d ptStart, Point2d ptEnd)
        {
            this.ptStart = ptStart;
            this.ptEnd = ptEnd;
        }
    }
}