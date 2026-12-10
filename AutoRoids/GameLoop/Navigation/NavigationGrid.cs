using Autodesk.AutoCAD.Geometry;
using System;

namespace AutoRoids.GameLoop.Navigation
{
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

        internal NavigationGrid(double worldWidth, double worldHeight, double cellSize)
        {
            Configure(worldWidth, worldHeight, cellSize);
        }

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

        internal bool NeedsReconfigure(double worldWidth, double worldHeight, double cellSize)
        {
            return Math.Abs(WorldWidth - worldWidth) > 0.001 ||
                   Math.Abs(WorldHeight - worldHeight) > 0.001 ||
                   Math.Abs(CellSize - cellSize) > 0.001;
        }

        internal void ClearBlocked()
        {
            Array.Clear(_blocked, 0, _blocked.Length);
        }

        internal int ToIndex(int x, int y)
        {
            return (y * Width) + x;
        }

        internal bool IsInBounds(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        internal bool IsBlocked(int x, int y)
        {
            if (!IsInBounds(x, y))
                return true;

            return _blocked[ToIndex(x, y)];
        }

        internal void SetBlocked(int x, int y, bool blocked)
        {
            if (!IsInBounds(x, y))
                return;

            _blocked[ToIndex(x, y)] = blocked;
        }

        internal bool TryWorldToCell(Point2d world, out int x, out int y)
        {
            x = (int)Math.Floor((world.X - MinX) / CellSize);
            y = (int)Math.Floor((world.Y - MinY) / CellSize);
            return IsInBounds(x, y);
        }

        internal Point2d CellToWorldCenter(int x, int y)
        {
            return new Point2d(MinX + ((x + 0.5) * CellSize),
                               MinY + ((y + 0.5) * CellSize));
        }

        internal bool IsBlockedWorld(Point2d world)
        {
            if (!TryWorldToCell(world, out int x, out int y))
                return true;

            return IsBlocked(x, y);
        }

        internal bool IsBoundaryCell(int x, int y)
        {
            return x == 0 || y == 0 || x == Width - 1 || y == Height - 1;
        }
    }
}
