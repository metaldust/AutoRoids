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
        internal void Init(xmlAutoRoids xmlAutoRoids)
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
            string strGravityReach = clsReg.GetGravityReach(out double dblGravityReach);
            string strMineGravityReach = clsReg.GetMineGravityReach(out double dblMineGravityReach);
            string strGravityTurnStrength = clsReg.GetGravityTurnStrength(out double dblGravityTurnStrength);
            string strGravityMaxInfluence = clsReg.GetGravityMaxInfluence(out double dblGravityMaxInfluence);
            string strGravityInwardPull = clsReg.GetGravityInwardPull(out double dblGravityInwardPull);
            string strMineGravityInwardPull = clsReg.GetMineGravityInwardPull(out double dblMineGravityInwardPull);
            string strExplodeRepelStrength = clsReg.GetExplodeRepelStrength(out double dblExplodeRepelStrength);

            xmlAutoRoids.txtRockCount.txtNum.Text = strRockCount;
            xmlAutoRoids.txtRockMinDistance.txtNum.Text = strRockMinDistance;
            xmlAutoRoids.txtRockMaxDistance.txtNum.Text = strRockMaxDistance;

            xmlAutoRoids.txtRockMinRotation.txtNum.Text = strRockMinRotation;
            xmlAutoRoids.txtRockMaxRotation.txtNum.Text = strRockMaxRotation;

            xmlAutoRoids.txtRockAngle.txtNum.Text = strRockAngle;

            xmlAutoRoids.txtShipRotation.txtNum.Text = strShipRotation;
            xmlAutoRoids.txtShipThrust.txtNum.Text = strShipThrust;

            xmlAutoRoids.txtGameScale.txtNum.Text = strGameScale;
            xmlAutoRoids.txtIdleDelay.txtNum.Text = strIdleDelay;

            //xmlAutoRoids.chkBlocks.IsChecked = clsReg.GetShowBlocks();
            xmlAutoRoids.chkBoundingBox.IsChecked = clsReg.GetShowBoundingBox();
            //xmlAutoRoids.chkOverlay.IsChecked = clsReg.GetShowOverlay();
            xmlAutoRoids.chkZoomToShip.IsChecked = clsReg.GetZoomToShip();
            xmlAutoRoids.chkExplodeRepelRocks.IsChecked = clsReg.GetExplodeRepelRocks();
            xmlAutoRoids.chkGravityAssist.IsChecked = clsReg.GetGravityAssist();
            xmlAutoRoids.chkGravityLines.IsChecked = clsReg.GetShowGravityLines();
            xmlAutoRoids.chkRockCollisionTransferSpeed.IsChecked = clsReg.GetRockCollisionTransferSpeed();
            xmlAutoRoids.chkRockSolidBounce.IsChecked = clsReg.GetRockSolidBounce();
            xmlAutoRoids.chkShipBounce.IsChecked = clsReg.GetShipBounce();
            xmlAutoRoids.chkBulletBounce.IsChecked = clsReg.GetBulletBounce();
            xmlAutoRoids.chkRockBorderBounce.IsChecked = clsReg.GetRockBorderBounce();

            string strGravityProfile = clsReg.GetGravityProfile();
            switch (strGravityProfile)
            {
                case "Arcade":
                    xmlAutoRoids.cmbGravityProfile.SelectedIndex = 0;
                    break;

                case "HeavyGravity":
                    xmlAutoRoids.cmbGravityProfile.SelectedIndex = 2;
                    break;

                default:
                    xmlAutoRoids.cmbGravityProfile.SelectedIndex = 1;
                    break;
            }

            StaticRock.strGravityProfile = strGravityProfile;

            xmlAutoRoids.txtBulletDelay.txtNum.Text = strBulletDelay;
            xmlAutoRoids.txtDeathBlossomDelay.txtNum.Text = strDeathBlossomDelay;
            xmlAutoRoids.txtGravityReach.txtNum.Text = strGravityReach;
            xmlAutoRoids.txtMineGravityReach.txtNum.Text = strMineGravityReach;
            xmlAutoRoids.txtGravityTurnStrength.txtNum.Text = strGravityTurnStrength;
            xmlAutoRoids.txtGravityMaxInfluence.txtNum.Text = strGravityMaxInfluence;
            xmlAutoRoids.txtGravityInwardPull.txtNum.Text = strGravityInwardPull;
            xmlAutoRoids.txtMineGravityInwardPull.txtNum.Text = strMineGravityInwardPull;
            xmlAutoRoids.txtExplodeRepelStrength.txtNum.Text = strExplodeRepelStrength;
            clsTimers.GameStopWatch = new GameStopWatch();

            InitBoundingBox();

            // Init Keyboard
            clsSharpDX.Main();
        }

        private void InitBoundingBox()
        {
            if (StaticRock.lstBoundingBox == null)
                StaticRock.lstBoundingBox = new List<EngineBoundingBox>();

            StaticRock.lstBoundingBox.Clear();
        }
    }
}