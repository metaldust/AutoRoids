using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.GameBuild.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    // Reuses a pool of bullet block references to minimize per-frame entity churn.
    internal class clsCacheGetBullet
    {
        internal static List<BlockReference> lstBullet;
        internal static List<Boolean> lstVisible;
        internal static int intBlkRef;

        // Returns a visible bullet entity for the current frame slot.
        // Repositions/recolors cached entities when available; creates new only when needed.
        internal BlockReference GetBullet(Transaction acTrans, Database acDb, BlockTable acBlkTbl, Point2d pt, int intColorIndex)
        {
            if (lstBullet == null)
                lstBullet = new List<BlockReference>();

            if (lstVisible == null)
                lstVisible = new List<Boolean>();

            BlockReference acBlkRef = null;

            if (intBlkRef < lstBullet.Count)
            {
                acBlkRef = lstBullet[intBlkRef];

                if (acBlkRef.IsValid(acTrans))
                {
                    acBlkRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
                    acBlkRef.Position = pt.ToPoint3d();
                    acBlkRef.Visible = true;
                    acBlkRef.ColorIndex = intColorIndex;
                    acBlkRef.ScaleFactors = new Scale3d(4 * StaticRock.dblGameScale);
                }
                lstVisible[intBlkRef] = true;
            }
            else
            {
                clsAddBlock clsAddBlock = new clsAddBlock();

                acBlkRef = clsAddBlock.BuildBullet(acTrans, acDb, acBlkTbl, "Bullet", 3, 4 * StaticRock.dblGameScale);
                acBlkRef.Position = pt.ToPoint3d();
                acBlkRef.ColorIndex = intColorIndex;
                lstBullet.Add(acBlkRef);
                lstVisible.Add(true);
            }

            intBlkRef++;

            return acBlkRef;
        }

        // Hides any pooled bullet entities that were not reused this frame.
        internal void HideBullet(Transaction acTrans)
        {
            if (lstBullet != null)
            {
                int intCount = 0;
                if (StaticRock.lstBullets.Count > 0)
                    intCount = StaticRock.lstBullets.Count - 1;

                if (lstVisible.Contains(true))
                {
                    for (int i = intCount; i < lstBullet.Count; i++)
                    {
                        if (lstVisible[i])
                        {
                            BlockReference acBlkRef = lstBullet[i];
                            if (acBlkRef.ObjectId.IsValid && !acBlkRef.ObjectId.IsErased)
                            {
                                acBlkRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
                                acBlkRef.Visible = false;
                                lstVisible[i] = false;
                            }
                        }
                    }
                }
            }
        }
    }
}