using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Game;
using AutoRoids.GameBuild.Geometry;
using AutoRoids.GameBuild.GetPoints;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    internal class clsCacheGetRock
    {
        private class RockPool
        {
            internal readonly Dictionary<ObjectId, Stack<ObjectId>> available = new Dictionary<ObjectId, Stack<ObjectId>>();
            internal readonly HashSet<ObjectId> availableIds = new HashSet<ObjectId>();
        }

        private static readonly Dictionary<Database, RockPool> pools = new Dictionary<Database, RockPool>();

        // Gets or initializes the reusable rock pool for the drawing database.
        private static RockPool GetPool(Database acDb)
        {
            if (!pools.TryGetValue(acDb, out RockPool pool))
            {
                pool = new RockPool();
                pools.Add(acDb, pool);
                acDb.DatabaseToBeDestroyed += OnDatabaseToBeDestroyed;
            }
            return pool;
        }

        // Removes the cached rock pool when its drawing database is destroyed.
        private static void OnDatabaseToBeDestroyed(object sender, EventArgs e)
        {
            Database acDb = (Database)sender;
            acDb.DatabaseToBeDestroyed -= OnDatabaseToBeDestroyed;
            pools.Remove(acDb);
        }

        // Reuses a hidden rock block or builds a new one from the supplied rock data.
        internal BlockReference GetRock(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                        GameRockData rockData, string strBlockName, out List<Point2d> lstRockPoint)
        {
            RockPool pool = GetPool(acDb);
            if (acBlkTbl.Has(strBlockName) &&
                pool.available.TryGetValue(acBlkTbl[strBlockName], out Stack<ObjectId> available))
            {
                ObjectId definitionId = acBlkTbl[strBlockName];
                while (available.Count > 0)
                {
                    ObjectId rockId = available.Pop();
                    pool.availableIds.Remove(rockId);
                    if (!rockId.IsValid || rockId.IsErased || rockId.Database != acDb)
                        continue;

                    BlockReference acBlkRef = (BlockReference)acTrans.GetObject(rockId, OpenMode.ForRead);
                    if (acBlkRef.Visible || acBlkRef.BlockTableRecord != definitionId)
                        continue;

                    if (!acBlkRef.IsWriteEnabled)
                        acBlkRef.UpgradeOpen();
                    acBlkRef.Position = rockData.ptBlockOrigin.ToPoint3d();
                    acBlkRef.Rotation = rockData.dblRotation;
                    acBlkRef.ColorIndex = rockData.intColorIndex;
                    acBlkRef.ScaleFactors = new Scale3d(rockData.dblScale);
                    acBlkRef.Visible = true;

                    clsGetPointsRock clsGetPointsRock = new clsGetPointsRock();
                    lstRockPoint = clsGetPointsRock.GetRock(rockData.intPosIndex);
                    return acBlkRef;
                }
            }

            clsAddBlock clsAddBlock = new clsAddBlock();
            return clsAddBlock.BuildRock(acTrans, acDb, acBlkTbl, strBlockName, "Continuous",
                                         rockData.ptBlockOrigin.ToPoint3d(), rockData.dblRotation,
                                         rockData.intColorIndex, rockData.intPosIndex,
                                         rockData.dblPolylineWidth, rockData.dblScale, out lstRockPoint);
        }

        // Hides a rock block and returns it to its database-specific reusable pool.
        internal void ReleaseRock(Transaction acTrans, Database acDb, BlockReference acBlkRef)
        {
            ObjectId rockId = acBlkRef.ObjectId;
            if (!rockId.IsValid || rockId.IsErased || rockId.Database != acDb)
                return;

            acBlkRef = (BlockReference)acTrans.GetObject(rockId, OpenMode.ForRead);
            if (acBlkRef.Visible)
            {
                if (!acBlkRef.IsWriteEnabled)
                    acBlkRef.UpgradeOpen();
                acBlkRef.Visible = false;
            }

            RockPool pool = GetPool(acDb);
            if (pool.availableIds.Add(rockId))
            {
                ObjectId definitionId = acBlkRef.BlockTableRecord;
                if (!pool.available.TryGetValue(definitionId, out Stack<ObjectId> available))
                {
                    available = new Stack<ObjectId>();
                    pool.available.Add(definitionId, available);
                }
                available.Push(rockId);
            }
        }
    }
}