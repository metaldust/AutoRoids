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
    // Polyline cache for gravity/vector lines.
    // Reuses entities and toggles visibility by frame index usage.
    internal class clsCacheGetVector
    {
        internal static List<Polyline> lstPolyline;
        internal static List<Boolean> lstVisible;
        internal static int intPolyline;

        // Returns a vector polyline for current slot (reuse-first pool behavior).
        internal Polyline GetPolyline(Transaction acTrans, Database acDb, List<Point2d> lstPoint,
                                       int intColor, double dblWidth)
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
                acPline = clsPolylineAdd.AddPolyLine(acTrans, acDb, lstPoint, dblWidth);

                lstPolyline.Add(acPline);
                lstVisible.Add(true);
            }

            intPolyline++;

            return acPline;
        }

        // Updates existing vector line geometry when vertex count already matches.
        internal void ModifyPolyline(Transaction acTrans, Polyline acPoly, List<Point2d> lstPoint,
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
            }
        }

        // Hides all vector polylines currently marked visible.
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

        // Hides pooled vector polylines beyond active count for this frame.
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

        // Computes expected line count from current vector debug model data.
        private int GetCount()
        {
            int intLineCount = 0;
            if (StaticRock.lstVector.Count > 0)
            {
                for (int i = 0; i < StaticRock.lstVector.Count; i++)
                {
                    EngineVector EngineBoundingBox = StaticRock.lstVector[i];
                    intLineCount += EngineBoundingBox.lstLine.Count;
                }
            }

            return intLineCount;
        }
    }
}