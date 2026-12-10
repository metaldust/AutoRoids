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

        internal Polyline GetPolyline(Transaction acTrans, Database acDb, List<Point2d> lstPoint,
                                       int intColor, double dblWidth, string strLineType)
        {
            if (lstPolyline == null)
                lstPolyline = new List<Polyline>();

            if (lstVisible == null)
                lstVisible = new List<Boolean>();

            Polyline acPline = null;

            if (intPolyline < lstPolyline.Count)
            {
                acPline = lstPolyline[intPolyline];
                ModifyPolyline(acTrans, acPline, lstPoint, intColor, dblWidth);
                lstVisible[intPolyline] = true;
            }
            else
            {
                clsAddGeometry clsPolylineAdd = new clsAddGeometry();
                acPline = clsPolylineAdd.AddPolyLine(acTrans, acDb, lstPoint, dblWidth, strLineType);

                lstPolyline.Add(acPline);
                lstVisible.Add(true);
            }

            intPolyline++;

            return acPline;
        }

        internal void ModifyPolyline(Transaction acTrans, Polyline acPoly, List<Point2d> lstPoint,
                                     int intColor, double dblWidth)
        {
            if (acPoly.ObjectId.IsValid && !acPoly.ObjectId.IsErased)
            {
                acPoly = acTrans.GetObject(acPoly.ObjectId, OpenMode.ForWrite) as Polyline;

                if (!HasValidPolylinePoints(lstPoint))
                {
                    acPoly.Visible = false;
                    return;
                }

                acPoly.Color = Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, (Int16)intColor);

                int intTargetVertices = lstPoint.Count;

                while (acPoly.NumberOfVertices > intTargetVertices)
                    acPoly.RemoveVertexAt(acPoly.NumberOfVertices - 1);

                while (acPoly.NumberOfVertices < intTargetVertices)
                {
                    int intIndex = acPoly.NumberOfVertices;
                    acPoly.AddVertexAt(intIndex, lstPoint[intIndex], 0, 0, 0);
                }

                for (int i = 0; i < intTargetVertices; i++)
                    acPoly.SetPointAt(i, lstPoint[i]);

                acPoly.ConstantWidth = dblWidth;

                acPoly.Visible = true;
            }
        }

        private bool HasValidPolylinePoints(List<Point2d> lstPoint)
        {
            if (lstPoint == null || lstPoint.Count < 2)
                return false;

            Point2d ptFirst = lstPoint[0];

            for (int i = 1; i < lstPoint.Count; i++)
            {
                if (!ptFirst.IsEqualTo(lstPoint[i]))
                    return true;
            }

            return false;
        }

        internal void HidePolyline(Transaction acTrans)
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

        private int GetCount()
        {
            int intLineCount = 0;
            if (StaticRock.lstBoundingBox.Count > 0)
            {
                for (int i = 0; i < StaticRock.lstBoundingBox.Count; i++)
                {
                    intLineCount++;
                }
            }

            return intLineCount;
        }
    }
}