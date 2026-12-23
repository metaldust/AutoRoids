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
        // Removes one player ship icon and reports whether the score list is now empty.
        internal Boolean RemovePlayer(Transaction acTrans)
        {
            EngineScore engineScore = StaticRock.engineScore;
            if (engineScore != null)
            {
                if (engineScore.lstBlkRefShip != null)
                {
                    if (engineScore.lstBlkRefShip.Count > 0)
                    {
                        int i = engineScore.lstBlkRefShip.Count - 1;
                        BlockReference acBlkRef = acTrans.GetObject(engineScore.lstBlkRefShip[i].ObjectId, OpenMode.ForWrite) as BlockReference;
                        acBlkRef?.Erase();
                        engineScore.lstBlkRefShip.RemoveAt(i);
                        return engineScore.lstBlkRefShip.Count == 0;
                    }
                }
            }

            return true;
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

                    for (int i = 0; i < StaticRock.intPlayerNumber; i++)
                        lstBlockReference.Add(AddPlayer(acTrans, acDb, acBlkTbl, i, StaticRock.dblGameScale));

                    List<ObjectId> oldDigits = StaticRock.engineScore != null
                        ? StaticRock.engineScore.scoreDigits : new List<ObjectId>();
                    double displayScale = StaticRock.dblGameScale;
                    List<ObjectId> scoreDigits = clsUpdateScore.DrawScore(acTrans, acDb, 0, oldDigits, displayScale);
                    acTrans.Commit();
                    StaticRock.engineScore = new EngineScore(lstBlockReference, scoreDigits, displayScale);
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