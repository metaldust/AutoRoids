using AutoRoids.Common.Static;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Controls;

namespace AutoRoids.UserFormCode
{
    internal partial class clsTextInput
    {
        // Reports whether the named text field represents a floating-point value.
        internal Boolean IsDouble(string strName)
        {
            List<String> lstValue = new List<string> { "txtRockMinDistance", "txtRockMaxDistance",
                                                       "txtRockMinRotation", "txtRockMaxRotation",
                                                       "txtRockAngle", "txtShipRotation",
                                                       "txtShipThrust", "txtGameScale" };

            if (lstValue.Contains(strName))
                return true;
            return false;
        }

        // Reports whether zero should be rejected for the named text field.
        internal Boolean DisableZero(string strName)
        {
            List<String> lstValue = new List<string> { "txtShipThrust", "txtGameScale" };

            if (lstValue.Contains(strName))
                return true;
            return false;
        }

        // Rewrites a lone decimal point as a valid leading-zero decimal value.
        internal string FilterDecimal(string strText)
        {
            if (strText == ".")
                strText = "0.";

            return strText;
        }

        // Validates text according to whether the field is integer or floating-point and whether zero is allowed.
        internal bool IsValidNumber(string strName, string text)
        {
            if (text.Length == 0)
                return true;

            if (IsDouble(strName))
            {
                if (double.TryParse(text, out double dblValue))
                {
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

        // Saves text-field values to the matching registry setting and refreshes shared state.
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

                default:
                    break;
            }

            StaticRock.SetStaticRegistry();
        }

        // Retrieves the registry value associated with a named text field.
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

                default:
                    break;
            }

            return "";
        }

        // Parses and increments a numeric text value, defaulting to one if parsing fails.
        internal string Up(string strValue)
        {
            strValue = double.TryParse(strValue, out double dblText) ? (dblText += 1.0).ToString() : "1";

            return strValue;
        }

        // Parses and decrements a positive numeric value without allowing it below zero.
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

        // Reports whether a string contains only numeric characters.
        internal bool IsNumeric(string text)
        {
            return !NonNumericRegex().IsMatch(text);
        }

        [GeneratedRegex("[^0-9]+")]
        private static partial Regex NonNumericRegex();

        // Persists a changed checkbox setting after form initialization.
        internal void UpdateChecked(Boolean bolIsInitalized, object sender)
        {
            if (!bolIsInitalized) return;

            CheckBox checkBox = (CheckBox)sender;

            clsReg clsReg = new clsReg();

            if (checkBox.Name == "chkBoundingBox")
                clsReg.SetShowBoundingBox((bool)checkBox.IsChecked);

            if (checkBox.Name == "chkBlocks")
                clsReg.SetShowBlocks((bool)checkBox.IsChecked);

            if (checkBox.Name == "chkOverlay")
                clsReg.SetShowOverlay((bool)checkBox.IsChecked);

            if (checkBox.Name == "chkZoomToShip")
                clsReg.SetZoomToShip((bool)checkBox.IsChecked);

            if (checkBox.Name == "chkHideStarsBehindRocks")
                clsReg.SetHideStarsBehindRocks((bool)checkBox.IsChecked);

            StaticRock.SetStaticRegistry();
        }
    }
}