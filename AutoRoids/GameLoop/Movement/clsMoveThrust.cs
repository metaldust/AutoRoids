using AutoRoids.Common.Enum;
using AutoRoids.GameLoop.Timers;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Movement
{
    // Controls thrust visual/audio toggle cadence and key-up reset behavior.
    internal class clsMoveThrust
    {
        // Updates thrust state from input; outputs whether thrust effect should toggle.
        internal Boolean Thrust(List<enumDirection> lstDirection, out Boolean bolToggle)
        {
            bolToggle = false;
            if (lstDirection.Contains(enumDirection.Up))
            {
                bolToggle = ToggleThrust();
                return false;
            }
            else
                clsTimers.GameStopWatch.StopWatchThrust.Stop();

            return true;
        }

        // 50ms cadence gate for thrust effect pulsing while thrust key is held.
        internal Boolean ToggleThrust()
        {
            Boolean rtnValue = false;

            if (clsTimers.GameStopWatch.StopWatchThrust.IsRunning)
            {
                int intElapsed = Convert.ToInt32(clsTimers.GameStopWatch.StopWatchThrust.ElapsedMilliseconds);

                if (intElapsed > 50)
                {
                    rtnValue = true;
                    clsTimers.GameStopWatch.StopWatchThrust.Restart();
                }
            }
            else
            {
                clsTimers.GameStopWatch.StopWatchThrust.Restart();
                rtnValue = true;
            }

            return rtnValue;
        }
    }
}