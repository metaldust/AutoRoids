using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.Common.Static;
using AutoRoids.GameBuild.Geometry;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.CreateLevel
{
    // Utility helpers for bullet-state cleanup/removal.
    internal class clsCreateBullet
    {
        // Clears runtime bullet model list.
        internal void EraseGameBullets()
        {
            if (StaticRock.lstBullets != null)
                StaticRock.lstBullets.Clear();
        }

        // Deletes one bullet block reference from the drawing.
        internal void DeleteBullet(Transaction acTrans, BlockReference acBlkRef)
        {
            clsDeleteEntity clsDeleteEntity = new clsDeleteEntity();
            List<BlockReference> lstBlkRef = new List<BlockReference> { acBlkRef };
            clsDeleteEntity.DeleteEntity(acTrans, ref lstBlkRef);
        }
    }
}