using System.Diagnostics;

namespace AutoRoids.GameLoop.Timers
{
    // Global timer container used by game loop systems for input/action throttling.
    internal static class clsTimers
    {
        internal static GameStopWatch GameStopWatch;
    }

    // Stopwatch bundle so related cooldown/state timers can be reset and managed together.
    internal class GameStopWatch
    {
        internal Stopwatch StopWatchIdle;
        internal Stopwatch StopWatchHyperSpace;
        internal Stopwatch StopWatchShield;
        internal Stopwatch StopWatchBullet;
        internal Stopwatch StopWatchThrust;
        internal Stopwatch StopWatchRestart;

        internal GameStopWatch()
        {
            this.StopWatchIdle = new Stopwatch();
            this.StopWatchHyperSpace = new Stopwatch();
            this.StopWatchShield = new Stopwatch();
            this.StopWatchBullet = new Stopwatch();
            this.StopWatchThrust = new Stopwatch();
            this.StopWatchRestart = new Stopwatch();
        }
    }
}