using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    internal class clsCacheLevelBlocks
    {
        private static readonly Dictionary<Database, Dictionary<string, List<ObjectId>>> caches =
            new Dictionary<Database, Dictionary<string, List<ObjectId>>>();

        private readonly Transaction _acTrans;
        private readonly Database _acDb;
        private readonly List<ObjectId> _lstBlockIds;
        private readonly HashSet<ObjectId> _lstUsedId = new HashSet<ObjectId>();

        // Initializes the cache and restores hidden level-block references for a drawing group.
        internal clsCacheLevelBlocks(Transaction acTrans, Database acDb, string group)
        {
            this._acTrans = acTrans;
            this._acDb = acDb;

            if (!caches.TryGetValue(acDb, out Dictionary<string, List<ObjectId>> groups))
            {
                groups = new Dictionary<string, List<ObjectId>>();
                caches.Add(acDb, groups);
                acDb.DatabaseToBeDestroyed += OnDatabaseToBeDestroyed;
            }

            if (!groups.TryGetValue(group, out _lstBlockIds))
            {
                _lstBlockIds = new List<ObjectId>();
                groups.Add(group, _lstBlockIds);
            }

            for (int i = _lstBlockIds.Count - 1; i >= 0; i--)
            {
                ObjectId id = _lstBlockIds[i];
                if (!id.IsValid || id.IsErased || id.Database != acDb)
                {
                    _lstBlockIds.RemoveAt(i);
                    continue;
                }

                BlockReference block = (BlockReference)acTrans.GetObject(id, OpenMode.ForWrite);
                block.Visible = false;
            }
        }

        // Removes level-block cache entries when their drawing database is destroyed.
        private static void OnDatabaseToBeDestroyed(object sender, EventArgs e)
        {
            Database acDb = (Database)sender;
            acDb.DatabaseToBeDestroyed -= OnDatabaseToBeDestroyed;
            caches.Remove(acDb);
        }

        // Returns an unused matching block reference from the cached level group.
        internal BlockReference GetBlock(BlockTable acBlkTbl, string blockName)
        {
            if (!acBlkTbl.Has(blockName))
                return null;

            ObjectId blockDefinition = acBlkTbl[blockName];
            foreach (ObjectId id in _lstBlockIds)
            {
                if (_lstUsedId.Contains(id))
                    continue;

                BlockReference block = (BlockReference)_acTrans.GetObject(id, OpenMode.ForRead);
                if (block.BlockTableRecord != blockDefinition)
                    continue;

                if (!block.IsWriteEnabled)
                    block.UpgradeOpen();
                _lstUsedId.Add(id);
                return block;
            }

            return null;
        }

        // Adds a level block reference to the cache and marks it as used.
        internal void AddBlock(BlockReference block)
        {
            if (block == null)
                throw new InvalidOperationException("Unable to create a cached level block reference.");
            if (block.ObjectId.Database != _acDb)
                throw new InvalidOperationException("The block reference belongs to a different drawing.");

            _lstBlockIds.Add(block.ObjectId);
            _lstUsedId.Add(block.ObjectId);
        }
    }
}
