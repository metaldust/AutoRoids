//using Autodesk.AutoCAD.DatabaseServices;
//using Autodesk.AutoCAD.Geometry;
//using AutoRoids.Common.Static;
//using AutoRoids.CustomClass.Engine;
//using AutoRoids.CustomClass.Game;
//using AutoRoids.GameBuild.CreateLevel;
//using AutoRoids.GameBuild.Geometry;
//using System;
//using System.Collections.Generic;

//namespace AutoRoids.GameBuild.Cache
//{
//    // Legacy/disabled rock cache prototype kept for reference.
//    // Current runtime rock creation/update path uses clsCreateRock + EngineRock lists.
//    internal class clsCacheGetRock
//    {
//        internal static List<GameRockData> lstGameRockData = new List<GameRockData>();
//        internal static List<EngineRock> lstEngineRock;
//        internal static List<BlockReference> lstRock;
//        internal static List<Boolean> lstVisible;
//        internal static int intBlkRef;

//        internal BlockReference GetRock(Transaction acTrans, Database acDb, BlockTable acBlkTbl, Point2d pt, int intColorIndex)
//        {
//            if (lstRock == null)
//                lstRock = new List<BlockReference>();

//            if (lstVisible == null)
//                lstVisible = new List<Boolean>();

//            BlockReference acBlkRef = null;

//            if (intBlkRef < lstRock.Count)
//            {
//                acBlkRef = lstRock[intBlkRef];

//                if (acBlkRef.IsValid(acTrans))
//                {
//                    acBlkRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
//                    acBlkRef.Position = pt.ToPoint3d();
//                    acBlkRef.Visible = true;
//                    acBlkRef.ColorIndex = intColorIndex;
//                    acBlkRef.ScaleFactors = new Scale3d(4 * StaticRock.dblGameScale);
//                }
//                lstVisible[intBlkRef] = true;
//            }
//            else
//            {
//                clsCreateRock clsCreateRock = new clsCreateRock();

//                //List<EngineRock> clsCreateRock = CreateGameRock(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
//                //                               int intRockCount, List<enumSize> lstenumSize, Boolean bolGameStart = true)

//                clsAddBlock clsAddBlock = new clsAddBlock();

//                acBlkRef = clsAddBlock.BuildBullet(acTrans, acDb, acBlkTbl, "Bullet", 3, 4 * StaticRock.dblGameScale);
//                acBlkRef.Position = pt.ToPoint3d();
//                acBlkRef.ColorIndex = intColorIndex;
//                lstRock.Add(acBlkRef);
//                lstVisible.Add(true);
//            }

//            intBlkRef++;

//            return acBlkRef;
//        }

//        internal void HideRock(Transaction acTrans)
//        {
//            if (lstRock != null)
//            {
//                int intCount = 0;
//                if (StaticRock.lstBullets.Count > 0)
//                    intCount = StaticRock.lstBullets.Count - 1;

//                if (lstVisible.Contains(true))
//                {
//                    for (int i = intCount; i < lstRock.Count; i++)
//                    {
//                        if (lstVisible[i])
//                        {
//                            BlockReference acBlkRef = lstRock[i];
//                            if (acBlkRef.ObjectId.IsValid && !acBlkRef.ObjectId.IsErased)
//                            {
//                                acBlkRef = acTrans.GetObject(acBlkRef.ObjectId, OpenMode.ForWrite) as BlockReference;
//                                acBlkRef.Visible = false;
//                                lstVisible[i] = false;
//                            }
//                        }
//                    }
//                }
//            }
//        }
//    }
//}