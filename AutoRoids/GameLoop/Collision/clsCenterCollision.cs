using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Collision
{
    // Checks whether the ship respawn area is currently unsafe due to nearby rock geometry.
    internal class clsCenterCollision
    {
        // Returns true when any active rock vertex is within minimum spacing of respawn origin.
        internal Boolean CheckIsCollision()
        {
            if (StaticRock.engineScore == null ||
                StaticRock.engineScore.lstBlkRefShip == null ||
                StaticRock.engineScore.lstBlkRefShip.Count == 0)
                return false;

            if (StaticRock.lstEngineRock == null || StaticRock.lstEngineRock.Count == 0)
                return false;

            Point2d ptRespawn = StaticRock.engineShip != null
                ? StaticRock.engineShip.ptStartOrigin
                : new Point2d();

            double minSpacing = 200;

            for (int k = StaticRock.lstEngineRock.Count - 1; k >= 0; k--)
            {
                EngineRock engineRock = StaticRock.lstEngineRock[k];

                if (engineRock.bolExploded || engineRock.lstMatrix3d == null)
                    continue;

                List<Point2d> lstPoints = engineRock.lstMatrix3d;
                for (int i = 0; i < lstPoints.Count; i++)
                {
                    double pointDistance = lstPoints[i].GetDistanceTo(ptRespawn);
                    if (pointDistance < minSpacing)
                        return true;
                }
            }

            return false;
        }
    }
}