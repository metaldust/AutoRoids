using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.CustomClass.Game;
using AutoRoids.Engine.EngineLevel;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.CreateLevel
{
    // Builds level entities (rock/mine/base/solid) as block refs and converts them
    // into engine runtime objects with initialized movement/collision state.
    internal class clsCreateRock
    {
        // High-level factory: generate rock data, create drawing entities, then engine objects.
        internal List<EngineRock> CreateGameRock(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                                 int intRockCount, List<enumSize> lstEnumSize, List<enumType> lstEnumType,
                                                 Boolean bolGameStart = true)
        {
            List<GameRockData> lstGRD = GetRockData(intRockCount, lstEnumSize, lstEnumType, bolGameStart);

            (List<BlockReference> lstBlockReference, List<String> lstBlockName,
             List<List<Point2d>> lstLstRockPoint) =
                AddBlockReference(acTrans, acDb, acBlkTbl, lstGRD);

            List<EngineRock> lstGameRock =
                AddGameRock(acTrans, acDb, lstBlockReference, lstBlockName, lstLstRockPoint, lstGRD);       

            return lstGameRock;
        }

        // Creates or inserts block references per generated rock data entry.
        // Also returns source point lists used for engine collision geometry.
        internal (List<BlockReference> lstBlockReference,
                  List<String> lstBlockName,
                  List<List<Point2d>> lstLstRockPoint)
            AddBlockReference(Transaction acTrans, Database acDb, BlockTable acBlkTbl, List<GameRockData> lstGRD)
        {
            clsAddBlock clsAddBlock = new clsAddBlock();
            List<BlockReference> lstBlockReference = new List<BlockReference>();
            List<String> lstBlockName = new List<String>();

            List<List<Point2d>> lstLstRockPoint = new List<List<Point2d>>();

            Random random = new Random();
            int intRandomColor = random.GetInt(1, 254);

            for (int i = 0; i < lstGRD.Count; i++)
            {
                if (lstGRD[i].enumType == enumType.Rock)
                {
                    int subdivisions = StaticRock.intRockSubdivisions;
                    string strBlockName = clsAddBlock.GetRockBlockName(lstGRD[i].intTypeIndex, subdivisions);

                    lstBlockReference.Add(clsAddBlock.BuildRock(acTrans, acDb, acBlkTbl,
                                                                "Continuous",
                                                                lstGRD[i].ptBlockOrigin.ToPoint3d(),
                                                                lstGRD[i].dblNextRotation,
                                                                lstGRD[i].intColorIndex,
                                                                lstGRD[i].intTypeIndex,
                                                                lstGRD[i].dblPolylineWidth,
                                                                lstGRD[i].dblScale,
                                                                subdivisions,
                                                                out List<Point2d> lstRockPoint));

                    lstBlockName.Add(strBlockName);
                    lstLstRockPoint.Add(lstRockPoint);
                }
                else if (lstGRD[i].enumType == enumType.Mine)
                {      
                   

                    string strBlockName = "Mine";
                    lstBlockReference.Add(
                        clsAddBlock.BuildMine(acTrans, acDb, acBlkTbl,
                                              strBlockName, "Continuous",
                                              lstGRD[i].ptBlockOrigin.ToPoint3d(),
                                              lstGRD[i].dblNextRotation,
                                              intRandomColor,
                                              lstGRD[i].dblPolylineWidth,
                                              lstGRD[i].dblScale,
                                              out List<Point2d> lstMinePoint));

                    lstBlockName.Add(strBlockName);
                    lstLstRockPoint.Add(lstMinePoint);
                }
                else if (lstGRD[i].enumType == enumType.Base)
                {
                    string strBlockName = "Base";
                    lstBlockReference.Add(
                        clsAddBlock.BuildBase(acTrans, acDb, acBlkTbl,
                                              strBlockName, "Hidden",
                                              lstGRD[i].ptBlockOrigin.ToPoint3d(),
                                              lstGRD[i].intColorIndex,
                                              lstGRD[i].dblPolylineWidth,
                                              lstGRD[i].dblScale,
                                              out List<Point2d> lstBasePoint));

                    lstBlockName.Add(strBlockName);
                    lstLstRockPoint.Add(lstBasePoint);
                }


                else if (lstGRD[i].enumType == enumType.Solid)
                {
                    string strBlockName = "Solid";
                    lstBlockReference.Add(
                        clsAddBlock.BuildSolid(acTrans, acDb, acBlkTbl,
                                              strBlockName, "Hidden",
                                              lstGRD[i].ptBlockOrigin.ToPoint3d(),
                                              lstGRD[i].intColorIndex,
                                              lstGRD[i].dblPolylineWidth,
                                              lstGRD[i].dblScale,
                                              out List<Point2d> lstBasePoint));

                    lstBlockName.Add(strBlockName);
                    lstLstRockPoint.Add(lstBasePoint);
                }
            }

            return (lstBlockReference, lstBlockName, lstLstRockPoint);
        }

        // Converts created block refs + metadata into runtime EngineRock objects
        // and initializes their matrix/bounding state.
        internal List<EngineRock> AddGameRock(Transaction acTrans, Database acDb,
                                              List<BlockReference> lstBlockReference,
                                              List<String> lstBlockName,
                                              List<List<Point2d>> lstLstCollisionPoint,
                                              List<GameRockData> lstGRD)
        {
            List<EngineRock> lstEngineRock = new List<EngineRock>();

            for (int i = 0; i < lstGRD.Count; i++)
            {
                BlockReference acBlkRef = lstBlockReference[i];
                string strBlockName = lstBlockName[i];
                Point2d ptBlockOrigin = lstGRD[i].ptBlockOrigin;
                double dblCurrentRotation = lstGRD[i].dblCurrentRotation;
                double dblScale = lstGRD[i].dblScale;
                double dblNextRotation = lstGRD[i].dblNextRotation;
                double dblVector = lstGRD[i].dblVector;
                double dblDistance = lstGRD[i].dblDistance;
                enumSize enumSize = lstGRD[i].enumSize;
                enumType enumType = lstGRD[i].enumType;
                int intColorIndex = lstGRD[i].intColorIndex;
                List<Point2d> lstCollision = lstLstCollisionPoint[i];

                acBlkRef.Rotation = dblNextRotation.ToRadians();

                clsCacheGetVector clsCacheGetVector = new clsCacheGetVector();
                List<Point2d> lstPoint = new List<Point2d> { new Point2d(), new Point2d() };
                Polyline acPline = clsCacheGetVector.GetPolyline(acTrans, acDb, lstPoint,
                                               intColorIndex, 1);

                clsCreateEngineRock clsCreateEngineRock = new clsCreateEngineRock();
                clsCreateEngineRock.SetHiddenLineType(acTrans, acDb, acPline);

                EngineRock engineRock =
                         new EngineRock(acBlkRef, strBlockName, ptBlockOrigin, dblCurrentRotation, dblScale,
                                        dblVector, dblNextRotation, dblDistance,
                                        lstCollision, enumSize, enumType, intColorIndex, acPline);

                lstEngineRock.Add(engineRock);
            }

            // Init Matrix 3d
            for (int k = 0; k < lstEngineRock.Count; k++)
            {
                clsUpdateMatrix EngineFormula = new clsUpdateMatrix();
                EngineRock engineRock = lstEngineRock[k];
                EngineFormula.UpdateMatrix(ref engineRock);
                lstEngineRock[k] = engineRock;
            }

            return lstEngineRock;
        }

        // Creates randomized spawn data used to construct GameRockData entries.
        internal List<GameRockData> GetRockData(int intRockCount,
                                                List<enumSize> lstEnumSize,
                                                List<enumType> lstEnumType,
                                                Boolean bolGameStart)
        {
            List<Double> lstBlockRotation = new List<double>();
            List<int> lstColorIndex = new List<int>();

            List<GameRockData> lstGameRockData = new List<GameRockData>();

            clsCreatePoints clsGeneratePoints = new clsCreatePoints();
            List<Point2d> lstOrigin = clsGeneratePoints.GetPoints(intRockCount, bolGameStart);

            Random random = clsGeneratePoints.GetRandom();

            List<int> lstTypeIndex = new List<int>();

            int intColor = 1;

            for (int i = 0; i < intRockCount; i++)
            {
                lstBlockRotation.Add(random.Next(0, 360));
                lstTypeIndex.Add(random.Next(0, 4));

                lstColorIndex.Add(intColor);
                intColor = intColor.GetCounter(1, 254);
            }

            clsCreateLevel clsCreateLevel = new clsCreateLevel();
            clsCreateLevel.GetDataRock(ref intRockCount,
                                       ref lstEnumSize,
                                       ref lstEnumType,
                                       ref lstOrigin,
                                       ref lstBlockRotation,
                                       ref lstColorIndex,
                                       ref lstTypeIndex,
                                       out List<Double> lstTravelAngle,
                                       out List<Double> lstTravelRotation,
                                       out List<Double> lstTravelDistance,
                                       out List<Double> lstScale);

            for (int i = 0; i < intRockCount; i++)
            {
                lstGameRockData.Add(new GameRockData(
                                    lstEnumSize[i],
                                    lstEnumType[i],
                                    lstOrigin[i],
                                    lstBlockRotation[i],
                                    lstColorIndex[i],
                                    lstTypeIndex[i],
                                    lstTravelAngle[i],
                                    lstTravelRotation[i],
                                    lstTravelDistance[i],
                                    lstScale[i],
                                    StaticRock.dblLineWidth));
            }

            return lstGameRockData;
        }      


    }
}