 using AutoRoids.Common.Static;
using AutoRoids.Common.Storage;
using AutoRoids.Bounce;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Controls;

namespace AutoRoids.UserFormCode
{
    internal class clsTextInput
    {
        internal Boolean IsDouble(string strName)
        {
            List<String> lstValue = new List<string> { "txtRockMinDistance", "txtRockMaxDistance",
                                                       "txtRockMinRotation", "txtRockMaxRotation",
                                                       "txtRockAngle", "txtShipRotation",
                                                       "txtShipThrust", "txtGameScale",
                                                       "txtGravityReach", "txtGravityTurnStrength",
                                                       "txtMineGravityReach",
                                                       "txtSolidGravityReach",
                                                       "txtGravityMaxInfluence", "txtGravityInwardPull",
                                                       "txtMineGravityInwardPull",
                                                        "txtMineDirectionResponseDistance",
                                                       "txtExplodeRepelStrength", "txtBallSquish" };

            if (lstValue.Contains(strName))
                return true;
            return false;
        }

        internal Boolean DisableZero(string strName)
        {
            List<String> lstValue = new List<string> { "txtShipThrust", "txtGameScale" };

            if (lstValue.Contains(strName))
                return true;
            return false;
        }

        internal string FilterDecimal(string strText)
        {
            if (strText == ".")
                strText = "0.";

            return strText;
        }

        internal bool IsValidNumber(string strName, string text)
        {
            if (text.Length == 0)
                return true;

            if (IsDouble(strName))
            {
                if (double.TryParse(text, out double dblValue))
                {
                    if (strName == "txtBallSquish" && (double.IsNaN(dblValue) || double.IsInfinity(dblValue) ||
                        dblValue < 0.0 || dblValue > clsGenerateBall.BallPhysics.dblMaxSquishiness))
                    {
                        Autodesk.AutoCAD.ApplicationServices.Core.Application.ShowAlertDialog(
                            "Ball and rock squishiness must be from 0 to " + clsGenerateBall.BallPhysics.dblMaxSquishiness + ".");
                        return false;
                    }
                    if (DisableZero(strName))
                    {
                        if (dblValue != 0)
                            return true;
                    }
                    else
                        return true;
                }
            }
            else
            {
                if (int.TryParse(text, out int intValue))
                {
                    if (DisableZero(strName))
                    {
                        if (intValue != 0)
                            return true;
                    }
                    else
                        return true;
                }
            }

            return false;
        }

        internal void SaveData(String strName, string strValue)
        {
            clsReg clsReg = new clsReg();

            switch (strName)
            {
                case "txtRockCount":
                    clsReg.SetRockCount(strValue);
                    break;

                case "txtRockAngle":
                    clsReg.SetRockAngle(strValue);
                    break;

                case "txtRockMinDistance":
                    clsReg.SetRockMinDistance(strValue);
                    break;

                case "txtRockMaxDistance":
                    clsReg.SetRockMaxDistance(strValue);
                    break;

                case "txtRockMinRotation":
                    clsReg.SetRockMinRotation(strValue);
                    break;

                case "txtRockMaxRotation":
                    clsReg.SetRockMaxRotation(strValue);
                    break;

                case "txtShipRotation":
                    clsReg.SetShipRotation(strValue);
                    break;

                case "txtShipThrust":
                    clsReg.SetShipThrust(strValue);
                    break;

                case "txtGameScale":
                    clsReg.SetGameScale(strValue);
                    break;

                case "txtIdleDelay":
                    clsReg.SetIdleDelay(strValue);
                    break;

                case "txtBulletDelay":
                    clsReg.SetBulletDelay(strValue);
                    break;

                case "txtDeathBlossomDelay":
                    clsReg.SetDeathBlossomDelay(strValue);
                    break;

                case "txtGravityReach":
                    clsReg.SetGravityReach(strValue);
                    break;

                case "txtMineGravityReach":
                    clsReg.SetMineGravityReach(strValue);
                    break;

                case "txtSolidGravityReach":
                    clsReg.SetSolidGravityReach(strValue);
                    break;

                case "txtGravityTurnStrength":
                    clsReg.SetGravityTurnStrength(strValue);
                    break;

                case "txtGravityMaxInfluence":
                    clsReg.SetGravityMaxInfluence(strValue);
                    break;

                case "txtGravityInwardPull":
                    clsReg.SetGravityInwardPull(strValue);
                    break;

                case "txtMineGravityInwardPull":
                    clsReg.SetMineGravityInwardPull(strValue);
                    break;

                case "txtMineDirectionResponseDistance":
                    clsReg.SetMineDirectionResponseDistance(strValue);
                    break;

                case "txtExplodeRepelStrength":
                    clsReg.SetExplodeRepelStrength(strValue);
                    break;

                case "txtBallSquish":
                    if (strValue.Length == 0 || !IsValidNumber(strName, strValue))
                        return;
                    clsReg.SetBallSquish(strValue);
                    break;

                case "txtRockSubdivisions":
                    if (strValue.Length == 0)
                        return;
                    if (!int.TryParse(strValue, out int subdivisions) || subdivisions < 1 ||
                        subdivisions > clsReg.MaxRockSubdivisions)
                    {
                        Autodesk.AutoCAD.ApplicationServices.Core.Application.ShowAlertDialog(
                            "Rock subdivisions must be a whole number from 1 to " + clsReg.MaxRockSubdivisions + ".");
                        return;
                    }
                    clsReg.SetRockSubdivisions(subdivisions.ToString());
                    break;

                default:
                    break;
            }

            StaticRock.SetStaticRegistry(false);
        }

        internal string GetData(String strName)
        {
            clsReg clsReg = new clsReg();

            double dblValue = 0;
            int intValue = 0;

            switch (strName)
            {
                case "txtRockCount":
                    return clsReg.GetRockCount(out intValue);

                case "txtRockAngle":
                    return clsReg.GetRockAngle(out dblValue);

                case "txtRockMinDistance":
                    return clsReg.GetRockMinDistance(out dblValue);

                case "txtRockMaxDistance":
                    return clsReg.GetRockMaxDistance(out dblValue);

                case "txtRockMinRotation":
                    return clsReg.GetRockMinRotation(out dblValue);

                case "txtRockMaxRotation":
                    return clsReg.GetRockMaxRotation(out dblValue);

                case "txtShipRotation":
                    return clsReg.GetShipRotation(out dblValue);

                case "txtShipThrust":
                    return clsReg.GetShipThrust(out dblValue);

                case "txtGameScale":
                    return clsReg.GetGameScale(out dblValue);

                case "txtIdleDelay":
                    return clsReg.GetIdleDelay(out intValue);

                case "txtBulletDelay":
                    return clsReg.GetBulletDelay(out intValue);

                case "txtDeathBlossomDelay":
                    return clsReg.GetDeathBlossomDelay(out intValue);

                case "txtGravityReach":
                    return clsReg.GetGravityReach(out dblValue);

                case "txtMineGravityReach":
                    return clsReg.GetMineGravityReach(out dblValue);

                case "txtSolidGravityReach":
                    return clsReg.GetSolidGravityReach(out dblValue);

                case "txtGravityTurnStrength":
                    return clsReg.GetGravityTurnStrength(out dblValue);

                case "txtGravityMaxInfluence":
                    return clsReg.GetGravityMaxInfluence(out dblValue);

                case "txtGravityInwardPull":
                    return clsReg.GetGravityInwardPull(out dblValue);

                case "txtMineGravityInwardPull":
                    return clsReg.GetMineGravityInwardPull(out dblValue);

                case "txtMineDirectionResponseDistance":
                    return clsReg.GetMineDirectionResponseDistance(out dblValue);

                case "txtExplodeRepelStrength":
                    return clsReg.GetExplodeRepelStrength(out dblValue);

                case "txtBallSquish":
                    return clsReg.GetBallSquish(out dblValue);

                case "txtRockSubdivisions":
                    return clsReg.GetRockSubdivisions(out intValue);

                default:
                    break;
            }

            return "";
        }

        internal string Up(string strValue)
        {
            strValue = double.TryParse(strValue, out double dblText) ? (dblText += 1.0).ToString() : "1";

            return strValue;
        }

        internal string Down(string strValue)
        {
            if (double.TryParse(strValue, out double dblText))
            {
                if (dblText > 0)
                {
                    dblText -= 1.0;

                    if (dblText < 0)
                        dblText = 0;

                    strValue = dblText.ToString();
                }
            }
            else
                strValue = "1";

            return strValue;
        }

        internal bool IsNumeric(string text)
        {
            // Use a regular expression to check if the input is numeric
            Regex regex = new Regex("[^0-9]+");
            return !regex.IsMatch(text);
        }

        internal void UpdateChecked(Boolean bolIsInitalized, object sender)
        {
            if (!bolIsInitalized) return;

            CheckBox checkBox = (CheckBox)sender;

            clsReg clsReg = new clsReg();

            bool bolChecked = (bool)checkBox.IsChecked;

            switch (checkBox.Name)
            {
                case "chkBoundingBox":
                    clsReg.SetShowBoundingBox(bolChecked);
                    break;

                case "chkDebugCellCompareLines":
                    clsReg.SetShowDebugCellCompareLines(bolChecked);
                    StaticRock.bolDebugCellCompareLines = bolChecked;
                    break;

                case "chkCellDebugBox":
                    clsReg.SetShowCellDebugBox(bolChecked);
                    StaticRock.bolCellDebugBox = bolChecked;
                    break;

                case "chkBlocks":
                    clsReg.SetShowBlocks(bolChecked);
                    break;

                case "chkOverlay":
                    clsReg.SetShowOverlay(bolChecked);
                    break;

                case "chkZoomToShip":
                    clsReg.SetZoomToShip(bolChecked);
                    break;

                case "chkExplodeRepelRocks":
                    clsReg.SetExplodeRepelRocks(bolChecked);
                    break;

                case "chkGravityAssist":
                    clsReg.SetGravityAssist(bolChecked);
                    break;

                case "chkShipGravity":
                    clsReg.SetShipGravity(bolChecked);
                    break;

                case "chkGravityLines":
                    clsReg.SetShowGravityLines(bolChecked);
                    StaticRock.bolGravityLines = bolChecked;
                    break;

                case "chkRockCollisionTransferSpeed":
                    clsReg.SetRockCollisionTransferSpeed(bolChecked);
                    break;

                case "chkRockSolidBounce":
                    clsReg.SetRockSolidBounce(bolChecked);
                    break;

                case "chkMineCollision":
                    clsReg.SetMineCollision(bolChecked);
                    break;

                case "chkMineExplodeBase":
                    clsReg.SetMineExplodeBase(bolChecked);
                    break;

                case "chkShipCollision":
                    clsReg.SetShipCollision(bolChecked);
                    StaticRock.bolShipCollision = bolChecked;
                    break;

                case "chkShipBounce":
                    clsReg.SetShipBounce(bolChecked);
                    break;

                case "chkShipRedirect":
                    clsReg.SetShipRedirect(bolChecked);
                    break;

                case "chkBulletBounce":
                    clsReg.SetBulletBounce(bolChecked);
                    break;

                case "chkRockBorderBounce":
                    clsReg.SetRockBorderBounce(bolChecked);
                    break;

                case "chkRockPhysics":
                    clsReg.SetRockPhysics(bolChecked);
                    break;

                case "chkSolidGravity":
                    clsReg.SetSolidGravity(bolChecked);
                    break;

                case "chkMineFlowFieldNavigation":
                    clsReg.SetMineFlowFieldNavigation(bolChecked);
                    StaticRock.bolMineFlowFieldNavigation = bolChecked;
                    break;

                case "chkMineNavigationDebug":
                    clsReg.SetMineNavigationDebug(bolChecked);
                    StaticRock.bolMineNavigationDebug = bolChecked;
                    break;

                case "chkMineDirectionDebug":
                    clsReg.SetMineDirectionDebug(bolChecked);
                    StaticRock.bolMineDirectionDebug = bolChecked;
                    break;

                case "chkMineSeparation":
                    clsReg.SetMineSeparation(bolChecked);
                    StaticRock.bolMineSeparation = bolChecked;
                    break;
            }

            StaticRock.SetStaticRegistry(false);
        }
    }
}