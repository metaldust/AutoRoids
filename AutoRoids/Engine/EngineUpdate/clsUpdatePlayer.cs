using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Geometry;
using AutoRoids.UserFormCode;
using System;
using System.Collections.Generic;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoRoids.Engine.EngineUpdate
{
    internal class clsUpdatePlayer
    {
        // Erases the last visible icon when the life loss falls within the display limit.
        internal void DrawLifeLoss(Transaction acTrans)
        {
            EngineScore engineScore = StaticRock.engineScore;
            if (engineScore == null || engineScore.lives <= 0)
                throw new InvalidOperationException("Cannot remove a life when none remain.");

            if (engineScore.lives <= StaticRock.intMaxDisplayedShips)
            {
                int i = engineScore.lstBlkRefShip.Count - 1;
                BlockReference acBlkRef = (BlockReference)acTrans.GetObject(engineScore.lstBlkRefShip[i].ObjectId, OpenMode.ForWrite);
                acBlkRef.Erase();
            }
        }

        // Erases all existing player ship block references.
        private void ErasePlayers(Transaction acTrans)
        {
            EngineScore engineScore = StaticRock.engineScore;
            if (engineScore != null)
            {
                if (engineScore.lstBlkRefShip != null)
                {
                    for (int i = 0; i < engineScore.lstBlkRefShip.Count; i++)
                    {
                        if (engineScore.lstBlkRefShip[i].IsValid(acTrans))
                        {
                            BlockReference acBlkRef = acTrans.GetObject(engineScore.lstBlkRefShip[i].ObjectId, OpenMode.ForWrite) as BlockReference;
                            acBlkRef?.Erase();
                        }
                    }
                }
            }
        }

        // Creates the configured number of player ship indicators in the drawing.
        internal void AddDefaultPlayer()
        {
            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            Database acDb = acDoc.Database;

            using (Transaction acTrans = acDb.TransactionManager.StartTransaction())
            {
                using (DocumentLock @lock = acDoc.LockDocument())
                {
                    BlockTable acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead) as BlockTable;

                    ErasePlayers(acTrans);

                    clsAddBlock clsAddBlock = new clsAddBlock();

                    List<BlockReference> lstBlockReference = new List<BlockReference>();
                    clsReg settings = new clsReg();
                    int startingLives = settings.GetStartingLives();
                    int extraLifeScore = settings.GetExtraLifeScore();

                    for (int i = 0; i < Math.Min(startingLives, StaticRock.intMaxDisplayedShips); i++)
                        lstBlockReference.Add(AddPlayer(acTrans, acDb, acBlkTbl, i, StaticRock.dblGameScale));

                    List<ObjectId> oldDigits = StaticRock.engineScore != null
                        ? StaticRock.engineScore.scoreDigits : new List<ObjectId>();
                    double displayScale = StaticRock.dblGameScale;
                    List<ObjectId> scoreDigits = clsUpdateScore.DrawScore(acTrans, acDb, 0, oldDigits, displayScale);
                    List<ObjectId> oldOverflow = StaticRock.engineScore != null
                        ? StaticRock.engineScore.overflowDigits : new List<ObjectId>();
                    long overflow = Math.Max(0, startingLives - StaticRock.intMaxDisplayedShips);
                    List<ObjectId> overflowDigits = clsLifeOverflowDisplay.Draw(acTrans, acDb, overflow,
                        lstBlockReference.Count, displayScale, oldOverflow);
                    acTrans.Commit();
                    StaticRock.engineScore = new EngineScore(lstBlockReference, scoreDigits, displayScale, startingLives, extraLifeScore)
                    {
                        overflowDigits = overflowDigits
                    };
                }
            }

            Application.UpdateScreen();
            Autodesk.AutoCAD.Internal.Utils.SetFocusToDwgView();
            acDoc.Editor.Regen();
        }

        // Creates a positioned player ship indicator in the caller's transaction.
        internal BlockReference AddPlayer(Transaction acTrans, Database acDb, BlockTable acBlkTbl, int i, double displayScale)
        {
            double dblTop = 1130 - (44.149 * displayScale);
            double dblLeft = -1700;

            double dblWidth = 0.003;
            int intColor = 3;
            clsAddBlock clsAddBlock = new clsAddBlock();
            BlockReference acBlkRefShip = clsAddBlock.BuildShip(acTrans, acDb, acBlkTbl, "Ship", intColor, 0, dblWidth, "Continuous",
                true, out _, true, out _);

            double dblRotation = 90;
            dblRotation = dblRotation.ToRadians();
            acBlkRefShip.Rotation = dblRotation;

            int columns = (int)Math.Min(int.MaxValue, Math.Max(1, Math.Floor((1600 - 24 * displayScale) / (60 * displayScale)) + 1));
            int row = i / columns;
            int column = i % columns;
            double dblOffset = 60 * column * displayScale;
            acBlkRefShip.Position = new Point3d(dblLeft + dblOffset, dblTop - 90 * row * displayScale, 0);
            acBlkRefShip.ScaleFactors = new Scale3d(24 * displayScale);
            acBlkRefShip.ColorIndex = 3;

            return acBlkRefShip;
        }
    }
}