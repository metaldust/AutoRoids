using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.GameBuild.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    internal class clsCacheGetDebris
    {
        private sealed class CacheState
        {
            internal readonly List<ObjectId> Ids = new List<ObjectId>();
            internal readonly HashSet<ObjectId> Used = new HashSet<ObjectId>();
        }

        private static readonly clsDatabaseCache<CacheState> _caches = new clsDatabaseCache<CacheState>();
        internal static int _intPolyline;

        // Reuses or creates a cached polyline for the next debris fragment.
        internal Polyline GetDebris(Transaction acTrans, Database acDb, List<Point2d> lstPoint,
                                    int intColor, double dblWidth)
        {
            CacheState cache = GetCache(acDb);

            if (_intPolyline == 0)
                cache.Used.Clear();

            Polyline acPline = null;
            while (_intPolyline < cache.Ids.Count)
            {
                ObjectId id = cache.Ids[_intPolyline++];
                acPline = OpenCached<Polyline>(cache, acTrans, acDb, id, OpenMode.ForWrite);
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
            }
            else
                UpdateDebris(acPline, lstPoint, intColor, dblWidth);

            cache.Used.Add(acPline.ObjectId);
            clsGameGraphicsBackend.Track(acPline.ObjectId);
            return acPline;
        }

        // Hides every currently visible debris polyline belonging to the supplied drawing.
        internal void HideDebris(Transaction acTrans, Database acDb)
        {
            CacheState cache = GetCache(acDb);
            Hide(cache, acTrans, acDb, false);
        }

        // Hides cached debris fragments that were not requested during this frame.
        internal void HideUnusedDebris(Transaction acTrans, Database acDb)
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

                Polyline acPline = OpenCached<Polyline>(cache, acTrans, acDb, id, OpenMode.ForWrite);
                if (acPline != null && acPline.Visible)
                    acPline.Visible = false;
            }
        }

        private static void UpdateDebris(Polyline acPline, List<Point2d> lstPoint, int intColor, double dblWidth)
        {
            acPline.Color = Color.FromColorIndex(ColorMethod.ByAci, (short)intColor);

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

        private static T OpenCached<T>(CacheState cache, Transaction acTrans, Database acDb,
                                       ObjectId id, OpenMode mode) where T : DBObject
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
            if (entity is T typed)
                return typed;
            throw new InvalidOperationException("Cached object " + id + " is not a " + typeof(T).Name + ".");
        }
    }
}
