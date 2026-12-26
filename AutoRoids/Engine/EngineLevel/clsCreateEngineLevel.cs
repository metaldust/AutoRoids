using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using AutoRoids.Common.Static;
using AutoRoids.Engine.EngineUpdate;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.CreateLevel;
using AutoRoids.GameBuild.UFO;
using AutoRoids.GameLoop.Movement;
using System;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoRoids.Engine.EngineLevel
{
    internal class clsCreateEngineLevel
    {
        // Initializes the drawing grid and current engine defaults, then refreshes the view.
        internal void CreateGrid(Boolean bolReset)
        {
            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            Database acDb = acDoc.Database;

            using (Transaction acTrans = acDb.TransactionManager.StartTransaction())
            using (clsCacheTransactionScope cacheScope = new clsCacheTransactionScope(acDb, acTrans))
            using (clsCacheGetRock.TransactionScope rockPool = new clsCacheGetRock.TransactionScope(acDb, acTrans))
            {
                using (DocumentLock @lock = acDoc.LockDocument())
                {
                    clsGameGraphicsBackend.ResetForLevel(acTrans, acDb);
                    // BlockTableRecord acBTR = (BlockTableRecord)acTrans.GetObject(acDb.CurrentSpaceId, OpenMode.ForWrite);
                    BlockTable acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead) as BlockTable;

                    SetDefaultValues(acTrans, acDb, bolReset);
                    SetDefaultBlocks(acTrans, acDb, acBlkTbl, bolReset);
                    SetOutsideBorderVisibility(acTrans, acDb, true);
                }

                acTrans.Commit();
                cacheScope.Commit();
                rockPool.Commit();
            }

            Autodesk.AutoCAD.ApplicationServices.Application.UpdateScreen();
            Autodesk.AutoCAD.Internal.Utils.SetFocusToDwgView();
            dynamic acadApp = Autodesk.AutoCAD.ApplicationServices.Application.AcadApplication;
            acadApp.ZoomExtents();

            using (DocumentLock @lock = acDoc.LockDocument())
            using (Transaction acTrans = acDb.TransactionManager.StartTransaction())
            {
                SetOutsideBorderVisibility(acTrans, acDb, false);
                acTrans.Commit();
            }
            acDoc.Editor.Regen();
        }

        private static void SetOutsideBorderVisibility(Transaction transaction, Database database, bool visible)
        {
            ObjectId id = StaticRock.engineBackGround.outsideBorderId;
            if (!id.IsValid || id.IsErased || id.Database != database)
                throw new InvalidOperationException("The outside border is not available in the active drawing.");

            BlockReference border = (BlockReference)transaction.GetObject(id, OpenMode.ForWrite);
            border.Visible = visible;
        }

        // Resets registry values and game state, optionally recreating player and effects.
        internal void SetDefaultValues(Transaction acTrans, Database acDb, Boolean bolReset)
        {
            clsCreateCommon clsCreateCommon = new clsCreateCommon();
            clsCreateCommon.SetDefaultProperties();

            StaticRock.SetStaticRegistry();

            clsCacheGetBoundingBox clsCacheGetBoundingBox = new clsCacheGetBoundingBox();
            clsCacheGetBoundingBox.HideBoundingBox(acTrans, acDb);

            clsCacheGetDebris clsCacheGetShip = new clsCacheGetDebris();
            clsCacheGetShip.HideDebris(acTrans, acDb);

            if (bolReset)
            {
                clsMoveShip.dblLocalAngle = 0.0;
                clsMoveShip.dblAccelerationAngle = 0.0;
                clsMoveShip.dblVelocity = 0.0;

                clsCreateExplode clsCreateExplode = new clsCreateExplode();
                clsCreateExplode.EraseGameExplode();

                clsCreateBullet clsCreateBullet = new clsCreateBullet();
                clsCreateBullet.EraseGameBullets();

                clsUpdatePlayer clsUpdatePlayer = new clsUpdatePlayer();
                clsUpdatePlayer.AddDefaultPlayer();
            }
        }

        // Creates or refreshes the ship, background, and rock block sets.
        internal void SetDefaultBlocks(Transaction acTrans, Database acDb, BlockTable acBlkTbl, Boolean bolReset)
        {
            new clsCacheGetTrim(acTrans, acDb, "Ship").HideRemaining();
            new clsCacheGetTrim(acTrans, acDb, "Border").HideRemaining();
            if (!bolReset)
            {
                BlockReference border = (BlockReference)acTrans.GetObject(StaticRock.engineBackGround.insideBorderId, OpenMode.ForWrite);
                border.Visible = true;
            }
            clsUpdateUFO.Reset(acTrans, acDb);
            if (bolReset)
            {
                clsCreateEngineShip clsCreateEngineShip = new clsCreateEngineShip();
                StaticRock.engineShip = clsCreateEngineShip.CreateShip(acTrans, acDb, acBlkTbl);

                clsCreateEngineBackGround clsCreateEngineBackGround = new clsCreateEngineBackGround();
                StaticRock.engineBackGround = clsCreateEngineBackGround.CreateBackGround(acTrans, acDb, acBlkTbl);
            }

            clsCreateEngineRock clsCreateEngineRock = new clsCreateEngineRock();
            StaticRock.lstEngineRock = clsCreateEngineRock.CreateGameRock(acTrans, acDb, acBlkTbl, bolReset);
        }
    }
}