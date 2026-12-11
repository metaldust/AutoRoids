using AutoRoids.Common.Static;
using AutoRoids.CustomClass.Engine;
using AutoRoids.GameLoop.Input;
using AutoRoids.GameLoop.Timers;
using AutoRoids.UserForm;
using AutoRoids.Common.Storage;
using System;
using System.Collections.Generic;
using System.Windows.Controls;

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
            string strSolidGravityReach = clsReg.GetSolidGravityReach(out double dblSolidGravityReach);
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

            xmlAutoRoids.chkBoundingBox.IsChecked = clsReg.GetShowBoundingBox();
            xmlAutoRoids.chkCellDebugBox.IsChecked = clsReg.GetShowCellDebugBox();
            xmlAutoRoids.chkDebugCellCompareLines.IsChecked = clsReg.GetShowDebugCellCompareLines();
            xmlAutoRoids.chkZoomToShip.IsChecked = clsReg.GetZoomToShip();
            xmlAutoRoids.chkExplodeRepelRocks.IsChecked = clsReg.GetExplodeRepelRocks();
            xmlAutoRoids.chkGravityAssist.IsChecked = clsReg.GetGravityAssist();
            xmlAutoRoids.chkShipGravity.IsChecked = clsReg.GetShipGravity();
            xmlAutoRoids.chkGravityLines.IsChecked = clsReg.GetShowGravityLines();
            xmlAutoRoids.chkRockCollisionTransferSpeed.IsChecked = clsReg.GetRockCollisionTransferSpeed();
            xmlAutoRoids.chkRockSolidBounce.IsChecked = clsReg.GetRockSolidBounce();
            xmlAutoRoids.chkMineCollision.IsChecked = clsReg.GetMineCollision();
            xmlAutoRoids.chkMineExplodeBase.IsChecked = clsReg.GetMineExplodeBase();
            SetCheckBox(xmlAutoRoids, "chkShipCollision", clsReg.GetShipCollision());
            xmlAutoRoids.chkShipBounce.IsChecked = clsReg.GetShipBounce();
            xmlAutoRoids.chkShipRedirect.IsChecked = clsReg.GetShipRedirect();
            xmlAutoRoids.chkBulletBounce.IsChecked = clsReg.GetBulletBounce();
            xmlAutoRoids.chkRockBorderBounce.IsChecked = clsReg.GetRockBorderBounce();
            xmlAutoRoids.chkSolidGravity.IsChecked = clsReg.GetSolidGravity();
            SetCheckBox(xmlAutoRoids, "chkMineFlowFieldNavigation", clsReg.GetMineFlowFieldNavigation());
            SetCheckBox(xmlAutoRoids, "chkMineNavigationDebug", clsReg.GetMineNavigationDebug());
            SetCheckBox(xmlAutoRoids, "chkMineSeparation", clsReg.GetMineSeparation());

            string strGravityProfile = clsReg.GetGravityProfile();
            string strGameMode = clsReg.GetGameMode();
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

            switch (strGameMode)
            {
                case "Asteroids":
                    xmlAutoRoids.cmbGameMode.SelectedIndex = 1;
                    break;

                case "Omega Race":
                    xmlAutoRoids.cmbGameMode.SelectedIndex = 2;
                    break;

                default:
                    xmlAutoRoids.cmbGameMode.SelectedIndex = 0;
                    break;
            }

            StaticRock.strGameMode = strGameMode;

            xmlAutoRoids.txtBulletDelay.txtNum.Text = strBulletDelay;
            xmlAutoRoids.txtDeathBlossomDelay.txtNum.Text = strDeathBlossomDelay;
            xmlAutoRoids.txtGravityReach.txtNum.Text = strGravityReach;
            xmlAutoRoids.txtMineGravityReach.txtNum.Text = strMineGravityReach;
            xmlAutoRoids.txtSolidGravityReach.txtNum.Text = strSolidGravityReach;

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

        private void SetCheckBox(xmlAutoRoids xmlAutoRoids, string strName, bool bolValue)
        {
            CheckBox chk = xmlAutoRoids.FindName(strName) as CheckBox;
            if (chk != null)
                chk.IsChecked = bolValue;
        }
    }
}