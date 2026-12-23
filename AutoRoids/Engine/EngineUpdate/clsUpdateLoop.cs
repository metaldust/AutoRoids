using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.UFO;
using AutoRoids.GameLoop.Collision;
using AutoRoids.GameLoop.Fire;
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
                {
                    using (DocumentLock @lock = acDoc.LockDocument())
                    {
                        BlockTable acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead) as BlockTable;

                        clsUpdateLoop.ResetCacheCounter();

                        clsUpdateRock clsUpdateRock = new clsUpdateRock();
                        clsBlockDisplayCache displayCache = clsBlockDisplayCache.BeginFrame(acDb);
                        long score = StaticRock.engineScore.score;
                        List<ObjectId> scoreDigits = null;
                        List<BlockReference> bonusLives = new List<BlockReference>();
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
                                // Transaction to Update Player Block
                                clsExplodeShip clsExplodeShip = new clsExplodeShip();
                                clsExplodeShip.ExplodeShip(acTrans);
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
                                long extraLives = clsUpdateScore.GetExtraLives(StaticRock.engineScore.score, score);
                                clsUpdatePlayer player = new clsUpdatePlayer();
                                for (long i = 0; i < extraLives; i++)
                                {
                                    int index = checked(StaticRock.engineScore.lstBlkRefShip.Count + bonusLives.Count);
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

                        acTrans.Commit();
                        if (scoreDigits != null)
                        {
                            StaticRock.engineScore.score = score;
                            StaticRock.engineScore.scoreDigits = scoreDigits;
                            StaticRock.engineScore.lstBlkRefShip.AddRange(bonusLives);
                            if (bonusLives.Count > 0)
                                StaticRock.engineScore.bolReset = false;
                        }
                        displayCache.CommitFrame();
                        if (OperatingSystem.IsWindows())
                        {
                            if (bonusLives.Count > 0)
                                clsSound.PlayExtraLife();
                            clsSound.SetThrustActive(thrustActive && !StaticRock.engineShip.bolExplode);
                            clsShieldSound.SetShieldActive(shieldActive && !StaticRock.engineShip.bolExplode);
                            clsUFOSound.SetUFOActive(clsUpdateUFO.IsActive, clsUpdateUFO.IsSmall);
                        }
                    }
                }

                Autodesk.AutoCAD.ApplicationServices.Application.UpdateScreen();
            }
        }

        // Shows or hides cached collision bounding-box graphics.
        private void SetBoundingBox(Transaction acTrans, Database acDb)
        {
            if (!StaticRock.bolBoundingBox)
            {
                clsCacheGetBoundingBox clsCacheGetBoundingBox = new clsCacheGetBoundingBox();
                clsCacheGetBoundingBox.HideBoundingBox(acTrans);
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

            clsCacheGetDebris.intPolyline = 0;

            if (StaticRock.lstBoundingBox == null)
                StaticRock.lstBoundingBox = new List<EngineBoundingBox>();
            else
                StaticRock.lstBoundingBox.Clear();

            clsCacheGetBoundingBox.intPolyline = 0;

            clsCacheGetPoint.intPoint = 0;
            clsCacheGetBullet.intBlkRef = 0;
            clsCacheGetExplode.intBlkRef = 0;
        }
    }
}