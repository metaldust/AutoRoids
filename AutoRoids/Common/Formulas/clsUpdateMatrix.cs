using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using System.Collections.Generic;
using System.Diagnostics;

namespace AutoRoids.Common.Formulas
{
    // Rebuilds transformed world-space geometry for engine entities.
    internal class clsUpdateMatrix
    {
        // Recomputes transformed rock geometry from current origin, rotation, and scale.
        internal void UpdateMatrix(ref EngineRock engineRock, bool applyPhysics = true)
        {
            clsGetMatrix3d clsGetMatrix3d = new clsGetMatrix3d();

            Matrix3d Matrix3d =
                    clsGetMatrix3d.CreateTransformMatrix(engineRock.ptBlockOrigin.ToPoint3d(),
                                                         engineRock.dblCurrentRotation, engineRock.dblScale);

            engineRock.lstMatrix3d = clsGetMatrix3d.SetPointMatrix(engineRock.lstCollision, Matrix3d);
            if (applyPhysics && StaticRock.bolRockPhysics && engineRock.enumType == Common.Enum.enumType.Rock &&
                engineRock.lstMatrix3d != null)
                engineRock.Physics.Apply(engineRock.lstMatrix3d, engineRock.ptBlockOrigin, engineRock.dblCurrentRotation);
            if (engineRock.lstMatrix3d == null)
            {
                // Diagnostic placeholder retained from previous debugging.
                Debug.Print("");
            }
        }

        // Recomputes transformed ship geometry from current origin, rotation, and scale.
        // Handles all ship polyline parts in one pass.
        internal void UpdateMatrix(ref EngineShip engineShip)
        {
            clsGetMatrix3d clsGetMatrix3d = new clsGetMatrix3d();

            Matrix3d Matrix3d =
                    clsGetMatrix3d.CreateTransformMatrix(engineShip.ptBlockOrigin.ToPoint3d(),
                                                         engineShip.dblCurrentRotation, engineShip.dblScale);

            engineShip.lstLstMatrix3dShip = new List<List<Point2d>>();

            for (int i = 0; i < engineShip.lstLstOriginalShip.Count; i++)
                engineShip.lstLstMatrix3dShip.Add(clsGetMatrix3d.SetPointMatrix(engineShip.lstLstOriginalShip[i], Matrix3d));
        }
    }
}