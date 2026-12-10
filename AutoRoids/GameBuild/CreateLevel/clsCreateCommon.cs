using Autodesk.AutoCAD.DatabaseServices;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.CreateLevel
{
    // Shared creation-time helpers for environment defaults and block visibility.
    internal class clsCreateCommon
    {
        // Applies drawing-level defaults used by AutoRoids visual setup.
        internal void SetDefaultProperties()
        {
            try
            {
                Autodesk.AutoCAD.ApplicationServices.Application.SetSystemVariable("LTSCALE", 100);
                Autodesk.AutoCAD.ApplicationServices.Application.SetSystemVariable("UCSICON", 0);
                Autodesk.AutoCAD.ApplicationServices.Application.SetSystemVariable("NAVVCUBEDISPLAY", 0);
                Autodesk.AutoCAD.ApplicationServices.Application.SetSystemVariable("NAVBARDISPLAY", 0);
            }
            catch (Exception)
            {
            }
        }

        // Hides each block reference in a list.
        internal void HideBlockReference(Transaction acTrans, List<BlockReference> lstBlkRef)
        {
            for (int i = 0; i < lstBlkRef.Count; i++)
                HideBlockReference(acTrans, lstBlkRef[i]);
        }

        // Hides one block reference if currently visible.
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