using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.GameBuild.GetPoints;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Geometry
{
    // Block-construction helper for all major gameplay shapes (rock, mine, base, solid, ship, etc.).
    // Creates block definitions once and reuses them via insertion thereafter.
    internal class clsAddBlock
    {
        // Builds mine geometry (rings + spokes), then returns an inserted block reference.
        internal BlockReference BuildMine(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                          string strBlockName, string strLineType,
                                          Point3d ptOrigin, double dblRotation,
                                          int intColor, double dblWidth,
                                          double dblScale,
                                          out List<Point2d> lstMinePoint)

        {
            if (dblRotation < 0)
                strBlockName += "_R";
            else
                strBlockName += "_L";

            clsGetMine clsGetMine = new clsGetMine();
            clsGetMine.GetMine(dblRotation, out List<double> lstCircle, out List<List<Point2d>> lstLstLine);

            lstMinePoint = new List<Point2d>();
            for (int i = 0; i < lstLstLine.Count; i++)
            {
                for (int j = 0; j < lstLstLine[i].Count; j++)
                    lstMinePoint.Add(lstLstLine[i][j]);
            }

            clsAddGeometry clsAddGeometry = new clsAddGeometry();

            BlockReference rtnValue = null;

            // Open the Block table for read
            clsGetPointsRock clsGetPointsRock = new clsGetPointsRock();

            if (!acBlkTbl.Has(strBlockName))
            {
                List<Entity> lstEntity = new List<Entity>();

                for (int i = 0; i < lstCircle.Count; i++)
                {
                    double dblStartAngleDegrees = 0;

                    lstEntity.Add(clsAddGeometry.AddPolygon(acTrans, acDb,
                                    new Point2d(), 12, lstCircle[i],
                                    0, dblWidth,
                                    strLineType,
                                    dblStartAngleDegrees,
                                    out List<Point2d> lstPoint));
                }

                for (int i = 0; i < lstLstLine.Count; i++)
                {
                    lstEntity.Add(clsAddGeometry.AddPolyLine(acTrans, acDb, lstLstLine[i], dblWidth, strLineType));
                }

                rtnValue = CreateBlock(acTrans, acDb, lstEntity, strBlockName, acBlkTbl);

                rtnValue.Rotation = dblRotation;
                rtnValue.Position = ptOrigin;
                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }
            else
            {
                clsAddBlock clsAddBlock = new clsAddBlock();
                rtnValue = clsAddBlock.InsertBlock(strBlockName, "0", intColor, acTrans, acDb);

                rtnValue.Rotation = dblRotation;
                rtnValue.Position = ptOrigin;
                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }

            return rtnValue;
        }

        // Builds base geometry (hex rings) and returns positioned/scaled block reference.
        internal BlockReference BuildBase(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                        string strBlockName, string strLineType,
                                        Point3d ptOrigin,
                                        int intColor, double dblWidth,
                                        double dblScale,
                                        out List<Point2d> lstPoint)

        {
            lstPoint = new List<Point2d>();

            clsGetMine clsGetMine = new clsGetMine();
            clsGetMine.GetBaseOrigin(out List<double> lstOrigin);

            clsAddGeometry clsAddGeometry = new clsAddGeometry();

            BlockReference rtnValue = null;

            // Open the Block table for read
            clsGetPointsRock clsGetPointsRock = new clsGetPointsRock();

            if (!acBlkTbl.Has(strBlockName))
            {
                List<Entity> lstEntity = new List<Entity>();

                for (int i = 0; i < lstOrigin.Count; i++)
                {
                    double dblStartAngleDegrees = 0;

                    lstEntity.Add(clsAddGeometry.AddPolygon(acTrans, acDb,
                                    new Point2d(), 6, lstOrigin[i],
                                    intColor, dblWidth,
                                    strLineType,
                                    dblStartAngleDegrees,
                                    out lstPoint));
                }

                rtnValue = CreateBlock(acTrans, acDb, lstEntity, strBlockName, acBlkTbl);

                rtnValue.Position = ptOrigin;
                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }
            else
            {
                double dblStartAngleDegrees = 0;

                lstPoint = clsAddGeometry.GetPolygonPoints(new Point2d(), 6, lstOrigin[0], dblStartAngleDegrees);

                clsAddBlock clsAddBlock = new clsAddBlock();
                rtnValue = clsAddBlock.InsertBlock(strBlockName, "0", intColor, acTrans, acDb);

                rtnValue.Position = ptOrigin;
                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }

            return rtnValue;
        }

        // Builds a solid obstacle rectangle block and returns positioned instance.
        internal BlockReference BuildSolid(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                           string strBlockName, string strLineType,
                                           Point3d ptOrigin,
                                           int intColor, double dblWidth,
                                           double dblScale,
                                           out List<Point2d> lstPoint)
        {

            clsGetPointsBorder clsGetPointsBorder = new clsGetPointsBorder();

            clsAddGeometry clsAddGeometry = new clsAddGeometry();

            BlockReference rtnValue = null;

            // Open the Block table for read
            clsGetPointsRock clsGetPointsRock = new clsGetPointsRock();

            if (!acBlkTbl.Has(strBlockName))
            {
                List<Entity> lstEntity = new List<Entity>();

                double dblStartAngleDegrees = 0;

                lstEntity.Add(clsAddGeometry.AddRectangle(acTrans, acDb,
                                new Point2d(), 40, 30,
                                dblWidth,
                                strLineType,
                                dblStartAngleDegrees,
                                out lstPoint));

                rtnValue = CreateBlock(acTrans, acDb, lstEntity, strBlockName, acBlkTbl);

                rtnValue.Position = ptOrigin;
                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }
            else
            {
                double dblStartAngleDegrees = 0;
                lstPoint = clsAddGeometry.GetRectanglePoints(new Point2d(), 40, 30, dblStartAngleDegrees);

                clsAddBlock clsAddBlock = new clsAddBlock();
                rtnValue = clsAddBlock.InsertBlock(strBlockName, "0", intColor, acTrans, acDb);

                rtnValue.Position = ptOrigin;
                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }

            return rtnValue;
        }

        internal static string GetRockBlockName(int rockIndex, int subdivisions)
        {
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "Rock-{0}-{1}", rockIndex, subdivisions);
        }

        // Builds subdivided rock blocks; the name separates geometry with different edge counts.
        internal BlockReference BuildRock(Transaction acTrans, Database acDb, BlockTable acBlkTbl,
                                          string strLineType,
                                          Point3d ptOrigin, double dblRotation,
                                          int intColor, int intPos, double dblWidth,
                                          double dblScale, int subdivisions, out List<Point2d> lstPoint)
        {
            BlockReference rtnValue = null;
            clsGetPointsRock clsGetPointsRock = new clsGetPointsRock();
            lstPoint = clsGetPointsRock.SubdivideRock(clsGetPointsRock.GetRock(intPos), subdivisions);
            string strBlockName = GetRockBlockName(intPos, subdivisions);


            if (!acBlkTbl.Has(strBlockName))
            {
                clsAddGeometry clsAddGeometry = new clsAddGeometry();

                Polyline acPline = clsAddGeometry.AddPolyLine(acTrans, acDb, lstPoint, dblWidth);

                acPline.Linetype = strLineType;

                List<Entity> lstEntity = new List<Entity> { (Entity)acPline };

                rtnValue = CreateBlock(acTrans, acDb, lstEntity, strBlockName, acBlkTbl);

                rtnValue.Rotation = dblRotation;
                rtnValue.Position = ptOrigin;
                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }
            else
            {
                clsAddBlock clsAddBlock = new clsAddBlock();
                rtnValue = clsAddBlock.InsertBlock(strBlockName, "0", intColor, acTrans, acDb);
                rtnValue.Rotation = dblRotation;
                rtnValue.Position = ptOrigin;
                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }

            return rtnValue;
        }


        internal BlockReference BuildBorder(Transaction acTrans, Database acDb, BlockTable acBlkTbl, string strBlockName,
                                            int intColor, int intPos, double dblWidth,
                                            double dblScale, string strLineType, out List<Point2d> lstPoint)
        {
            clsGetPointsBorder clsGetPointsBorder = new clsGetPointsBorder();
            lstPoint = clsGetPointsBorder.GetBorder(intPos, false);

            return BuildBorder(acTrans, acDb, acBlkTbl, strBlockName,
                                            intColor, dblWidth,
                                         dblScale, strLineType, lstPoint);
        }

        internal BlockReference BuildBorder(Transaction acTrans, Database acDb, BlockTable acBlkTbl, string strBlockName,
                                            int intColor, double dblWidth,
                                            double dblScale, string strLineType, List<Point2d> lstPoint)
        {
            BlockReference rtnValue = null;


            if (!acBlkTbl.Has(strBlockName))
            {
                clsAddGeometry clsAddGeometry = new clsAddGeometry();

                Polyline acPline = clsAddGeometry.AddPolyLine(acTrans, acDb, lstPoint, dblWidth);

                acPline.Linetype = strLineType;

                List<Entity> lstEntity = new List<Entity> { (Entity)acPline };

                rtnValue = CreateBlock(acTrans, acDb, lstEntity, strBlockName, acBlkTbl);
                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }
            else
            {
                clsAddBlock clsAddBlock = new clsAddBlock();
                rtnValue = clsAddBlock.InsertBlock(strBlockName, "0", intColor, acTrans, acDb);

                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }

            return rtnValue;
        }

        internal BlockReference BuildShip(Transaction acTrans, Database acDb, BlockTable acBlkTbl, string strBlockName,
                                          int intColor, int intPos, double dblWidth,
                                          string strLineType, Boolean bolClosePolyline,
                                          out List<Point2d> lstPoint, Boolean bolIsVisible, out double dblScale)
        {
            dblScale = 24 * StaticRock.dblGameScale;

            clsGetPointsShip clsGetPointsShip = new clsGetPointsShip();
            lstPoint = clsGetPointsShip.GetShip(intPos);

            BlockReference rtnValue = null;

            if (!acBlkTbl.Has(strBlockName))
            {
                clsAddGeometry clsAddGeometry = new clsAddGeometry();

                Polyline acPline = clsAddGeometry.AddPolyLine(acTrans, acDb, lstPoint, dblWidth, strLineType, bolClosePolyline);

                acPline.Linetype = strLineType;

                List<Entity> lstEntity = new List<Entity> { (Entity)acPline };

                rtnValue = CreateBlock(acTrans, acDb, lstEntity, strBlockName, acBlkTbl);

                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }
            else
            {
                clsAddBlock clsAddBlock = new clsAddBlock();
                rtnValue = clsAddBlock.InsertBlock(strBlockName, "0", intColor, acTrans, acDb);

                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }

            rtnValue = acTrans.GetObject(rtnValue.ObjectId, OpenMode.ForWrite) as BlockReference;
            rtnValue.Visible = bolIsVisible;

            return rtnValue;
        }

        internal BlockReference BuildBullet(Transaction acTrans, Database acDb, BlockTable acBlkTbl, string strBlockName,
                                          int intColor, double dblScale)
        {
            BlockReference rtnValue = null;

            if (!acBlkTbl.Has(strBlockName))
            {
                List<Entity> lstEntity = CreateBullet(acTrans, acDb, acBlkTbl);

                rtnValue = CreateBlock(acTrans, acDb, lstEntity, strBlockName, acBlkTbl);

                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }
            else
            {
                clsAddBlock clsAddBlock = new clsAddBlock();
                rtnValue = clsAddBlock.InsertBlock(strBlockName, "0", intColor, acTrans, acDb);

                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }

            return rtnValue;
        }

        internal BlockReference BuildStar(Transaction acTrans, Database acDb, BlockTable acBlkTbl, string strBlockName,
                                          int intColor, double dblScale)
        {
            BlockReference rtnValue = null;

            if (!acBlkTbl.Has(strBlockName))
            {
                clsAddGeometry clsAddGeometry = new clsAddGeometry();

                List<Point2d> lstPoints = new List<Point2d> { new Point2d(), new Point2d() };
                Polyline acPline = clsAddGeometry.AddPolyLine(acTrans, acDb, lstPoints, 0);

                List<Entity> lstEntity = new List<Entity> { acPline };

                rtnValue = CreateBlock(acTrans, acDb, lstEntity, strBlockName, acBlkTbl);

                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }
            else
            {
                clsAddBlock clsAddBlock = new clsAddBlock();
                rtnValue = clsAddBlock.InsertBlock(strBlockName, "0", intColor, acTrans, acDb);

                rtnValue.ColorIndex = intColor;
                rtnValue.ScaleFactors = new Scale3d(dblScale, dblScale, dblScale);
            }

            return rtnValue;
        }

        internal BlockReference CreateBlock(Transaction acTrans, Database acDb,
                                            List<Entity> lstEntity,
                                            string strBlockName,
                                            BlockTable acBlkTbl)
        {
            if (!acBlkTbl.Has(strBlockName))
            {
                BlockTableRecord btr =
                    new BlockTableRecord { Name = strBlockName };

                ObjectId objId = acBlkTbl.ObjectId;

                if (objId.IsObjectIdValid(acDb))
                {
                    acBlkTbl = acTrans.GetObject(acBlkTbl.ObjectId, OpenMode.ForWrite) as BlockTable;

                    ObjectId btrId = acBlkTbl.Add(btr);
                    acTrans.AddNewlyCreatedDBObject(btr, true);

                    ObjectIdCollection objIdColl = new ObjectIdCollection();

                    for (int i = 0; i < lstEntity.Count; i++)
                        objIdColl.Add(lstEntity[i].ObjectId);

                    btr.AssumeOwnershipOf(objIdColl);

                    BlockTableRecord ms = (BlockTableRecord)acTrans.GetObject(acBlkTbl[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    BlockReference br = new BlockReference(Point3d.Origin, btrId);

                    ms.AppendEntity(br);

                    acTrans.AddNewlyCreatedDBObject(br, true);

                    return br;
                }
            }

            return null;
        }

        internal BlockReference InsertBlock(string strBlockname, string strLayerName, int intColor,
                                          Transaction acTrans, Database acDb)
        {
            BlockReference rtnValue = null;
            {
                // Open the Block table for read
                BlockTable acBlkTbl = default;

                try
                {
                    acBlkTbl = (BlockTable)acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead);
                }
                catch (System.Exception)
                {
                    return null;
                }

                ObjectId blkRecId = ObjectId.Null;
                if (acBlkTbl.Has(strBlockname))
                {
                    blkRecId = acBlkTbl[strBlockname];
                }
                // Insert the block into the current space
                if (blkRecId != ObjectId.Null)
                {
                    BlockReference acBlkRef = new BlockReference(Point3d.Origin, blkRecId) { Layer = strLayerName };
                    acBlkRef.ColorIndex = intColor;
                    BlockTableRecord btr = (BlockTableRecord)acTrans.GetObject(acBlkTbl[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
                    btr.AppendEntity(acBlkRef);
                    acTrans.AddNewlyCreatedDBObject(acBlkRef, true);
                    rtnValue = acBlkRef;
                }
            }

            return rtnValue;
        }

        internal List<Entity> CreateBullet(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            // Open the Block table record Model space for write
            BlockTableRecord acBlkTblRec = acTrans.GetObject(acBlkTbl[BlockTableRecord.ModelSpace],
                                            OpenMode.ForWrite) as BlockTableRecord;

            clsAddGeometry clsAddGeometry = new clsAddGeometry();
            Entity acCircle = clsAddGeometry.AddCircle(acTrans, acDb, 1, 0, "Continuous");

            clsAddHatch clsAddHatch = new clsAddHatch();
            string strPattern = "Solid";

            Hatch acHatch = clsAddHatch.ProcessHatch(acTrans, acDb, acBlkTblRec,
                                                    strPattern, 1, acCircle);

            List<Entity> lstEntity = new List<Entity> { (Entity)acCircle, (Entity)acHatch };

            return lstEntity;
        }
    }
}