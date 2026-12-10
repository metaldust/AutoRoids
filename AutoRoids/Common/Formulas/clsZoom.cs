using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Application = Autodesk.AutoCAD.ApplicationServices.Core.Application;

namespace AutoRoids.Common.Formulas
{
    // View navigation helper for camera centering on gameplay entities.
    internal class clsZoom
    {
        // Centers current view on a given world point.
        public void ZoomToPoint(Point3d pt)
        {
            Document acDoc = Application.DocumentManager.MdiActiveDocument;
            Database acDb = acDoc.Database;

            Editor acEd = acDoc.Editor;

            using (var view = acEd.GetCurrentView())
            {
                // Build transform from UCS/world into display coordinate system,
                // then place target point at current view center.
                var UCS2DCS =
                    (Matrix3d.Rotation(-view.ViewTwist, view.ViewDirection, view.Target) *
                    Matrix3d.Displacement(view.Target - Point3d.Origin) *
                    Matrix3d.PlaneToWorld(view.ViewDirection)).Inverse() *
                    acEd.CurrentUserCoordinateSystem;
                var center = pt.TransformBy(UCS2DCS);
                view.CenterPoint = new Point2d(center.X, center.Y);
                acEd.SetCurrentView(view);
            }
        }
    }
}