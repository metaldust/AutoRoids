using System;

namespace AutoRoids.GameBuild.UFO
{
    internal sealed class clsUFOSpawnTimer
    {
        internal const int DefaultSeconds = 15;
        internal const int MinimumSeconds = 1;
        internal const int MaximumSeconds = 3600;
        private int intervalSeconds;
        private double elapsedMilliseconds;

        internal clsUFOSpawnTimer(int intervalSeconds)
        {
            IntervalSeconds = intervalSeconds;
        }

        internal int IntervalSeconds
        {
            get => intervalSeconds;
            set
            {
                if (value < MinimumSeconds || value > MaximumSeconds)
                    throw new ArgumentOutOfRangeException(nameof(value));
                intervalSeconds = value;
            }
        }

        internal void Advance(double milliseconds)
        {
            elapsedMilliseconds += milliseconds;
        }

        internal void Reset()
        {
            elapsedMilliseconds = 0;
        }

        internal double RemainingSeconds(double pendingMilliseconds = 0)
        {
            return Math.Max(0, intervalSeconds - (elapsedMilliseconds + pendingMilliseconds) / 1000.0);
        }
    }
}
