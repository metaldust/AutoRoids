using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using System;
using System.Collections.Generic;
using Application = Autodesk.AutoCAD.ApplicationServices.Application;

namespace AutoRoids.GameBuild.Geometry
{
    internal class clsAddGeometry
    {
        internal Polyline AddPolyLine(Transaction acTrans, Database acDb, List<Point2d> lstPoint, int intColor, double dblWidth = 0,
                                      string strLineType = "Continuous", Boolean bolClosePolyline = true)
        {
            intColor = 0;

            LoadLinetype(strLineType);

            BlockTable acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead) as BlockTable;
            // Open the Block table record Model space for write
            BlockTableRecord acBlkTblRec = acTrans.GetObject(acBlkTbl[BlockTableRecord.ModelSpace],
                                            OpenMode.ForWrite) as BlockTableRecord;

            Polyline acPline = new Polyline
            {
                Color = Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, (Int16)intColor),
                Linetype = strLineType
            };

            acPline.SetDatabaseDefaults();

            for (int i = 0; i < lstPoint.Count; i++)
                acPline.AddVertexAt(i, new Point2d(lstPoint[i].X, lstPoint[i].Y), 0, dblWidth, dblWidth);

            if (bolClosePolyline && lstPoint.Count > 2)
                acPline.Closed = true;

            // Add the new object to the block table record and the transaction
            acBlkTblRec.AppendEntity(acPline);
            acTrans.AddNewlyCreatedDBObject(acPline, true);

            acPline = acTrans.GetObject(acPline.ObjectId, OpenMode.ForWrite) as Polyline;

            return acPline;
        }

        internal Entity AddCircle(Transaction acTrans, Database acDb, double dblSize, int intColor, double dblWidth = 0, string strLineType = "Continuous")
        {
            LoadLinetype(strLineType);

            BlockTable acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead) as BlockTable;
            // Open the Block table record Model space for write
            BlockTableRecord acBlkTblRec = acTrans.GetObject(acBlkTbl[BlockTableRecord.ModelSpace],
                                            OpenMode.ForWrite) as BlockTableRecord;

            Circle acCircle = new Circle
            {
                Color = Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, (Int16)intColor),
                Radius = dblSize,
                Linetype = strLineType,
                LineWeight = LineWeight.LineWeight030
            };

            // Add the new object to the block table record and the transaction
            acBlkTblRec.AppendEntity(acCircle);
            acTrans.AddNewlyCreatedDBObject(acCircle, true);

            // acPline = acTrans.GetObject(acPline.ObjectId, OpenMode.ForWrite) as Polyline;

            return acCircle;
        }

        public static void LoadLinetype(string strLineType)
        {
            // Get the current document and database
            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            Database acCurDb = acDoc.Database;

            // Start a transaction
            using (Transaction acTrans = acCurDb.TransactionManager.StartTransaction())
            {
                // Open the Linetype table for read
                LinetypeTable acLineTypTbl;
                acLineTypTbl = acTrans.GetObject(acCurDb.LinetypeTableId,
                                                    OpenMode.ForRead) as LinetypeTable;

                if (acLineTypTbl.Has(strLineType) == false)
                {
                    // Load the Center Linetype
                    acCurDb.LoadLineTypeFile(strLineType, "acad.lin");
                }

                // Save the changes and dispose of the transaction
                acTrans.Commit();
            }
        }

        internal DBPoint AddPoint(Transaction acTrans, Database acDb, Point2d ptPoint, int intColor)
        {
            BlockTable acBlkTbl = acTrans.GetObject(acDb.BlockTableId, OpenMode.ForRead) as BlockTable;
            // Open the Block table record Model space for write
            BlockTableRecord acBlkTblRec = acTrans.GetObject(acBlkTbl[BlockTableRecord.ModelSpace],
                                            OpenMode.ForWrite) as BlockTableRecord;

            DBPoint acPoint = new DBPoint
            {
                Color = Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, (Int16)intColor),
                Position = ptPoint.ToPoint3d()
            };

            acPoint.SetDatabaseDefaults();

            // Add the new object to the block table record and the transaction
            acBlkTblRec.AppendEntity(acPoint);
            acTrans.AddNewlyCreatedDBObject(acPoint, true);

            return acPoint;
        }



        internal Polyline AddPolygon(Transaction acTrans, Database acDb,
                                     Point2d ptCenter, int intSides, double dblRadius,
                                     int intColor, double dblWidth,
                                     string strLineType,
                                     double dblStartAngleDegrees,
                                     out List<Point2d> lstPoint)
        {
            lstPoint = GetPolygonPoints(ptCenter, intSides, dblRadius, dblStartAngleDegrees);

            return AddPolyLine(acTrans, acDb, lstPoint, intColor, dblWidth, strLineType, true);
        }

        internal Polyline AddRectangle(Transaction acTrans, Database acDb,
                                       Point2d ptCenter, double dblWidth, double dblHeight,
                                       int intColor, double dblLineWidth,
                                       string strLineType,
                                       double dblStartAngleDegrees,
                                       out List<Point2d> lstPoint)
        {
            lstPoint = GetRectanglePoints(ptCenter, dblWidth, dblHeight, dblStartAngleDegrees);

            return AddPolyLine(acTrans, acDb, lstPoint, intColor, dblLineWidth, strLineType, true);
        }

        internal List<Point2d> GetPolygonPoints(Point2d ptCenter, int intSides, double dblRadius, double dblStartAngleDegrees)
        {
            List<Point2d> lstPoint = new List<Point2d>();
            double dblStep = 360.0 / intSides;

            for (int i = 0; i < intSides; i++)
            {
                double dblAngle = (dblStartAngleDegrees + (i * dblStep)).ToRadians();
                double dblX = ptCenter.X + (Math.Cos(dblAngle) * dblRadius);
                double dblY = ptCenter.Y + (Math.Sin(dblAngle) * dblRadius);
                lstPoint.Add(new Point2d(dblX, dblY));
            }

            return lstPoint;
        }

        internal List<Point2d> GetRectanglePoints(Point2d ptCenter, double dblWidth, double dblheight, double dblStartAngleDegrees)
        {
            double dblHalfWidth = dblWidth / 2.0;
            double dblHalfHeight = dblheight / 2.0;

            List<Point2d> lstPoint = new List<Point2d>
            {
                new Point2d(ptCenter.X - dblHalfWidth, ptCenter.Y - dblHalfHeight),
                new Point2d(ptCenter.X + dblHalfWidth, ptCenter.Y - dblHalfHeight),
                new Point2d(ptCenter.X + dblHalfWidth, ptCenter.Y + dblHalfHeight),
                new Point2d(ptCenter.X - dblHalfWidth, ptCenter.Y + dblHalfHeight)
            };

            if (Math.Abs(dblStartAngleDegrees) <= 0.0000001)
                return lstPoint;

            double dblAngle = dblStartAngleDegrees.ToRadians();
            double dblCos = Math.Cos(dblAngle);
            double dblSin = Math.Sin(dblAngle);

            for (int i = 0; i < lstPoint.Count; i++)
            {
                double dx = lstPoint[i].X - ptCenter.X;
                double dy = lstPoint[i].Y - ptCenter.Y;

                double rx = (dx * dblCos) - (dy * dblSin);
                double ry = (dx * dblSin) + (dy * dblCos);

                lstPoint[i] = new Point2d(ptCenter.X + rx, ptCenter.Y + ry);
            }

            return lstPoint;
        }
    }
}