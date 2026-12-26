using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.GameBuild.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    internal class clsCacheGetBoundingBox
    {
        private sealed class CacheState
        {
            internal readonly List<ObjectId> Ids = new List<ObjectId>();
            internal readonly HashSet<ObjectId> Used = new HashSet<ObjectId>();

        }

        private static readonly clsDatabaseCache<CacheState> _caches = new clsDatabaseCache<CacheState>();
        internal static int _intPolyline;

        // Reuses or creates a cached polyline for the requested bounding box.
        internal Polyline GetBoundingBox(Transaction acTrans, Database acDb, List<Point2d> lstPoint,
                                         int intColor, double dblWidth, clsBlockDisplayCache displayCache)
        {
            CacheState cache = GetCache(acDb);

            if (_intPolyline == 0)
                cache.Used.Clear();

            Polyline acPline = null;
            while (_intPolyline < cache.Ids.Count)
            {
                ObjectId id = cache.Ids[_intPolyline++];
                acPline = OpenCached(cache, acTrans, acDb, id, OpenMode.ForRead);
                if (acPline != null)
                    break;
            }

            if (acPline == null)
            {
                acPline = new clsAddGeometry().AddPolyLine(acTrans, acDb, lstPoint, intColor, dblWidth);
                ObjectId id = acPline.ObjectId;
                cache.Ids.Add(id);
                clsCacheTransactionScope.Enlist(acDb, acTrans, null, () =>
                {
                    cache.Ids.Remove(id);
                    cache.Used.Remove(id);
                });
                _intPolyline++;
                if (lstPoint.Count == 2)
                    displayCache.Remember(acPline.ObjectId,
                        clsBlockDisplayCache.DisplayState.DebugLine(lstPoint[0], lstPoint[1], intColor, dblWidth));
            }
            else if (lstPoint.Count == 2)
            {
                clsBlockDisplayCache.DisplayState state =
                    clsBlockDisplayCache.DisplayState.DebugLine(lstPoint[0], lstPoint[1], intColor, dblWidth);
                if (displayCache.NeedsUpdate(acPline.ObjectId, state) || !acPline.Visible)
                {
                    if (!acPline.IsWriteEnabled)
                        acPline.UpgradeOpen();
                    UpdateBoundingBox(acPline, lstPoint, intColor, dblWidth);
                    displayCache.Remember(acPline.ObjectId, state);
                }
            }
            else
            {
                if (!acPline.IsWriteEnabled)
                    acPline.UpgradeOpen();
                UpdateBoundingBox(acPline, lstPoint, intColor, dblWidth);
            }

            cache.Used.Add(acPline.ObjectId);
            clsGameGraphicsBackend.Track(acPline.ObjectId);
            return acPline;
        }

        // Hides all cached bounding polylines in the supplied drawing.
        internal void HideBoundingBox(Transaction acTrans, Database acDb)
        {
            CacheState cache = GetCache(acDb);

            Hide(cache, acTrans, acDb, false);
        }

        // Hides cached bounding polylines not requested during this frame.
        internal void HideRemaining(Transaction acTrans, Database acDb)
        {
            CacheState cache = GetCache(acDb);

            if (_intPolyline == 0)
                cache.Used.Clear();
            Hide(cache, acTrans, acDb, true);
        }

        private static void Hide(CacheState cache, Transaction acTrans, Database acDb, bool unusedOnly)
        {
            foreach (ObjectId id in cache.Ids)
            {
                clsGameGraphicsBackend.Track(id);
                if (unusedOnly && cache.Used.Contains(id))
                    continue;

                Polyline acPline = OpenCached(cache, acTrans, acDb, id, OpenMode.ForWrite);
                if (acPline != null && acPline.Visible)
                    acPline.Visible = false;
            }
        }

        private static void UpdateBoundingBox(Polyline acPline, List<Point2d> lstPoint, int intColor, double dblWidth)
        {
            acPline.Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                Autodesk.AutoCAD.Colors.ColorMethod.ByAci, (short)intColor);

            int sharedCount = Math.Min(acPline.NumberOfVertices, lstPoint.Count);
            for (int i = 0; i < sharedCount; i++)
                acPline.SetPointAt(i, lstPoint[i]);
            while (acPline.NumberOfVertices > lstPoint.Count)
                acPline.RemoveVertexAt(acPline.NumberOfVertices - 1);
            while (acPline.NumberOfVertices < lstPoint.Count)
            {
                int index = acPline.NumberOfVertices;
                acPline.AddVertexAt(index, lstPoint[index], 0, dblWidth, dblWidth);
            }

            acPline.ConstantWidth = dblWidth;
            acPline.Visible = true;
        }

        private static CacheState GetCache(Database acDb)
        {
            return _caches.GetOrCreate(acDb, () => new CacheState());
        }

        private static Polyline OpenCached(CacheState cache, Transaction acTrans, Database acDb,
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
            if (entity is Polyline cachedEntity)
                return cachedEntity;
            throw new InvalidOperationException("Cached object " + id + " is not a Polyline.");
        }
    }
}
