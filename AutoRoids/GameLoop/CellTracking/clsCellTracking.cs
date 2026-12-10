using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.CellTracking
{
    // Handles dynamic spatial cell partitioning for collision candidate generation
    // and optional debug visualization overlays.
    internal class clsCellTracking
    {
        // Default and clamp range for spatial grid cell size.
        // The size is auto-adjusted at runtime based on object dimensions.
        private const double dblGridCellSizeDefault = 300.0;
        private const double dblGridCellSizeMin = 80.0;
        private const double dblGridCellSizeMax = 300.0;

        // Multiplier used when deriving target cell size from median rock size.
        // Larger values yield fewer, larger cells; smaller values yield finer grids.
        private const double dblGridCellSizeObjectScale = 2.0;

        // Hysteresis threshold to avoid resizing the grid every frame for small fluctuations.
        // Example: 0.15 means target must differ by >=15% before applying.
        private const double dblGridCellResizeThreshold = 0.15;

        // Spatial grid map:
        // key   = packed (cellX, cellY)
        // value = list of indices into StaticRock.lstEngineRock that overlap that cell
        private readonly Dictionary<long, List<int>> _spatialGrid = new Dictionary<long, List<int>>();

        // Unique candidate collision pairs built from shared cell occupancy.
        // Each pair key is order-independent (i,j == j,i).
        private readonly HashSet<long> _candidatePairs = new HashSet<long>();

        // Instance cell size used for all coordinate->cell mapping in this tracker.
        private double _dblGridCellSize = dblGridCellSizeDefault;

        // Latest grid size exposed for UI diagnostics (FPS panel "Cell").
        private static double _dblGridCellSizeCurrent = dblGridCellSizeDefault;

        // Read-only candidate set consumed by collision code.
        internal IReadOnlyCollection<long> CandidatePairs => _candidatePairs;

        // Returns latest cell size for diagnostics/debug display.
        internal static double GetGridCellSize()
        {
            return _dblGridCellSizeCurrent;
        }

        // Rebuilds the spatial grid and candidate pair list for the current frame.
        //
        // Flow:
        // 1) Normalize null input to empty list
        // 2) Clear prior frame state
        // 3) Update dynamic cell size from current rock dimensions
        // 4) Insert each active rock into every overlapped cell
        // 5) While inserting, generate unique same-cell pair candidates
        // 6) Draw optional debug overlay for cells/lines
        internal void BuildRockCandidatePairs(List<EngineRock> lstEngineRock)
        {
            lstEngineRock = lstEngineRock ?? new List<EngineRock>();

            _spatialGrid.Clear();
            _candidatePairs.Clear();

            UpdateDynamicGridCellSize(lstEngineRock);

            for (int i = 0; i < lstEngineRock.Count; i++)
            {
                EngineRock rock = lstEngineRock[i];
                if (rock == null || rock.bolExploded)
                    continue;

                if (!TryGetRockBounds(rock, out double left, out double right, out double bottom, out double top))
                    continue;

                int minX = GetCell(left);
                int maxX = GetCell(right);
                int minY = GetCell(bottom);
                int maxY = GetCell(top);

                // Add this rock index into every cell overlapped by its AABB.
                // Any existing rock indices already in a cell become candidate pairs.
                for (int cellX = minX; cellX <= maxX; cellX++)
                {
                    for (int cellY = minY; cellY <= maxY; cellY++)
                    {
                        long cellKey = MakeCellKey(cellX, cellY);
                        if (!_spatialGrid.TryGetValue(cellKey, out List<int> lstIndex))
                        {
                            lstIndex = new List<int>();
                            _spatialGrid[cellKey] = lstIndex;
                        }

                        for (int k = 0; k < lstIndex.Count; k++)
                            _candidatePairs.Add(MakePairKey(i, lstIndex[k]));

                        lstIndex.Add(i);
                    }
                }
            }

            DrawSpatialGridCells();
        }

        // Entry point used when collision toggles are off but debug cell overlay is enabled.
        // Builds cell state only when one of the cell debug options is active.
        internal void DrawCellDebugIfEnabled(List<EngineRock> lstEngineRock)
        {
            if (!StaticRock.bolCellDebugBox && !StaticRock.bolDebugCellCompareLines)
                return;

            BuildRockCandidatePairs(lstEngineRock ?? new List<EngineRock>());
        }

        // Computes adaptive grid cell size from the current rock population.
        //
        // Strategy:
        // - Measure each active rock's max(AABB width, AABB height)
        // - Use median size to avoid outlier dominance
        // - Multiply by scale factor, clamp into [min,max]
        // - Apply only when change exceeds resize threshold
        private void UpdateDynamicGridCellSize(List<EngineRock> lstEngineRock)
        {
            if (lstEngineRock == null || lstEngineRock.Count == 0)
                return;

            List<double> lstSize = new List<double>();

            for (int i = 0; i < lstEngineRock.Count; i++)
            {
                EngineRock rock = lstEngineRock[i];
                if (rock == null || rock.bolExploded)
                    continue;

                if (!TryGetRockBounds(rock, out double left, out double right, out double bottom, out double top))
                    continue;

                double dblWidth = Math.Abs(right - left);
                double dblHeight = Math.Abs(top - bottom);
                double dblSize = Math.Max(dblWidth, dblHeight);

                if (dblSize > 0.0001)
                    lstSize.Add(dblSize);
            }

            if (lstSize.Count == 0)
                return;

            lstSize.Sort();
            double dblMedian = lstSize[lstSize.Count / 2];
            double dblTarget = Math.Max(dblGridCellSizeMin,
                                         Math.Min(dblGridCellSizeMax, dblMedian * dblGridCellSizeObjectScale));

            if (_dblGridCellSize <= 0.0001)
            {
                _dblGridCellSize = dblTarget;
                _dblGridCellSizeCurrent = _dblGridCellSize;
                return;
            }

            double dblDeltaRatio = Math.Abs(dblTarget - _dblGridCellSize) / _dblGridCellSize;
            if (dblDeltaRatio >= dblGridCellResizeThreshold)
                _dblGridCellSize = dblTarget;

            _dblGridCellSizeCurrent = _dblGridCellSize;
        }

        // Renders debug overlay content derived from cell occupancy.
        //
        // It can draw:
        // - Cell boxes (`bolCellDebugBox`)
        // - Cell compare lines (`bolDebugCellCompareLines`)
        //
        // Overlay includes rock cells plus bullet/ship cells so occupancy is visible
        // even when a cell contains no rock.
        private void DrawSpatialGridCells()
        {
            if (!StaticRock.bolCellDebugBox && !StaticRock.bolDebugCellCompareLines)
                return;

            // Track all cells currently occupied by bullet origins.
            HashSet<long> hsBulletCells = new HashSet<long>();
            if (StaticRock.lstBullets != null)
            {
                for (int i = 0; i < StaticRock.lstBullets.Count; i++)
                {
                    EngineBullet engineBullet = StaticRock.lstBullets[i];
                    int cellX = GetCell(engineBullet.ptOrigin.X);
                    int cellY = GetCell(engineBullet.ptOrigin.Y);
                    hsBulletCells.Add(MakeCellKey(cellX, cellY));
                }
            }

            // Track all cells occupied by the ship.
            // Prefer ship AABB coverage (possibly multiple cells),
            // fallback to ship origin cell if AABB is unavailable.
            HashSet<long> hsShipCells = new HashSet<long>();
            if (StaticRock.engineShip != null && !StaticRock.engineShip.bolExplode)
            {
                List<Point2d> lstShipBox = null;
                if (StaticRock.engineShip.lstLstBoundingBoxShip != null && StaticRock.engineShip.lstLstBoundingBoxShip.Count > 0)
                    lstShipBox = StaticRock.engineShip.lstLstBoundingBoxShip[0];

                if (HasBox(lstShipBox))
                {
                    double shipLeft = lstShipBox[0].X;
                    double shipRight = lstShipBox[1].X;
                    double shipBottom = lstShipBox[0].Y;
                    double shipTop = lstShipBox[3].Y;

                    int minShipCellX = GetCell(shipLeft);
                    int maxShipCellX = GetCell(shipRight);
                    int minShipCellY = GetCell(shipBottom);
                    int maxShipCellY = GetCell(shipTop);

                    for (int shipCellX = minShipCellX; shipCellX <= maxShipCellX; shipCellX++)
                    {
                        for (int shipCellY = minShipCellY; shipCellY <= maxShipCellY; shipCellY++)
                            hsShipCells.Add(MakeCellKey(shipCellX, shipCellY));
                    }
                }
                else
                {
                    Point2d ptShip = StaticRock.engineShip.ptBlockOrigin;
                    int shipCellX = GetCell(ptShip.X);
                    int shipCellY = GetCell(ptShip.Y);
                    hsShipCells.Add(MakeCellKey(shipCellX, shipCellY));
                }
            }

            // Nothing to draw if no rock/bullet/ship occupancy exists.
            if (_spatialGrid.Count == 0 && hsBulletCells.Count == 0 && hsShipCells.Count == 0)
                return;

            // Merge all cell sources into one iteration set.
            HashSet<long> hsCells = new HashSet<long>();
            foreach (KeyValuePair<long, List<int>> kvp in _spatialGrid)
                hsCells.Add(kvp.Key);

            foreach (long bulletCell in hsBulletCells)
                hsCells.Add(bulletCell);

            foreach (long shipCell in hsShipCells)
                hsCells.Add(shipCell);

            clsGetBoundingBox clsGetBoundingBox = new clsGetBoundingBox();

            // De-duplicate compare lines across multiple shared cells.
            HashSet<long> hsConnectedPairs = new HashSet<long>();

            // De-duplicate ship-to-rock lines so the same rock is only linked once.
            HashSet<int> hsShipConnectedRocks = new HashSet<int>();

            foreach (long cellKey in hsCells)
            {
                _spatialGrid.TryGetValue(cellKey, out List<int> lstIndex);
                bool bolHasBullet = hsBulletCells.Contains(cellKey);
                bool bolHasShip = hsShipCells.Contains(cellKey);

                int cellX = (int)(cellKey >> 32);
                int cellY = (int)(cellKey & uint.MaxValue);

                double left = cellX * _dblGridCellSize;
                double right = (cellX + 1) * _dblGridCellSize;
                double bottom = cellY * _dblGridCellSize;
                double top = (cellY + 1) * _dblGridCellSize;

                List<Point2d> lstCell = new List<Point2d>
                {
                    new Point2d(left, bottom),
                    new Point2d(right, bottom),
                    new Point2d(right, top),
                    new Point2d(left, top),
                    new Point2d(left, bottom)
                };

                // Base debug color priority:
                // ship cell (2) > bullet cell (3) > default (8),
                // but a non-solid rock color can override below.
                int intColor = bolHasShip ? 2 : (bolHasBullet ? 3 : 8);
                bool bolHasNonSolid = false;
                if (lstIndex != null && StaticRock.lstEngineRock != null)
                {
                    for (int i = 0; i < lstIndex.Count; i++)
                    {
                        int intRockIndex = lstIndex[i];
                        if (intRockIndex < 0 || intRockIndex >= StaticRock.lstEngineRock.Count)
                            continue;

                        EngineRock engineRock = StaticRock.lstEngineRock[intRockIndex];
                        if (engineRock == null || engineRock.bolExploded)
                            continue;

                        if (engineRock.enumType == enumType.Solid)
                            continue;

                        // Non-solid rock in the cell: mark as meaningful and inherit its color.
                        bolHasNonSolid = true;

                        if (engineRock.intColorIndex > 0)
                            intColor = engineRock.intColorIndex;

                        break;
                    }
                }

                if (!bolHasNonSolid && !bolHasBullet && !bolHasShip)
                    continue;

                if (StaticRock.bolCellDebugBox)
                    clsGetBoundingBox.AddBoundingBox(lstCell, intColor, true);

                // Compare-line mode requires rock membership for this cell.
                if (!StaticRock.bolDebugCellCompareLines ||
                    lstIndex == null || lstIndex.Count == 0 || StaticRock.lstEngineRock == null)
                    continue;

                // Draw ship->(rock/mine) lines for members sharing ship-overlapped cells.
                if (bolHasShip && StaticRock.engineShip != null && !StaticRock.engineShip.bolExplode)
                {
                    for (int r = 0; r < lstIndex.Count; r++)
                    {
                        int idxRock = lstIndex[r];
                        if (idxRock < 0 || idxRock >= StaticRock.lstEngineRock.Count)
                            continue;

                        EngineRock engineRock = StaticRock.lstEngineRock[idxRock];
                        if (engineRock == null || engineRock.bolExploded)
                            continue;

                        if (engineRock.enumType != enumType.Rock && engineRock.enumType != enumType.Mine)
                            continue;

                        if (!hsShipConnectedRocks.Add(idxRock))
                            continue;

                        List<Point2d> lstShipPairLine = new List<Point2d>
                        {
                            StaticRock.engineShip.ptBlockOrigin,
                            engineRock.ptBlockOrigin
                        };

                        int intShipPairColor = engineRock.intColorIndex > 0 ? engineRock.intColorIndex : 2;
                        clsGetBoundingBox.AddBoundingBox(lstShipPairLine, intShipPairColor, true);
                    }
                }

                // Need at least two rocks to form rock-rock compare pairs.
                if (lstIndex.Count < 2)
                    continue;

                // Build unique rock-rock compare lines for this cell.
                for (int a = 0; a < lstIndex.Count - 1; a++)
                {
                    int idxA = lstIndex[a];
                    if (idxA < 0 || idxA >= StaticRock.lstEngineRock.Count)
                        continue;

                    EngineRock rockA = StaticRock.lstEngineRock[idxA];
                    if (rockA == null || rockA.bolExploded)
                        continue;

                    if (rockA.enumType == enumType.Solid)
                        continue;

                    for (int b = a + 1; b < lstIndex.Count; b++)
                    {
                        int idxB = lstIndex[b];
                        if (idxB < 0 || idxB >= StaticRock.lstEngineRock.Count)
                            continue;

                        EngineRock rockB = StaticRock.lstEngineRock[idxB];
                        if (rockB == null || rockB.bolExploded)
                            continue;

                        if (rockB.enumType == enumType.Solid)
                            continue;

                        long pairKey = MakePairKey(idxA, idxB);
                        if (!hsConnectedPairs.Add(pairKey))
                            continue;

                        List<Point2d> lstPairLine = new List<Point2d>
                        {
                            rockA.ptBlockOrigin,
                            rockB.ptBlockOrigin
                        };

                        int intPairColor = rockA.intColorIndex > 0 ? rockA.intColorIndex : 8;
                        clsGetBoundingBox.AddBoundingBox(lstPairLine, intPairColor, true);
                    }
                }
            }
        }

        // Maps world coordinate to integer cell index for current grid size.
        private int GetCell(double coordinate)
        {
            return (int)Math.Floor(coordinate / _dblGridCellSize);
        }

        // Packs two 32-bit cell indices into one 64-bit key.
        // Used as dictionary/hash keys for cell lookup.
        private static long MakeCellKey(int x, int y)
        {
            return ((long)x << 32) ^ (uint)y;
        }

        // Builds order-independent pair key for rock index pair de-duplication.
        private static long MakePairKey(int i, int j)
        {
            if (i < j)
                return ((long)i << 32) | (uint)j;

            return ((long)j << 32) | (uint)i;
        }

        // Gets rock AABB extents.
        // Prefers cached bounding box when present; falls back to matrix points.

        //AABB extents means Axis-Aligned Bounding Box extents.
        //•	AABB: a box aligned to world X/Y axes (not rotated).
        //•	Extents: the min/max bounds of that box:
        //  •	left = min X
        //  •	right = max X
        //  •	bottom = min Y
        //  •	top = max Y
        //So “get AABB extents” means: compute those four values for an object’s shape.
        //It’s used for fast broad-phase checks (cell occupancy, overlap pre-checks) before more expensive polygon intersection tests.

        private static bool TryGetRockBounds(EngineRock rock, out double left, out double right, out double bottom, out double top)
        {
            left = 0;
            right = 0;
            bottom = 0;
            top = 0;

            List<Point2d> lstBox = rock.lstBoundingBox;
            if (HasBox(lstBox))
            {
                left = lstBox[0].X;
                right = lstBox[1].X;
                bottom = lstBox[0].Y;
                top = lstBox[3].Y;
                return true;
            }

            List<Point2d> lstMatrix = rock.lstMatrix3d;
            if (lstMatrix == null || lstMatrix.Count == 0)
                return false;

            left = lstMatrix[0].X;
            right = left;
            bottom = lstMatrix[0].Y;
            top = bottom;

            for (int i = 1; i < lstMatrix.Count; i++)
            {
                Point2d pt = lstMatrix[i];

                if (pt.X < left) left = pt.X;
                if (pt.X > right) right = pt.X;
                if (pt.Y < bottom) bottom = pt.Y;
                if (pt.Y > top) top = pt.Y;
            }

            return true;
        }

        // Minimal validity check for [pt1,pt2,pt3,pt4,...] style box lists.
        private static bool HasBox(List<Point2d> lstBox)
        {
            return lstBox != null && lstBox.Count >= 4;
        }
    }
}
