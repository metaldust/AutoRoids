using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.AI;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.UFO;
using AutoRoids.GameLoop.Collision;
using AutoRoids.GameLoop.Fire;
using AutoRoids.GameLoop.Movement;
using AutoRoids.Sound;
using System;
using System.Collections.Generic;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoRoids.Engine.EngineUpdate
{
    internal class clsUpdateLoop
    {
        // Runs one timed update cycle for movement, firing, collisions, and graphics.
        internal void GameLoop(int intElapsed, int intIdleDelay)
        {
            if (intElapsed < intIdleDelay)
                return;

            Document acDoc = Application.DocumentManager.MdiActiveDocument;

            if (acDoc != null && StaticRock.acDocument != null &&
                !string.Equals(acDoc.Name, StaticRock.acDocument.Name, StringComparison.OrdinalIgnoreCase))
                return;

            if (acDoc != null)
            {
                Database acDb = acDoc.Database;

                using (Transaction acTrans = acDb.TransactionManager.StartTransaction())
                using (clsCacheTransactionScope cacheScope = new clsCacheTransactionScope(acDb, acTrans))
                using (clsCacheGetRock.TransactionScope rockPool = new clsCacheGetRock.TransactionScope(acDb, acTrans))
                {
                    using (DocumentLock @lock = acDoc.LockDocument())
                    {
                        BlockTable acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead) as BlockTable;

                        clsUpdateLoop.ResetCacheCounter();
                        clsGameGraphicsBackend.BeginFrame(acTrans, acDb);
                        clsGameGraphicsBackend.TrackGameEntities();

                        clsUpdateRock clsUpdateRock = new clsUpdateRock();
                        clsBlockDisplayCache displayCache = clsBlockDisplayCache.BeginFrame(acDb);
                        using clsBlockDisplayCache.FrameGuard displayFrame = new clsBlockDisplayCache.FrameGuard(displayCache);
                        long score = StaticRock.engineScore.score;
                        long initialLives = StaticRock.engineScore.lives;
                        List<ObjectId> scoreDigits = null;
                        List<ObjectId> overflowDigits = null;
                        List<BlockReference> bonusLives = new List<BlockReference>();
                        long extraLives = 0;
                        bool lostLife = false;
                        bool thrustActive = false;
                        bool shieldActive = false;

                        if (intElapsed >= intIdleDelay)
                        {
                            clsFireBullets clsFireBullets = new clsFireBullets();

                            clsFireCollision fireCollision = new clsFireCollision();

                            clsUpdateRock.UpdateRockPosition();
                            // Fragments created later in the frame have no movement to sweep.
                            int movedRockCount = StaticRock.lstEngineRock.Count;

                            if (!StaticRock.engineShip.bolExplode)
                            {
                                clsUpdateShip clsUpdateShip = new clsUpdateShip();
                                List<enumDirection> lstDirection = clsUpdateShip.UpdateShipPosition();
                                thrustActive = lstDirection.Contains(enumDirection.Up);
                                shieldActive = lstDirection.Contains(enumDirection.Shield);
                                clsFireBullets.FireBullet(lstDirection);

                                if (!shieldActive)
                                {
                                    if (fireCollision.ShipCollision(acTrans, acDb, acBlkTbl))
                                        StaticRock.engineShip.bolExplode = true;
                                }
                            }
                            else
                            {
                                if (AsteroidsAIController.Enabled)
                                    AsteroidsAIController.Reset();
                                // Transaction to Update Player Block
                                clsExplodeShip clsExplodeShip = new clsExplodeShip();
                                lostLife = clsExplodeShip.ExplodeShip(acTrans);
                                if (lostLife)
                                {
                                    EngineShip ship = StaticRock.engineShip;
                                    var oldOrigin = ship.ptBlockOrigin;
                                    var oldGeometry = ship.lstLstMatrix3dShip;
                                    int oldExplode = ship.intExplode;
                                    double oldAngle = clsMoveShip.dblLocalAngle;
                                    double oldAccelerationAngle = clsMoveShip.dblAccelerationAngle;
                                    double oldVelocity = clsMoveShip.dblVelocity;
                                    clsCacheTransactionScope.Enlist(acDb, acTrans, null, () =>
                                    {
                                        ship.ptBlockOrigin = oldOrigin;
                                        ship.lstLstMatrix3dShip = oldGeometry;
                                        ship.bolExplode = true;
                                        ship.intExplode = oldExplode;
                                        clsMoveShip.dblLocalAngle = oldAngle;
                                        clsMoveShip.dblAccelerationAngle = oldAccelerationAngle;
                                        clsMoveShip.dblVelocity = oldVelocity;
                                    });
                                    ship.ptBlockOrigin = new Autodesk.AutoCAD.Geometry.Point2d();
                                    ship.bolExplode = false;
                                    ship.intExplode = 0;
                                    clsMoveShip.dblLocalAngle = 0.0;
                                    clsMoveShip.dblAccelerationAngle = 0.0;
                                    clsMoveShip.dblVelocity = 0.0;
                                }
                            }

                            clsFireBullets.OffsetBullets();
                            clsFireBullets.WrapBullet();

                            clsUpdateUFO.Update(acTrans, acDb, acBlkTbl);
                            long points = clsUpdateUFO.CheckCollisions(acTrans, acDb, acBlkTbl, shieldActive, movedRockCount);
                            clsUpdateUFO.FinishFrame(acTrans, acDb);
                            points = checked(points + fireCollision.FireCollision(acTrans, acDb, acBlkTbl));
                            if (points > 0)
                            {
                                score = checked(score + points);
                                scoreDigits = clsUpdateScore.DrawScore(acTrans, acDb, score,
                                                                       StaticRock.engineScore.scoreDigits,
                                                                       StaticRock.engineScore.displayScale);
                                extraLives = clsUpdateScore.GetExtraLives(StaticRock.engineScore.score, score,
                                                                            StaticRock.engineScore.extraLifeScore);
                                int displayedBonusLives = StaticRock.engineScore.GetDisplayedBonusLives(extraLives, lostLife);
                                int displayedLives = StaticRock.engineScore.lstBlkRefShip.Count -
                                    (lostLife && initialLives <= StaticRock.intMaxDisplayedShips ? 1 : 0);
                                clsUpdatePlayer player = new clsUpdatePlayer();
                                for (int i = 0; i < displayedBonusLives; i++)
                                {
                                    int index = checked(displayedLives + bonusLives.Count);
                                    bonusLives.Add(player.AddPlayer(acTrans, acDb, acBlkTbl, index,
                                                                    StaticRock.engineScore.displayScale));
                                }
                            }
                            clsFireCollision.OffsetExplode();

                            // Engine Objects (Debug)
                            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;
                            List<EngineBullet> lstBullets = StaticRock.lstBullets;
                            List<EngineExplode> lstExplode = StaticRock.lstExplode;
                            EngineShip EngineShip = StaticRock.engineShip;

                            SetBoundingBox(acTrans, acDb);

                            clsUpdateRock.UpdateGraphics(acTrans, acDb, acBlkTbl, displayCache);
                        }

                        long totalLives = checked(initialLives - (lostLife ? 1 : 0) + extraLives);
                        if (totalLives != initialLives)
                        {
                            long overflow = Math.Max(0, totalLives - StaticRock.intMaxDisplayedShips);
                            int visibleIcons = checked(StaticRock.engineScore.lstBlkRefShip.Count + bonusLives.Count -
                                (lostLife && initialLives <= StaticRock.intMaxDisplayedShips ? 1 : 0));
                            overflowDigits = clsLifeOverflowDisplay.Draw(acTrans, acDb, overflow, visibleIcons,
                                StaticRock.engineScore.displayScale, StaticRock.engineScore.overflowDigits);
                        }

                        clsGameGraphicsBackend.TrackGameEntities();
                        if (scoreDigits != null)
                            foreach (ObjectId id in scoreDigits)
                                clsGameGraphicsBackend.Track(id);
                        if (overflowDigits != null)
                            foreach (ObjectId id in overflowDigits)
                                clsGameGraphicsBackend.Track(id);
                        foreach (BlockReference lifeIcon in bonusLives)
                            clsGameGraphicsBackend.Track(lifeIcon.ObjectId);
                        acTrans.Commit();
                        cacheScope.Commit();
                        rockPool.Commit();
                        if (overflowDigits != null)
                            StaticRock.engineScore.overflowDigits = overflowDigits;
                        if (lostLife && initialLives <= StaticRock.intMaxDisplayedShips)
                            StaticRock.engineScore.lstBlkRefShip.RemoveAt(StaticRock.engineScore.lstBlkRefShip.Count - 1);
                        StaticRock.engineScore.lives = totalLives;
                        if (scoreDigits != null)
                        {
                            StaticRock.engineScore.score = score;
                            StaticRock.engineScore.scoreDigits = scoreDigits;
                            StaticRock.engineScore.lstBlkRefShip.AddRange(bonusLives);
                        }
                        if (lostLife || extraLives > 0)
                            StaticRock.engineScore.bolReset = totalLives == 0;
                        displayCache.CommitFrame();
                        displayFrame.Complete();
                        AsteroidsAIController.DrawOverlay();
                        if (OperatingSystem.IsWindows())
                        {
                            if (extraLives > 0)
                                clsSound.PlayExtraLife();
                            clsSound.SetThrustActive(thrustActive && !StaticRock.engineShip.bolExplode);
                            clsShieldSound.SetShieldActive(shieldActive && !StaticRock.engineShip.bolExplode);
                            clsUFOSound.SetUFOActive(clsUpdateUFO.IsActive, clsUpdateUFO.IsSmall);
                        }
                    }
                }

                clsGameGraphicsBackend.RenderFrame(acDb);
                Autodesk.AutoCAD.ApplicationServices.Application.UpdateScreen();
            }
        }

        // Shows or hides cached collision bounding-box graphics.
        private void SetBoundingBox(Transaction acTrans, Database acDb)
        {
            if (!StaticRock.bolBoundingBox)
            {
                clsCacheGetBoundingBox clsCacheGetBoundingBox = new clsCacheGetBoundingBox();
                clsCacheGetBoundingBox.HideBoundingBox(acTrans, acDb);
            }
            else
            {
                clsGetBoundingBox clsGetBoundingBox = new clsGetBoundingBox();
                clsGetBoundingBox.DrawingBoundingBox(acTrans, acDb);
            }
        }

        // Resets debris and block-display caches at the start of a frame.
        private static void ResetCacheCounter()
        {
            if (StaticRock.lstShipDebris == null)
                StaticRock.lstShipDebris = new List<EngineShipDebris>();
            else
                StaticRock.lstShipDebris.Clear();

            clsCacheGetDebris._intPolyline = 0;

            if (StaticRock.lstBoundingBox == null)
                StaticRock.lstBoundingBox = new List<EngineBoundingBox>();
            else
                StaticRock.lstBoundingBox.Clear();

            clsCacheGetBoundingBox._intPolyline = 0;

            clsCacheGetPoint._intPoint = 0;
            clsCacheGetBullet._intBlkRef = 0;
            clsCacheGetExplode._intBlkRef = 0;
        }
    }
}