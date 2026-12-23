using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.GameBuild.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    internal class clsCacheGetBullet
    {
        internal static List<BlockReference> _lstBullet;
        internal static List<Boolean> _lstIsVisible;
        internal static int intBlkRef;
        private static ObjectId databaseId;

        // Reuses or creates a block reference for the next active bullet.
        internal BlockReference GetBullet(Transaction acTrans, Database acDb, BlockTable acBlkTbl, Point2d pt, int intColorIndex, clsBlockDisplayCache displayCache)
        {
            // Managed database wrappers can differ for the same native drawing.
            if (databaseId != acDb.BlockTableId)
            {
                _lstBullet = null;
                _lstIsVisible = null;
                intBlkRef = 0;
                databaseId = acDb.BlockTableId;
            }

            if (_lstBullet == null)
                _lstBullet = new List<BlockReference>();

            if (_lstIsVisible == null)
                _lstIsVisible = new List<Boolean>();

            BlockReference acBlkRef;
            Point3d position = pt.ToPoint3d();
            double scale = 4 * StaticRock.dblGameScale;
            clsBlockDisplayCache.DisplayState state = clsBlockDisplayCache.DisplayState.Particle(position, intColorIndex, scale);

            if (intBlkRef < _lstBullet.Count)
            {
                acBlkRef = _lstBullet[intBlkRef];

                if (displayCache.NeedsUpdate(acBlkRef.ObjectId, state) && acBlkRef.IsValid(acTrans))
                {
                    acBlkRef = (BlockReference)acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForRead);
                    acBlkRef.UpdateParticleDisplay(position, intColorIndex, scale);
                    displayCache.Remember(acBlkRef.ObjectId, state);
                }
                _lstIsVisible[intBlkRef] = true;
            }
            else
            {
                clsAddBlock clsAddBlock = new clsAddBlock();

                acBlkRef = clsAddBlock.BuildBullet(acTrans, acDb, acBlkTbl, "Bullet", 3, 4 * StaticRock.dblGameScale);
                acBlkRef.Position = pt.ToPoint3d();
                acBlkRef.ColorIndex = intColorIndex;
                _lstBullet.Add(acBlkRef);
                _lstIsVisible.Add(true);
                displayCache.Remember(acBlkRef.ObjectId, state);
            }

            intBlkRef++;

            return acBlkRef;
        }

        // Hides bullet block references beyond the active bullet count.
        internal void ReleaseBullet(Transaction acTrans)
        {
            if (_lstBullet != null)
            {
                int intCount = StaticRock.lstBullets != null ? StaticRock.lstBullets.Count : 0;

                if (_lstIsVisible.Contains(true))
                {
                    for (int i = intCount; i < _lstBullet.Count; i++)
                    {
                        if (_lstIsVisible[i])
                        {
                            BlockReference acBlkRef = _lstBullet[i];
                            if (acBlkRef.ObjectId.IsValid && !acBlkRef.ObjectId.IsErased)
                            {
                                acBlkRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
                                acBlkRef.Visible = false;
                                _lstIsVisible[i] = false;
                            }
                        }
                    }
                }
            }
        }
    }
}