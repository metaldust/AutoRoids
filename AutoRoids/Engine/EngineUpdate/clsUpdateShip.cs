using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameLoop.Input;
using AutoRoids.GameLoop.Movement;
using System;
using System.Collections.Generic;

namespace AutoRoids.Engine.EngineUpdate
{
    // Applies input-driven ship state changes (movement, thrust visuals, shield state).
    internal class clsUpdateShip
    {
        private readonly clsKeyboard _clsKeyboard = new clsKeyboard();
        private readonly clsMoveThrust _clsMoveThrust = new clsMoveThrust();
        private readonly clsMoveShip _clsMoveShip = new clsMoveShip();
        private readonly clsMoveHyperSpace _clsMoveHyperSpace = new clsMoveHyperSpace();

        // Runs one ship control update and returns the raw input directions used.
        internal List<enumDirection> MoveShip()
        {
            EngineShip EngineShip = StaticRock.engineShip;

            List<enumDirection> lstDirection = _clsKeyboard.GetDirection();

            Boolean bolHideThrust = _clsMoveThrust.Thrust(lstDirection, out Boolean bolToggle);

            _clsMoveShip.ProcessShipMovement(ref EngineShip, lstDirection);

            _clsMoveHyperSpace.HyperSpace(lstDirection, ref EngineShip.ptBlockOrigin);

            SetCurrentPosition(EngineShip.ptBlockOrigin, EngineShip.dblCurrentRotation,
                               bolHideThrust, bolToggle, lstDirection.Contains(enumDirection.Shield));

            return lstDirection;
        }

        // Commits computed position/rotation and updates thrust/shield visual flags.
        internal void SetCurrentPosition(Point2d pt, Double dblAngle, Boolean bolHideThrust,
                                      Boolean bolToggleThrust, Boolean bolShowShield)
        {
            EngineShip EngineShip = StaticRock.engineShip;
            List<BlockReference> lstShip = EngineShip.lstBlkRefShip;

            EngineShip.ptBlockOrigin = pt;
            EngineShip.dblCurrentRotation = dblAngle;

            if (lstShip.Count > 1)
            {
                if (bolHideThrust)
                    EngineShip.bolVisibleThrust = false;
                else
                {
                    if (bolToggleThrust)
                        StaticRock.engineShip.bolVisibleThrust = !StaticRock.engineShip.bolVisibleThrust;
                }
            }

            EngineShip.bolVisibleShield = bolShowShield;

            if (bolShowShield)
            {
                for (int i = 0; i < EngineShip.lstBlkRefShield.Count; i++)
                {
                    if (i.IsEven())
                        EngineShip.lstRotationShield[i] += 0.4;
                    else
                        EngineShip.lstRotationShield[i] -= 0.4;
                }
            }

            StaticRock.engineShip = EngineShip;
        }
    }
}