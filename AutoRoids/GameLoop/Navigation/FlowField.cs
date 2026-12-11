using Autodesk.AutoCAD.Geometry;
using System;

namespace AutoRoids.GameLoop.Navigation
{
    // Holds per-cell flow-field data generated from one shared target.
    // `Integration` stores accumulated traversal cost to target.
    // `Directions` stores best local movement direction for each cell.
    internal class FlowField
    {
        private float[] _integration;
        private Vector2d[] _directions;

        internal bool HasValidTarget { get; set; }
        internal int TargetIndex { get; set; }

        internal float[] Integration => _integration;
        internal Vector2d[] Directions => _directions;

        // Ensures internal arrays match the current grid cell count.
        // Reallocates both arrays only when size changes, so repeated
        // frame updates can reuse memory and avoid extra allocations.
        //
        // Parameters:
        // - cellCount: total number of navigation cells in the grid.
        internal void EnsureSize(int cellCount)
        {
            if (_integration == null || _integration.Length != cellCount)
            {
                _integration = new float[cellCount];
                _directions = new Vector2d[cellCount];
            }
        }

        // Resets all flow-field state for a fresh generation pass.
        //
        // Behavior:
        // - Resizes backing arrays if needed.
        // - Initializes every integration cost to +Infinity (unreachable).
        // - Initializes every direction to zero vector (no guidance).
        // - Clears target metadata (`HasValidTarget`, `TargetIndex`).
        //
        // Parameters:
        // - cellCount: total number of cells expected by current grid.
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

        // Returns the precomputed flow direction for a world-space point.
        //
        // Lookup path:
        // 1) Validate that a flow field exists and has a valid target.
        // 2) Convert world coordinate to grid cell.
        // 3) Read the direction vector from that cell.
        // 4) Reject near-zero vectors (treated as no valid local direction).
        //
        // Return value:
        // - true  => `direction` contains a usable normalized steering vector.
        // - false => no valid direction for this world point.
        //
        // Parameters:
        // - grid: navigation grid used for world-to-cell conversion.
        // - world: world-space position to sample.
        // - direction: output steering direction when successful.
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
