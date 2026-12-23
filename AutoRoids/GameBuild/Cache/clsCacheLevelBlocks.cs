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

        private readonly Transaction acTrans;
        private readonly Database acDb;
        private readonly List<ObjectId> blockIds;
        private readonly HashSet<ObjectId> usedIds = new HashSet<ObjectId>();

        // Initializes the cache and restores hidden level-block references for a drawing group.
        internal clsCacheLevelBlocks(Transaction acTrans, Database acDb, string group)
        {
            this.acTrans = acTrans;
            this.acDb = acDb;

            if (!caches.TryGetValue(acDb, out Dictionary<string, List<ObjectId>> groups))
            {
                groups = new Dictionary<string, List<ObjectId>>();
                caches.Add(acDb, groups);
                acDb.DatabaseToBeDestroyed += OnDatabaseToBeDestroyed;
            }

            if (!groups.TryGetValue(group, out blockIds))
            {
                blockIds = new List<ObjectId>();
                groups.Add(group, blockIds);
            }

            for (int i = blockIds.Count - 1; i >= 0; i--)
            {
                ObjectId id = blockIds[i];
                if (!id.IsValid || id.IsErased || id.Database != acDb)
                {
                    blockIds.RemoveAt(i);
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
            foreach (ObjectId id in blockIds)
            {
                if (usedIds.Contains(id))
                    continue;

                BlockReference block = (BlockReference)acTrans.GetObject(id, OpenMode.ForRead);
                if (block.BlockTableRecord != blockDefinition)
                    continue;

                if (!block.IsWriteEnabled)
                    block.UpgradeOpen();
                usedIds.Add(id);
                return block;
            }

            return null;
        }

        // Adds a level block reference to the cache and marks it as used.
        internal void AddBlock(BlockReference block)
        {
            if (block == null)
                throw new InvalidOperationException("Unable to create a cached level block reference.");
            if (block.ObjectId.Database != acDb)
                throw new InvalidOperationException("The block reference belongs to a different drawing.");

            blockIds.Add(block.ObjectId);
            usedIds.Add(block.ObjectId);
        }
    }

    internal class clsBlockDisplayCache
    {
        private enum StateKind { Rock, Ship, HiddenShield, Particle, DebugLine }

        internal struct DisplayState : IEquatable<DisplayState>
        {
            private readonly StateKind kind;
            private readonly Point3d position;
            private readonly Point3d endPosition;
            private readonly double rotation;
            private readonly bool visible;
            private readonly int color;
            private readonly double scale;

            // Creates an immutable display state snapshot for change detection.
            private DisplayState(StateKind kind, Point3d position, double rotation, bool visible, int color, double scale, Point3d endPosition = default(Point3d))
            {
                this.kind = kind;
                this.position = position;
                this.endPosition = endPosition;
                this.rotation = rotation;
                this.visible = visible;
                this.color = color;
                this.scale = scale;
            }

            // Builds the display state used for a rock block.
            internal static DisplayState Rock(Point3d position, double rotation, bool visible)
            {
                return new DisplayState(StateKind.Rock, position, rotation, visible, 0, 0);
            }

            // Builds the display state used for a ship or hidden shield state.
            internal static DisplayState Ship(Point3d position, double rotation, bool visible, bool updateTransform)
            {
                return new DisplayState(updateTransform ? StateKind.Ship : StateKind.HiddenShield,
                                        updateTransform ? position : Point3d.Origin,
                                        updateTransform ? rotation : 0, visible, 0, 0);
            }

            // Builds the display state used for a colored particle block.
            internal static DisplayState Particle(Point3d position, int color, double scale)
            {
                return new DisplayState(StateKind.Particle, position, 0, true, color, scale);
            }

            // Builds the display state used for a colored debug line.
            internal static DisplayState DebugLine(Point2d start, Point2d end, int color, double width)
            {
                return new DisplayState(StateKind.DebugLine, new Point3d(start.X, start.Y, 0), 0, true,
                                        color, width, new Point3d(end.X, end.Y, 0));
            }

            // Compares every display-state field for cached update detection.
            public bool Equals(DisplayState other)
            {
                return kind == other.kind && position.X == other.position.X && position.Y == other.position.Y &&
                       position.Z == other.position.Z && endPosition.X == other.endPosition.X &&
                       endPosition.Y == other.endPosition.Y && endPosition.Z == other.endPosition.Z &&
                       rotation == other.rotation && visible == other.visible &&
                       color == other.color && scale == other.scale;
            }
        }

        private static readonly Dictionary<Database, clsBlockDisplayCache> caches = new Dictionary<Database, clsBlockDisplayCache>();
        private readonly Database database;
        private readonly Dictionary<ObjectId, DisplayState> committed = new Dictionary<ObjectId, DisplayState>();
        // Publish pending state only after the drawing transaction commits.
        private readonly Dictionary<ObjectId, DisplayState> pending = new Dictionary<ObjectId, DisplayState>();

        // Initializes display-state tracking and database change subscriptions.
        private clsBlockDisplayCache(Database database)
        {
            this.database = database;
            database.ObjectModified += OnObjectModified;
            database.ObjectErased += OnObjectErased;
            database.DatabaseToBeDestroyed += OnDatabaseToBeDestroyed;
        }

        // Gets the cache for a drawing and starts a fresh pending display frame.
        internal static clsBlockDisplayCache BeginFrame(Database database)
        {
            if (!caches.TryGetValue(database, out clsBlockDisplayCache cache))
            {
                cache = new clsBlockDisplayCache(database);
                caches.Add(database, cache);
            }
            cache.pending.Clear();
            return cache;
        }

        // Determines whether an object's display state differs from its committed state.
        internal bool NeedsUpdate(ObjectId id, DisplayState state)
        {
            return !id.IsValid || id.IsErased || id.Database != database ||
                   !committed.TryGetValue(id, out DisplayState previous) || !previous.Equals(state);
        }

        // Records an object's display state for publication at frame commit.
        internal void Remember(ObjectId id, DisplayState state)
        {
            pending[id] = state;
        }

        // Publishes pending display states as the committed frame state.
        internal void CommitFrame()
        {
            foreach (KeyValuePair<ObjectId, DisplayState> entry in pending)
                committed[entry.Key] = entry.Value;
            pending.Clear();
        }

        // Invalidates cached display state for an object after an external change.
        private void Invalidate(ObjectId id)
        {
            committed.Remove(id);
            pending.Remove(id);
        }

        // Invalidates an object's cached state after it is modified.
        private void OnObjectModified(object sender, ObjectEventArgs e)
        {
            Invalidate(e.DBObject.ObjectId);
        }

        // Invalidates an object's cached state after it is erased.
        private void OnObjectErased(object sender, ObjectErasedEventArgs e)
        {
            Invalidate(e.DBObject.ObjectId);
        }

        // Unsubscribes and removes display cache data when the database is destroyed.
        private void OnDatabaseToBeDestroyed(object sender, EventArgs e)
        {
            database.ObjectModified -= OnObjectModified;
            database.ObjectErased -= OnObjectErased;
            database.DatabaseToBeDestroyed -= OnDatabaseToBeDestroyed;
            caches.Remove(database);
        }
    }
}
