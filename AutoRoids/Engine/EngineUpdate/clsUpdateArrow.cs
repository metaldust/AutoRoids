using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using System;
using System.Collections.Generic;

namespace AutoRoids.Engine.EngineUpdate
{
    internal class clsUpdateArrow
    {
        private sealed class ArrowState
        {
            internal ObjectId ObjectId = ObjectId.Null;
            internal bool Visible;
            internal bool HasTransformState;
            internal Point3d Position;
            internal double Rotation;
            internal Scale3d Scale;
            internal int ColorIndex;
        }

        private readonly List<ArrowState> _lstMineDirectionArrow = new List<ArrowState>();
        private bool _bolArrowDefinitionVerified;
        private const string strMineDirectionArrowBlockName = "Arrow";
        private const double dblMineDirectionArrowBaseLength = 100.0;
        private const double dblTransformTolerance = 0.0001;

        internal void ProcessMineDirectionDebug(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            if (StaticRock.lstMineDirectionDebug == null || StaticRock.lstMineDirectionDebug.Count == 0)
            {
                HideUnusedMineDirectionArrows(acTrans, 0);
                return;
            }

            ObjectId objArrowBlockId = EnsureArrowBlockDefinition(acTrans, acDb, acBlkTbl);
            if (objArrowBlockId.IsNull)
            {
                HideUnusedMineDirectionArrows(acTrans, 0);
                return;
            }

            int intActive = 0;
            for (int i = 0; i < StaticRock.lstMineDirectionDebug.Count; i++)
            {
                EngineBoundingBox debug = StaticRock.lstMineDirectionDebug[i];
                if (debug == null || debug.lstLine == null || debug.lstLine.Count == 0)
                    continue;

                AutoRoids.CustomClass.Game.GameLine line = debug.lstLine[0];
                Point2d start = line.ptStart;
                Point2d end = line.ptEnd;

                double dx = end.X - start.X;
                double dy = end.Y - start.Y;
                double len = Math.Sqrt((dx * dx) + (dy * dy));
                if (len <= 0.0001)
                    continue;

                Point3d ptTarget = start.ToPoint3d();
                double dblTargetRotation = Math.Atan2(dy, dx);
                double dblTargetScale = len / dblMineDirectionArrowBaseLength;
                Scale3d targetScale = new Scale3d(dblTargetScale, dblTargetScale, 1.0);
                int intTargetColor = debug.intColor > 0 ? debug.intColor : 6;

                ArrowState state = GetOrCreateArrowState(intActive);
                bool bolNeedsVisible = !state.Visible;
                bool bolNeedsTransform = !state.HasTransformState ||
                                         !ArePointsEqual(state.Position, ptTarget) ||
                                         !AreClose(state.Rotation, dblTargetRotation) ||
                                         !AreClose(state.Scale.X, targetScale.X) ||
                                         !AreClose(state.Scale.Y, targetScale.Y) ||
                                         !AreClose(state.Scale.Z, targetScale.Z) ||
                                         state.ColorIndex != intTargetColor;

                bool bolNeedsRecreate = state.ObjectId.IsNull || state.ObjectId.IsErased;

                if (bolNeedsVisible || bolNeedsTransform || bolNeedsRecreate)
                {
                    BlockReference acArrow = GetOrCreateMineDirectionArrow(acTrans, acDb, objArrowBlockId, state);
                    if (acArrow == null)
                        continue;

                    if (bolNeedsTransform)
                    {
                        acArrow.Position = ptTarget;
                        acArrow.Rotation = dblTargetRotation;
                        acArrow.ScaleFactors = targetScale;
                        acArrow.ColorIndex = intTargetColor;
                    }

                    if (bolNeedsVisible)
                        acArrow.Visible = true;

                    state.ObjectId = acArrow.ObjectId;
                    state.Visible = true;
                    state.HasTransformState = true;
                    state.Position = ptTarget;
                    state.Rotation = dblTargetRotation;
                    state.Scale = targetScale;
                    state.ColorIndex = intTargetColor;
                }

                intActive++;
            }

            HideUnusedMineDirectionArrows(acTrans, intActive);
        }

        private ObjectId EnsureArrowBlockDefinition(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            if (acBlkTbl.Has(strMineDirectionArrowBlockName))
            {
                ObjectId existingId = acBlkTbl[strMineDirectionArrowBlockName];
                if (!_bolArrowDefinitionVerified)
                {
                    BlockTableRecord existingBtr = acTrans.GetObject(existingId, OpenMode.ForWrite) as BlockTableRecord;
                    if (existingBtr != null)
                    {
                        foreach (ObjectId entId in existingBtr)
                        {
                            Entity ent = acTrans.GetObject(entId, OpenMode.ForWrite) as Entity;
                            if (ent != null && ent.ColorIndex != 0)
                                ent.ColorIndex = 0;
                        }
                    }

                    _bolArrowDefinitionVerified = true;
                }

                return existingId;
            }

            acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForWrite) as BlockTable;

            BlockTableRecord btr = new BlockTableRecord { Name = strMineDirectionArrowBlockName };
            ObjectId btrId = acBlkTbl.Add(btr);
            acTrans.AddNewlyCreatedDBObject(btr, true);

            Point3d p0 = Point3d.Origin;
            Point3d p1 = new Point3d(dblMineDirectionArrowBaseLength, 0, 0);
            Point3d p2 = new Point3d(dblMineDirectionArrowBaseLength * 0.72, dblMineDirectionArrowBaseLength * 0.22, 0);
            Point3d p3 = new Point3d(dblMineDirectionArrowBaseLength * 0.72, -dblMineDirectionArrowBaseLength * 0.22, 0);

            Line shaft = new Line(p0, p1);
            Line wingA = new Line(p1, p2);
            Line wingB = new Line(p1, p3);

            shaft.ColorIndex = 0;
            wingA.ColorIndex = 0;
            wingB.ColorIndex = 0;

            btr.AppendEntity(shaft);
            acTrans.AddNewlyCreatedDBObject(shaft, true);

            btr.AppendEntity(wingA);
            acTrans.AddNewlyCreatedDBObject(wingA, true);

            btr.AppendEntity(wingB);
            acTrans.AddNewlyCreatedDBObject(wingB, true);

            _bolArrowDefinitionVerified = true;

            return btrId;
        }

        private ArrowState GetOrCreateArrowState(int index)
        {
            while (_lstMineDirectionArrow.Count <= index)
                _lstMineDirectionArrow.Add(new ArrowState());

            return _lstMineDirectionArrow[index];
        }

        private BlockReference GetOrCreateMineDirectionArrow(Transaction acTrans, Database acDb, ObjectId objArrowBlockId, ArrowState state)
        {
            ObjectId objArrowId = state.ObjectId;

            if (objArrowId.IsNull || objArrowId.IsErased)
            {
                ObjectId recreatedId = CreateArrowReference(acTrans, acDb, objArrowBlockId);
                state.ObjectId = recreatedId;
                state.Visible = false;
                state.HasTransformState = false;
                objArrowId = recreatedId;
            }

            BlockReference acRef = acTrans.GetObject(objArrowId, OpenMode.ForWrite) as BlockReference;
            if (acRef == null)
            {
                ObjectId recreatedId = CreateArrowReference(acTrans, acDb, objArrowBlockId);
                state.ObjectId = recreatedId;
                state.Visible = false;
                state.HasTransformState = false;
                acRef = acTrans.GetObject(recreatedId, OpenMode.ForWrite) as BlockReference;
            }

            return acRef;
        }

        private ObjectId CreateArrowReference(Transaction acTrans, Database acDb, ObjectId objArrowBlockId)
        {
            BlockReference created = new BlockReference(Point3d.Origin, objArrowBlockId);
            BlockTable acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead) as BlockTable;
            BlockTableRecord ms = acTrans.GetObject(acBlkTbl[BlockTableRecord.ModelSpace], OpenMode.ForWrite) as BlockTableRecord;
            ms.AppendEntity(created);
            acTrans.AddNewlyCreatedDBObject(created, true);
            created.Visible = false;
            return created.ObjectId;
        }

        private void HideUnusedMineDirectionArrows(Transaction acTrans, int intUsedCount)
        {
            for (int i = intUsedCount; i < _lstMineDirectionArrow.Count; i++)
            {
                ArrowState state = _lstMineDirectionArrow[i];
                if (!state.Visible)
                    continue;

                ObjectId objArrowId = state.ObjectId;
                if (objArrowId.IsNull || objArrowId.IsErased)
                {
                    state.Visible = false;
                    state.HasTransformState = false;
                    continue;
                }

                BlockReference acArrow = acTrans.GetObject(objArrowId, OpenMode.ForWrite) as BlockReference;
                if (acArrow == null)
                {
                    state.Visible = false;
                    state.HasTransformState = false;
                    continue;
                }

                acArrow.Visible = false;
                state.Visible = false;
            }
        }

        private static bool ArePointsEqual(Point3d pt1, Point3d pt2)
        {
            return AreClose(pt1.X, pt2.X) &&
                   AreClose(pt1.Y, pt2.Y) &&
                   AreClose(pt1.Z, pt2.Z);
        }

        private static bool AreClose(double x, double y)
        {
            return Math.Abs(x - y) <= dblTransformTolerance;
        }
    }

    internal class clsUpdateBlocked
    {
        private sealed class BlockedState
        {
            internal ObjectId ObjectId = ObjectId.Null;
            internal bool Visible;
            internal bool HasTransformState;
            internal Point3d Position;
            internal Scale3d Scale;
            internal int ColorIndex;
        }

        private readonly List<BlockedState> _lstBlockedRefs = new List<BlockedState>();
        private bool _hasAppliedBlockedState;
        private int _lastBlockedCount = -1;
        private long _lastBlockedHash;
        private bool _bolBlockedDefinitionVerified;
        private const string strBlockedBlockName = "Blocked";
        private const double dblBlockedBlockBaseSize = 100.0;
        private const double dblTransformTolerance = 0.0001;

        internal void ProcessMineBlockedDebug(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            if (StaticRock.lstMineBlockedDebug == null || StaticRock.lstMineBlockedDebug.Count == 0)
            {
                HideUnusedBlocked(acTrans, 0);
                _hasAppliedBlockedState = false;
                _lastBlockedCount = 0;
                _lastBlockedHash = 0;
                return;
            }

            int intCount = StaticRock.lstMineBlockedDebug.Count;
            long lngHash = ComputeBlockedDebugHash(StaticRock.lstMineBlockedDebug);
            if (_hasAppliedBlockedState && intCount == _lastBlockedCount && lngHash == _lastBlockedHash)
                return;

            ObjectId objBlockedBlockId = EnsureBlockedBlockDefinition(acTrans, acDb, acBlkTbl);
            if (objBlockedBlockId.IsNull)
            {
                HideUnusedBlocked(acTrans, 0);
                return;
            }

            int intActive = 0;
            for (int i = 0; i < StaticRock.lstMineBlockedDebug.Count; i++)
            {
                EngineBoundingBox debug = StaticRock.lstMineBlockedDebug[i];
                if (!TryGetBounds(debug, out double minX, out double maxX, out double minY, out double maxY))
                    continue;

                double width = maxX - minX;
                double height = maxY - minY;
                if (width <= 0.0001 || height <= 0.0001)
                    continue;

                BlockReference acBlocked = GetOrCreateBlocked(acTrans, acDb, objBlockedBlockId, intActive);
                if (acBlocked == null)
                    continue;

                BlockedState state = _lstBlockedRefs[intActive];

                Point3d ptTarget = new Point3d((minX + maxX) * 0.5, (minY + maxY) * 0.5, 0.0);
                Scale3d targetScale = new Scale3d(width / dblBlockedBlockBaseSize,
                                                  height / dblBlockedBlockBaseSize,
                                                  1.0);
                int intTargetColor = debug.intColor > 0 ? debug.intColor : 1;

                bool bolNeedsTransform = !state.HasTransformState ||
                                         !ArePointsEqual(state.Position, ptTarget) ||
                                         !AreClose(state.Scale.X, targetScale.X) ||
                                         !AreClose(state.Scale.Y, targetScale.Y) ||
                                         !AreClose(state.Scale.Z, targetScale.Z) ||
                                         state.ColorIndex != intTargetColor;
                bool bolNeedsVisible = !state.Visible;
                bool bolNeedsRecreate = state.ObjectId.IsNull || state.ObjectId.IsErased;

                if (bolNeedsTransform || bolNeedsVisible || bolNeedsRecreate)
                {
                    acBlocked.UpgradeOpen();

                    if (bolNeedsTransform)
                    {
                        acBlocked.Position = ptTarget;
                        acBlocked.Rotation = 0.0;
                        acBlocked.ScaleFactors = targetScale;
                        acBlocked.ColorIndex = intTargetColor;
                    }

                    if (bolNeedsVisible)
                        acBlocked.Visible = true;

                    state.ObjectId = acBlocked.ObjectId;
                    state.Visible = true;
                    state.HasTransformState = true;
                    state.Position = ptTarget;
                    state.Scale = targetScale;
                    state.ColorIndex = intTargetColor;
                }

                intActive++;
            }

            HideUnusedBlocked(acTrans, intActive);
            _hasAppliedBlockedState = true;
            _lastBlockedCount = intCount;
            _lastBlockedHash = lngHash;
        }

        private long ComputeBlockedDebugHash(List<EngineBoundingBox> lstBlocked)
        {
            unchecked
            {
                long hash = 1469598103934665603L;
                for (int i = 0; i < lstBlocked.Count; i++)
                {
                    EngineBoundingBox debug = lstBlocked[i];
                    if (!TryGetBounds(debug, out double minX, out double maxX, out double minY, out double maxY))
                        continue;

                    long qMinX = (long)Math.Round(minX * 1000.0);
                    long qMaxX = (long)Math.Round(maxX * 1000.0);
                    long qMinY = (long)Math.Round(minY * 1000.0);
                    long qMaxY = (long)Math.Round(maxY * 1000.0);

                    hash = (hash * 1099511628211L) ^ qMinX;
                    hash = (hash * 1099511628211L) ^ qMaxX;
                    hash = (hash * 1099511628211L) ^ qMinY;
                    hash = (hash * 1099511628211L) ^ qMaxY;
                    hash = (hash * 1099511628211L) ^ (debug != null ? debug.intColor : 0);
                }

                return hash;
            }
        }

        private ObjectId EnsureBlockedBlockDefinition(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            if (acBlkTbl.Has(strBlockedBlockName))
            {
                ObjectId existingId = acBlkTbl[strBlockedBlockName];
                if (!_bolBlockedDefinitionVerified)
                {
                    BlockTableRecord existingBtr = acTrans.GetObject(existingId, OpenMode.ForWrite) as BlockTableRecord;
                    if (existingBtr != null)
                    {
                        foreach (ObjectId entId in existingBtr)
                        {
                            Entity ent = acTrans.GetObject(entId, OpenMode.ForWrite) as Entity;
                            if (ent != null && ent.ColorIndex != 0)
                                ent.ColorIndex = 0;
                        }
                    }

                    _bolBlockedDefinitionVerified = true;
                }

                return existingId;
            }

            acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForWrite) as BlockTable;

            BlockTableRecord btr = new BlockTableRecord { Name = strBlockedBlockName };
            ObjectId btrId = acBlkTbl.Add(btr);
            acTrans.AddNewlyCreatedDBObject(btr, true);

            double half = dblBlockedBlockBaseSize * 0.5;
            Point3d p1 = new Point3d(-half, -half, 0.0);
            Point3d p2 = new Point3d(half, -half, 0.0);
            Point3d p3 = new Point3d(half, half, 0.0);
            Point3d p4 = new Point3d(-half, half, 0.0);

            Line l1 = new Line(p1, p2) { ColorIndex = 0 };
            Line l2 = new Line(p2, p3) { ColorIndex = 0 };
            Line l3 = new Line(p3, p4) { ColorIndex = 0 };
            Line l4 = new Line(p4, p1) { ColorIndex = 0 };

            btr.AppendEntity(l1);
            acTrans.AddNewlyCreatedDBObject(l1, true);

            btr.AppendEntity(l2);
            acTrans.AddNewlyCreatedDBObject(l2, true);

            btr.AppendEntity(l3);
            acTrans.AddNewlyCreatedDBObject(l3, true);

            btr.AppendEntity(l4);
            acTrans.AddNewlyCreatedDBObject(l4, true);

            _bolBlockedDefinitionVerified = true;

            return btrId;
        }

        private BlockReference GetOrCreateBlocked(Transaction acTrans, Database acDb, ObjectId objBlockedBlockId, int index)
        {
            while (_lstBlockedRefs.Count <= index)
                _lstBlockedRefs.Add(new BlockedState());

            BlockedState state = _lstBlockedRefs[index];
            ObjectId objRefId = state.ObjectId;

            if (objRefId.IsNull || objRefId.IsErased)
            {
                ObjectId recreatedId = CreateBlockedReference(acTrans, acDb, objBlockedBlockId);
                state.ObjectId = recreatedId;
                state.Visible = false;
                state.HasTransformState = false;
                objRefId = recreatedId;
            }

            BlockReference acRef = acTrans.GetObject(objRefId, OpenMode.ForRead) as BlockReference;
            if (acRef == null)
            {
                ObjectId recreatedId = CreateBlockedReference(acTrans, acDb, objBlockedBlockId);
                state.ObjectId = recreatedId;
                state.Visible = false;
                state.HasTransformState = false;
                acRef = acTrans.GetObject(recreatedId, OpenMode.ForRead) as BlockReference;
            }

            return acRef;
        }

        private ObjectId CreateBlockedReference(Transaction acTrans, Database acDb, ObjectId objBlockedBlockId)
        {
            BlockReference created = new BlockReference(Point3d.Origin, objBlockedBlockId);
            BlockTable acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead) as BlockTable;
            BlockTableRecord ms = acTrans.GetObject(acBlkTbl[BlockTableRecord.ModelSpace], OpenMode.ForWrite) as BlockTableRecord;
            ms.AppendEntity(created);
            acTrans.AddNewlyCreatedDBObject(created, true);
            created.Visible = false;
            return created.ObjectId;
        }

        private void HideUnusedBlocked(Transaction acTrans, int intUsedCount)
        {
            for (int i = intUsedCount; i < _lstBlockedRefs.Count; i++)
            {
                BlockedState state = _lstBlockedRefs[i];
                if (!state.Visible)
                    continue;

                ObjectId objRefId = state.ObjectId;
                if (objRefId.IsNull || objRefId.IsErased)
                {
                    state.Visible = false;
                    state.HasTransformState = false;
                    continue;
                }

                BlockReference acRef = acTrans.GetObject(objRefId, OpenMode.ForRead) as BlockReference;
                if (acRef == null)
                {
                    state.Visible = false;
                    state.HasTransformState = false;
                    continue;
                }

                if (acRef.Visible)
                {
                    acRef.UpgradeOpen();
                    acRef.Visible = false;
                }
                state.Visible = false;
            }
        }

        private static bool TryGetBounds(EngineBoundingBox debug,
                                         out double minX,
                                         out double maxX,
                                         out double minY,
                                         out double maxY)
        {
            minX = 0.0;
            maxX = 0.0;
            minY = 0.0;
            maxY = 0.0;

            if (debug == null || debug.lstLine == null || debug.lstLine.Count == 0)
                return false;

            bool bolHasPoint = false;
            for (int i = 0; i < debug.lstLine.Count; i++)
            {
                var line = debug.lstLine[i];
                if (line == null)
                    continue;

                Point2d[] points = { line.ptStart, line.ptEnd };
                for (int p = 0; p < points.Length; p++)
                {
                    Point2d pt = points[p];
                    if (!bolHasPoint)
                    {
                        minX = maxX = pt.X;
                        minY = maxY = pt.Y;
                        bolHasPoint = true;
                        continue;
                    }

                    if (pt.X < minX) minX = pt.X;
                    if (pt.X > maxX) maxX = pt.X;
                    if (pt.Y < minY) minY = pt.Y;
                    if (pt.Y > maxY) maxY = pt.Y;
                }
            }

            return bolHasPoint;
        }

        private static bool ArePointsEqual(Point3d pt1, Point3d pt2)
        {
            return AreClose(pt1.X, pt2.X) &&
                   AreClose(pt1.Y, pt2.Y) &&
                   AreClose(pt1.Z, pt2.Z);
        }

        private static bool AreClose(double x, double y)
        {
            return Math.Abs(x - y) <= dblTransformTolerance;
        }
    }
}
