using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoRoids.AI;
using AutoRoids.Common.Enum;
using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameLoop.Input;
using AutoRoids.GameLoop.Movement;
using System;
using System.Collections.Generic;

namespace AutoRoids.Engine.EngineUpdate
{
    internal class clsUpdateShip
    {
        // Reads player input and applies ship movement, thrust, and hyperspace updates.
        internal List<enumDirection> UpdateShipPosition()
        {
            EngineShip EngineShip = StaticRock.engineShip;

            clsKeyboard clsKeyboard = new clsKeyboard();
            List<enumDirection> lstDirection = AsteroidsAIController.Enabled
                ? AsteroidsAIController.GetDirection()
                : clsKeyboard.GetDirection();

            clsMoveThrust clsMoveThrust = new clsMoveThrust();
            Boolean bolHideThrust = clsMoveThrust.Thrust(lstDirection, out Boolean bolToggle);

            clsMoveShip clsMovement = new clsMoveShip();
            clsMovement.ProcessShipMovement(ref EngineShip, lstDirection);

            clsMoveHyperSpace clsMoveHyperSpace = new clsMoveHyperSpace();
            if (clsMoveHyperSpace.HyperSpace(lstDirection, ref EngineShip.ptBlockOrigin))
            {
                clsWrap.UpdateShipGeometry(ref EngineShip);
                if (AsteroidsAIController.Enabled)
                    AsteroidsAIController.AfterHyperspace();
            }

            if (!clsMoveHyperSpace.IsReady)
                lstDirection.RemoveAll(direction => direction == enumDirection.Shield);

            SetCurrentPosition(EngineShip.ptBlockOrigin, EngineShip.dblBlockRotation,
                               bolHideThrust, bolToggle, lstDirection.Contains(enumDirection.Shield));

            return lstDirection;
        }

        // Updates the cached ship position, thrust state, and shield visibility.
        internal void SetCurrentPosition(Point2d pt, Double dblAngle, Boolean bolHideThrust,
                                      Boolean bolToggleThrust, Boolean bolShowShield)
        {
            EngineShip EngineShip = StaticRock.engineShip;
            List<BlockReference> lstShip = EngineShip.lstBlkRefShip;

            for (int i = 0; i < lstShip.Count; i++)
            {
                EngineShip.ptBlockOrigin = pt;
                EngineShip.dblBlockRotation = dblAngle;

                if (i == 1)
                {
                    if (bolHideThrust)
                        EngineShip.bolVisibleThrust = false;
                    else
                    {
                        if (bolToggleThrust)
                            StaticRock.engineShip.bolVisibleThrust = !StaticRock.engineShip.bolVisibleThrust;
                    }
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