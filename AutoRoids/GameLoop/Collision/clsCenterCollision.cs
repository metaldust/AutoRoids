using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Collision
{
    internal class clsCenterCollision
    {
        // Checks whether any active rock vertex is within the ship-reset collision radius.
        internal Boolean CheckIsCollision()
        {
            if (StaticRock.engineScore.lstBlkRefShip.Count > 0)
            {
                double minSpacing = 200;
                for (int k = StaticRock.lstEngineRock.Count - 1; k >= 0; k--)
                {
                    EngineRock engineRock = StaticRock.lstEngineRock[k];

                    if (!engineRock.bolExploded)
                    {
                        List<Point2d> lstPoints = engineRock.lstMatrix3d;
                        for (int i = 0; i < lstPoints.Count; i++)
                        {
                            double pointDistance = lstPoints[i].GetDistanceTo(new Point2d());
                            if (pointDistance < minSpacing)
                            {
                                return true;
                            }
                        }
                    }
                }
            }

            return false;
        }
    }
}