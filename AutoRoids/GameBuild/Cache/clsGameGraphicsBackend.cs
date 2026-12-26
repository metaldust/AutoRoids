using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.GraphicsInterface;
using AutoRoids.Common.Static;
using Polyline = Autodesk.AutoCAD.DatabaseServices.Polyline;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    internal static class clsGameGraphicsBackend
    {
        private static readonly HashSet<ObjectId> knownIds = new HashSet<ObjectId>();
        private static readonly List<ObjectId> knownOrder = new List<ObjectId>();
        private static readonly HashSet<ObjectId> frameIds = new HashSet<ObjectId>();
        private static readonly List<ObjectId> frameOrder = new List<ObjectId>();
        private static readonly Dictionary<ObjectId, bool> desiredVisibility = new Dictionary<ObjectId, bool>();
        private static readonly List<Entity> transients = new List<Entity>();
        private static readonly Dictionary<ObjectId, Entity> transientPool = new Dictionary<ObjectId, Entity>();
        private static readonly IntegerCollection viewports = new IntegerCollection();
        private static bool transientMode;

        internal static bool TransientMode => transientMode;

        internal static void Initialize(bool enabled)
        {
            transientMode = enabled;
        }

        internal static void BeginFrame(Transaction transaction, Database database)
        {
            frameIds.Clear();
            frameOrder.Clear();
            if (!transientMode)
                return;

            foreach (ObjectId id in knownOrder)
            {
                if (!IsUsable(id, database) || !desiredVisibility.TryGetValue(id, out bool visible))
                    continue;
                Entity entity = transaction.GetObject(id, OpenMode.ForWrite, false) as Entity;
                if (entity != null && entity.Visible != visible)
                    entity.Visible = visible;
            }
        }

        internal static void Track(ObjectId id)
        {
            if (id.IsNull || !id.IsValid || id.IsErased)
                return;
            if (knownIds.Add(id))
                knownOrder.Add(id);
            if (frameIds.Add(id))
                frameOrder.Add(id);
        }

        internal static void TrackGameEntities()
        {
            if (StaticRock.engineBackGround != null)
                foreach (BlockReference block in StaticRock.engineBackGround.lstBlkRef)
                    Track(block.ObjectId);
            if (StaticRock.lstEngineRock != null)
                foreach (var rock in StaticRock.lstEngineRock)
                    Track(rock.acBlkRef.ObjectId);
            if (StaticRock.engineShip != null)
            {
                foreach (BlockReference block in StaticRock.engineShip.lstBlkRefShip)
                    Track(block.ObjectId);
                foreach (BlockReference block in StaticRock.engineShip.lstBlkRefShield)
                    Track(block.ObjectId);
            }
            if (StaticRock.engineScore != null)
            {
                foreach (BlockReference block in StaticRock.engineScore.lstBlkRefShip)
                    Track(block.ObjectId);
                if (StaticRock.engineScore.scoreDigits != null)
                    foreach (ObjectId id in StaticRock.engineScore.scoreDigits)
                        Track(id);
                if (StaticRock.engineScore.overflowDigits != null)
                    foreach (ObjectId id in StaticRock.engineScore.overflowDigits)
                        Track(id);
            }
            foreach (var ufo in AutoRoids.GameBuild.UFO.clsUpdateUFO.ActiveUFOs)
                Track(ufo.acBlkRef.ObjectId);
            if (StaticRock.lstPline != null)
                foreach (Polyline line in StaticRock.lstPline)
                    Track(line.ObjectId);
            if (StaticRock.lstPoint != null)
                foreach (DBPoint point in StaticRock.lstPoint)
                    Track(point.ObjectId);
        }

        internal static void ResetForLevel(Transaction transaction, Database database)
        {
            ClearTransientEntities();
            foreach (KeyValuePair<ObjectId, bool> entry in desiredVisibility)
            {
                ObjectId id = entry.Key;
                if (!IsUsable(id, database))
                    continue;
                Entity entity = transaction.GetObject(id, OpenMode.ForWrite, false) as Entity;
                if (entity != null)
                    entity.Visible = entry.Value;
            }
            knownIds.Clear();
            knownOrder.Clear();
            frameIds.Clear();
            frameOrder.Clear();
            desiredVisibility.Clear();
        }

        internal static void SuspendTransientDisplay()
        {
            if (transientMode)
                ClearTransientEntities();
        }

        internal static void RefreshTransientDisplay()
        {
            Document document = StaticRock.acDocument;
            Database database = StaticRock.acDrawing;
            if (!transientMode || document == null || database == null ||
                !ReferenceEquals(document, Autodesk.AutoCAD.ApplicationServices.Core.Application.DocumentManager.MdiActiveDocument))
                return;

            HideTransientEntities();
            try
            {
                using (DocumentLock documentLock = document.LockDocument())
                using (Transaction transaction = database.TransactionManager.StartTransaction())
                {
                    foreach (ObjectId id in knownOrder)
                    {
                        if (!IsUsable(id, database) || !desiredVisibility.TryGetValue(id, out bool visible) || !visible)
                            continue;
                        Entity source = (Entity)transaction.GetObject(id, OpenMode.ForRead, false);
                        Entity clone = GetTransient(id, source);
                        clone.Visible = true;
                        transients.Add(clone);
                        TransientManager.CurrentTransientManager.AddTransient(
                            clone, TransientDrawingMode.DirectShortTerm, 128, viewports);
                    }
                    transaction.Commit();
                }
            }
            catch
            {
                ClearTransientEntities();
                throw;
            }
        }

        internal static void RenderFrame(Database database)
        {
            if (!transientMode || database == null)
                return;

            HideTransientEntities();
            try
            {
                using (DocumentLock documentLock = StaticRock.acDocument.LockDocument())
                using (Transaction transaction = database.TransactionManager.StartTransaction())
                {
                    foreach (ObjectId id in frameOrder)
                    {
                        if (!IsUsable(id, database))
                            continue;
                        Entity source = transaction.GetObject(id, OpenMode.ForWrite, false) as Entity;
                        if (source == null)
                            continue;

                        bool visible = source.Visible;
                        desiredVisibility[id] = visible;
                        if (!visible)
                            continue;

                        Entity clone = GetTransient(id, source);
                        clone.Visible = true;
                        transients.Add(clone);
                        TransientManager.CurrentTransientManager.AddTransient(
                            clone, TransientDrawingMode.DirectShortTerm, 128, viewports);
                        source.Visible = false;
                    }
                    transaction.Commit();
                }
            }
            catch
            {
                ClearTransientEntities();
                throw;
            }
        }

        internal static void SetTransientMode(bool enabled)
        {
            if (transientMode == enabled)
                return;

            transientMode = enabled;
            ClearTransientEntities();
            Database database = StaticRock.acDrawing;
            Document document = StaticRock.acDocument;
            if (database == null || document == null)
                return;
            bool drawingActive = ReferenceEquals(document,
                Autodesk.AutoCAD.ApplicationServices.Core.Application.DocumentManager.MdiActiveDocument);

            try
            {
                using (DocumentLock documentLock = document.LockDocument())
                using (Transaction transaction = database.TransactionManager.StartTransaction())
                {
                    foreach (ObjectId id in knownOrder)
                    {
                        if (!IsUsable(id, database))
                            continue;
                        Entity entity = transaction.GetObject(id, OpenMode.ForWrite, false) as Entity;
                        if (entity == null)
                            continue;

                        if (enabled)
                        {
                            if (!desiredVisibility.TryGetValue(id, out bool visible))
                                visible = entity.Visible;
                            desiredVisibility[id] = visible;
                            if (visible && drawingActive)
                            {
                                Entity clone = GetTransient(id, entity);
                                clone.Visible = true;
                                transients.Add(clone);
                                TransientManager.CurrentTransientManager.AddTransient(
                                    clone, TransientDrawingMode.DirectShortTerm, 128, viewports);
                            }
                            if (entity.Visible)
                                entity.Visible = false;
                        }
                        else if (desiredVisibility.TryGetValue(id, out bool visible))
                        {
                            entity.Visible = visible;
                        }
                    }
                    transaction.Commit();
                }

                if (!enabled)
                    desiredVisibility.Clear();
            }
            catch
            {
                ClearTransientEntities();
                transientMode = !enabled;
                throw;
            }
        }

        private static Entity GetTransient(ObjectId id, Entity source)
        {
            if (transientPool.TryGetValue(id, out Entity entity))
                entity.CopyFrom(source);
            else
            {
                entity = (Entity)source.Clone();
                transientPool.Add(id, entity);
            }
            return entity;
        }

        private static void HideTransientEntities()
        {
            foreach (Entity entity in transients)
                TransientManager.CurrentTransientManager.EraseTransient(entity, viewports);
            transients.Clear();
        }

        internal static void ClearTransientEntities()
        {
            HideTransientEntities();
            foreach (Entity entity in transientPool.Values)
                entity.Dispose();
            transientPool.Clear();
        }

        private static bool IsUsable(ObjectId id, Database database)
        {
            return !id.IsNull && id.IsValid && !id.IsErased && id.Database == database;
        }
    }
}
