using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameLoop.Collision;
using AutoRoids.GameLoop.Fire;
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

            if (acDoc != null)
            {
                Database acDb = acDoc.Database;

                using (Transaction acTrans = acDb.TransactionManager.StartTransaction())
                {
                    using (DocumentLock @lock = acDoc.LockDocument())
                    {
                        BlockTable acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead) as BlockTable;

                        ResetCacheCounter();

                        clsUpdateRock clsUpdateRock = new clsUpdateRock();
                        clsBlockDisplayCache displayCache = clsBlockDisplayCache.BeginFrame(acDb);

                        if (intElapsed >= intIdleDelay)
                        {
                            clsFireBullets clsFireBullets = new clsFireBullets();

                            clsFireCollision clsFireCollision = new clsFireCollision();

                            clsUpdateRock.UpdateRockPosition();

                            if (!StaticRock.engineShip.bolExplode)
                            {
                                clsUpdateShip clsUpdateShip = new clsUpdateShip();
                                List<enumDirection> lstDirection = clsUpdateShip.UpdateShipPosition();
                                clsFireBullets.FireBullet(lstDirection);

                                if (!lstDirection.Contains(enumDirection.Shield))
                                {
                                    if (clsFireCollision.ShipCollision(acTrans, acDb, acBlkTbl))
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

                            clsFireCollision.FireCollision(acTrans, acDb, acBlkTbl);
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
                        displayCache.CommitFrame();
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
        private void ResetCacheCounter()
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