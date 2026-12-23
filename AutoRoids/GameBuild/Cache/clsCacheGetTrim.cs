using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.GameBuild.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    internal class clsCacheGetTrim
    {
        private static readonly Dictionary<Database, Dictionary<string, List<ObjectId>>> caches =
            new Dictionary<Database, Dictionary<string, List<ObjectId>>>();
        private readonly Transaction acTrans;
        private readonly Database acDb;
        private readonly List<ObjectId> polylineIds;
        private readonly List<Point2d> points = new List<Point2d>(2);
        private int usedCount;

        internal clsCacheGetTrim(Transaction acTrans, Database acDb, string group = "Rock")
        {
            this.acTrans = acTrans;
            this.acDb = acDb;
            if (!caches.TryGetValue(acDb, out Dictionary<string, List<ObjectId>> groups))
            {
                groups = new Dictionary<string, List<ObjectId>>();
                caches.Add(acDb, groups);
                acDb.DatabaseToBeDestroyed += OnDatabaseToBeDestroyed;
            }
            // Independent render passes must not reuse or hide each other's segments.
            if (!groups.TryGetValue(group, out polylineIds))
            {
                polylineIds = new List<ObjectId>();
                groups.Add(group, polylineIds);
            }

            for (int i = polylineIds.Count - 1; i >= 0; i--)
            {
                ObjectId id = polylineIds[i];
                if (!id.IsValid || id.IsErased || id.Database != acDb)
                            polylineIds.RemoveAt(i);
                        }
                    }

                    // Updates or creates a cached segment for the current frame.
                    internal void GetSegment(Point2d start, Point2d end, int color, double width, clsBlockDisplayCache displayCache)
                    {
            clsBlockDisplayCache.DisplayState state = clsBlockDisplayCache.DisplayState.DebugLine(start, end, color, width);
            Polyline acPline;
            if (usedCount < polylineIds.Count)
            {
                ObjectId id = polylineIds[usedCount++];
                if (!displayCache.NeedsUpdate(id, state))
                    return;

                acPline = (Polyline)acTrans.GetObject(id, OpenMode.ForWrite);
                acPline.SetPointAt(0, start);
                acPline.SetPointAt(1, end);
                acPline.ColorIndex = color;
                acPline.ConstantWidth = width;
                acPline.Visible = true;
            }
            else
            {
                points.Clear();
                points.Add(start);
                points.Add(end);
                acPline = new clsAddGeometry().AddPolyLine(acTrans, acDb, points, color, width, false);
                acPline.ConstantWidth = width;
                polylineIds.Add(acPline.ObjectId);
                usedCount++;
            }
            displayCache.Remember(acPline.ObjectId, state);
        }

        // Hides cached segments that were not used in the current frame.
        internal void HideRemaining()
        {
            for (int i = usedCount; i < polylineIds.Count; i++)
            {
                Polyline acPline = (Polyline)acTrans.GetObject(polylineIds[i], OpenMode.ForRead);
                if (acPline.Visible)
                {
                    if (!acPline.IsWriteEnabled)
                        acPline.UpgradeOpen();
                    acPline.Visible = false;
                }
            }
        }

        private static void OnDatabaseToBeDestroyed(object sender, EventArgs e)
        {
            Database database = (Database)sender;
            database.DatabaseToBeDestroyed -= OnDatabaseToBeDestroyed;
            caches.Remove(database);
        }
    }
}
