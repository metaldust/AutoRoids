using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.GameLoop.Collision;
using System.Collections.Generic;

namespace AutoRoids.CustomClass.Engine
{
    internal class EngineBackGround
    {
        internal readonly List<BlockReference> lstBlkRef;
        internal readonly ObjectId outsideBorderId;
        internal readonly ObjectId insideBorderId;
        private readonly List<BlockReference> lstStar;
        private readonly List<Point2d> lstStarOrig;
        private readonly List<Point2d> lstStarCurr;

        // Initializes background references and snapshots of star positions.
        internal EngineBackGround(List<BlockReference> lstBlkRefStar,
                                  List<BlockReference> lstBlkRefBorder,
                                  List<Point2d> lstPointOutside,
                                  List<Point2d> lstPointInside)

        {
            lstBlkRef = new List<BlockReference>();
            outsideBorderId = lstBlkRefBorder[0].ObjectId;
            insideBorderId = lstBlkRefBorder[1].ObjectId;

            for (int i = 0; i < lstBlkRefStar.Count; i++)
                lstBlkRef.Add(lstBlkRefStar[i]);

            // Copy to Star for Physics
            lstStar = new List<BlockReference>();
            lstStarOrig = new List<Point2d>();
            lstStarCurr = new List<Point2d>();

            for (int i = 0; i < lstBlkRefStar.Count; i++)
            {
                lstStar.Add(lstBlkRefStar[i]);
                lstStarOrig.Add(lstBlkRefStar[i].Position.ToPoint2d());
                lstStarCurr.Add(lstBlkRefStar[i].Position.ToPoint2d());
            }

            for (int i = 0; i < lstBlkRefBorder.Count; i++)
                lstBlkRef.Add(lstBlkRefBorder[i]); ;
        }

        internal void UpdateStarVisibility(Transaction transaction, IReadOnlyList<EngineRock> rocks,
                                           bool hideCovered, clsTrim trim)
        {
            // The first background object is Earth, not a star.
            for (int i = 1; i < lstStar.Count; i++)
            {
                BlockReference reference = lstStar[i];
                if (!reference.IsValid(transaction))
                    continue;
                BlockReference star = (BlockReference)transaction.GetObject(reference.ObjectId, OpenMode.ForRead);
                Point2d point = star.Position.ToPoint2d();
                bool covered = false;
                if (hideCovered && trim.IsInsideBorder(point))
                {
                    foreach (EngineRock rock in rocks)
                    {
                        List<Point2d> bounds = rock.lstBoundingBox;
                        if (point.X >= bounds[0].X && point.X <= bounds[2].X &&
                            point.Y >= bounds[0].Y && point.Y <= bounds[2].Y &&
                            clsRockOcclusion.Contains(rock.lstMatrix3d, point, Tolerance.Global.EqualPoint))
                        {
                            covered = true;
                            break;
                        }
                    }
                }
                if (star.Visible == covered)
                {
                    if (!star.IsWriteEnabled)
                        star.UpgradeOpen();
                    star.Visible = !covered;
                }
            }
        }
    }
}