using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;

namespace AutoRoids.CustomClass.Engine
{
    internal class EngineBullet
    {
        internal Point2d ptOrigin;
        internal double dblAngle;
        internal double dblTraveled;
        internal double dblMaxTravel;
        internal int intColor = 3;

        // Initializes a bullet with origin, angle, and configured travel limit.
        internal EngineBullet(Point2d ptOrigin,
                              double dblAngle)
        {
            this.ptOrigin = ptOrigin;
            this.dblAngle = dblAngle;
            this.dblMaxTravel = StaticRock.dblBulletMaxTravel;
        }
    }
}