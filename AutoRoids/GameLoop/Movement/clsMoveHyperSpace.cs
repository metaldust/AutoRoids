using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.GameBuild.CreateLevel;
using AutoRoids.GameLoop.Timers;
using System;
using System.Collections.Generic;

namespace AutoRoids.GameLoop.Movement
{
    internal class clsMoveHyperSpace
    {
        internal const int CooldownMilliseconds = 1000;

        internal static bool IsReady =>
            (!clsTimers.GameStopWatch.StopWatchHyperSpace.IsRunning && clsTimers.GameStopWatch.StopWatchHyperSpace.ElapsedTicks == 0) ||
            clsTimers.GameStopWatch.StopWatchHyperSpace.ElapsedMilliseconds > CooldownMilliseconds;

        internal static int RemainingCooldownMilliseconds => IsReady ? 0 :
            (int)Math.Max(0, CooldownMilliseconds + 1 - clsTimers.GameStopWatch.StopWatchHyperSpace.ElapsedMilliseconds);

        // Teleports the ship after the hyperspace delay and reports whether movement occurred.
        internal Boolean HyperSpace(List<enumDirection> lstDirection, ref Point2d ptOrigin)
        {
            if (!lstDirection.Contains(enumDirection.Hyperspace) || !IsReady)
                return false;

            clsCreatePoints clsGeneratePoints = new clsCreatePoints();
            ptOrigin = clsGeneratePoints.GetPoint();
            clsTimers.GameStopWatch.StopWatchHyperSpace.Restart();
            return true;
        }
    }
}