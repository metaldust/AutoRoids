using Autodesk.AutoCAD.Colors;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Geometry;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    internal class clsCacheGetBoundingBox
    {
        internal static List<Polyline> lstPolyline;
        internal static List<Boolean> lstVisible;
        internal static int intPolyline;
        private static ObjectId databaseId;

        // Reuses or creates a cached polyline for the requested bounding box.
        internal Polyline GetBoundingBox(Transaction acTrans, Database acDb, List<Point2d> lstPoint,
                                       int intColor, double dblWidth, clsBlockDisplayCache displayCache)
        {
            // Managed database wrappers can differ for the same native drawing.
            if (databaseId != acDb.BlockTableId)
            {
                lstPolyline = null;
                lstVisible = null;
                intPolyline = 0;
                databaseId = acDb.BlockTableId;
            }

            if (lstPolyline == null)
                lstPolyline = new List<Polyline>();

            if (lstVisible == null)
                lstVisible = new List<Boolean>();

            Polyline acPline = null;

            if (intPolyline < lstPolyline.Count)
            {
                acPline = lstPolyline[intPolyline];
                if (lstPoint.Count == 2)
                {
                    clsBlockDisplayCache.DisplayState state = clsBlockDisplayCache.DisplayState.DebugLine(lstPoint[0], lstPoint[1], intColor, dblWidth);
                    if (displayCache.NeedsUpdate(acPline.ObjectId, state) &&
                        ModifyBoundingBox(acTrans, acPline, lstPoint, intColor, dblWidth))
                        displayCache.Remember(acPline.ObjectId, state);
                }
                else
                    ModifyBoundingBox(acTrans, acPline, lstPoint, intColor, dblWidth);
                lstVisible[intPolyline] = true;
            }
            else
            {
                clsAddGeometry clsPolylineAdd = new clsAddGeometry();
                acPline = clsPolylineAdd.AddPolyLine(acTrans, acDb, lstPoint, intColor, dblWidth);

                lstPolyline.Add(acPline);
                lstVisible.Add(true);
            }

            intPolyline++;

            return acPline;
        }

        // Updates a cached bounding polyline's geometry, color, width, and visibility.
        internal bool ModifyBoundingBox(Transaction acTrans, Polyline acPoly, List<Point2d> lstPoint,
                                     int intColor, double dblWidth)
        {
            if (acPoly.ObjectId.IsValid && !acPoly.ObjectId.IsErased)
            {
                acPoly = acTrans.GetObject(acPoly.ObjectId, OpenMode.ForWrite) as Polyline;

                acPoly.Color = Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, (Int16)intColor);

                if (acPoly.NumberOfVertices == lstPoint.Count)
                {
                    for (int i = 0; i < lstPoint.Count; i++)
                        acPoly.SetPointAt(i, lstPoint[i]);
                }

                acPoly.ConstantWidth = dblWidth;

                acPoly.Visible = true;
                return acPoly.NumberOfVertices == lstPoint.Count;
            }
            return false;
        }

        // Hides all currently visible cached bounding polylines.
        internal void HideBoundingBox(Transaction acTrans)
        {
            if (lstPolyline != null)
            {
                if (lstVisible.Contains(true))
                {
                    for (int i = 0; i < lstPolyline.Count; i++)
                    {
                        Polyline acPoly = lstPolyline[i];

                        if (lstVisible[i] == true)
                        {
                            if (acPoly.ObjectId.IsValid && !acPoly.ObjectId.IsErased)
                            {
                                acPoly = acTrans.GetObject(acPoly.ObjectId, OpenMode.ForWrite) as Polyline;
                                acPoly.Visible = false;
                                lstVisible[i] = false;
                            }
                        }
                    }
                }
            }
        }

        // Hides cached bounding polylines beyond the active bounding-box line count.
        internal void HideRemaining(Transaction acTrans)
        {
            if (lstPolyline != null)
            {
                int intTotal = GetCount();
                int intPline = lstPolyline.Count;

                {
                    for (int i = intTotal; i < intPline; i++)
                    {
                        if (lstVisible[i])
                        {
                            Polyline acPline = lstPolyline[i];
                            acPline = acTrans.GetObject(acPline.ObjectId, OpenMode.ForWrite) as Polyline;
                            acPline.Visible = false;
                            lstVisible[i] = false;
                        }
                    }
                }
            }
        }

        // Counts the line entities represented by the active engine bounding boxes.
        private int GetCount()
        {
            int intLineCount = 0;
            if (StaticRock.lstBoundingBox.Count > 0)
            {
                for (int i = 0; i < StaticRock.lstBoundingBox.Count; i++)
                {
                    EngineBoundingBox EngineBoundingBox = StaticRock.lstBoundingBox[i];
                    intLineCount += EngineBoundingBox.lstLine.Count;
                }
            }

            return intLineCount;
        }
    }
}