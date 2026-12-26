using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameLoop.Input;
using AutoRoids.GameLoop.Timers;
using AutoRoids.UserForm;
using System;
using System.Collections.Generic;

namespace AutoRoids.UserFormCode
{
    internal class clsInit
    {
        // Loads registry settings into the game form and initializes engine input and graphics.
        internal void Init(ucAutoRoids ucAutoRoids)
        {
            clsReg clsReg = new clsReg();

            String strRockCount = clsReg.GetRockCount(out int intRockCount);

            string strRockMinDistance = clsReg.GetRockMinDistance(out double dblRockMinDistance);
            string strRockMaxDistance = clsReg.GetRockMaxDistance(out double dblRockMaxDistance);

            string strRockMinRotation = clsReg.GetRockMinRotation(out double dblRockMinRotation);
            string strRockMaxRotation = clsReg.GetRockMaxRotation(out double dblRockMaxRotation);

            string strRockAngle = clsReg.GetRockAngle(out double dblRockAngle);

            string strShipRotation = clsReg.GetShipRotation(out double dblShipRotation);
            string strShipThrust = clsReg.GetShipThrust(out double dblThrust);

            string strGameScale = clsReg.GetGameScale(out double dblGameScale);
            string strIdleDelay = clsReg.GetIdleDelay(out int intIdleDelay);

            string strBulletDelay = clsReg.GetBulletDelay(out int dblBulletDelay);

            string strDeathBlossomDelay = clsReg.GetDeathBlossomDelay(out int dblDeathBlossomDelay);

            ucAutoRoids.txtRockCount.txtNum.Text = strRockCount;
            ucAutoRoids.txtRockMinDistance.txtNum.Text = strRockMinDistance;
            ucAutoRoids.txtRockMaxDistance.txtNum.Text = strRockMaxDistance;

            ucAutoRoids.txtRockMinRotation.txtNum.Text = strRockMinRotation;
            ucAutoRoids.txtRockMaxRotation.txtNum.Text = strRockMaxRotation;

            ucAutoRoids.txtRockAngle.txtNum.Text = strRockAngle;

            ucAutoRoids.txtShipRotation.txtNum.Text = strShipRotation;
            ucAutoRoids.txtShipThrust.txtNum.Text = strShipThrust;

            ucAutoRoids.txtGameScale.txtNum.Text = strGameScale;
            ucAutoRoids.txtIdleDelay.txtNum.Text = strIdleDelay;

            ucAutoRoids.chkBlocks.IsChecked = clsReg.GetShowBlocks();
            ucAutoRoids.chkBoundingBox.IsChecked = clsReg.GetShowBoundingBox();
            ucAutoRoids.chkOverlay.IsChecked = clsReg.GetShowOverlay();
            ucAutoRoids.chkZoomToShip.IsChecked = clsReg.GetZoomToShip();
            ucAutoRoids.cmbRockOverlap.SelectedIndex = (int)clsReg.GetRockOverlapMode();
            ucAutoRoids.cmbGameGraphicsBackend.SelectedIndex = clsReg.GetGameGraphicsTransient() ? 1 : 0;
            StaticRock.bolTransientGraphics = clsReg.GetGameGraphicsTransient();
            AutoRoids.GameBuild.Cache.clsGameGraphicsBackend.Initialize(StaticRock.bolTransientGraphics);
            ucAutoRoids.chkHideStarsBehindRocks.IsChecked = clsReg.GetHideStarsBehindRocks();

            ucAutoRoids.txtBulletDelay.txtNum.Text = strBulletDelay;
            ucAutoRoids.txtDeathBlossomDelay.txtNum.Text = strDeathBlossomDelay;
            clsTimers.GameStopWatch = new GameStopWatch();
            clsTimers.GameStopWatch.StopWatchIdle.Start();

            InitBoundingBox();

            // Init Keyboard
            clsSharpDX.Main();
        }

        // Initializes and clears the shared bounding-box collection.
        private void InitBoundingBox()
        {
            if (StaticRock.lstBoundingBox == null)
                StaticRock.lstBoundingBox = new List<EngineBoundingBox>();

            StaticRock.lstBoundingBox.Clear();
        }
    }
}