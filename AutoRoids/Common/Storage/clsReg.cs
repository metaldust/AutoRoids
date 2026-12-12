using AutoRoids.Bounce;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Windows;

namespace AutoRoids.Common.Storage
{
    internal class clsReg
    {
        private static readonly string strBase = "SOFTWARE";
        private static readonly string strGPKey = "AutoRoids";
        private static readonly string strGPProgramName = "AutoRoids";

        internal String GetAutoRoids()
        {
            return getGuid("AutoRoidsPalette");
        }

        internal void SetIdleDelay(string strValue)
        {
            SaveData("IdleDelay", strValue);
        }

        internal string GetIdleDelay(out int intIdleDelay)
        {
            string strValue = GetData("IdleDelay");

            if (int.TryParse(strValue, out intIdleDelay))
                return strValue;
            else
            {
                intIdleDelay = 0;
                return "0";
            }
        }

        internal void SetGameScale(string strValue)
        {
            SaveData("GameScale", strValue);
        }

        internal string GetGameScale(out double dblSpeed)
        {
            string strValue = GetData("GameScale");

            if (double.TryParse(strValue, out dblSpeed))
                return strValue;
            else
            {
                dblSpeed = 1;
                return "1";
            }
        }

        internal void SetShipRotation(string strValue)
        {
            SaveData("ShipRotation", strValue);
        }

        internal string GetShipRotation(out double dblShipRotation)
        {
            string strValue = GetData("ShipRotation");

            if (double.TryParse(strValue, out dblShipRotation))
                return strValue;
            else
            {
                dblShipRotation = 2.8;
                return "2.8";
            }
        }

        internal void SetShipThrust(string strValue)
        {
            SaveData("ShipThrust", strValue);
        }

        internal string GetShipThrust(out double dblShipThrust)
        {
            string strValue = GetData("ShipThrust");

            if (double.TryParse(strValue, out dblShipThrust))
                return strValue;
            else
            {
                dblShipThrust = 16;
                return "16";
            }
        }

        internal void SetRockCount(string strValue)
        {
            SaveData("RockCount", strValue);
        }

        internal string GetRockCount(out int intRockCount)
        {
            string strValue = GetData("RockCount");

            if (int.TryParse(strValue, out intRockCount))
                return strValue;
            else
            {
                intRockCount = 12;
                return "12";
            }
        }

        internal void SetRockAngle(string strValue)
        {
            SaveData("RockAngle", strValue);
        }

        internal string GetRockAngle(out double dblRockDistance)
        {
            string strValue = GetData("RockAngle");

            if (double.TryParse(strValue, out dblRockDistance))
                return strValue;
            else
            {
                dblRockDistance = 0;
                return "0";
            }
        }

        internal void SetRockMinDistance(string strValue)
        {
            SaveData("RockMinDistance", strValue);
        }

        internal string GetRockMinDistance(out double dblRockDistance)
        {
            string strValue = GetData("RockMinDistance");

            if (double.TryParse(strValue, out dblRockDistance))
                return strValue;
            else
            {
                dblRockDistance = 1;
                return "1";
            }
        }

        internal void SetRockMaxDistance(string strValue)
        {
            SaveData("RockMaxDistance", strValue);
        }

        internal string GetRockMaxDistance(out double dblRockDistance)
        {
            string strValue = GetData("RockMaxDistance");

            if (double.TryParse(strValue, out dblRockDistance))
                return strValue;
            else
            {
                dblRockDistance = 3;
                return "3";
            }
        }

        internal void SetRockMinRotation(string strValue)
        {
            SaveData("RockMinRotation", strValue);
        }

        internal string GetRockMinRotation(out double dblRockRotation)
        {
            string strValue = GetData("RockMinRotation");

            if (double.TryParse(strValue, out dblRockRotation))
                return strValue;
            else
            {
                dblRockRotation = 0;
                return "0";
            }
        }

        internal void SetRockMaxRotation(string strValue)
        {
            SaveData("RockMaxRotation", strValue);
        }

        internal string GetRockMaxRotation(out double dblRockRotation)
        {
            string strValue = GetData("RockMaxRotation");

            if (double.TryParse(strValue, out dblRockRotation))
                return strValue;
            else
            {
                dblRockRotation = 1;
                return "1";
            }
        }

        internal void SetBulletDelay(string strValue)
        {
            SaveData("RockBulletDelay", strValue);
        }

        internal string GetBulletDelay(out int dblBulletDelay)
        {
            string strValue = GetData("RockBulletDelay");

            if (int.TryParse(strValue, out dblBulletDelay))
                return strValue;
            else
            {
                dblBulletDelay = 150;
                return "150";
            }
        }

        internal void SetDeathBlossomDelay(string strValue)
        {
            SaveData("RockDeathBlossomDelay", strValue);
        }

        internal string GetDeathBlossomDelay(out int dblBulletDelay)
        {
            string strValue = GetData("RockDeathBlossomDelay");

            if (int.TryParse(strValue, out dblBulletDelay))
                return strValue;
            else
            {
                dblBulletDelay = 50;
                return "50";
            }
        }

        internal void SetGravityReach(string strValue)
        {
            SaveData("GravityReach", strValue);
        }

        internal string GetGravityReach(out double dblGravityReach)
        {
            string strValue = GetData("GravityReach");

            if (double.TryParse(strValue, out dblGravityReach) && dblGravityReach >= 0)
                return strValue;

            dblGravityReach = 1450;
            return "1450";
        }

        internal void SetMineGravityReach(string strValue)
        {
            SaveData("MineGravityReach", strValue);
        }

        internal string GetMineGravityReach(out double dblMineGravityReach)
        {
            string strValue = GetData("MineGravityReach");

            if (double.TryParse(strValue, out dblMineGravityReach) && dblMineGravityReach >= 0)
                return strValue;

            dblMineGravityReach = 1450;
            return "1450";
        }

        internal void SetSolidGravityReach(string strValue)
        {
            SaveData("SolidGravityReach", strValue);
        }

        internal string GetSolidGravityReach(out double dblSolidGravityReach)
        {
            string strValue = GetData("SolidGravityReach");

            if (double.TryParse(strValue, out dblSolidGravityReach) && dblSolidGravityReach >= 0)
                return strValue;

            dblSolidGravityReach = 1450;
            return "1450";
        }

        internal void SetGravityTurnStrength(string strValue)
        {
            if (!double.TryParse(strValue, out double dblGravityTurnStrength))
                dblGravityTurnStrength = 10.0;

            dblGravityTurnStrength = Math.Max(1.0, Math.Min(30.0, dblGravityTurnStrength));

            SaveData("GravityTurnStrength", dblGravityTurnStrength.ToString());
        }

        internal string GetGravityTurnStrength(out double dblGravityTurnStrength)
        {
            string strValue = GetData("GravityTurnStrength");

            if (!double.TryParse(strValue, out dblGravityTurnStrength))
                dblGravityTurnStrength = 10.0;

            dblGravityTurnStrength = Math.Max(1.0, Math.Min(30.0, dblGravityTurnStrength));
            return dblGravityTurnStrength.ToString();
        }

        internal void SetGravityMaxInfluence(string strValue)
        {
            if (!double.TryParse(strValue, out double dblGravityMaxInfluence))
                dblGravityMaxInfluence = 1.0;

            dblGravityMaxInfluence = Math.Max(0.0, Math.Min(1.0, dblGravityMaxInfluence));

            SaveData("GravityMaxInfluence", dblGravityMaxInfluence.ToString());
        }

        internal string GetGravityMaxInfluence(out double dblGravityMaxInfluence)
        {
            string strValue = GetData("GravityMaxInfluence");

            if (!double.TryParse(strValue, out dblGravityMaxInfluence))
                dblGravityMaxInfluence = 1.0;

            dblGravityMaxInfluence = Math.Max(0.0, Math.Min(1.0, dblGravityMaxInfluence));
            return dblGravityMaxInfluence.ToString();
        }

        internal void SetGravityInwardPull(string strValue)
        {
            if (!double.TryParse(strValue, out double dblGravityInwardPull))
                dblGravityInwardPull = 1.0;

            dblGravityInwardPull = Math.Max(0.0, Math.Min(3.0, dblGravityInwardPull));

            SaveData("GravityInwardPull", dblGravityInwardPull.ToString());
        }

        internal string GetGravityInwardPull(out double dblGravityInwardPull)
        {
            string strValue = GetData("GravityInwardPull");

            if (!double.TryParse(strValue, out dblGravityInwardPull))
                dblGravityInwardPull = 1.0;

            dblGravityInwardPull = Math.Max(0.0, Math.Min(3.0, dblGravityInwardPull));
            return dblGravityInwardPull.ToString();
        }

        internal void SetMineGravityInwardPull(string strValue)
        {
            if (!double.TryParse(strValue, out double dblMineGravityInwardPull))
                dblMineGravityInwardPull = 1.0;

            dblMineGravityInwardPull = Math.Max(0.0, Math.Min(3.0, dblMineGravityInwardPull));

            SaveData("MineGravityInwardPull", dblMineGravityInwardPull.ToString());
        }

        internal string GetMineGravityInwardPull(out double dblMineGravityInwardPull)
        {
            string strValue = GetData("MineGravityInwardPull");

            if (!double.TryParse(strValue, out dblMineGravityInwardPull))
                dblMineGravityInwardPull = 1.0;

            dblMineGravityInwardPull = Math.Max(0.0, Math.Min(3.0, dblMineGravityInwardPull));
            return dblMineGravityInwardPull.ToString();
        }

        internal void SetMineDirectionResponseDistance(string strValue)
        {
            if (!double.TryParse(strValue, out double dblValue))
                dblValue = 1200.0;

            dblValue = Math.Max(0.0, dblValue);
            SaveData("MineDirectionResponseDistance", dblValue.ToString());
        }

        internal string GetMineDirectionResponseDistance(out double dblValue)
        {
            string strValue = GetData("MineDirectionResponseDistance");

            if (!double.TryParse(strValue, out dblValue))
                dblValue = 1200.0;

            dblValue = Math.Max(0.0, dblValue);
            return dblValue.ToString();
        }

        internal void SetZoomToShip(Boolean strValue)
        {
            SaveData("ZoomToShip", strValue.ToString());
        }

        internal Boolean GetZoomToShip()
        {
            string strValue = GetData("ZoomToShip");

            if (strValue.Length == 0 ||
                strValue == "False") return false;
            return true;
        }

        internal void SetShowOverlay(Boolean strValue)
        {
            SaveData("ShowOverlay", strValue.ToString());
        }

        internal Boolean GetShowOverlay()
        {
            string strValue = GetData("ShowOverlay");

            if (strValue.Length == 0 ||
                strValue == "True") return true;
            return false;
        }

        internal void SetShowBlocks(Boolean strValue)
        {
            SaveData("ShowBlocks", strValue.ToString());
        }

        internal Boolean GetShowBlocks()
        {
            string strValue = GetData("ShowBlocks");

            if (strValue.Length == 0 ||
                strValue == "True") return true;
            return false;
        }

        internal void SetShowBoundingBox(Boolean strValue)
        {
            SaveData("ShowBoundingBox", strValue.ToString());
        }

        internal Boolean GetShowBoundingBox()
        {
            string strValue = GetData("ShowBoundingBox");

            if (strValue.Length == 0 ||
                strValue == "True") return true;
            return false;
        }

        internal void SetShowCellDebugBox(Boolean strValue)
        {
            SaveData("ShowCellDebugBox", strValue.ToString());
        }

        internal Boolean GetShowCellDebugBox()
        {
            string strValue = GetData("ShowCellDebugBox");

            if (strValue.Length == 0 || strValue == "False") return false;
            return true;
        }

        internal void SetShowDebugCellCompareLines(Boolean strValue)
        {
            SaveData("ShowDebugCellCompareLines", strValue.ToString());
        }

        internal Boolean GetShowDebugCellCompareLines()
        {
            string strValue = GetData("ShowDebugCellCompareLines");

            if (strValue.Length == 0 || strValue == "False") return false;
            return true;
        }

        internal void SetShowGravityLines(Boolean strValue)
        {
            SaveData("ShowGravityLines", strValue.ToString());
        }

        internal Boolean GetShowGravityLines()
        {
            string strValue = GetData("ShowGravityLines");

            if (strValue.Length == 0 || strValue == "False") return false;
            return true;
        }

        internal void SetExplodeRepelRocks(Boolean strValue)
        {
            SaveData("ExplodeRepelRocks", strValue.ToString());
        }

        internal Boolean GetExplodeRepelRocks()
        {
            string strValue = GetData("ExplodeRepelRocks");

            if (strValue.Length == 0 || strValue == "False") return false;
            return true;
        }

        internal void SetGravityAssist(Boolean strValue)
        {
            SaveData("GravityAssist", strValue.ToString());
        }

        internal Boolean GetGravityAssist()
        {
            string strValue = GetData("GravityAssist");

            if (strValue.Length == 0 || strValue == "True") return true;
            return false;
        }

        internal void SetShipGravity(Boolean strValue)
        {
            SaveData("ShipGravity", strValue.ToString());
        }

        internal Boolean GetShipGravity()
        {
            string strValue = GetData("ShipGravity");

            if (strValue.Length == 0 || strValue == "False") return false;
            return true;
        }

        internal void SetRockCollisionTransferSpeed(Boolean strValue)
        {
            SaveData("RockCollisionTransferSpeed", strValue.ToString());
        }

        internal Boolean GetRockCollisionTransferSpeed()
        {
            string strValue = GetData("RockCollisionTransferSpeed");

            if (strValue.Length == 0 || strValue == "False") return false;
            return true;
        }

        internal void SetRockSolidBounce(Boolean strValue)
        {
            SaveData("RockSolidBounce", strValue.ToString());
        }

        internal Boolean GetRockSolidBounce()
        {
            string strValue = GetData("RockSolidBounce");

            if (strValue.Length == 0 || strValue == "True") return true;
            return false;
        }

        internal void SetMineCollision(Boolean strValue)
        {
            SaveData("MineCollision", strValue.ToString());
        }

        internal Boolean GetMineCollision()
        {
            string strValue = GetData("MineCollision");

            if (strValue.Length == 0 || strValue == "True") return true;
            return false;
        }

        internal void SetMineExplodeBase(Boolean strValue)
        {
            SaveData("MineExplodeBase", strValue.ToString());
        }

        internal Boolean GetMineExplodeBase()
        {
            string strValue = GetData("MineExplodeBase");

            if (strValue.Length == 0 || strValue == "False") return false;
            return true;
        }

        internal void SetShipCollision(Boolean strValue)
        {
            SaveData("ShipCollision", strValue.ToString());
        }

        internal Boolean GetShipCollision()
        {
            string strValue = GetData("ShipCollision");

            if (strValue.Length == 0 || strValue == "True") return true;
            return false;
        }

        internal void SetShipBounce(Boolean strValue)
        {
            SaveData("ShipBounce", strValue.ToString());
        }

        internal Boolean GetShipBounce()
        {
            string strValue = GetData("ShipBounce");

            if (strValue.Length == 0 || strValue == "False") return false;
            return true;
        }

        internal void SetShipRedirect(Boolean strValue)
        {
            SaveData("ShipRedirect", strValue.ToString());
        }

        internal Boolean GetShipRedirect()
        {
            string strValue = GetData("ShipRedirect");

            if (strValue.Length == 0 || strValue == "True") return true;
            return false;
        }

        internal void SetBulletBounce(Boolean strValue)
        {
            SaveData("BulletBounce", strValue.ToString());
        }

        internal Boolean GetBulletBounce()
        {
            string strValue = GetData("BulletBounce");

            if (strValue.Length == 0 || strValue == "False") return false;
            return true;
        }

        internal void SetRockBorderBounce(Boolean strValue)
        {
            SaveData("RockBorderBounce", strValue.ToString());
        }

        internal Boolean GetRockBorderBounce()
        {
            string strValue = GetData("RockBorderBounce");

            if (strValue.Length == 0 || strValue == "False") return false;
            return true;
        }

        internal void SetSolidGravity(Boolean strValue)
        {
            SaveData("SolidGravity", strValue.ToString());
        }

        internal Boolean GetSolidGravity()
        {
            string strValue = GetData("SolidGravity");

            if (strValue.Length == 0 || strValue == "False") return false;
            return true;
        }

        internal void SetMineFlowFieldNavigation(Boolean strValue)
        {
            SaveData("MineFlowFieldNavigation", strValue.ToString());
        }

        internal Boolean GetMineFlowFieldNavigation()
        {
            string strValue = GetData("MineFlowFieldNavigation");

            if (strValue.Length == 0 || strValue == "True") return true;
            return false;
        }

        internal void SetMineNavigationDebug(Boolean strValue)
        {
            SaveData("MineNavigationDebug", strValue.ToString());
        }

        internal Boolean GetMineNavigationDebug()
        {
            string strValue = GetData("MineNavigationDebug");

            if (strValue.Length == 0 || strValue == "True") return true;
            return false;
        }

        internal void SetMineDirectionDebug(Boolean strValue)
        {
            SaveData("MineDirectionDebug", strValue.ToString());
        }

        internal Boolean GetMineDirectionDebug()
        {
            string strValue = GetData("MineDirectionDebug");

            if (strValue.Length == 0 || strValue == "True") return true;
            return false;
        }

        internal void SetMineSeparation(Boolean strValue)
        {
            SaveData("MineSeparation", strValue.ToString());
        }

        internal Boolean GetMineSeparation()
        {
            string strValue = GetData("MineSeparation");

            if (strValue.Length == 0 || strValue == "True") return true;
            return false;
        }

        internal void SetMineFlowDirectionSamples(int intValue)
        {
            intValue = Math.Max(8, Math.Min(64, intValue));
            if (intValue % 8 != 0)
                intValue = ((int)Math.Round(intValue / 8.0)) * 8;

            SaveData("MineFlowDirectionSamples", intValue.ToString());
        }

        internal int GetMineFlowDirectionSamples()
        {
            string strValue = GetData("MineFlowDirectionSamples");

            if (!int.TryParse(strValue, out int intValue))
                intValue = 8;

            intValue = Math.Max(8, Math.Min(64, intValue));
            if (intValue % 8 != 0)
                intValue = ((int)Math.Round(intValue / 8.0)) * 8;

            return intValue;
        }

        internal void SetExplodeRepelStrength(string strValue)
        {
            SaveData("ExplodeRepelStrength", strValue);
        }

        internal string GetExplodeRepelStrength(out double dblExplodeRepelStrength)
        {
            string strValue = GetData("ExplodeRepelStrength");

            if (double.TryParse(strValue, out dblExplodeRepelStrength))
            {
                dblExplodeRepelStrength = Math.Max(0.0, dblExplodeRepelStrength);
                return dblExplodeRepelStrength.ToString();
            }

            dblExplodeRepelStrength = 1.0;
            return "1.0";
        }

        internal const int MaxRockSubdivisions = 64;

        internal void SetRockSubdivisions(string strValue)
        {
            SaveData("RockSubdivisions", strValue);
        }

        internal string GetRockSubdivisions(out int intValue)
        {
            if (!int.TryParse(GetData("RockSubdivisions"), out intValue) ||
                intValue < 1 || intValue > MaxRockSubdivisions)
                intValue = 1;
            return intValue.ToString();
        }

        internal void SetRockPhysics(bool bolValue)
        {
            SaveData("RockPhysics", bolValue.ToString());
        }

        internal bool GetRockPhysics()
        {
            return GetData("RockPhysics") == "True";
        }

        internal void SetBallSquish(string strValue)
        {
            SaveData("BallSquish", strValue);
        }

        internal string GetBallSquish(out double dblBallSquish)
        {
            string strValue = GetData("BallSquish");

            if (double.TryParse(strValue, out dblBallSquish) && !double.IsNaN(dblBallSquish) &&
                !double.IsInfinity(dblBallSquish))
            {
                dblBallSquish = Math.Max(0.0, Math.Min(clsGenerateBall.BallPhysics.dblMaxSquishiness, dblBallSquish));
                return dblBallSquish.ToString();
            }

            dblBallSquish = 1.0;
            return "1.0";
        }

        internal void SetGravityProfile(string strValue)
        {
            SaveData("GravityProfile", strValue);
        }

        internal string GetGravityProfile()
        {
            string strValue = GetData("GravityProfile");

            if (strValue == "Arcade" || strValue == "Balanced" || strValue == "HeavyGravity")
                return strValue;

            return "Balanced";
        }

        internal void SetGameMode(string strValue)
        {
            SaveData("GameMode", strValue);
        }

        internal string GetGameMode()
        {
            string strValue = GetData("GameMode");

            if (strValue == "All" || strValue == "Asteroids" || strValue == "Omega Race")
                return strValue;

            return "All";
        }

        #region "Basic Code"

        private bool GetGPkey(ref RegistryKey gpKey)
        {
            bool rtnValue;
            RegistryKey regBaseKey = null;
            try
            {
                // get the base software key
                regBaseKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(strBase, true);
                rtnValue = GetSubKey(ref regBaseKey, strGPKey, ref gpKey);
            }
            catch (Exception)
            {
                rtnValue = false;
            }
            finally
            {
                if (regBaseKey != null) regBaseKey.Close();
            }

            return rtnValue;
        }

        // Get GUID of palette or create a new one
        private string getGuid(string strKey)
        {
            string strGuid = "";
            try
            {
                RegistryKey gpKey = null;
                // get Default key
                if (GetGPkey(ref gpKey))
                {
                    RegistryKey guidKey = null;
                    // Get sub key
                    if (GetSubKey(ref gpKey, strKey, ref guidKey))
                    {
                        // Get Guid
                        if (HasValue(ref guidKey, "GUID"))
                        {
                            strGuid = guidKey.GetValue("GUID", "").ToString();
                        }
                        else
                        {
                            // Create new Guid
                            strGuid = "{" + Guid.NewGuid() + "}";
                            guidKey.SetValue("GUID", strGuid);
                        }
                        guidKey.Close();
                    }
                }
                gpKey.Close();
                return strGuid;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error Saving GUID" + "\n" + ex);
            }
            return "";
        }

        // Check if the Registry Key contains a subkey
        private bool GetSubKeyList(ref RegistryKey subkey, ref List<string> lstKeys)
        {
            foreach (string item in subkey.GetSubKeyNames())
            {
                lstKeys.Add(item);
            }

            return true;
        }

        // Check if the Registry Key contains a subkey
        private bool GetSubKeyValueList(ref RegistryKey subkey, ref List<string> lstKeys)
        {
            foreach (string item in subkey.GetValueNames())
            {
                if (!string.IsNullOrEmpty(item))
                {
                    lstKeys.Add(item);
                }
            }
            return true;
        }

        // Check if the Registry Key contains a subkey
        private bool HasValue(ref RegistryKey subkey, string value)
        {
            foreach (string item in subkey.GetValueNames())
            {
                if (item == value)
                {
                    return true;
                }
            }
            return false;
        }

        // Delete the name in the SubKey Given
        private bool DeleteSubKeyName(string strKey, string name)
        {
            bool rtnValue = false;
            try
            {
                RegistryKey gpKey = null;
                // get Default key
                if (GetGPkey(ref gpKey))
                {
                    if (HasSubKey(ref gpKey, strKey))
                    {
                        RegistryKey subkey = null;
                        // get subkey
                        if (GetSubKey(ref gpKey, strKey, ref subkey))
                        {
                            // Delete the name of the Key
                            foreach (string item in subkey.GetSubKeyNames())
                            {
                                if (item == name)
                                {
                                    subkey.DeleteValue(name);
                                    rtnValue = true;
                                    break; // TODO: might not be correct. Was : Exit For
                                }
                            }
                            subkey.DeleteValue(name);
                            subkey.Close();
                        }
                    }
                    gpKey.Close();
                }
            }
            catch (Exception)
            {
                return false;
            }
            return rtnValue;
        }

        // Check if the Registry Key contains a subkey
        private bool HasSubKey(ref RegistryKey subkey, string value)
        {
            if (subkey == null || string.IsNullOrEmpty(value))
                return false;

            RegistryKey testKey = null;
            try
            {
                testKey = subkey.OpenSubKey(value, false);
                return testKey != null;
            }
            finally
            {
                if (testKey != null)
                    testKey.Close();
            }
        }

        // get SubKey and or create a new one and return the new key
        private bool GetSubKey(ref RegistryKey key, string strkey, ref RegistryKey rtnKey)
        {
            try
            {
                rtnKey = key.OpenSubKey(strkey, true);

                if (rtnKey == null)
                    rtnKey = key.CreateSubKey(strkey);

                return rtnKey != null;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void SaveData(string strName, string Value)
        {
            SaveValue(strGPProgramName, strName, Value);
        }

        private string GetData(string strName)
        {
            string strValue = GetValue(strGPProgramName, strName);
            return strValue;
        }

        private void SaveValue(string strKey, string myName, string myData)
        {
            RegistryKey gpKey = null;
            if (GetGPkey(ref gpKey))
            {
                RegistryKey subkey = null;
                if (GetSubKey(ref gpKey, strKey, ref subkey))
                {
                    subkey.SetValue(myName, myData);
                }
            }
        }

        private string GetValue(string strKey, string myName)
        {
            RegistryKey gpKey = null;
            if (GetGPkey(ref gpKey))
            {
                RegistryKey subkey = null;
                if (GetSubKey(ref gpKey, strKey, ref subkey))
                {
                    return (string)subkey.GetValue(myName, "");
                }
            }
            return "";
        }

        #endregion "Basic Code"
    }
}