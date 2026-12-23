using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameBuild.Cache;
using AutoRoids.GameBuild.Geometry;
using AutoRoids.GameBuild.GetPoints;
using System.Collections.Generic;

namespace AutoRoids.Engine.EngineLevel
{
    internal class clsCreateEngineShip
    {
        // Builds or retrieves the ship and shield blocks used to initialize the engine state.
        internal EngineShip CreateShip(Transaction acTrans, Database acDb, BlockTable acBlkTbl)
        {
            clsCacheLevelBlocks cache = new clsCacheLevelBlocks(acTrans, acDb, "Ship");

            double dblWidth = StaticRock.dblShipLineWidth;

            // Color Index
            int intShip = 3;
            int intThrust = 2;
            int intShield = 2;

            double dblScale = 0.0;
            double dblDistance = 1.0;

            BlockReference acBlkRefShip = GetShipBlock(cache, acTrans, acDb, acBlkTbl, "Ship", intShip, 0, dblWidth, "Continuous", true, out List<Point2d> lstPointShip, true, out dblScale);
            BlockReference acBlkRefThrust = GetShipBlock(cache, acTrans, acDb, acBlkTbl, "Thrust", intThrust, 1, dblWidth, "Continuous", false, out List<Point2d> lstPointThrust, false, out dblScale);

            BlockReference acBlkRefInside = GetShipBlock(cache, acTrans, acDb, acBlkTbl, "Inside", intShield, 2, dblWidth, "Dashed", true, out List<Point2d> lstPointInside, false, out dblScale);
            BlockReference acBlkRefOutside = GetShipBlock(cache, acTrans, acDb, acBlkTbl, "Outside", intShield, 3, dblWidth, "Dashed", true, out List<Point2d> lstPointOutside, false, out dblScale);

            List<BlockReference> lstBlkRefShip = new List<BlockReference> { acBlkRefShip, acBlkRefThrust };
            List<BlockReference> lstBlkRefShield = new List<BlockReference> { acBlkRefInside, acBlkRefOutside };

            List<List<Point2d>> lstLstOriginalShip = new List<List<Point2d>> { lstPointShip, lstPointThrust };
            List<List<Point2d>> lstLstOriginalShield = new List<List<Point2d>> { lstPointInside, lstPointOutside };

            List<double> lstRotationShield = new List<double> { 0, 0 };

            EngineShip EngineShip = new EngineShip(lstBlkRefShip,
                                                   lstBlkRefShield,
                                                   lstLstOriginalShip,
                                                   lstLstOriginalShield,
                                                   lstRotationShield,
                                                   dblScale, dblDistance);
            return EngineShip;
        }

        // Gets a cached ship block or creates and caches a newly configured block.
        private BlockReference GetShipBlock(clsCacheLevelBlocks cache, Transaction acTrans, Database acDb,
                                            BlockTable acBlkTbl, string blockName, int color, int position,
                                            double width, string lineType, bool closePolyline,
                                            out List<Point2d> points, bool visible, out double scale)
        {
            BlockReference block = cache.GetBlock(acBlkTbl, blockName);
            if (block == null)
            {
                clsAddBlock clsAddBlock = new clsAddBlock();
                block = clsAddBlock.BuildShip(acTrans, acDb, acBlkTbl, blockName, color, position, width,
                                              lineType, closePolyline, out points, visible, out scale);
                cache.AddBlock(block);
            }
            else
            {
                clsGetPointsShip clsGetPointsShip = new clsGetPointsShip();
                points = clsGetPointsShip.GetShip(position);
                scale = 24 * StaticRock.dblGameScale;
            }

            block.Position = Point3d.Origin;
            block.Rotation = 0;
            block.ColorIndex = color;
            block.ScaleFactors = new Scale3d(scale);
            block.Visible = visible;
            return block;
        }

        // Leaves the main ship visible while hiding the thrust and shield blocks.
        internal void HideDefault(Transaction acTrans, List<BlockReference> lstBlkRefShip, List<BlockReference> lstBlkRefShield)
        {
            for (int i = 0; i < lstBlkRefShip.Count; i++)
            {
                if (i == 0)
                    (acTrans.GetObject(lstBlkRefShip[i].ObjectId, OpenMode.ForWrite) as BlockReference).Visible = true;
                else
                    (acTrans.GetObject(lstBlkRefShip[i].ObjectId, OpenMode.ForWrite) as BlockReference).Visible = false;
            }

            for (int i = 0; i < lstBlkRefShield.Count; i++)
                (acTrans.GetObject(lstBlkRefShield[1].ObjectId, OpenMode.ForWrite) as BlockReference).Visible = false;
        }

        // Hides every ship and shield block reference in the supplied lists.
        internal void HideAll(Transaction acTrans, List<BlockReference> lstBlkRefShip, List<BlockReference> lstBlkRefShield)
        {
            for (int i = 0; i < lstBlkRefShip.Count; i++)
            {
                (acTrans.GetObject(lstBlkRefShip[i].ObjectId, OpenMode.ForWrite) as BlockReference).Visible = false;
            }

            for (int i = 0; i < lstBlkRefShield.Count; i++)
                (acTrans.GetObject(lstBlkRefShield[1].ObjectId, OpenMode.ForWrite) as BlockReference).Visible = false;
        }
    }
}