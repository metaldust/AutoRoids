using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameLoop.Collision;
using AutoRoids.GameLoop.Fire;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoRoids.Engine.EngineUpdate
{
    // Master per-frame orchestrator for gameplay simulation and drawing updates.
    // Handles timing gates, transaction scope, subsystem ordering, and perf counters.
    internal class clsUpdateLoop
    {
        private const double dblUpdateScreenIntervalMs = 16.0;

        // Snapshot payload returned to UI for frame/per-stage telemetry display.
        internal struct GameLoopPerfSnapshot
        {
            internal long TotalFrames;
            internal long UpdatedFrames;
            internal long SkippedFrames;
            internal double UpdatedTotalMs;
            internal double SkippedTotalMs;
            internal double AvgUpdatedMs;
            internal double AvgSkippedMs;
            internal double AvgRockUpdateMs;
            internal double AvgBounceMs;
            internal double AvgShipMs;
            internal double AvgBulletMoveMs;
            internal double AvgFireCollisionMs;
            internal double AvgGraphicsMs;
            internal double AvgCommitMs;
            internal double AvgUpdateScreenMs;
        }

        private readonly clsUpdateRock _clsUpdateRock = new clsUpdateRock();
        private readonly clsFireBullets _clsFireBullets = new clsFireBullets();
        private readonly clsFireCollision _clsFireCollision = new clsFireCollision();
        private readonly clsUpdateShip _clsUpdateShip = new clsUpdateShip();
        private readonly clsExplodeShip _clsExplodeShip = new clsExplodeShip();

        private static long _totalFrames;
        private static long _updatedFrames;
        private static long _skippedFrames;
        private static long _updatedTicks;
        private static long _skippedTicks;
        private static long _rockUpdateTicks;
        private static long _bounceTicks;
        private static long _shipTicks;
        private static long _bulletMoveTicks;
        private static long _fireCollisionTicks;
        private static long _graphicsTicks;
        private static long _commitTicks;
        private static long _updateScreenTicks;
        private static long _lastUpdateScreenTicks;

        // Resets all aggregated performance counters.
        internal static void ResetPerfCounters()
        {
            Interlocked.Exchange(ref _totalFrames, 0);
            Interlocked.Exchange(ref _updatedFrames, 0);
            Interlocked.Exchange(ref _skippedFrames, 0);
            Interlocked.Exchange(ref _updatedTicks, 0);
            Interlocked.Exchange(ref _skippedTicks, 0);
            Interlocked.Exchange(ref _rockUpdateTicks, 0);
            Interlocked.Exchange(ref _bounceTicks, 0);
            Interlocked.Exchange(ref _shipTicks, 0);
            Interlocked.Exchange(ref _bulletMoveTicks, 0);
            Interlocked.Exchange(ref _fireCollisionTicks, 0);
            Interlocked.Exchange(ref _graphicsTicks, 0);
            Interlocked.Exchange(ref _commitTicks, 0);
            Interlocked.Exchange(ref _updateScreenTicks, 0);
            Interlocked.Exchange(ref _lastUpdateScreenTicks, 0);
        }

        // Returns thread-safe performance averages for the last sampling window.
        internal static GameLoopPerfSnapshot GetPerfSnapshot()
        {
            long totalFrames = Interlocked.Read(ref _totalFrames);
            long updatedFrames = Interlocked.Read(ref _updatedFrames);
            long skippedFrames = Interlocked.Read(ref _skippedFrames);
            long updatedTicks = Interlocked.Read(ref _updatedTicks);
            long skippedTicks = Interlocked.Read(ref _skippedTicks);
            long rockUpdateTicks = Interlocked.Read(ref _rockUpdateTicks);
            long bounceTicks = Interlocked.Read(ref _bounceTicks);
            long shipTicks = Interlocked.Read(ref _shipTicks);
            long bulletMoveTicks = Interlocked.Read(ref _bulletMoveTicks);
            long fireCollisionTicks = Interlocked.Read(ref _fireCollisionTicks);
            long graphicsTicks = Interlocked.Read(ref _graphicsTicks);
            long commitTicks = Interlocked.Read(ref _commitTicks);
            long updateScreenTicks = Interlocked.Read(ref _updateScreenTicks);

            double tickToMs = 1000.0 / Stopwatch.Frequency;
            double updatedTotalMs = updatedTicks * tickToMs;
            double skippedTotalMs = skippedTicks * tickToMs;

            return new GameLoopPerfSnapshot
            {
                TotalFrames = totalFrames,
                UpdatedFrames = updatedFrames,
                SkippedFrames = skippedFrames,
                UpdatedTotalMs = updatedTotalMs,
                SkippedTotalMs = skippedTotalMs,
                AvgUpdatedMs = updatedFrames > 0 ? (updatedTotalMs / updatedFrames) : 0.0,
                AvgSkippedMs = skippedFrames > 0 ? (skippedTotalMs / skippedFrames) : 0.0,
                AvgRockUpdateMs = updatedFrames > 0 ? ((rockUpdateTicks * tickToMs) / updatedFrames) : 0.0,
                AvgBounceMs = updatedFrames > 0 ? ((bounceTicks * tickToMs) / updatedFrames) : 0.0,
                AvgShipMs = updatedFrames > 0 ? ((shipTicks * tickToMs) / updatedFrames) : 0.0,
                AvgBulletMoveMs = updatedFrames > 0 ? ((bulletMoveTicks * tickToMs) / updatedFrames) : 0.0,
                AvgFireCollisionMs = updatedFrames > 0 ? ((fireCollisionTicks * tickToMs) / updatedFrames) : 0.0,
                AvgGraphicsMs = updatedFrames > 0 ? ((graphicsTicks * tickToMs) / updatedFrames) : 0.0,
                AvgCommitMs = updatedFrames > 0 ? ((commitTicks * tickToMs) / updatedFrames) : 0.0,
                AvgUpdateScreenMs = updatedFrames > 0 ? ((updateScreenTicks * tickToMs) / updatedFrames) : 0.0
            };
        }

        // Records a frame that was skipped due to idle-delay or invalid doc context.
        private static void RecordSkippedFrame(long startTicks)
        {
            long elapsedTicks = Stopwatch.GetTimestamp() - startTicks;
            Interlocked.Increment(ref _totalFrames);
            Interlocked.Increment(ref _skippedFrames);
            Interlocked.Add(ref _skippedTicks, elapsedTicks);
        }

        // Records a frame that executed full update logic.
        private static void RecordUpdatedFrame(long startTicks)
        {
            long elapsedTicks = Stopwatch.GetTimestamp() - startTicks;
            Interlocked.Increment(ref _totalFrames);
            Interlocked.Increment(ref _updatedFrames);
            Interlocked.Add(ref _updatedTicks, elapsedTicks);
        }

        // Executes one game-loop frame.
        // Order is important: simulation, collision, bullet movement, graphics, commit.
        internal void GameLoop(int intElapsed, int intIdleDelay)
        {
            long startTicks = Stopwatch.GetTimestamp();
            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            if (acDoc == null || intElapsed < intIdleDelay)
            {
                RecordSkippedFrame(startTicks);
                return;
            }

            Database acDb = acDoc.Database;
            long stageTicks;

            using (Transaction acTrans = acDb.TransactionManager.StartTransaction())
            {
                using (DocumentLock @lock = acDoc.LockDocument())
                {
                    BlockTable acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead) as BlockTable;

                    ResetCacheCounter(acTrans);

                    stageTicks = Stopwatch.GetTimestamp();
                    _clsUpdateRock.UpdateRockDataFrame();
                    Interlocked.Add(ref _rockUpdateTicks, Stopwatch.GetTimestamp() - stageTicks);

                    stageTicks = Stopwatch.GetTimestamp();
                    bool bolHasMine = false;
                    bool bolHasSolid = false;

                    if (StaticRock.lstEngineRock != null)
                    {
                        for (int i = 0; i < StaticRock.lstEngineRock.Count; i++)
                        {
                            var rock = StaticRock.lstEngineRock[i];
                            if (rock == null || rock.bolExploded)
                                continue;

                            if (rock.enumType == enumType.Mine)
                                bolHasMine = true;
                            else if (rock.enumType == enumType.Solid)
                                bolHasSolid = true;

                            if (bolHasMine && bolHasSolid)
                                break;
                        }
                    }

                    bool bolNeedsRockPairCollision = StaticRock.bolRockSolidBounce ||
                                                     StaticRock.bolMineCollision ||
                                                     StaticRock.bolMineExplodeBase ||
                                                     (bolHasMine && bolHasSolid);

                    if (!bolNeedsRockPairCollision)
                    {
                        _clsFireCollision.ClearSoftContacts();
                        _clsFireCollision.DrawCellDebugIfEnabled();
                    }
                    else
                        _clsFireCollision.BounceRockSolidCollision(acTrans, acDb, acBlkTbl);
                    Interlocked.Add(ref _bounceTicks, Stopwatch.GetTimestamp() - stageTicks);

                    stageTicks = Stopwatch.GetTimestamp();
                    if (!StaticRock.engineShip.bolExplode)
                    {
                        List<enumDirection> lstDirection = _clsUpdateShip.MoveShip();
                        _clsFireBullets.FireBullet(lstDirection);

                        if (!lstDirection.Contains(enumDirection.Shield))
                        {
                            if (_clsFireCollision.ShipCollision(acTrans, acDb, acBlkTbl))
                                StaticRock.engineShip.bolExplode = true;
                        }
                    }
                    else
                    {
                        // Transaction to Update Player Block
                        _clsExplodeShip.ExplodeShip(acTrans);
                    }
                    Interlocked.Add(ref _shipTicks, Stopwatch.GetTimestamp() - stageTicks);

                    stageTicks = Stopwatch.GetTimestamp();
                    _clsFireBullets.OffsetBullets();
                    _clsFireBullets.WrapBullet();
                    Interlocked.Add(ref _bulletMoveTicks, Stopwatch.GetTimestamp() - stageTicks);

                    stageTicks = Stopwatch.GetTimestamp();
                    _clsFireCollision.FireCollision(acTrans, acDb, acBlkTbl);
                    _clsFireCollision.OffsetExplode();
                    Interlocked.Add(ref _fireCollisionTicks, Stopwatch.GetTimestamp() - stageTicks);

                    stageTicks = Stopwatch.GetTimestamp();
                    _clsUpdateRock.UpdateGraphics(acTrans, acDb, acBlkTbl);
                    Interlocked.Add(ref _graphicsTicks, Stopwatch.GetTimestamp() - stageTicks);

                    stageTicks = Stopwatch.GetTimestamp();
                    acTrans.Commit();
                    Interlocked.Add(ref _commitTicks, Stopwatch.GetTimestamp() - stageTicks);
                }
            }

            stageTicks = Stopwatch.GetTimestamp();
            long lastUpdateScreenTicks = Interlocked.Read(ref _lastUpdateScreenTicks);
            long minUpdateScreenTicks = (long)(Stopwatch.Frequency * (dblUpdateScreenIntervalMs / 1000.0));

            if (lastUpdateScreenTicks == 0 || (stageTicks - lastUpdateScreenTicks) >= minUpdateScreenTicks)
            {
                Autodesk.AutoCAD.ApplicationServices.Application.UpdateScreen();
                long endUpdateScreenTicks = Stopwatch.GetTimestamp();
                Interlocked.Exchange(ref _lastUpdateScreenTicks, endUpdateScreenTicks);
                Interlocked.Add(ref _updateScreenTicks, endUpdateScreenTicks - stageTicks);
            }

            RecordUpdatedFrame(startTicks);
        }

        // Resets per-frame cache cursors and transient line/debris containers.
        private void ResetCacheCounter(Transaction acTrans)
        {
            if (StaticRock.lstShipDebris == null)
                StaticRock.lstShipDebris = new List<EngineShipDebris>();
            else
                StaticRock.lstShipDebris.Clear();

            clsCacheGetDebris.intPolyline = 0;

            if (StaticRock.lstBoundingBox == null)
                StaticRock.lstBoundingBox = new List<EngineBoundingBox>();
            else
                StaticRock.lstBoundingBox.Clear();

            if (StaticRock.lstMineDirectionDebug == null)
                StaticRock.lstMineDirectionDebug = new List<EngineBoundingBox>();
            else
                StaticRock.lstMineDirectionDebug.Clear();

            if (StaticRock.lstMineBlockedDebug == null)
                StaticRock.lstMineBlockedDebug = new List<EngineBoundingBox>();
            else
                StaticRock.lstMineBlockedDebug.Clear();

            clsCacheGetBoundingBox.intPolyline = 0;

            clsCacheGetPoint.intPoint = 0;
            clsCacheGetBullet.intBlkRef = 0;
            clsCacheGetExplode.intBlkRef = 0;
        }
    }
}