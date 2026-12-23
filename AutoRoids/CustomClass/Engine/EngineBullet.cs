using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;

namespace AutoRoids.CustomClass.Engine
{
    internal class EngineBullet
    {
        internal Point2d ptOrigin;
        internal Point2d previousPosition;
        internal Point2d unwrappedPosition;
        internal double dblAngle;
        internal double dblTraveled;
        internal double dblMaxTravel;
        internal int intColor = 3;
        internal bool isEnemy;
        internal bool hasHit;

        // Initializes a bullet with origin, angle, and configured travel limit.
        internal EngineBullet(Point2d ptOrigin,
                              double dblAngle)
        {
            this.ptOrigin = ptOrigin;
            this.previousPosition = ptOrigin;
            this.unwrappedPosition = ptOrigin;
            this.dblAngle = dblAngle;
            this.dblMaxTravel = StaticRock.dblBulletMaxTravel;
        }
    }
}