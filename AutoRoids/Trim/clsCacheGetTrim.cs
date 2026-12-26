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
        private readonly Transaction _acTrans;
        private readonly Database _acDb;
        private readonly List<ObjectId> _lstPlineId;
        private readonly string _strLineType;
        private readonly double _strLineTypeScale;
        private int usedCount;

        internal clsCacheGetTrim(Transaction acTrans, Database acDb, string group = "Rock",
                                 string lineType = null, double lineTypeScale = 1)
        {
            this._acTrans = acTrans;
            this._acDb = acDb;
            this._strLineType = lineType;
            this._strLineTypeScale = lineTypeScale;

            if (!caches.TryGetValue(acDb, out Dictionary<string, List<ObjectId>> groups))
            {
                groups = new Dictionary<string, List<ObjectId>>();
                caches.Add(acDb, groups);
                acDb.DatabaseToBeDestroyed += OnDatabaseToBeDestroyed;
            }
            // Independent render passes must not reuse or hide each other's segments.
            if (!groups.TryGetValue(group, out _lstPlineId))
            {
                _lstPlineId = new List<ObjectId>();
                groups.Add(group, _lstPlineId);
            }

            for (int i = _lstPlineId.Count - 1; i >= 0; i--)
            {
                ObjectId id = _lstPlineId[i];
                if (!id.IsValid || id.IsErased || id.Database != acDb)
                    _lstPlineId.RemoveAt(i);
            }
        }

        internal void GetSegment(Point2d start, Point2d end, int color, double width, clsBlockDisplayCache displayCache)
        {
            GetPolyline(new List<Point2d> { start, end }, false, color, width);
        }

        internal void GetPolyline(List<Point2d> points, bool closed, int color, double width)
        {
            Polyline acPline;
            if (usedCount < _lstPlineId.Count)
            {
                ObjectId id = _lstPlineId[usedCount++];
                acPline = (Polyline)_acTrans.GetObject(id, OpenMode.ForRead);
                bool matches = acPline.Visible && acPline.Closed == closed &&
                               acPline.NumberOfVertices == points.Count && acPline.ColorIndex == color &&
                               acPline.ConstantWidth == width &&
                               (_strLineType == null || (acPline.Linetype == _strLineType &&
                                                         acPline.LinetypeScale == _strLineTypeScale));
                for (int i = 0; matches && i < points.Count; i++)
                {
                    Point2d existing = acPline.GetPoint2dAt(i);
                    matches = existing.X == points[i].X && existing.Y == points[i].Y;
                }
                if (matches)
                    return;

                if (!acPline.IsWriteEnabled)
                    acPline.UpgradeOpen();
                acPline.Closed = false;
                while (acPline.NumberOfVertices > points.Count)
                    acPline.RemoveVertexAt(acPline.NumberOfVertices - 1);
                for (int i = 0; i < points.Count; i++)
                {
                    if (i < acPline.NumberOfVertices)
                        acPline.SetPointAt(i, points[i]);
                    else
                        acPline.AddVertexAt(i, points[i], 0, width, width);
                }
                acPline.Closed = closed;
                acPline.ColorIndex = color;
                acPline.ConstantWidth = width;
                acPline.Visible = true;
            }
            else
            {
                acPline = new clsAddGeometry().AddPolyLine(_acTrans, _acDb, points, color, width, closed);
                acPline.ConstantWidth = width;
                _lstPlineId.Add(acPline.ObjectId);
                usedCount++;
            }
            if (_strLineType != null)
            {
                acPline.Linetype = _strLineType;
                acPline.LinetypeScale = _strLineTypeScale;
            }
            clsGameGraphicsBackend.Track(acPline.ObjectId);
        }

        // Hides cached segments that were not used in the current frame.
        internal void HideRemaining()
        {
            for (int i = 0; i < _lstPlineId.Count; i++)
                clsGameGraphicsBackend.Track(_lstPlineId[i]);
            for (int i = usedCount; i < _lstPlineId.Count; i++)
            {
                Polyline acPline = (Polyline)_acTrans.GetObject(_lstPlineId[i], OpenMode.ForRead);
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
