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
        private sealed class CacheState
        {
            internal readonly List<ObjectId> Ids = new List<ObjectId>();
            internal readonly HashSet<ObjectId> Used = new HashSet<ObjectId>();
        }

        private static readonly clsDatabaseCache<CacheState> _caches = new clsDatabaseCache<CacheState>();
        internal static int _intBlkRef;

        // Reuses or creates a block reference for the next active bullet.
        internal BlockReference GetBullet(Transaction acTrans, Database acDb, BlockTable acBlkTbl, Point2d pt,
                                          int intColorIndex, clsBlockDisplayCache displayCache)
        {
            CacheState cache = GetCache(acDb);

            if (_intBlkRef == 0)
                cache.Used.Clear();

            Point3d position = pt.ToPoint3d();
            double scale = 4 * StaticRock.dblGameScale;
            clsBlockDisplayCache.DisplayState state = clsBlockDisplayCache.DisplayState.Particle(position, intColorIndex, scale);
            BlockReference acBlkRef = null;
            while (_intBlkRef < cache.Ids.Count)
            {
                ObjectId id = cache.Ids[_intBlkRef++];
                acBlkRef = OpenCached(cache, acTrans, acDb, id, OpenMode.ForRead);
                if (acBlkRef != null)
                    break;
            }

            if (acBlkRef == null)
            {
                acBlkRef = new clsAddBlock().BuildBullet(acTrans, acDb, acBlkTbl, "Bullet", 3, scale);
                acBlkRef.Position = position;
                acBlkRef.ColorIndex = intColorIndex;
                acBlkRef.Visible = true;
                ObjectId id = acBlkRef.ObjectId;
                cache.Ids.Add(id);
                clsCacheTransactionScope.Enlist(acDb, acTrans, null, () =>
                {
                    cache.Ids.Remove(id);
                    cache.Used.Remove(id);
                });
                _intBlkRef++;
                displayCache.Remember(id, state);
            }
            else if (displayCache.NeedsUpdate(acBlkRef.ObjectId, state) || !acBlkRef.Visible)
            {
                acBlkRef.UpdateParticleDisplay(position, intColorIndex, scale);
                displayCache.Remember(acBlkRef.ObjectId, state);
            }

            cache.Used.Add(acBlkRef.ObjectId);
            clsGameGraphicsBackend.Track(acBlkRef.ObjectId);
            return acBlkRef;
        }

        // Hides cached bullets not requested during this frame using their current entity state.
        internal void ReleaseBullet(Transaction acTrans, Database acDb)
        {
            CacheState cache = GetCache(acDb);

            if (_intBlkRef == 0)
                cache.Used.Clear();
            foreach (ObjectId id in cache.Ids)
            {
                clsGameGraphicsBackend.Track(id);
                if (cache.Used.Contains(id))
                    continue;

                BlockReference acBlkRef = OpenCached(cache, acTrans, acDb, id, OpenMode.ForWrite);
                if (acBlkRef != null && acBlkRef.Visible)
                {
                    if (!acBlkRef.IsWriteEnabled)
                        acBlkRef.UpgradeOpen();
                    acBlkRef.Visible = false;
                }
            }
        }

        private static CacheState GetCache(Database acDb)
        {
            return _caches.GetOrCreate(acDb, () => new CacheState());
        }

        private static BlockReference OpenCached(CacheState cache, Transaction acTrans, Database acDb,
                                                 ObjectId id, OpenMode mode)
        {
            if (!id.IsValid || id.IsErased || id.Database == null ||
                id.Database.BlockTableId != acDb.BlockTableId)
            {
                clsCacheTransactionScope.Enlist(acDb, acTrans, () =>
                {
                    if (!id.IsValid || id.IsErased || id.Database == null ||
                        id.Database.BlockTableId != acDb.BlockTableId)
                    {
                        cache.Ids.Remove(id);
                        cache.Used.Remove(id);
                    }
                }, null);
                return null;
            }

            DBObject entity = acTrans.GetObject(id, mode);
            if (entity is BlockReference blockReference)
                return blockReference;
            throw new InvalidOperationException("Cached object " + id + " is not a BlockReference.");
        }
    }
}
