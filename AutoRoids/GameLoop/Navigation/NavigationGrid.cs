using Autodesk.AutoCAD.Geometry;
using System;

namespace AutoRoids.GameLoop.Navigation
{
    // Represents a fixed-size 2D navigation raster over world space.
    // Stores blocked/traversable state and provides coordinate conversions.
    internal class NavigationGrid
    {
        private bool[] _blocked;

        internal double WorldWidth { get; private set; }
        internal double WorldHeight { get; private set; }
        internal double CellSize { get; private set; }
        internal double MinX { get; private set; }
        internal double MinY { get; private set; }

        internal int Width { get; private set; }
        internal int Height { get; private set; }
        internal int CellCount { get; private set; }

        internal bool[] Blocked => _blocked;

        // Creates a grid immediately configured to the requested world dimensions.
        internal NavigationGrid(double worldWidth, double worldHeight, double cellSize)
        {
            Configure(worldWidth, worldHeight, cellSize);
        }

        // Configures grid dimensions and coordinate origin.
        // World space is centered at (0,0), so MinX/MinY are negative half extents.
        // Reuses previously allocated blocked buffer when possible.
        internal void Configure(double worldWidth, double worldHeight, double cellSize)
        {
            WorldWidth = Math.Max(40.0, worldWidth);
            WorldHeight = Math.Max(40.0, worldHeight);
            CellSize = Math.Max(1.0, cellSize);

            Width = Math.Max(1, (int)Math.Round(WorldWidth / CellSize));
            Height = Math.Max(1, (int)Math.Round(WorldHeight / CellSize));
            CellCount = Width * Height;

            MinX = -WorldWidth * 0.5;
            MinY = -WorldHeight * 0.5;

            if (_blocked == null || _blocked.Length != CellCount)
                _blocked = new bool[CellCount];
            else
                ClearBlocked();
        }

        // Returns true if any world/grid sizing value changed enough to require rebuild.
        internal bool NeedsReconfigure(double worldWidth, double worldHeight, double cellSize)
        {
            return Math.Abs(WorldWidth - worldWidth) > 0.001 ||
                   Math.Abs(WorldHeight - worldHeight) > 0.001 ||
                   Math.Abs(CellSize - cellSize) > 0.001;
        }

        // Clears all blocked flags for a fresh rasterization pass.
        internal void ClearBlocked()
        {
            Array.Clear(_blocked, 0, _blocked.Length);
        }

        // Converts integer cell coordinate to a linear array index.
        internal int ToIndex(int x, int y)
        {
            return (y * Width) + x;
        }

        // Returns true when the cell coordinate is valid for this grid.
        internal bool IsInBounds(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        // Returns whether a cell is blocked.
        // Out-of-bounds cells are treated as blocked by design.
        internal bool IsBlocked(int x, int y)
        {
            if (!IsInBounds(x, y))
                return true;

            return _blocked[ToIndex(x, y)];
        }

        // Sets a cell's blocked flag if coordinate is valid.
        internal void SetBlocked(int x, int y, bool blocked)
        {
            if (!IsInBounds(x, y))
                return;

            _blocked[ToIndex(x, y)] = blocked;
        }

        // Attempts to map a world position to a grid cell.
        // Returns false if the world point falls outside grid extents.
        internal bool TryWorldToCell(Point2d world, out int x, out int y)
        {
            x = (int)Math.Floor((world.X - MinX) / CellSize);
            y = (int)Math.Floor((world.Y - MinY) / CellSize);
            return IsInBounds(x, y);
        }

        // Returns world-space center point of a given cell.
        internal Point2d CellToWorldCenter(int x, int y)
        {
            return new Point2d(MinX + ((x + 0.5) * CellSize),
                               MinY + ((y + 0.5) * CellSize));
        }

        // Convenience world-space blocked query.
        // Out-of-range positions are treated as blocked.
        internal bool IsBlockedWorld(Point2d world)
        {
            if (!TryWorldToCell(world, out int x, out int y))
                return true;

            return IsBlocked(x, y);
        }

        // Returns true if a cell lies on the outer edge of the grid.
        internal bool IsBoundaryCell(int x, int y)
        {
            return x == 0 || y == 0 || x == Width - 1 || y == Height - 1;
        }
    }
}
