using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Navigation
{
    // Builds integration cost and direction data for a shared flow field.
    // Uses Dijkstra from target cell and supports 8-direction movement.
    internal class FlowFieldGenerator
    {
        private static readonly int[] _neighborDx = { -1, 0, 1, -1, 1, -1, 0, 1 };
        private static readonly int[] _neighborDy = { -1, -1, -1, 0, 0, 1, 1, 1 };

        private readonly MinHeap _heap = new MinHeap();
        private readonly Queue<int> _queue = new Queue<int>(128);

        // Generates a complete flow field from a target grid cell.
        // Returns false if no reachable target cell can be chosen.
        internal bool Generate(NavigationGrid grid, FlowField flowField, int targetCellX, int targetCellY)
        {
            flowField.Reset(grid.CellCount);

            int targetIndex = FindBestTargetCell(grid, targetCellX, targetCellY);
            if (targetIndex < 0)
                return false;

            flowField.HasValidTarget = true;
            flowField.TargetIndex = targetIndex;

            float[] integration = flowField.Integration;
            integration[targetIndex] = 0f;

            _heap.Clear();
            _heap.Push(targetIndex, 0f);

            while (_heap.Count > 0)
            {
                _heap.Pop(out int currentIndex, out float currentCost);
                if (currentCost > integration[currentIndex])
                    continue;

                int cx = currentIndex % grid.Width;
                int cy = currentIndex / grid.Width;

                for (int n = 0; n < 8; n++)
                {
                    int nx = cx + _neighborDx[n];
                    int ny = cy + _neighborDy[n];

                    if (!grid.IsInBounds(nx, ny) || grid.IsBlocked(nx, ny))
                        continue;

                    if (IsDiagonal(n) && IsDiagonalCornerBlocked(grid, cx, cy, nx, ny))
                        continue;

                    float moveCost = IsDiagonal(n) ? 1.41421356f : 1f;
                    int nextIndex = grid.ToIndex(nx, ny);
                    float nextCost = currentCost + moveCost;

                    if (nextCost >= integration[nextIndex])
                        continue;

                    integration[nextIndex] = nextCost;
                    _heap.Push(nextIndex, nextCost);
                }
            }

            BuildDirections(grid, flowField);
            return true;
        }

        // Chooses actual target cell for Dijkstra.
        // If requested target is blocked, performs local flood search to find nearest
        // unblocked substitute cell.
        private int FindBestTargetCell(NavigationGrid grid, int targetCellX, int targetCellY)
        {
            if (!grid.IsInBounds(targetCellX, targetCellY))
                return -1;

            if (!grid.IsBlocked(targetCellX, targetCellY))
                return grid.ToIndex(targetCellX, targetCellY);

            bool[] visited = new bool[grid.CellCount];
            _queue.Clear();

            int start = grid.ToIndex(targetCellX, targetCellY);
            visited[start] = true;
            _queue.Enqueue(start);

            while (_queue.Count > 0)
            {
                int index = _queue.Dequeue();
                int cx = index % grid.Width;
                int cy = index / grid.Width;

                for (int n = 0; n < 8; n++)
                {
                    int nx = cx + _neighborDx[n];
                    int ny = cy + _neighborDy[n];

                    if (!grid.IsInBounds(nx, ny))
                        continue;

                    int nextIndex = grid.ToIndex(nx, ny);
                    if (visited[nextIndex])
                        continue;

                    visited[nextIndex] = true;

                    if (!grid.IsBlocked(nx, ny))
                        return nextIndex;

                    _queue.Enqueue(nextIndex);
                }
            }

            return -1;
        }

        // Converts integration costs into local steering vectors.
        // For each cell, picks the neighboring traversable cell with the lowest
        // integration cost and points toward it.
        private void BuildDirections(NavigationGrid grid, FlowField flowField)
        {
            float[] integration = flowField.Integration;
            Vector2d[] directions = flowField.Directions;
            int intDirectionSamples = Math.Max(8, StaticRock.intMineFlowDirectionSamples);
            double angleStep = (Math.PI * 2.0) / intDirectionSamples;
            double sampleDistance = Math.Max(1.0, grid.CellSize * 0.85);

            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    int index = grid.ToIndex(x, y);

                    if (grid.IsBlocked(x, y) || float.IsPositiveInfinity(integration[index]))
                    {
                        directions[index] = new Vector2d();
                        continue;
                    }

                    Point2d center = grid.CellToWorldCenter(x, y);
                    float currentCost = integration[index];
                    float bestCost = currentCost;
                    double bestDx = 0.0;
                    double bestDy = 0.0;

                    for (int s = 0; s < intDirectionSamples; s++)
                    {
                        double angle = s * angleStep;
                        double dirX = Math.Cos(angle);
                        double dirY = Math.Sin(angle);

                        Point2d probe = new Point2d(center.X + (dirX * sampleDistance),
                                                    center.Y + (dirY * sampleDistance));

                        if (!grid.TryWorldToCell(probe, out int nx, out int ny))
                            continue;

                        if (!grid.IsInBounds(nx, ny) || grid.IsBlocked(nx, ny))
                            continue;

                        if (nx == x && ny == y)
                            continue;

                        int neighborIndex = grid.ToIndex(nx, ny);
                        float candidate = integration[neighborIndex];
                        if (candidate < bestCost)
                        {
                            bestCost = candidate;
                            bestDx = dirX;
                            bestDy = dirY;
                        }
                    }

                    if (bestCost >= currentCost)
                    {
                        directions[index] = new Vector2d();
                        continue;
                    }

                    double len = Math.Sqrt((bestDx * bestDx) + (bestDy * bestDy));

                    if (len <= 0.0001)
                        directions[index] = new Vector2d();
                    else
                        directions[index] = new Vector2d(bestDx / len, bestDy / len);
                }
            }
        }

        // Returns true if neighbor index corresponds to diagonal movement.
        private bool IsDiagonal(int n)
        {
            return _neighborDx[n] != 0 && _neighborDy[n] != 0;
        }

        // Prevents diagonal corner-cutting through blocked cardinal neighbors.
        private bool IsDiagonalCornerBlocked(NavigationGrid grid, int fromX, int fromY, int toX, int toY)
        {
            int sideX = toX;
            int sideY = fromY;
            int side2X = fromX;
            int side2Y = toY;
            return grid.IsBlocked(sideX, sideY) || grid.IsBlocked(side2X, side2Y);
        }

        // Lightweight binary min-heap for Dijkstra open set.
        // Stores (cellIndex, cost) pairs.
        private sealed class MinHeap
        {
            private int[] _indices = new int[256];
            private float[] _costs = new float[256];
            private int _count;

            // Current number of heap items.
            internal int Count => _count;

            // Clears heap content without releasing backing arrays.
            internal void Clear()
            {
                _count = 0;
            }

            // Inserts a node and restores heap order by bubbling up.
            internal void Push(int index, float cost)
            {
                EnsureCapacity(_count + 1);

                int i = _count;
                _count++;

                _indices[i] = index;
                _costs[i] = cost;

                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (_costs[parent] <= _costs[i])
                        break;

                    Swap(i, parent);
                    i = parent;
                }
            }

            // Removes minimum-cost node and restores heap order by bubbling down.
            internal void Pop(out int index, out float cost)
            {
                index = _indices[0];
                cost = _costs[0];

                _count--;
                if (_count <= 0)
                    return;

                _indices[0] = _indices[_count];
                _costs[0] = _costs[_count];

                int i = 0;
                while (true)
                {
                    int left = (i * 2) + 1;
                    int right = left + 1;
                    if (left >= _count)
                        break;

                    int smallest = left;
                    if (right < _count && _costs[right] < _costs[left])
                        smallest = right;

                    if (_costs[i] <= _costs[smallest])
                        break;

                    Swap(i, smallest);
                    i = smallest;
                }
            }

            // Grows arrays when capacity is insufficient.
            private void EnsureCapacity(int size)
            {
                if (_indices.Length >= size)
                    return;

                int newSize = _indices.Length * 2;
                while (newSize < size)
                    newSize *= 2;

                Array.Resize(ref _indices, newSize);
                Array.Resize(ref _costs, newSize);
            }

            // Swaps two heap entries.
            private void Swap(int a, int b)
            {
                int tempIndex = _indices[a];
                _indices[a] = _indices[b];
                _indices[b] = tempIndex;

                float tempCost = _costs[a];
                _costs[a] = _costs[b];
                _costs[b] = tempCost;
            }
        }
    }
}
