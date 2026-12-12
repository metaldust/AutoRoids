using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Formulas;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.CustomClass.Game;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace AutoRoids.GameLoop.Navigation
{
    // Coordinates grid/raster/flow-field lifecycle and exposes shared direction lookups.
    // Also maintains optional debug overlay cache for navigation visualization.
    internal class NavigationManager
    {
        private readonly ObstacleRasterizer _rasterizer = new ObstacleRasterizer();
        private readonly FlowFieldGenerator _flowFieldGenerator = new FlowFieldGenerator();
        private readonly FlowField _flowField = new FlowField();
        private readonly List<List<Point2d>> _obstaclePolygons = new List<List<Point2d>>();
        private readonly clsGetBoundingBox _clsGetBoundingBox = new clsGetBoundingBox();
        private readonly List<EngineBoundingBox> _lstDebugOverlayCache = new List<EngineBoundingBox>(6000);
        private readonly List<EngineBoundingBox> _lstFlowArrowCache = new List<EngineBoundingBox>(6000);
        private int _lastDebugArrowStride = int.MinValue;
        private int _lastDebugBlockedStride = int.MinValue;

        private NavigationGrid _grid;

        private long _lastFieldBuildTicks;
        private Point2d _lastShipPoint;
        private bool _hasShipPoint;
        private int _lastShipCellX = int.MinValue;
        private int _lastShipCellY = int.MinValue;
        private bool _hasObstacleStateHash;
        private long _lastObstacleStateHash;
        private bool _hasRasterizedObstacles;

        internal NavigationGrid Grid => _grid;
        internal FlowField FlowField => _flowField;

        internal NavigationManager()
        {
        }

        // Per-frame navigation manager update.
        // Decides whether flow field must be regenerated based on:
        // - target cell change,
        // - movement threshold,
        // - optional interval trigger.
        // Also refreshes debug cache/overlay when enabled.
        internal void Update(Point2d shipPosition, List<EngineRock> rocks)
        {
            EnsureGrid();

            long obstacleStateHash = ComputeObstacleStateHash(rocks);
            bool obstacleStateChanged = !_hasObstacleStateHash || obstacleStateHash != _lastObstacleStateHash;

            bool hasShipCell = _grid.TryWorldToCell(shipPosition, out int shipCellX, out int shipCellY);
            bool shipCellChanged = hasShipCell && (shipCellX != _lastShipCellX || shipCellY != _lastShipCellY);

            double shipMoveThreshold = Math.Max(0.0, StaticRock.dblMineFlowTargetMoveThreshold);
            bool shipMovedFar = _hasShipPoint && shipPosition.GetDistance(_lastShipPoint) >= shipMoveThreshold;

            long nowTicks = Stopwatch.GetTimestamp();
            double updateIntervalSec = StaticRock.dblMineFlowUpdateIntervalSec;
            bool bolIntervalEnabled = updateIntervalSec > 0.0;
            bool intervalElapsed = false;

            if (bolIntervalEnabled)
            {
                long intervalTicks = (long)(Stopwatch.Frequency * updateIntervalSec);
                intervalElapsed = _lastFieldBuildTicks == 0 || (nowTicks - _lastFieldBuildTicks) >= intervalTicks;
            }

            bool bolRebuiltField = false;
            if (shipCellChanged || shipMovedFar || intervalElapsed || obstacleStateChanged)
            {
                bool bolNeedsObstacleRasterize = !_hasRasterizedObstacles || obstacleStateChanged;
                if (bolNeedsObstacleRasterize)
                {
                    CollectObstaclePolygons(rocks);
                    _rasterizer.Rasterize(_grid, _obstaclePolygons, StaticRock.dblNavObstacleClearance);
                    _hasRasterizedObstacles = true;
                }

                bool generated = hasShipCell && _flowFieldGenerator.Generate(_grid, _flowField, shipCellX, shipCellY);
                if (!generated)
                    _flowField.Reset(_grid.CellCount);

                _lastFieldBuildTicks = nowTicks;
                _lastShipPoint = shipPosition;
                _hasShipPoint = true;
                _lastShipCellX = hasShipCell ? shipCellX : int.MinValue;
                _lastShipCellY = hasShipCell ? shipCellY : int.MinValue;
                _hasObstacleStateHash = true;
                _lastObstacleStateHash = obstacleStateHash;
                bolRebuiltField = true;
            }

            if (StaticRock.bolMineNavigationDebug)
            {
                int intDebugArrowStride = Math.Max(1, StaticRock.intMineDebugArrowStride);
                int intDebugBlockedStride = Math.Max(0, StaticRock.intMineDebugBlockedStride);

                bool bolStrideChanged = intDebugArrowStride != _lastDebugArrowStride ||
                                        intDebugBlockedStride != _lastDebugBlockedStride;

                if (bolStrideChanged)
                {
                    _lastDebugArrowStride = intDebugArrowStride;
                    _lastDebugBlockedStride = intDebugBlockedStride;
                }

                bool bolNeedSeedFlowCache = _lstFlowArrowCache.Count == 0;
                bool bolNeedSeedBlockedCache = intDebugBlockedStride > 0 && _lstDebugOverlayCache.Count == 0;
                bool bolDebugCacheDirty = bolRebuiltField || bolStrideChanged || bolNeedSeedFlowCache || bolNeedSeedBlockedCache;

                if (bolDebugCacheDirty)
                    RebuildDebugCache(shipPosition, intDebugArrowStride, intDebugBlockedStride);

                DrawGridDebug(shipPosition);
            }
            else if (_lstDebugOverlayCache.Count > 0 || _lstFlowArrowCache.Count > 0)
            {
                _lstDebugOverlayCache.Clear();
                _lstFlowArrowCache.Clear();
                _lastDebugArrowStride = int.MinValue;
                _lastDebugBlockedStride = int.MinValue;
            }

            if (StaticRock.bolMineDirectionDebug)
                DrawMineHeadingDebug(rocks);
        }

        // Retrieves current flow direction for a world position.
        internal bool TryGetDirection(Point2d worldPoint, out Vector2d direction)
        {
            direction = new Vector2d();

            if (_grid == null)
                return false;

            return _flowField.TryGetDirection(_grid, worldPoint, out direction);
        }

        // Creates or reconfigures the navigation grid to current static settings.
        // When dimensions change, invalidates cached target state and field data.
        private void EnsureGrid()
        {
            double width = Math.Max(40.0, StaticRock.dblNavWorldWidth);
            double height = Math.Max(40.0, StaticRock.dblNavWorldHeight);
            double cellSize = Math.Max(4.0, StaticRock.dblNavCellSize);

            if (_grid == null)
            {
                _grid = new NavigationGrid(width, height, cellSize);
                return;
            }

            if (_grid.NeedsReconfigure(width, height, cellSize))
            {
                _grid.Configure(width, height, cellSize);
                _flowField.Reset(_grid.CellCount);
                _lastFieldBuildTicks = 0;
                _lastShipCellX = int.MinValue;
                _lastShipCellY = int.MinValue;
                _hasShipPoint = false;
                _hasRasterizedObstacles = false;
            }
        }

        // Builds obstacle polygon list from active level entities.
        // Blockers (Base/Solid/Rock) are included.
        private void CollectObstaclePolygons(List<EngineRock> rocks)
        {
            _obstaclePolygons.Clear();

            if (rocks == null)
                return;

            for (int i = 0; i < rocks.Count; i++)
            {
                EngineRock rock = rocks[i];
                if (rock == null || rock.bolExploded)
                    continue;

                if (rock.enumType != enumType.Base &&
                    rock.enumType != enumType.Solid &&
                    rock.enumType != enumType.Rock)
                    continue;

                if (rock.lstMatrix3d == null || rock.lstMatrix3d.Count < 3)
                    continue;

                _obstaclePolygons.Add(rock.lstMatrix3d);
            }
        }

        // Rebuilds cached debug geometry when flow data changes.
        // Applies stride/element-limit settings to reduce debug overhead.
        private void RebuildDebugCache(Point2d shipPosition, int intDebugArrowStride, int intDebugBlockedStride)
        {
            _lstDebugOverlayCache.Clear();
            _lstFlowArrowCache.Clear();

            if (_grid == null)
                return;

            int intDebugMaxOverlayElements = Math.Max(1, StaticRock.intMineDebugMaxOverlayElements);

            for (int y = 0; y < _grid.Height; y++)
            {
                for (int x = 0; x < _grid.Width; x++)
                {
                    Point2d center = _grid.CellToWorldCenter(x, y);

                    if (_grid.IsBlocked(x, y))
                    {
                        if (intDebugBlockedStride > 0 &&
                            _lstDebugOverlayCache.Count < intDebugMaxOverlayElements &&
                            (x % intDebugBlockedStride) == 0 &&
                            (y % intDebugBlockedStride) == 0)
                        {
                            AddCellBoxToCache(center, 1);
                        }

                        continue;
                    }

                    if ((x % intDebugArrowStride) != 0 || (y % intDebugArrowStride) != 0)
                        continue;

                    int index = _grid.ToIndex(x, y);
                    Vector2d dir = new Vector2d();

                    if (_flowField.Integration != null && !float.IsPositiveInfinity(_flowField.Integration[index]))
                        dir = _flowField.Directions[index];

                    if (dir.Length <= 0.0001)
                    {
                        double toShipX = shipPosition.X - center.X;
                        double toShipY = shipPosition.Y - center.Y;
                        double toShipLen = Math.Sqrt((toShipX * toShipX) + (toShipY * toShipY));
                        if (toShipLen <= 0.0001)
                            continue;

                        dir = new Vector2d(toShipX / toShipLen, toShipY / toShipLen);
                    }

                    Point2d end = new Point2d(center.X + (dir.X * (_grid.CellSize * 0.35)),
                                              center.Y + (dir.Y * (_grid.CellSize * 0.35)));
                    AddFlowArrowToCache(center, end, 3);
                }
            }
        }

        private long ComputeObstacleStateHash(List<EngineRock> rocks)
        {
            unchecked
            {
                long hash = 1469598103934665603L;

                if (rocks == null)
                    return hash;

                for (int i = 0; i < rocks.Count; i++)
                {
                    EngineRock rock = rocks[i];
                    if (rock == null || rock.bolExploded)
                        continue;

                    if (rock.enumType != enumType.Base &&
                        rock.enumType != enumType.Solid &&
                        rock.enumType != enumType.Rock)
                        continue;

                    double cellSize = _grid != null ? Math.Max(1.0, _grid.CellSize) : 1.0;
                    long qx = (long)Math.Round(rock.ptBlockOrigin.X / cellSize);
                    long qy = (long)Math.Round(rock.ptBlockOrigin.Y / cellSize);
                    long qr = (long)Math.Round(rock.dblCurrentRotation / 5.0);

                    hash = (hash * 1099511628211L) ^ (long)rock.enumType;
                    hash = (hash * 1099511628211L) ^ qx;
                    hash = (hash * 1099511628211L) ^ qy;
                    hash = (hash * 1099511628211L) ^ qr;
                }

                return hash;
            }
        }

        // Emits cached grid debug overlays for the current frame and draws ship marker.
        private void DrawGridDebug(Point2d shipPosition)
        {
            if (_grid == null ||
                StaticRock.lstBoundingBox == null ||
                StaticRock.lstMineDirectionDebug == null ||
                StaticRock.lstMineBlockedDebug == null)
                return;

            for (int i = 0; i < _lstDebugOverlayCache.Count; i++)
                StaticRock.lstMineBlockedDebug.Add(_lstDebugOverlayCache[i]);

            for (int i = 0; i < _lstFlowArrowCache.Count; i++)
                StaticRock.lstMineDirectionDebug.Add(_lstFlowArrowCache[i]);

            _clsGetBoundingBox.AddBoundingBox(shipPosition.CreateBoundingBoxFromPoint(_grid.CellSize * 0.9), 2, true);
        }

        // Draws heading vectors for mine entities so debug view shows the
        // exact angle currently used for mine movement (`engineRock.dblVector`).
        private void DrawMineHeadingDebug(List<EngineRock> rocks)
        {
            if (rocks == null || StaticRock.lstMineDirectionDebug == null)
                return;

            double lineLength = Math.Max(20.0, _grid.CellSize * 0.9);

            for (int i = 0; i < rocks.Count; i++)
            {
                EngineRock rock = rocks[i];
                if (rock == null || rock.bolExploded || rock.enumType != enumType.Mine)
                    continue;

                Point2d origin = rock.ptBlockOrigin;

                double radians = rock.dblVector.ToRadians();
                Point2d end = new Point2d(origin.X + (Math.Cos(radians) * lineLength),
                                          origin.Y + (Math.Sin(radians) * lineLength));

                StaticRock.lstMineDirectionDebug.Add(new EngineBoundingBox(
                    new List<GameLine> { new GameLine(origin, end) },
                    rock.intColorIndex));
            }
        }

        // Adds one blocked-cell debug square to overlay cache.
        private void AddCellBoxToCache(Point2d center, int color)
        {
            double half = _grid.CellSize * 0.5;

            Point2d p1 = new Point2d(center.X - half, center.Y - half);
            Point2d p2 = new Point2d(center.X + half, center.Y - half);
            Point2d p3 = new Point2d(center.X + half, center.Y + half);
            Point2d p4 = new Point2d(center.X - half, center.Y + half);

            _lstDebugOverlayCache.Add(new EngineBoundingBox(
                new List<GameLine>
                {
                    new GameLine(p1, p2),
                    new GameLine(p2, p3),
                    new GameLine(p3, p4),
                    new GameLine(p4, p1)
                },
                color));
        }

        // Adds one flow-arrow descriptor to cache.
        // These are rendered as Arrow block references in update graphics.
        private void AddFlowArrowToCache(Point2d start, Point2d end, int color)
        {
            _lstFlowArrowCache.Add(new EngineBoundingBox(
                new List<GameLine> { new GameLine(start, end) },
                color));
        }

    }
}
