using Autodesk.AutoCAD.Geometry;
using System;

namespace AutoRoids.GameLoop.Navigation
{
    internal class FlowField
    {
        private float[] _integration;
        private Vector2d[] _directions;

        internal bool HasValidTarget { get; set; }
        internal int TargetIndex { get; set; }

        internal float[] Integration => _integration;
        internal Vector2d[] Directions => _directions;

        internal void EnsureSize(int cellCount)
        {
            if (_integration == null || _integration.Length != cellCount)
            {
                _integration = new float[cellCount];
                _directions = new Vector2d[cellCount];
            }
        }

        internal void Reset(int cellCount)
        {
            EnsureSize(cellCount);

            for (int i = 0; i < cellCount; i++)
            {
                _integration[i] = float.PositiveInfinity;
                _directions[i] = new Vector2d();
            }

            HasValidTarget = false;
            TargetIndex = -1;
        }

        internal bool TryGetDirection(NavigationGrid grid, Point2d world, out Vector2d direction)
        {
            direction = new Vector2d();

            if (!HasValidTarget || _directions == null)
                return false;

            if (!grid.TryWorldToCell(world, out int x, out int y))
                return false;

            int index = grid.ToIndex(x, y);
            Vector2d candidate = _directions[index];
            if (candidate.Length <= 0.0001)
                return false;

            direction = candidate;
            return true;
        }
    }
}
