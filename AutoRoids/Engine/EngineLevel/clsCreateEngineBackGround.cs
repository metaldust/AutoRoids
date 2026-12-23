using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.CreateLevel;
using AutoRoids.GameBuild.Geometry;
using AutoRoids.GameBuild.GetPoints;
using System;
using System.Collections.Generic;

namespace AutoRoids.Engine.EngineLevel
{
    internal class clsCreateEngineBackGround
    {
        // Creates the starfield and border blocks that make up the background engine state.
        internal EngineBackGround CreateBackGround(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            clsCacheLevelBlocks cache = new clsCacheLevelBlocks(acTrans, acDb, "Background");
            List<BlockReference> lstStars = GetStars(cache, acTrans, acDb, acBlkTbl);
            List<BlockReference> lstBorder = GetBorder(cache, acTrans, acDb, acBlkTbl, out List<List<Point2d>> lstLstPoint);

            EngineBackGround EngineBackGround =
                new EngineBackGround(lstStars, lstBorder, lstLstPoint[0], lstLstPoint[1]);

            return EngineBackGround;
        }

        // Creates or retrieves positioned star and Earth block references.
        private List<BlockReference> GetStars(clsCacheLevelBlocks cache, Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            clsCreateStarfield clsCreateStarfield = new clsCreateStarfield();
            List<Point2d> lstPoints = clsCreateStarfield.GetStarField();
            clsAddBlock clsAddBlock = new clsAddBlock();

            List<BlockReference> lstBlkRef = new List<BlockReference>();

            for (int i = 0; i < lstPoints.Count; i++)
            {
                bool isEarth = i == 0;
                string blockName = isEarth ? "Earth" : "Star";
                int color = isEarth ? 5 : 7;
                double scale = isEarth ? 5 : 1.0;
                BlockReference acBlkRef = cache.GetBlock(acBlkTbl, blockName);
                if (acBlkRef == null)
                {
                    acBlkRef = isEarth
                        ? clsAddBlock.BuildBullet(acTrans, acDb, acBlkTbl, blockName, color, scale)
                        : clsAddBlock.BuildStar(acTrans, acDb, acBlkTbl, blockName, color, scale);
                    cache.AddBlock(acBlkRef);
                }

                acBlkRef.Position = lstPoints[i].ToPoint3d();
                acBlkRef.Rotation = 0;
                acBlkRef.ColorIndex = color;
                acBlkRef.ScaleFactors = new Scale3d(scale);
                acBlkRef.Visible = true;
                lstBlkRef.Add(acBlkRef);
            }

            return lstBlkRef;
        }

        // Creates or retrieves the inside and outside border block references and points.
        private List<BlockReference> GetBorder(clsCacheLevelBlocks cache, Transaction acTrans, Database acDb, BlockTable acBlkTbl, out List<List<Point2d>> lstLstPoint)
        {
            List<BlockReference> lstBlkRef = new List<BlockReference>();
            lstLstPoint = new List<List<Point2d>>();

            clsAddBlock clsAddBlock = new clsAddBlock();

            double dblScale = StaticRock.dblBorderScale;
            double dblWidth = StaticRock.dblBorderLineWidth;

            List<int> lstColor = new List<int> { 3, 3 };
            List<String> lstLineType = new List<String> { "Continuous", "Continuous" };
            List<String> lstBlockName = new List<String> { "Outside", "Inside" };

            for (int i = 0; i < 2; i++)
            {
                int intPos = i;
                string blockName = String.Format("Border-{0}", lstBlockName[i]);
                BlockReference acBlkRef = cache.GetBlock(acBlkTbl, blockName);
                List<Point2d> lstPoint;
                if (acBlkRef == null)
                {
                    acBlkRef = clsAddBlock.BuildBorder(acTrans, acDb, acBlkTbl, blockName,
                                                      lstColor[i], intPos, dblWidth, dblScale, lstLineType[i], out lstPoint);
                    cache.AddBlock(acBlkRef);
                }
                else
                {
                    clsGetPointsBorder clsGetPointsBorder = new clsGetPointsBorder();
                    lstPoint = clsGetPointsBorder.GetBorder(intPos, false);
                }

                acBlkRef.Position = Point3d.Origin;
                acBlkRef.Rotation = 0;
                acBlkRef.ColorIndex = lstColor[i];
                acBlkRef.ScaleFactors = new Scale3d(dblScale);
                acBlkRef.Visible = true;
                lstBlkRef.Add(acBlkRef);
                lstLstPoint.Add(lstPoint);
            }

            return lstBlkRef;
        }
    }
}