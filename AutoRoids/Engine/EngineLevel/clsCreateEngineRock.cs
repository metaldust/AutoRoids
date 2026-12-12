using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.CustomClass.Game;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.CreateLevel;
using AutoRoids.Common.Storage;
using System;
using System.Collections.Generic;
using System.Windows;
using AutoRoids.GameBuild.Geometry;

namespace AutoRoids.Engine.EngineLevel
{
    internal class clsCreateEngineRock
    {
        private void DeleteGameRock(Transaction acTrans)
        {
            List<EngineRock> lstEngineRock = StaticRock.lstEngineRock;

            if (lstEngineRock != null)
            {
                List<BlockReference> lstBlockReference = new List<BlockReference>();

                for (int i = 0; i < lstEngineRock.Count; i++)
                    lstBlockReference.Add(lstEngineRock[i].acBlkRef);

                List<Polyline> lstPline = new List<Polyline>();

                for (int i = 0; i < lstEngineRock.Count; i++)
                {
                    lstPline.Add(lstEngineRock[i].acPline);
                    ObjectId outline = lstEngineRock[i].objPhysicsOutline;
                    if (!outline.IsNull && outline.IsValid && !outline.IsErased)
                        acTrans.GetObject(outline, OpenMode.ForWrite).Erase();
                }

                lstBlockReference.DeleteBlockReference(acTrans);
                lstPline.DeletePolyline(acTrans);

                StaticRock.lstEngineRock.Clear();
            }
        }

        internal List<EngineRock> CreateGameRock(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                                 Boolean bolGameStart = true)
        {
            clsReg clsReg = new clsReg();
            clsReg.GetRockCount(out int intRockCount);

            string strGameMode = StaticRock.strGameMode ?? "All";

            List<enumSize> lstEnumSize = new List<enumSize> { enumSize.Large };

            List<enumType> lstEnumType = new List<enumType> { enumType.Rock };

            DeleteGameRock(acTrans);

            List<EngineRock> rtnValue = new List<EngineRock>();

            clsCreateRock clsCreateRock = new clsCreateRock();
            List<GameRockData> lstGRD = new List<GameRockData>();

            if (ShowRocks(strGameMode))
            {
                lstGRD =
                    clsCreateRock.
                    GetRockData(intRockCount,
                                lstEnumSize,
                                lstEnumType,
                                bolGameStart);
            }

            if (ShowBaseAndSolids(strGameMode))
            {
                AppendBase(lstGRD);
               // AppendSolid(lstGRD);
            }

            // Return Block Reference and Original Rock Points
            (List<BlockReference> lstBlockReference,
              List<String> lstBlockName,
              List<List<Point2d>> lstLstCollisionPoint) =
                 clsCreateRock.AddBlockReference(acTrans, acDb, acBlkTbl, lstGRD);

            for (int i = 0; i < lstGRD.Count; i++)
            {
                GameRockData grd = lstGRD[i];

                BlockReference acBlkRef = lstBlockReference[i];
                String strBlockName = lstBlockName[i];

                List<Point2d> lstCollision = lstLstCollisionPoint[i];

                acBlkRef.Rotation = grd.dblCurrentRotation.ToRadians();

                clsCacheGetVector clsCacheGetVector = new clsCacheGetVector();
                List<Point2d> lstPoint = new List<Point2d> { new Point2d(), new Point2d() };

                double dblWidth = 1.0;
                Polyline acPline = clsCacheGetVector.GetPolyline(acTrans, acDb, lstPoint, grd.intColorIndex, dblWidth);

                SetHiddenLineType(acTrans, acDb, acPline);

                EngineRock engineRock =
                         new EngineRock(acBlkRef, strBlockName, grd.ptBlockOrigin, grd.dblCurrentRotation, grd.dblScale,
                                        grd.dblVector, grd.dblNextRotation, grd.dblDistance,
                                        lstCollision, grd.enumSize, grd.enumType, grd.intColorIndex, acPline);

                rtnValue.Add(engineRock);
            }

            //clsCreateRock clsCreateRock1 = new clsCreateRock();
            //rtnValue.Add(clsCreateRock.GetSolidEngineRock(acTrans, acDb, acBlkTbl));

            // Init Matrix 3d for all rocks (including Solid)
            clsUpdateMatrix clsUpdateMatrix = new clsUpdateMatrix();
            for (int i = 0; i < rtnValue.Count; i++)
            {
                EngineRock engineRock = rtnValue[i];
                clsUpdateMatrix.UpdateMatrix(ref engineRock);
                rtnValue[i] = engineRock;
            }


            return rtnValue;
        }

        private bool ShowRocks(string strGameMode)
        {
            return strGameMode == "All" || strGameMode == "Asteroids";
        }

        private bool ShowBaseAndSolids(string strGameMode)
        {
            return strGameMode == "All" || strGameMode == "Omega Race";
        }

        internal void AppendSolid(List<GameRockData> lstGRD)
        {
            List<Double> lstNextRotation = new List<double> { 0.1, -0.1 };
            List<Point2d> lstOrigin = new List<Point2d> { new Point2d(700, 0), new Point2d(-700, 0) };

            for (int i = 0; i < lstNextRotation.Count; i++)
            {
                enumSize enumSize = enumSize.Medium;
                enumType enumType = enumType.Solid;
                Point2d ptBlockOrigin = lstOrigin[i];
                double dblCurrentRotation = 0;
                int intColorIndex = 3;
                int intTypeIndex = 0;
                double dblVector = 0;
                double dblNextRotation = lstNextRotation[i];
                double dblDistance = 0;
                clsCreateLevel clsCreateLevel = new clsCreateLevel();
                double dblScale = clsCreateLevel.GetEnumSize(enumSize.Large) * StaticRock.dblGameScale;
                double dblPolylineWidth = StaticRock.dblLineWidth;

                lstGRD.Add(new GameRockData(enumSize,
                                            enumType,
                                            ptBlockOrigin,
                                            dblCurrentRotation,
                                            intColorIndex,
                                            intTypeIndex,
                                            dblVector,
                                            dblNextRotation,
                                            dblDistance,
                                            dblScale,
                                            dblPolylineWidth));
            }


        }

        internal void AppendBase(List<GameRockData> lstGRD)
        {
            Random random = new Random();
            List<Point2d> lstOrigin = new List<Point2d>();

            // X 1200
            lstOrigin.Add(new Point2d(0, 0));
            lstOrigin.Add(new Point2d(1600, 800));
            lstOrigin.Add(new Point2d(1600, -800));
            lstOrigin.Add(new Point2d(-1600, 800));
            lstOrigin.Add(new Point2d(-1600, -800));

            List<Double> lstNextRotation = new List<double> { -1, 1, 1, -1, 1 };
            List<int> lstNextColor = new List<int> { 1, 2, 3, 4, 6 };
            //TR, BR,TL,BL:

            Shuffle(lstNextRotation);
            Shuffle(lstNextColor);

            for (int i = 0; i < lstNextRotation.Count; i++)
            {
                enumSize enumSize = enumSize.Medium;
                enumType enumType = enumType.Base;
                Point2d ptBlockOrigin = lstOrigin[i];
                double dblCurrentRotation = 0;
                int intColorIndex = lstNextColor[i];
                int intTypeIndex = 0;
                double dblVector = 0;
                double dblNextRotation = lstNextRotation[i];
                double dblDistance = 0;
                clsCreateLevel clsCreateLevel = new clsCreateLevel();
                double dblScale = clsCreateLevel.GetEnumSize(enumSize.Medium) * StaticRock.dblGameScale;
                double dblPolylineWidth = StaticRock.dblLineWidth;

                lstGRD.Add(new GameRockData(enumSize,
                                            enumType,
                                            ptBlockOrigin,
                                            dblCurrentRotation,
                                            intColorIndex,
                                            intTypeIndex,
                                            dblVector,
                                            dblNextRotation,
                                            dblDistance,
                                            dblScale,
                                            dblPolylineWidth));
            }
        }

        private static void Shuffle<T>(IList<T> list, Random rng = null)
        {
            if (list == null || list.Count < 2)
                return;

            rng = rng ?? new Random();

            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }





        internal void SetHiddenLineType(Transaction acTrans, Database acDb, Polyline acPline)
        {
            // Ensure linetype exists
            LinetypeTable lt = (LinetypeTable)acTrans.GetObject(acDb.LinetypeTableId, OpenMode.ForRead);

            if (!lt.Has("HIDDEN"))
            {
                acDb.LoadLineTypeFile("HIDDEN", "acad.lin");
            }
            acPline.Linetype = "HIDDEN";
            acPline.LinetypeScale = 2.0;
            acPline.Visible = false;
        }
    }
}