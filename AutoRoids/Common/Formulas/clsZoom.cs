using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using System;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoRoids.Common.Formulas
{
    internal class clsZoom
    {
        // Centers the active AutoCAD view on a 3D point.
        public void ZoomToPoint(Point3d pt)
        {
            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            Database acDb = acDoc.Database;

            Editor acEd = acDoc.Editor;

            using (ViewTableRecord view = acEd.GetCurrentView())
            {
                Matrix3d UCS2DCS =
                    (Matrix3d.Rotation(-view.ViewTwist, view.ViewDirection, view.Target) *
                    Matrix3d.Displacement(view.Target - Point3d.Origin) *
                    Matrix3d.PlaneToWorld(view.ViewDirection)).Inverse() *
                    acEd.CurrentUserCoordinateSystem;
                Point3d center = pt.TransformBy(UCS2DCS);
                view.CenterPoint = new Point2d(center.X, center.Y);
                acEd.SetCurrentView(view);
            }
        }

        // Reduces the active view dimensions to zoom the view out.
        public void ZoomScale()
        {
            Double dblScale = 3;
            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            Database acDb = acDoc.Database;

            Editor acEd = acDoc.Editor;

            using (ViewTableRecord view = acEd.GetCurrentView())
            {
                view.Width /= dblScale;
                view.Height /= dblScale;
                acEd.SetCurrentView(view);
            }
        }
    }
}