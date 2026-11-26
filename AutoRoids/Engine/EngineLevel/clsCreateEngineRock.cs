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
using System.Windows;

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

            List<enumSize> lstEnumSize = new List<enumSize> { enumSize.Large };

            List<enumType> lstEnumType = new List<enumType> { enumType.Rock };

            DeleteGameRock(acTrans);

            List<EngineRock> rtnValue = new List<EngineRock>();

            clsCreateRock clsCreateRock = new clsCreateRock();
            List<GameRockData> lstGRD =
                clsCreateRock.
                GetRockData(intRockCount,
                            lstEnumSize,
                            lstEnumType,
                            bolGameStart);

            AppendMine(lstGRD);

            // Return Block Reference and Original Rock Points
            (List<BlockReference> lstBlockReference,
              List<String> lstBlockName,
              List<List<Point2d>> lstLsCollisionPoint) =
                 clsCreateRock.AddBlockReference(acTrans, acDb, acBlkTbl, lstGRD);

            for (int i = 0; i < lstGRD.Count; i++)
            {
                BlockReference acBlkRef = lstBlockReference[i];
                String strBlockName = lstBlockName[i];

                GetData(lstGRD[i],
                        out Point2d ptBlockOrigin,
                        out double dblCurrentRotation,
                        out double dblScale,
                        out double dblRotation,
                        out double dblVector,
                        out double dblDistance,
                        out enumSize enumSize,
                        out enumType enumType,
                        out int intColorIndex);

                List<Point2d> lstCollision = lstLsCollisionPoint[i];

                acBlkRef.Rotation = dblCurrentRotation.ToRadians();

                clsCacheGetVector clsCacheGetVector = new clsCacheGetVector();
                List<Point2d> lstPoint = new List<Point2d> { new Point2d(), new Point2d() };
                Polyline acPline = clsCacheGetVector.GetPolyline(acTrans, acDb, lstPoint,
                                               intColorIndex, 1);

                SetHidden(acTrans, acDb, acPline);

                EngineRock engineRock =
                         new EngineRock(acBlkRef, strBlockName, ptBlockOrigin, dblCurrentRotation, dblScale,
                                        dblVector, dblRotation, dblDistance,
                                        lstCollision, enumSize, enumType, intColorIndex, acPline);

                rtnValue.Add(engineRock);
            }
            return rtnValue;
        }

        internal void GetData(GameRockData GRD,
                              out Point2d ptBlockOrigin,
                              out double dblCurrentRotation,
                              out double dblScale,
                              out double dblRotation,
                              out double dblVector,
                              out double dblDistance,
                              out enumSize enumSize,
                              out enumType enumType,
                              out int intColorIndex)
        {
            ptBlockOrigin = GRD.ptBlockOrigin;
            dblCurrentRotation = GRD.dblCurrentRotation;
            dblScale = GRD.dblScale;
            dblRotation = GRD.dblNextRotation;
            dblVector = GRD.dblVector;
            dblDistance = GRD.dblDistance;
            enumSize = GRD.enumSize;
            enumType = GRD.enumType;
            intColorIndex = GRD.intColorIndex;
        }

        internal void AppendMine(List<GameRockData> lstGRD)
        {
            List<Point2d> lstOrigin = new List<Point2d>();
                        
            // X 1200
            lstOrigin.Add(new Point2d(1600, 800));
            lstOrigin.Add(new Point2d(1600, -800));
            lstOrigin.Add(new Point2d(-1600, 800));
            lstOrigin.Add(new Point2d(-1600, -800));

            List<Double> lstNextRotation = new List<double> { -1, 1, 1, -1 };
            //TR, BR,TL,BL:

            for (int i = 0; i < 4; i++)
            {
                enumSize enumSize = enumSize.Medium;
                enumType enumType = enumType.Base;
                Point2d ptBlockOrigin = lstOrigin[i];
                double dblCurrentRotation = 0;
                int intColorIndex = 1;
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

        internal void SetHidden(Transaction acTrans, Database acDb, Polyline acPline)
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