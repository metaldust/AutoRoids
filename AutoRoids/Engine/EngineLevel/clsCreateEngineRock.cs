using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.CustomClass.Game;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.CreateLevel;
using AutoRoids.UserFormCode;
using System;
using System.Collections.Generic;

namespace AutoRoids.Engine.EngineLevel
{
    internal class clsCreateEngineRock
    {
        // Releases existing rock blocks and clears the cached rock list.
        private void DeleteGameRock(Transaction acTrans, Database acDb)
        {
            new clsCacheGetTrim(acTrans, acDb).HideRemaining();
            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;

            if (lstEngineRock != null)
            {
                clsCacheGetRock clsCacheGetRock = new clsCacheGetRock();

                for (int i = 0; i < lstEngineRock.Count; i++)
                    clsCacheGetRock.ReleaseRock(acTrans, acDb, lstEngineRock[i].acBlkRef);

                StaticRock.lstEngineRock.Clear();
            }
        }

        // Creates registered game rocks and returns their initialized engine objects.
        internal List<EngineRock> CreateGameRock(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                                 Boolean bolGameStart = true)
        {
            clsReg clsReg = new clsReg();
            clsReg.GetRockCount(out int intRockCount);

            List<enumSize> lstRockSize = new List<enumSize> { enumSize.Large };

            DeleteGameRock(acTrans, acDb);

            List<EngineRock> rtnValue = new List<EngineRock>();

            clsCreateRock clsCreateRock = new clsCreateRock();
            List<GameRockData> lstGameRockData = clsCreateRock.GetRockData(intRockCount, lstRockSize, bolGameStart);

            // Return Block Reference and Original Rock Points
            (List<BlockReference> lstBlockReference, List<String> lstBlockName,
             List<List<Point2d>> lstLstOriginalPoint) =
                clsCreateRock.AddBlockReference(acTrans, acDb, acBlkTbl, lstGameRockData);

            for (int i = 0; i < lstGameRockData.Count; i++)
            {
                BlockReference acBlkRef = lstBlockReference[i];
                String strBlockName = lstBlockName[i];
                Point2d ptBlockOrigin = lstGameRockData[i].ptBlockOrigin;
                double dblBlockRotation = lstGameRockData[i].dblBlockRotation;
                double dblScale = lstGameRockData[i].dblScale;
                double dblRotation = lstGameRockData[i].dblRotation;
                double dblAngle = lstGameRockData[i].dblAngle;
                double dblDistance = lstGameRockData[i].dblDistance;
                enumSize RockSize = lstGameRockData[i].RockSize;
                int intColorIndex = lstGameRockData[i].intColorIndex;
                List<Point2d> lstOriginal = lstLstOriginalPoint[i];

                acBlkRef.Rotation = dblBlockRotation.ToRadians();

                EngineRock engineRock =
                         new EngineRock(acBlkRef, strBlockName, ptBlockOrigin, dblBlockRotation, dblScale,
                                        dblAngle, dblRotation, dblDistance,
                                        lstOriginal, RockSize, intColorIndex);

                rtnValue.Add(engineRock);
            }
            return rtnValue;
        }
    }
}