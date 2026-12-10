using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.GameBuild.Geometry;
using System.Collections.Generic;

namespace AutoRoids.GameBuild.Cache
{
    internal class clsCacheGetPoint
    {
        internal static List<DBPoint> lstPoint;
        internal static int intPoint;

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

        internal void ModifyPoint(Transaction acTrans, DBPoint acPoint, Point2d pt)
        {
            acPoint = acTrans.GetObject(acPoint.ObjectId, OpenMode.ForWrite) as DBPoint;

            // acPoint.Color = Color.FromColorIndex(Autodesk.AutoCAD.Colors.ColorMethod.ByAci, (Int16)intColor);

            acPoint.Position = pt.ToPoint3d();

            acPoint.Visible = true;
        }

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