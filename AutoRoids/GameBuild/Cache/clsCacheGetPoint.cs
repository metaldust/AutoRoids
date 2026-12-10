using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.GameBuild.Geometry;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    // DBPoint cache used for lightweight debug/marker rendering without constant reallocation.
    internal class clsCacheGetPoint
    {
        internal static List<DBPoint> lstPoint;
        internal static int intPoint;

        // Returns a point entity for current frame index, reusing pooled entries when possible.
        internal DBPoint GetPoint(Transaction acTrans, Database acDb, Point2d pt)
        {
            if (lstPoint == null)
                lstPoint = new List<DBPoint>();

            DBPoint acPoint = null;

            if (intPoint < lstPoint.Count)
            {
                acPoint = lstPoint[intPoint];
                ModifyPoint(acTrans, acPoint, pt);
            }
            else
            {
                clsAddGeometry clsPolylineAdd = new clsAddGeometry();
                acPoint = clsPolylineAdd.AddPoint(acTrans, acDb, pt);

                lstPoint.Add(acPoint);
            }

            intPoint++;

            return acPoint;
        }

        // Updates a cached point's position and ensures visibility.
        internal void ModifyPoint(Transaction acTrans, DBPoint acPoint, Point2d pt)
        {
            acPoint = acTrans.GetObject(acPoint.ObjectId, OpenMode.ForWrite) as DBPoint;

            // acPoint.Color = Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, (Int16)intColor);

            acPoint.Position = pt.ToPoint3d();

            acPoint.Visible = true;
        }

        // Hides all cached points at end-of-frame when they are not actively used.
        internal void HidePoint(Transaction acTrans)
        {
            if (lstPoint != null)
            {
                for (int i = 0; i < lstPoint.Count; i++)
                {
                    DBPoint acPoint = lstPoint[i];
                    if (acPoint.ObjectId.IsValid && !acPoint.ObjectId.IsErased)
                    {
                        if (acPoint.Visible == true)
                        {
                            acPoint = acTrans.GetObject(acPoint.ObjectId, OpenMode.ForWrite) as DBPoint;
                            acPoint.Visible = false;
                        }
                    }
                }
            }
        }
    }
}