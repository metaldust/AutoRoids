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
        internal class RockPool
        {
            internal readonly Dictionary<ObjectId, Stack<ObjectId>> lstAvailable = new Dictionary<ObjectId, Stack<ObjectId>>();
            internal readonly HashSet<ObjectId> lstAvailableIds = new HashSet<ObjectId>();

            internal RockPool Clone()
            {
                RockPool copy = new RockPool();
                foreach (KeyValuePair<ObjectId, Stack<ObjectId>> entry in lstAvailable)
                    copy.lstAvailable.Add(entry.Key, new Stack<ObjectId>(new Stack<ObjectId>(entry.Value)));
                copy.lstAvailableIds.UnionWith(lstAvailableIds);
                return copy;
            }
        }

        internal sealed class TransactionScope : IDisposable
        {
            private readonly Database database;
            private readonly Transaction transaction;
            private RockPool pool;

            internal TransactionScope(Database database, Transaction transaction)
            {
                this.database = database;
                this.transaction = transaction;
                pendingPools.Add(transaction, this);
            }

            internal RockPool GetPool(Database requestedDatabase)
            {
                if (requestedDatabase != database)
                    throw new InvalidOperationException("The rock cache transaction belongs to a different drawing.");
                if (pool == null)
                {
                    if (!lstPools.TryGetValue(database, out RockPool committed))
                    {
                        committed = new RockPool();
                        lstPools.Add(database, committed);
                        database.DatabaseToBeDestroyed += OnDatabaseToBeDestroyed;
                    }
                    pool = committed.Clone();
                }
                return pool;
            }

            // Called only after the drawing transaction has committed successfully.
            internal void Commit()
            {
                if (pool != null)
                    lstPools[database] = pool;
            }

            public void Dispose()
            {
                pendingPools.Remove(transaction);
            }
        }

        private static readonly Dictionary<Database, RockPool> lstPools = new Dictionary<Database, RockPool>();
        private static readonly Dictionary<Transaction, TransactionScope> pendingPools = new Dictionary<Transaction, TransactionScope>();

        private static RockPool GetPool(Transaction transaction, Database database)
        {
            if (!pendingPools.TryGetValue(transaction, out TransactionScope scope))
                throw new InvalidOperationException("Rock cache operations require a transaction scope.");
            return scope.GetPool(database);
        }

        // Removes the cached rock pool when its drawing database is destroyed.
        private static void OnDatabaseToBeDestroyed(object sender, EventArgs e)
        {
            Database acDb = (Database)sender;
            acDb.DatabaseToBeDestroyed -= OnDatabaseToBeDestroyed;
            lstPools.Remove(acDb);
        }

        // Reuses a hidden rock block or builds a new one from the supplied rock data.
        internal BlockReference GetRock(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                        GameRockData rockData, string strBlockName, out List<Point2d> lstRockPoint)
        {
            BlockReference acBlkRef = TakeBlock(acTrans, acDb, acBlkTbl, strBlockName);
            if (acBlkRef != null)
            {
                acBlkRef.Position = rockData.ptBlockOrigin.ToPoint3d();
                acBlkRef.Rotation = rockData.dblRotation;
                acBlkRef.ColorIndex = rockData.intColorIndex;
                acBlkRef.ScaleFactors = new Scale3d(rockData.dblScale);
                acBlkRef.Visible = true;

                lstRockPoint = new clsGetPointsRock().GetRock(rockData.intPosIndex);
                return acBlkRef;
            }

            clsAddBlock clsAddBlock = new clsAddBlock();
            return clsAddBlock.BuildRock(acTrans, acDb, acBlkTbl, strBlockName, "Continuous",
                                         rockData.ptBlockOrigin.ToPoint3d(), rockData.dblRotation,
                                         rockData.intColorIndex, rockData.intPosIndex,
                                         rockData.dblPolylineWidth, rockData.dblScale, out lstRockPoint);
        }

        // Returns a pooled rock block or null when none is available.
        internal BlockReference TakeBlock(Transaction acTrans, Database acDb, BlockTable acBlkTbl, string blockName)
        {
            RockPool pool = GetPool(acTrans, acDb);
            if (!acBlkTbl.Has(blockName) ||
                !pool.lstAvailable.TryGetValue(acBlkTbl[blockName], out Stack<ObjectId> available))
                return null;

            ObjectId definitionId = acBlkTbl[blockName];
            while (available.Count > 0)
            {
                ObjectId id = available.Pop();
                pool.lstAvailableIds.Remove(id);
                if (!id.IsValid || id.IsErased || id.Database != acDb)
                    continue;

                BlockReference block = (BlockReference)acTrans.GetObject(id, OpenMode.ForRead);
                if (block.Visible || block.BlockTableRecord != definitionId)
                    continue;
                if (!block.IsWriteEnabled)
                    block.UpgradeOpen();
                return block;
            }
            return null;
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
            clsGameGraphicsBackend.Track(rockId);

            RockPool pool = GetPool(acTrans, acDb);
            if (pool.lstAvailableIds.Add(rockId))
            {
                ObjectId definitionId = acBlkRef.BlockTableRecord;
                if (!pool.lstAvailable.TryGetValue(definitionId, out Stack<ObjectId> available))
                {
                    available = new Stack<ObjectId>();
                    pool.lstAvailable.Add(definitionId, available);
                }
                available.Push(rockId);
            }
        }
    }
}