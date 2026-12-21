using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using System.Collections.Generic;

namespace AutoRoids.Common.Formulas
{
    internal class clsUpdateMatrix
    {
        // Recalculates rock geometry and caches the source transform state.
        internal void UpdateMatrix(ref EngineRock engineRock)
        {
            if (engineRock.lstMatrix3d != null && engineRock.lstBoundingBox != null &&
                engineRock.geometrySource == engineRock.lstOriginal &&
                engineRock.geometryOrigin.X == engineRock.ptBlockOrigin.X &&
                engineRock.geometryOrigin.Y == engineRock.ptBlockOrigin.Y &&
                engineRock.geometryRotation == engineRock.dblBlockRotation &&
                engineRock.geometryScale == engineRock.dblScale)
                return;

            clsGetMatrix3d clsGetMatrix3d = new clsGetMatrix3d();

            Matrix3d Matrix3d =
                    clsGetMatrix3d.CreateTransformMatrix(engineRock.ptBlockOrigin.ToPoint3d(),
                                                         engineRock.dblBlockRotation, engineRock.dblScale);

            engineRock.lstMatrix3d = clsGetMatrix3d.SetPointMatrix(engineRock.lstOriginal, Matrix3d);
            engineRock.lstBoundingBox = new clsGetBoundingBox().GetBoundingBox(engineRock.lstMatrix3d);
            engineRock.geometryOrigin = engineRock.ptBlockOrigin;
            engineRock.geometryRotation = engineRock.dblBlockRotation;
            engineRock.geometryScale = engineRock.dblScale;
            engineRock.geometrySource = engineRock.lstOriginal;
        }

        // Applies the ship transform to every original ship geometry set.
        internal void UpdateMatrix(ref EngineShip engineShip)
        {
            clsGetMatrix3d clsGetMatrix3d = new clsGetMatrix3d();

            Matrix3d Matrix3d =
                    clsGetMatrix3d.CreateTransformMatrix(engineShip.ptBlockOrigin.ToPoint3d(),
                                                         engineShip.dblBlockRotation, engineShip.dblScale);

            engineShip.lstLstMatrix3dShip = new List<List<Point2d>>();

            for (int i = 0; i < engineShip.lstLstOriginalShip.Count; i++)
                engineShip.lstLstMatrix3dShip.Add(clsGetMatrix3d.SetPointMatrix(engineShip.lstLstOriginalShip[i], Matrix3d));
        }
    }
}