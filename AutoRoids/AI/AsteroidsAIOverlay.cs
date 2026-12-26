using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.GraphicsInterface;
using AutoRoids.Common.Static;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Polyline = Autodesk.AutoCAD.DatabaseServices.Polyline;

namespace AutoRoids.AI
{
    // AI geometry is rendered through pooled transients or reusable database entities.
    internal static class AsteroidsAIOverlay
    {
        private static readonly List<Polyline> lstPline = new List<Polyline>();
        private static readonly List<DBText> lstDBText = new List<DBText>();
        private static readonly IntegerCollection Viewports = new IntegerCollection();
        private static readonly List<ObjectId> cachedPolylines = new List<ObjectId>();
        private static readonly List<ObjectId> cachedLabels = new List<ObjectId>();
        private static int used, labelsUsed;
        private static bool transientMode = true;
        private static bool cachedGraphicsVisible;
        private static Transaction cacheTransaction;
        private static BlockTableRecord cacheModelSpace;
        private static Database cacheDatabase;
        private static Vector2 min;
        private static Vector2 max;

        internal static bool TransientMode => transientMode;

        internal static void SetTransientMode(bool enabled)
        {
            if (transientMode == enabled)
                return;
            ClearTransientEntities();
            HideCachedEntities();
            transientMode = enabled;
        }

        internal static void Draw(AiDiagnostics diagnostics, AiFrame frame, AiConfiguration configuration,
            bool desiredDirection, bool targetTracking, bool bulletIntersections, bool bulletFiringLine,
            bool targetInterceptMotion, bool threatIntersections, bool dangerZones, bool motionTrails, bool centerRings,
            bool escapeAlternatives, bool velocityArrows, bool targetRankings, bool emergencyStatus)
        {
            if (transientMode)
            {
                DrawCore(diagnostics, frame, configuration, desiredDirection, targetTracking, bulletIntersections,
                    bulletFiringLine, targetInterceptMotion, threatIntersections, dangerZones, motionTrails, centerRings,
                    escapeAlternatives, velocityArrows, targetRankings, emergencyStatus);
                return;
            }

            Document document = StaticRock.acDocument;
            Database database = StaticRock.acDrawing;
            if (document == null || database == null)
            {
                Clear();
                return;
            }

            using (DocumentLock documentLock = document.LockDocument())
            using (Transaction transaction = database.TransactionManager.StartTransaction())
            {
                cacheTransaction = transaction;
                cacheDatabase = database;
                BlockTable table = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForRead);
                cacheModelSpace = (BlockTableRecord)transaction.GetObject(table[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
                try
                {
                    DrawCore(diagnostics, frame, configuration, desiredDirection, targetTracking, bulletIntersections,
                        bulletFiringLine, targetInterceptMotion, threatIntersections, dangerZones, motionTrails, centerRings,
                        escapeAlternatives, velocityArrows, targetRankings, emergencyStatus);
                    HideUnusedCachedEntities();
                    transaction.Commit();
                }
                finally
                {
                    cacheTransaction = null;
                    cacheDatabase = null;
                    cacheModelSpace = null;
                }
            }
        }

        private static void DrawCore(AiDiagnostics diagnostics, AiFrame frame, AiConfiguration configuration,
            bool desiredDirection, bool targetTracking, bool bulletIntersections, bool bulletFiringLine,
            bool targetInterceptMotion, bool threatIntersections, bool dangerZones, bool motionTrails, bool centerRings,
            bool escapeAlternatives, bool velocityArrows, bool targetRankings, bool emergencyStatus)
        {
            used = labelsUsed = 0;
            min = diagnostics.BorderMin;
            max = diagnostics.BorderMax;
            if (max.X <= min.X || max.Y <= min.Y)
            {
                Clear();
                return;
            }
            Vector2 ship = diagnostics.ShipPosition;
            if (centerRings)
            {
                configuration.GetCenterRadii(max - min, out float inner, out float outer);
                Vector2 center = (min + max) * 0.5f;
                bool returning = configuration.PreferScreenCenter && diagnostics.CenterReturnActive;
                Circle(center, inner, configuration.PreferScreenCenter ? 3 : 8);
                Circle(center, outer, returning ? 4 : configuration.PreferScreenCenter ? 2 : 8);
                Label(center, !configuration.PreferScreenCenter ? "Center preference: off" :
                    returning ? "Center: returning" : "Center: waiting for next UFO", returning ? 4 : 8);
            }
            if (motionTrails)
                MotionTrail(ship, frame.ShipVelocity, Math.Clamp(configuration.DangerHorizonFrames, 1f, 240f), 7);
            if (velocityArrows) VelocityArrow(ship, frame.ShipVelocity, 7);
            if (motionTrails || velocityArrows)
            {
                foreach (AiBody body in frame.Bodies)
                {
                    if (body.RemainingFrames <= 0f) continue;
                    bool ufo = body.Kind == AiTargetKind.SmallUfo || body.Kind == AiTargetKind.LargeUfo;
                    if (ufo && (body.Position.X < min.X || body.Position.X >= max.X)) continue;
                    int color = body.Kind == AiTargetKind.EnemyBullet ? 6 : 8;
                    if (velocityArrows) VelocityArrow(body.Position, body.Velocity, color);
                    if (!motionTrails) continue;
                    float duration = Math.Min(Math.Clamp(configuration.DangerHorizonFrames, 1f, 240f), body.RemainingFrames);
                    if (ufo && body.Velocity.X > 0f) duration = Math.Min(duration, (max.X - body.Position.X) / body.Velocity.X);
                    else if (ufo && body.Velocity.X < 0f) duration = Math.Min(duration, (min.X - body.Position.X) / body.Velocity.X);
                    MotionTrail(body.Position, body.Velocity, duration, color, ufo);
                }
            }
            if (dangerZones)
            {
                foreach (AiBodyDiagnostic prediction in diagnostics.NearbyBodies)
                {
                    AiBody body = prediction.Body;
                    int color = prediction.Risk >= configuration.EvadeThreshold ? 1 :
                        prediction.Risk >= configuration.EvadeExitThreshold ? 2 : 3;
                    Circle(body.Position, body.Radius + frame.ShipRadius + Math.Max(0f, configuration.CollisionMargin), color);
                }
            }
            if (escapeAlternatives)
            {
                for (int i = 0; i < diagnostics.EscapeAlternativeCount; i++)
                {
                    if (i == diagnostics.SelectedEscapeIndex) continue;
                    AiEscapeDiagnostic candidate = diagnostics.EscapeAlternatives[i];
                    Path(candidate.Path, float.IsFinite(candidate.FirstCollision) || candidate.Risk >= configuration.EvadeThreshold ? 1 : 2);
                }
                if (diagnostics.SelectedEscapeIndex >= 0 && diagnostics.SelectedEscapeIndex < diagnostics.EscapeAlternativeCount)
                    Path(diagnostics.EscapeAlternatives[diagnostics.SelectedEscapeIndex].Path, 3);
            }
            if (targetRankings)
            {
                for (int i = 0; i < diagnostics.TargetRankings.Count; i++)
                {
                    AiTargetDiagnostic target = diagnostics.TargetRankings[i];
                    bool selected = diagnostics.SelectedTargetId != null && ReferenceEquals(target.Body.Id, diagnostics.SelectedTargetId);
                    Label(target.Body.Position + new Vector2(18, 18),
                        string.Format(CultureInfo.InvariantCulture, "{0}#{1} {2}: {3:0.0}", selected ? "* " : "", i + 1, target.Body.Kind, target.Priority), selected ? 2 : 8);
                    if (selected) Circle(target.Body.Position, target.Body.Radius + 10, 2);
                }
            }
            if (emergencyStatus) EmergencyStatus(diagnostics, frame, configuration);
            if (desiredDirection && diagnostics.EscapePath.Count > 1)
            {
                for (int i = 1; i < diagnostics.EscapePath.Count; i++)
                    WrappedLine(diagnostics.EscapePath[i - 1], Shortest(diagnostics.EscapePath[i - 1], diagnostics.EscapePath[i]), 3);
            }
            else if (desiredDirection && diagnostics.State != AiState.Hyperspace)
            {
                double angle = diagnostics.DesiredHeadingDegrees * Math.PI / 180;
                WrappedLine(ship, new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * 180, 3);
            }

            if (targetTracking && diagnostics.TargetPosition.HasValue)
                Marker(diagnostics.TargetPosition.Value, 18, 2);
            if (bulletFiringLine && diagnostics.FiringPosition.HasValue && diagnostics.AimVector.HasValue)
                WrappedLine(diagnostics.FiringPosition.Value, diagnostics.AimVector.Value, 4);
            if (targetInterceptMotion && diagnostics.TargetPosition.HasValue && diagnostics.TargetDisplacement.HasValue)
            {
                Vector2 target = diagnostics.TargetPosition.Value;
                bool ufo = diagnostics.TargetKind == AiTargetKind.SmallUfo || diagnostics.TargetKind == AiTargetKind.LargeUfo;
                if (!ufo || (target.X >= min.X && target.X < max.X))
                {
                    if (!targetTracking) Marker(target, 18, 2);
                    Arrow(target, diagnostics.TargetDisplacement.Value, 2);
                }
            }
            if (bulletIntersections && diagnostics.InterceptionPoint.HasValue)
                Marker(diagnostics.InterceptionPoint.Value, 24, 4);
            if (threatIntersections)
            {
                for (int i = 0; i < Math.Min(32, diagnostics.Threats.Count); i++)
                    Marker(diagnostics.Threats[i].CollisionPoint, 15, 1);
            }

            if (transientMode)
            {
                while (lstPline.Count > used)
                {
                    int index = lstPline.Count - 1;
                    TransientManager.CurrentTransientManager.EraseTransient(lstPline[index], Viewports);
                    lstPline[index].Dispose();
                    lstPline.RemoveAt(index);
                }
                while (lstDBText.Count > labelsUsed)
                {
                    int index = lstDBText.Count - 1;
                    TransientManager.CurrentTransientManager.EraseTransient(lstDBText[index], Viewports);
                    lstDBText[index].Dispose();
                    lstDBText.RemoveAt(index);
                }
            }
        }

        internal static void Clear()
        {
            ClearTransientEntities();
            HideCachedEntities();
            used = labelsUsed = 0;
        }

        internal static void ClearForDocumentClose()
        {
            ClearTransientEntities();
            cachedGraphicsVisible = false;
            used = labelsUsed = 0;
        }

        private static void ClearTransientEntities()
        {
            foreach (Polyline line in lstPline)
            {
                TransientManager.CurrentTransientManager.EraseTransient(line, Viewports);
                line.Dispose();
            }
            lstPline.Clear();
            foreach (DBText label in lstDBText)
            {
                TransientManager.CurrentTransientManager.EraseTransient(label, Viewports);
                label.Dispose();
            }
            lstDBText.Clear();
        }

        private static void HideCachedEntities()
        {
            if (cacheTransaction != null)
            {
                HideCachedEntities(cacheTransaction);
                return;
            }
            if (!cachedGraphicsVisible || StaticRock.acDocument == null || StaticRock.acDrawing == null)
                return;

            using (DocumentLock documentLock = StaticRock.acDocument.LockDocument())
            using (Transaction transaction = StaticRock.acDrawing.TransactionManager.StartTransaction())
            {
                HideCachedEntities(transaction);
                transaction.Commit();
            }
        }

        private static void HideCachedEntities(Transaction transaction)
        {
            foreach (ObjectId id in cachedPolylines)
                HideCachedEntity(transaction, id);
            foreach (ObjectId id in cachedLabels)
                HideCachedEntity(transaction, id);
            cachedGraphicsVisible = false;
        }

        private static void HideCachedEntity(Transaction transaction, ObjectId id)
        {
            if (id.IsNull || !id.IsValid || id.IsErased || id.Database != StaticRock.acDrawing)
                return;
            Entity entity = transaction.GetObject(id, OpenMode.ForWrite, false) as Entity;
            if (entity != null && entity.Visible)
                entity.Visible = false;
        }

        private static Polyline GetCachedPolyline(int index)
        {
            if (cacheTransaction == null || cacheModelSpace == null)
                throw new InvalidOperationException("The cached AI overlay requires an active drawing transaction.");

            if (index < cachedPolylines.Count)
            {
                ObjectId id = cachedPolylines[index];
                if (!id.IsNull && id.IsValid && !id.IsErased && id.Database == cacheDatabase)
                    return (Polyline)cacheTransaction.GetObject(id, OpenMode.ForWrite);
            }

            Polyline line = new Polyline(2);
            line.SetDatabaseDefaults(cacheDatabase);
            cacheModelSpace.AppendEntity(line);
            cacheTransaction.AddNewlyCreatedDBObject(line, true);
            if (index < cachedPolylines.Count)
                cachedPolylines[index] = line.ObjectId;
            else
                cachedPolylines.Add(line.ObjectId);
            return line;
        }

        private static void SetSegment(Polyline line, Vector2 start, Vector2 end, int color)
        {
            Point2d first = new Point2d(start.X, start.Y);
            Point2d second = new Point2d(end.X, end.Y);
            while (line.NumberOfVertices > 2)
                line.RemoveVertexAt(line.NumberOfVertices - 1);
            if (line.NumberOfVertices > 0)
                line.SetPointAt(0, first);
            else
                line.AddVertexAt(0, first, 0, 0, 0);
            if (line.NumberOfVertices > 1)
                line.SetPointAt(1, second);
            else
                line.AddVertexAt(1, second, 0, 0, 0);
            line.ColorIndex = color;
        }

        private static DBText GetCachedLabel(int index)
        {
            if (cacheTransaction == null || cacheModelSpace == null)
                throw new InvalidOperationException("The cached AI overlay requires an active drawing transaction.");

            if (index < cachedLabels.Count)
            {
                ObjectId id = cachedLabels[index];
                if (!id.IsNull && id.IsValid && !id.IsErased && id.Database == cacheDatabase)
                    return (DBText)cacheTransaction.GetObject(id, OpenMode.ForWrite);
            }

            DBText label = new DBText();
            label.SetDatabaseDefaults(cacheDatabase);
            cacheModelSpace.AppendEntity(label);
            cacheTransaction.AddNewlyCreatedDBObject(label, true);
            if (index < cachedLabels.Count)
                cachedLabels[index] = label.ObjectId;
            else
                cachedLabels.Add(label.ObjectId);
            return label;
        }

        private static void HideUnusedCachedEntities()
        {
            for (int i = used; i < cachedPolylines.Count; i++)
                HideCachedEntity(cacheTransaction, cachedPolylines[i]);
            for (int i = labelsUsed; i < cachedLabels.Count; i++)
                HideCachedEntity(cacheTransaction, cachedLabels[i]);
            cachedGraphicsVisible = used > 0 || labelsUsed > 0;
        }

        private static void Path(List<Vector2> points, int color)
        {
            for (int i = 1; i < points.Count; i++)
                WrappedLine(points[i - 1], Shortest(points[i - 1], points[i]), color);
        }

        private static void VelocityArrow(Vector2 position, Vector2 velocity, int color)
        {
            float speed = velocity.Length();
            if (!float.IsFinite(speed) || speed <= 0.0001f) return;
            Arrow(position, velocity * 10f, color);
        }

        private static void Arrow(Vector2 position, Vector2 delta, int color)
        {
            float length = delta.Length();
            if (!float.IsFinite(length) || length <= 0.0001f) return;
            WrappedLine(position, delta, color);
            Vector2 direction = delta / length, normal = new Vector2(-direction.Y, direction.X);
            float head = Math.Min(18f, length * 0.3f);
            WrappedLine(position + delta, (-direction + normal * 0.5f) * head, color);
            WrappedLine(position + delta, (-direction - normal * 0.5f) * head, color);
        }

        private static void EmergencyStatus(AiDiagnostics diagnostics, AiFrame frame, AiConfiguration configuration)
        {
            string cooldown = (frame.HyperspaceCooldownMilliseconds / 1000f).ToString("0.000", CultureInfo.InvariantCulture) + "s";
            string shield = !configuration.EnableShield ? "disabled" : !frame.HyperspaceAvailable ? "cooldown " + cooldown :
                diagnostics.ShieldActive ? "active" : "ready";
            bool aiDelay = diagnostics.HyperspaceCooldownFrames > 0;
            string hyperspace = !configuration.EnableHyperspace ? "disabled" : !frame.HyperspaceAvailable ? "cooldown " + cooldown : aiDelay ? "waiting" : "ready";
            if (configuration.EnableHyperspace && aiDelay)
                hyperspace += " | AI delay: " + diagnostics.HyperspaceCooldownFrames.ToString(CultureInfo.InvariantCulture) + " updates";
            float height = TextHeight;
            Label(new Vector2(min.X + height, min.Y + height * 2.5f), "Shield: " + shield,
                !configuration.EnableShield ? 8 : frame.HyperspaceAvailable ? 3 : 1);
            Label(new Vector2(min.X + height, min.Y + height), "Hyperspace: " + hyperspace,
                !configuration.EnableHyperspace ? 8 : !frame.HyperspaceAvailable ? 1 : aiDelay ? 2 : 3);
        }

        private static float TextHeight => Math.Max(8f, Math.Min(max.X - min.X, max.Y - min.Y) * 0.012f);

        private static void Label(Vector2 position, string text, int color)
        {
            if (!transientMode)
            {
                DBText cached = GetCachedLabel(labelsUsed++);
                cached.Position = new Point3d(Wrap(position.X, min.X, max.X - min.X), Wrap(position.Y, min.Y, max.Y - min.Y), 0);
                cached.Height = TextHeight;
                cached.TextString = text;
                cached.ColorIndex = color;
                cached.Visible = true;
                return;
            }

            DBText label;
            if (labelsUsed < lstDBText.Count)
            {
                label = lstDBText[labelsUsed];
                TransientManager.CurrentTransientManager.EraseTransient(label, Viewports);
            }
            else
            {
                label = new DBText();
                lstDBText.Add(label);
            }
            labelsUsed++;
            label.Position = new Point3d(Wrap(position.X, min.X, max.X - min.X), Wrap(position.Y, min.Y, max.Y - min.Y), 0);
            label.Height = TextHeight;
            label.TextString = text;
            label.ColorIndex = color;
            TransientManager.CurrentTransientManager.AddTransient(label, TransientDrawingMode.DirectShortTerm, 128, Viewports);
        }

        private static void Circle(Vector2 center, float radius, int color)
        {
            if (!float.IsFinite(radius) || radius <= 0f) return;
            const int segments = 24;
            Vector2 previous = center + new Vector2(radius, 0);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * (2f * (float)Math.PI / segments);
                Vector2 next = center + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * radius;
                WrappedLine(previous, next - previous, color);
                previous = next;
            }
        }

        private static void MotionTrail(Vector2 start, Vector2 velocity, float frames, int color, bool exitsHorizontally = false)
        {
            if (!float.IsFinite(frames) || frames <= 0f || !float.IsFinite(velocity.X) || !float.IsFinite(velocity.Y)) return;
            Vector2 displacement = velocity * frames;
            WrappedLine(start, displacement, color);
            Vector2 end = start + displacement;
            if (!exitsHorizontally || (end.X > min.X + 0.001f && end.X < max.X - 0.001f))
                Marker(end, 6, color);
        }

        private static void Marker(Vector2 point, float size, int color)
        {
            WrappedLine(point - new Vector2(size, 0), new Vector2(size * 2, 0), color);
            WrappedLine(point - new Vector2(0, size), new Vector2(0, size * 2), color);
        }

        private static Vector2 Shortest(Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start, size = max - min;
            if (delta.X > size.X / 2) delta.X -= size.X;
            if (delta.X < -size.X / 2) delta.X += size.X;
            if (delta.Y > size.Y / 2) delta.Y -= size.Y;
            if (delta.Y < -size.Y / 2) delta.Y += size.Y;
            return delta;
        }

        private static void WrappedLine(Vector2 start, Vector2 delta, int color)
        {
            Vector2 size = max - min;
            start = new Vector2(Wrap(start.X, min.X, size.X), Wrap(start.Y, min.Y, size.Y));
            while (delta.LengthSquared() > 0.0001f)
            {
                float tx = delta.X > 0 ? (max.X - start.X) / delta.X : delta.X < 0 ? (min.X - start.X) / delta.X : float.PositiveInfinity;
                float ty = delta.Y > 0 ? (max.Y - start.Y) / delta.Y : delta.Y < 0 ? (min.Y - start.Y) / delta.Y : float.PositiveInfinity;
                float fraction = Math.Min(1, Math.Min(tx, ty));
                Vector2 end = start + delta * fraction;
                if (fraction > 0.00001f) Segment(start, end, color);
                if (fraction >= 1) break;
                delta *= 1 - fraction;
                start = end;
                if (tx <= ty) start.X = delta.X > 0 ? min.X : max.X;
                if (ty <= tx) start.Y = delta.Y > 0 ? min.Y : max.Y;
            }
        }

        private static float Wrap(float value, float min, float size)
        {
            float offset = (value - min) % size;
            return min + (offset < 0 ? offset + size : offset);
        }

        private static void Segment(Vector2 start, Vector2 end, int color)
        {
            if (!transientMode)
            {
                Polyline cached = GetCachedPolyline(used++);
                SetSegment(cached, start, end, color);
                cached.Visible = true;
                return;
            }

            Polyline line;
            if (used < lstPline.Count)
            {
                line = lstPline[used];
                TransientManager.CurrentTransientManager.EraseTransient(line, Viewports);
                line.SetPointAt(0, new Point2d(start.X, start.Y));
                line.SetPointAt(1, new Point2d(end.X, end.Y));
                line.ColorIndex = color;
            }
            else
            {
                line = new Polyline(2);
                line.AddVertexAt(0, new Point2d(start.X, start.Y), 0, 0, 0);
                line.AddVertexAt(1, new Point2d(end.X, end.Y), 0, 0, 0);
                line.ColorIndex = color;
                lstPline.Add(line);
            }
            used++;
            TransientManager.CurrentTransientManager.AddTransient(line, TransientDrawingMode.DirectShortTerm, 128, Viewports);
        }
    }
}
