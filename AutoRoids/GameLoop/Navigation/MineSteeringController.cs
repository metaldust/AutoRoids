using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Navigation
{
    // Per-mine steering logic that combines global flow direction with
    // local obstacle avoidance and optional neighbor separation.
    internal class MineSteeringController
    {
        private readonly Dictionary<ObjectId, MineSteeringState> _steeringState = new Dictionary<ObjectId, MineSteeringState>();
        private readonly MineSpatialHash _separationHash = new MineSpatialHash();

        // Builds spatial hash once per frame for efficient separation queries.
        internal void BeginFrame(List<EngineRock> rocks, List<int> mineIndices)
        {
            _separationHash.Build(rocks, mineIndices, Math.Max(10.0, StaticRock.dblMineSeparationDistance));
        }

        // Updates one mine's steering/motion for the frame.
        // Keeps spawn speed fixed, only adjusts heading.
        internal void UpdateMine(ref EngineRock mine, NavigationManager navigationManager, List<EngineRock> rocks, double dtSeconds)
        {
            if (navigationManager == null || navigationManager.Grid == null)
                return;

            Vector2d desired = GetDesiredDirection(mine, navigationManager);
            Vector2d heading = AngleToDirection(mine.dblVector);

            MineSteeringState state = GetState(mine.acBlkRef != null ? mine.acBlkRef.ObjectId : ObjectId.Null);
            if (!state.HasSpawnSpeed)
            {
                state.HasSpawnSpeed = true;
                state.SpawnSpeed = Math.Max(0.01, mine.dblDistance);
            }

            Vector2d avoidance = GetAvoidanceDirection(mine, desired, heading, navigationManager, dtSeconds, ref state);
            Vector2d separation = StaticRock.bolMineSeparation
                ? _separationHash.GetSeparation(mine, rocks, Math.Max(10.0, StaticRock.dblMineSeparationDistance))
                : new Vector2d();

            double desiredWeight = 1.0;
            double avoidWeight = Math.Max(0.0, StaticRock.dblMineObstacleAvoidanceStrength);
            double separationWeight = Math.Max(0.0, StaticRock.dblMineSeparationStrength);

            double blendX = (desired.X * desiredWeight) +
                            (avoidance.X * avoidWeight) +
                            (separation.X * separationWeight);
            double blendY = (desired.Y * desiredWeight) +
                            (avoidance.Y * avoidWeight) +
                            (separation.Y * separationWeight);

            Vector2d targetDirection = Normalize(blendX, blendY, desired);

            double currentAngle = mine.dblVector.NormalizeAngle();
            double targetAngle = Math.Atan2(targetDirection.Y, targetDirection.X).ToDegrees().NormalizeAngle();

            double delta = NormalizeDelta(targetAngle - currentAngle);
            double responsiveness = Math.Max(0.01, StaticRock.dblMineSteeringResponsiveness);
            double directionResponseDistance = StaticRock.dblMineDirectionResponseDistance;
            double responsivenessScale = 1.0;
            double turnScale = 1.0;

            if (directionResponseDistance > 0.0)
            {
                double distanceToShip = directionResponseDistance;
                if (StaticRock.engineShip != null)
                    distanceToShip = mine.ptBlockOrigin.GetDistance(StaticRock.engineShip.ptBlockOrigin);

                double nearFactor = 1.0 - Math.Min(1.0, distanceToShip / directionResponseDistance);
                responsivenessScale = 0.25 + (0.75 * nearFactor);
                turnScale = 0.35 + (0.65 * nearFactor);
            }

            responsiveness *= responsivenessScale * state.ResponseScale;
            double interpolation = Math.Min(1.0, responsiveness * dtSeconds);
            double desiredTurn = delta * interpolation;

            double maxTurn = Math.Max(1.0, StaticRock.dblMineMaxTurnRateDegPerSec) * turnScale * state.ResponseScale * dtSeconds;
            if (desiredTurn > maxTurn)
                desiredTurn = maxTurn;
            else if (desiredTurn < -maxTurn)
                desiredTurn = -maxTurn;

            double nextAngle = (currentAngle + desiredTurn).NormalizeAngle();
            mine.dblVector = nextAngle;

            mine.dblDistance = state.SpawnSpeed;

            mine.ptBlockOrigin = mine.ptBlockOrigin.CalculatePoint(mine.dblVector, mine.dblDistance);
            mine.dblGravityBlend = 0.0;

            SaveState(mine.acBlkRef != null ? mine.acBlkRef.ObjectId : ObjectId.Null, state);
        }

        // Gets desired global direction from flow field;
        // falls back to direct ship-seeking when flow data is unavailable.
        private Vector2d GetDesiredDirection(EngineRock mine, NavigationManager navigationManager)
        {
            if (navigationManager.TryGetDirection(mine.ptBlockOrigin, out Vector2d flowDirection) && flowDirection.Length > 0.0001)
                return flowDirection;

            if (StaticRock.engineShip == null)
                return AngleToDirection(mine.dblVector);

            Point2d ship = StaticRock.engineShip.ptBlockOrigin;
            double dx = ship.X - mine.ptBlockOrigin.X;
            double dy = ship.Y - mine.ptBlockOrigin.Y;
            return Normalize(dx, dy, AngleToDirection(mine.dblVector));
        }

        // Produces local avoidance steering when forward probes detect blocked cells.
        // Uses side-lock hysteresis to reduce left/right oscillation.
        private Vector2d GetAvoidanceDirection(EngineRock mine,
                                               Vector2d desired,
                                               Vector2d heading,
                                               NavigationManager navigationManager,
                                               double dtSeconds,
                                               ref MineSteeringState state)
        {
            double probeDistance = Math.Max(20.0, StaticRock.dblMineAvoidanceProbeDistance);
            bool blockedAhead = IsBlockedAhead(mine.ptBlockOrigin,
                                               mine.dblVector,
                                               navigationManager.Grid,
                                               probeDistance);

            if (blockedAhead)
            {
                int side = state.AvoidanceSide;
                if (state.LockSeconds <= 0.0 || side == 0)
                    side = SelectAvoidanceSide(mine, desired, navigationManager.Grid, probeDistance);

                state.AvoidanceSide = side;
                state.LockSeconds = Math.Max(0.0, StaticRock.dblMineAvoidanceHysteresisSec);

                Vector2d sideVector = side >= 0
                    ? new Vector2d(-heading.Y, heading.X)
                    : new Vector2d(heading.Y, -heading.X);

                return Normalize(sideVector.X, sideVector.Y, desired);
            }

            state.LockSeconds = Math.Max(0.0, state.LockSeconds - dtSeconds);
            if (state.LockSeconds <= 0.0)
                state.AvoidanceSide = 0;

            return new Vector2d();
        }

        // Chooses whether to avoid left or right.
        // Prefers side with better probe clearance, then ship alignment tie-break.
        private int SelectAvoidanceSide(EngineRock mine, Vector2d desired, NavigationGrid grid, double probeDistance)
        {
            Vector2d left = new Vector2d(-desired.Y, desired.X);
            Vector2d right = new Vector2d(desired.Y, -desired.X);

            double leftScore = ScoreProbeDirection(mine.ptBlockOrigin, left, grid, probeDistance);
            double rightScore = ScoreProbeDirection(mine.ptBlockOrigin, right, grid, probeDistance);

            if (Math.Abs(leftScore - rightScore) > 0.05)
                return leftScore > rightScore ? 1 : -1;

            if (StaticRock.engineShip == null)
                return 1;

            Point2d ship = StaticRock.engineShip.ptBlockOrigin;
            double toShipX = ship.X - mine.ptBlockOrigin.X;
            double toShipY = ship.Y - mine.ptBlockOrigin.Y;
            Vector2d toShip = Normalize(toShipX, toShipY, desired);

            double leftDot = (left.X * toShip.X) + (left.Y * toShip.Y);
            double rightDot = (right.X * toShip.X) + (right.Y * toShip.Y);
            return leftDot >= rightDot ? 1 : -1;
        }

        // Scores a probe direction by sampling a few points and penalizing blocked hits.
        private double ScoreProbeDirection(Point2d origin, Vector2d direction, NavigationGrid grid, double probeDistance)
        {
            if (direction.Length <= 0.0001)
                return -1000.0;

            int samples = 4;
            double blockedPenalty = 0.0;

            for (int i = 1; i <= samples; i++)
            {
                double d = (probeDistance * i) / samples;
                Point2d probe = new Point2d(origin.X + (direction.X * d), origin.Y + (direction.Y * d));

                if (grid.IsBlockedWorld(probe))
                    blockedPenalty += 1.0;
            }

            return samples - blockedPenalty;
        }

        // Forward obstacle probe used by avoidance logic.
        private bool IsBlockedAhead(Point2d origin, double headingDeg, NavigationGrid grid, double probeDistance)
        {
            Vector2d heading = AngleToDirection(headingDeg);
            int samples = 4;

            for (int i = 1; i <= samples; i++)
            {
                double d = (probeDistance * i) / samples;
                Point2d probe = new Point2d(origin.X + (heading.X * d), origin.Y + (heading.Y * d));
                if (grid.IsBlockedWorld(probe))
                    return true;
            }

            return false;
        }

        // Converts heading angle (degrees) into unit direction vector.
        private Vector2d AngleToDirection(double angleDeg)
        {
            double radians = angleDeg.ToRadians();
            return new Vector2d(Math.Cos(radians), Math.Sin(radians));
        }

        // Normalizes vector (x,y), with fallback if magnitude is near zero.
        private Vector2d Normalize(double x, double y, Vector2d fallback)
        {
            double len = Math.Sqrt((x * x) + (y * y));
            if (len <= 0.0001)
                return fallback;

            return new Vector2d(x / len, y / len);
        }

        // Legacy helper retained for potential future speed blending.
        // Not currently used because mine speed is fixed to spawn speed.
        private double MoveTowards(double current, double target, double accelStep, double decelStep)
        {
            if (current < target)
                return Math.Min(target, current + accelStep);

            return Math.Max(target, current - decelStep);
        }

        // Wraps angle delta into [-180, 180] for shortest-turn steering.
        private double NormalizeDelta(double delta)
        {
            while (delta > 180.0)
                delta -= 360.0;

            while (delta < -180.0)
                delta += 360.0;

            return delta;
        }

        // Returns cached steering state for a mine, creating one if missing.
        private MineSteeringState GetState(ObjectId objectId)
        {
            if (!_steeringState.TryGetValue(objectId, out MineSteeringState state))
            {
                state = new MineSteeringState();

                int hash = Math.Abs(objectId.GetHashCode());
                double norm = (hash % 31) / 30.0; // 0..1
                state.ResponseScale = 0.85 + (norm * 0.30); // 0.85..1.15

                _steeringState[objectId] = state;
            }

            return state;
        }

        // Stores updated per-mine steering state.
        private void SaveState(ObjectId objectId, MineSteeringState state)
        {
            _steeringState[objectId] = state;
        }

        // Per-mine temporal steering memory.
        private sealed class MineSteeringState
        {
            internal int AvoidanceSide;
            internal double LockSeconds;
            internal bool HasSpawnSpeed;
            internal double SpawnSpeed;
            internal double ResponseScale = 1.0;
        }

        // Lightweight spatial hash for mine-neighbor lookup used by separation steering.
        private sealed class MineSpatialHash
        {
            private readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>();
            private double _cellSize = 40.0;

            // Rebuilds hash from active mine indices.
            internal void Build(List<EngineRock> rocks, List<int> mineIndices, double separationDistance)
            {
                _cells.Clear();
                _cellSize = Math.Max(10.0, separationDistance);

                if (rocks == null || mineIndices == null)
                    return;

                for (int i = 0; i < mineIndices.Count; i++)
                {
                    int index = mineIndices[i];
                    if (index < 0 || index >= rocks.Count)
                        continue;

                    EngineRock mine = rocks[index];
                    if (mine == null || mine.bolExploded)
                        continue;

                    int cellX = ToCell(mine.ptBlockOrigin.X);
                    int cellY = ToCell(mine.ptBlockOrigin.Y);
                    long key = MakeKey(cellX, cellY);

                    if (!_cells.TryGetValue(key, out List<int> list))
                    {
                        list = new List<int>();
                        _cells[key] = list;
                    }

                    list.Add(index);
                }
            }

            // Computes normalized repulsion direction from nearby mines.
            // Searches only local neighboring hash cells to avoid all-to-all checks.
            internal Vector2d GetSeparation(EngineRock mine, List<EngineRock> rocks, double separationDistance)
            {
                double separationDistanceSq = separationDistance * separationDistance;
                double repulseX = 0.0;
                double repulseY = 0.0;
                int count = 0;

                int centerX = ToCell(mine.ptBlockOrigin.X);
                int centerY = ToCell(mine.ptBlockOrigin.Y);

                for (int ox = -1; ox <= 1; ox++)
                {
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        long key = MakeKey(centerX + ox, centerY + oy);
                        if (!_cells.TryGetValue(key, out List<int> list))
                            continue;

                        for (int i = 0; i < list.Count; i++)
                        {
                            EngineRock other = rocks[list[i]];
                            if (other == null || other.bolExploded || ReferenceEquals(other, mine))
                                continue;

                            double dx = mine.ptBlockOrigin.X - other.ptBlockOrigin.X;
                            double dy = mine.ptBlockOrigin.Y - other.ptBlockOrigin.Y;
                            double distSq = (dx * dx) + (dy * dy);

                            if (distSq <= 0.0001 || distSq > separationDistanceSq)
                                continue;

                            double dist = Math.Sqrt(distSq);
                            double weight = 1.0 - (dist / separationDistance);
                            repulseX += (dx / dist) * weight;
                            repulseY += (dy / dist) * weight;
                            count++;
                        }
                    }
                }

                if (count == 0)
                    return new Vector2d();

                double len = Math.Sqrt((repulseX * repulseX) + (repulseY * repulseY));
                if (len <= 0.0001)
                    return new Vector2d();

                return new Vector2d(repulseX / len, repulseY / len);
            }

            // Maps world coordinate to spatial hash cell coordinate.
            private int ToCell(double value)
            {
                return (int)Math.Floor(value / _cellSize);
            }

            // Packs integer cell coordinates into one dictionary key.
            private long MakeKey(int x, int y)
            {
                return ((long)x << 32) ^ (uint)y;
            }
        }
    }
}
