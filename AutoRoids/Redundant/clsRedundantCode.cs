using Autodesk.AutoCAD.Geometry;

namespace AutoRoids.Redundant
{
    internal static class clsRedundantCode
    {
        // Archived redundant game-loop snippets removed during cleanup.

        // Previous duplicate assignment pattern from rock update loop:
        // lstEngineRock[i] = clsGravityOrbit.UpdateRockOrbit(engineRock);
        // ... mutate engineRock ...
        // lstEngineRock[i] = engineRock;

        // Previous per-iteration object creation in rock update loop:
        // clsWrap clsWrap = new clsWrap(); inside for each rock.

        // Previous duplicate bounding-box pass in update loop:
        // private void SetBoundingBox(Transaction acTrans, Database acDb)
        // {
        //     if (!StaticRock.bolBoundingBox)
        //     {
        //         clsCacheGetBoundingBox clsCacheGetBoundingBox = new clsCacheGetBoundingBox();
        //         clsCacheGetBoundingBox.HidePolyline(acTrans);
        //     }
        //     else
        //     {
        //         // placeholder path
        //     }
        // }

        // Previous repeated assignment in ship update:
        // EngineShip.ptBlockOrigin = pt;
        // EngineShip.dblCurrentRotation = dblAngle;
        // repeated inside a loop over ship blocks.

        // Archived unreferenced methods (kept here as notes by request):

        // clsGravityOrbit.Orbit(EngineRock, Point2d, Point2d)
        // - Legacy exact circular-orbit helper that is no longer called.

        // clsGravityOrbit.IsRockNearBorder(EngineRock)
        // - Legacy inner-border check replaced by current border flow.

        // clsGravityOrbit.BlendPoint(Point2d, Point2d, double)
        // - Legacy point interpolation helper no longer used.

        // clsTimerEvents.PrintTime(double)
        // - Legacy moving-average timer utility no longer used.

        // clsZoom.ZoomScale()
        // - Legacy fixed zoom helper currently unreferenced.

        internal static Point2d PreservePoint(Point2d pt)
        {
            return pt;
        }
    }
}
