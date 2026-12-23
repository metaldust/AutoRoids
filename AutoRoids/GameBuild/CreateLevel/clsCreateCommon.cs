using Autodesk.AutoCAD.DatabaseServices;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.CreateLevel
{
    internal class clsCreateCommon
    {
        // Applies the game-required AutoCAD linetype scale and viewport settings.
        internal void SetDefaultProperties()
        {
            try
            {
                Autodesk.AutoCAD.ApplicationServices.Application.SetSystemVariable("LTSCALE", 100);
                Autodesk.AutoCAD.ApplicationServices.Application.SetSystemVariable("GRIDMODE", 0);
                Autodesk.AutoCAD.ApplicationServices.Application.SetSystemVariable("UCSICON", 0);
                Autodesk.AutoCAD.ApplicationServices.Application.SetSystemVariable("NAVVCUBEDISPLAY", 0);
                Autodesk.AutoCAD.ApplicationServices.Application.SetSystemVariable("NAVBARDISPLAY", 0);
            }
            catch (Exception)
            {
            }
        }

        // Hides each block reference in the supplied collection.
        internal void HideBlockReference(Transaction acTrans, List<BlockReference> lstBlkRef)
        {
            for (int i = 0; i < lstBlkRef.Count; i++)
                HideBlockReference(acTrans, lstBlkRef[i]);
        }

        // Hides one block reference through a write-enabled drawing transaction.
        internal void HideBlockReference(Transaction acTrans, BlockReference acBlkRef)
        {
            if (acBlkRef.Visible)
            {
                acBlkRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
                acBlkRef.Visible = false;
            }
        }
    }
}