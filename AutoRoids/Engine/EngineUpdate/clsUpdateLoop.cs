using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.Common.Enum;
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
        private readonly clsUpdateRock _clsUpdateRock = new clsUpdateRock();
        private readonly clsFireBullets _clsFireBullets = new clsFireBullets();
        private readonly clsFireCollision _clsFireCollision = new clsFireCollision();
        private readonly clsUpdateShip _clsUpdateShip = new clsUpdateShip();
        private readonly clsExplodeShip _clsExplodeShip = new clsExplodeShip();

        internal void GameLoop(int intElapsed, int intIdleDelay)
        {
            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            bool bolUpdated = false;

            if (acDoc != null)
            {
                Database acDb = acDoc.Database;

                using (Transaction acTrans = acDb.TransactionManager.StartTransaction())
                {
                    using (DocumentLock @lock = acDoc.LockDocument())
                    {
                        BlockTable acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead) as BlockTable;

                        ResetCacheCounter(acTrans);

                        if (intElapsed >= intIdleDelay)
                        {
                            bolUpdated = true;
                            _clsUpdateRock.UpdateRockDataFrame();

                            if (StaticRock.bolRockSolidBounce)
                                _clsFireCollision.BounceRockSolidCollision();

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

                            _clsFireBullets.OffsetBullets();
                            _clsFireBullets.WrapBullet();

                            _clsFireCollision.FireCollision(acTrans, acDb, acBlkTbl);
                            _clsFireCollision.OffsetExplode();

                            _clsUpdateRock.UpdateGraphics(acTrans, acDb, acBlkTbl);
                        }

                        acTrans.Commit();
                    }
                }

                if (bolUpdated)
                    Autodesk.AutoCAD.ApplicationServices.Application.UpdateScreen();
            }
        }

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

            clsCacheGetBoundingBox.intPolyline = 0;

            clsCacheGetPoint.intPoint = 0;
            clsCacheGetBullet.intBlkRef = 0;
            clsCacheGetExplode.intBlkRef = 0;
        }
    }
}