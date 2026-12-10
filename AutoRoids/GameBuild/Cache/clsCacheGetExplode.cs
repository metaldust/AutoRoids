using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.GameBuild.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    // Reuses explosion block references to avoid repeated block creation/deletion.
    internal class clsCacheGetExplode
    {
        internal static List<BlockReference> lstExplode;
        internal static List<Boolean> lstIsVisible;
        internal static int intBlkRef;

        // Returns a visible explosion block for the current frame index.
        // Reuses cached instances whenever possible.
        internal BlockReference GetExplode(Transaction acTrans, Database acDb,
                                           BlockTable acBlkTbl, Point2d pt, int intColorIndex)
        {
            if (lstExplode == null)
                lstExplode = new List<BlockReference>();

            if (lstIsVisible == null)
                lstIsVisible = new List<Boolean>();

            lstExplode = DeleteErased(lstExplode);

            BlockReference acBlkRef = null;

            if (intBlkRef < lstExplode.Count)
            {
                acBlkRef = lstExplode[intBlkRef];

                acBlkRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
                acBlkRef.Position = pt.ToPoint3d();
                acBlkRef.Visible = true;
                acBlkRef.ColorIndex = intColorIndex;
                acBlkRef.ScaleFactors = new Scale3d(3 * StaticRock.dblGameScale);
                lstIsVisible[intBlkRef] = true;
            }
            else
            {
                clsAddBlock clsAddBlock = new clsAddBlock();

                acBlkRef = clsAddBlock.BuildBullet(acTrans, acDb, acBlkTbl, "Explode", intColorIndex, 3 * StaticRock.dblGameScale);
                acBlkRef.Position = pt.ToPoint3d();
                lstExplode.Add(acBlkRef);
                lstIsVisible.Add(true);
            }

            intBlkRef++;

            return acBlkRef;
        }

        // Removes erased references from cache list to keep index alignment valid.
        internal List<BlockReference> DeleteErased(List<BlockReference> lstValue)
        {
            for (int i = lstValue.Count - 1; i >= 0; i--)
            {
                if (lstValue[i].IsErased)
                {
                    lstValue.RemoveAt(i);
                }
            }

            return lstValue;
        }

        // Hides explosion blocks that are no longer active in current frame data.
        internal void HideExplode(Transaction acTrans)
        {
            if (lstExplode != null)
            {
                int intCount = 0;
                if (StaticRock.lstExplode.Count > 0)
                    intCount = StaticRock.lstExplode.Count - 1;

                for (int i = intCount; i < lstExplode.Count; i++)
                {
                    if (lstIsVisible[i])
                    {
                        BlockReference acBlkRef = lstExplode[i];
                        if (acBlkRef.ObjectId.IsValid && !acBlkRef.ObjectId.IsErased)
                        {
                            acBlkRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
                            acBlkRef.Visible = false;
                            lstIsVisible[i] = false;
                        }
                    }
                }
            }
        }
    }
}