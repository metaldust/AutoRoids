using AutoRoids.Common.Static;
using AutoRoids.GameBuild.UFO;
using AutoRoids.Sound;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Windows;

namespace AutoRoids.UserFormCode
{
    internal class clsReg
    {
        private static readonly string strBase = "SOFTWARE";
        private static readonly string strGPKey = "AutoRoids";
        private static readonly string strGPProgramName = "AutoRoids";
        internal const int DefaultStartingLives = 5;
        internal const int DefaultExtraLifeScore = 10000;

        internal int GetStartingLives()
        {
            return int.TryParse(GetData("StartingLives"), out int value) && value > 0
                ? value : DefaultStartingLives;
        }

        internal bool GetGameGraphicsTransient()
        {
            return string.Equals(GetData("GameGraphicsBackend"), "Transient", StringComparison.OrdinalIgnoreCase);
        }

        internal void SetGameGraphicsTransient(bool transient)
        {
            SaveData("GameGraphicsBackend", transient ? "Transient" : "Cached");
        }

        internal bool GetAIOverlayTransient()
        {
            string value = GetData("AIOverlayBackend");
            return value.Length == 0 || string.Equals(value, "Transient", StringComparison.OrdinalIgnoreCase);
        }

        internal void SetAIOverlayTransient(bool transient)
        {
            SaveData("AIOverlayBackend", transient ? "Transient" : "Cached");
        }

        internal void SetStartingLives(int value)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            SaveData("StartingLives", value.ToString());
        }

        internal int GetExtraLifeScore()
        {
            return int.TryParse(GetData("ExtraLifeScore"), out int value) && value > 0
                ? value : DefaultExtraLifeScore;
        }

        internal void SetExtraLifeScore(int value)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            SaveData("ExtraLifeScore", value.ToString());
        }

        // Retrieves the saved AutoRoids palette GUID.
        internal String GetAutoRoids()
        {
            return getGuid("AutoRoidsPalette");
        }

        // Saves the master volume percentage.
        internal void SetMasterVolume(int volumePercent)
        {
            SaveData("MasterVolume", volumePercent.ToString());
        }

        // Retrieves the saved master volume percentage.
        internal int GetMasterVolume()
        {
            return int.TryParse(GetData("MasterVolume"), out int volumePercent)
                ? Math.Clamp(volumePercent, 0, 100)
                : 100;
        }

        // Saves the bullet volume percentage.
        internal void SetBulletVolume(int volumePercent)
        {
            SaveData("BulletVolume", volumePercent.ToString());
        }

        // Retrieves the saved bullet volume percentage.
        internal int GetBulletVolume()
        {
            return GetVolume("BulletVolume");
        }

        // Saves the heartbeat volume percentage.
        internal void SetHeartbeatVolume(int volumePercent)
        {
            SaveData("HeartbeatVolume", volumePercent.ToString());
        }

        // Retrieves the saved heartbeat volume percentage.
        internal int GetHeartbeatVolume()
        {
            return GetVolume("HeartbeatVolume");
        }

        // Saves the thrust volume percentage.
        internal void SetThrustVolume(int volumePercent)
        {
            SaveData("ThrustVolume", volumePercent.ToString());
        }

        // Retrieves the saved thrust volume percentage.
        internal int GetThrustVolume()
        {
            return GetVolume("ThrustVolume");
        }

        // Saves the shield volume percentage.
        internal void SetShieldVolume(int volumePercent)
        {
            SaveData("ShieldVolume", volumePercent.ToString());
        }

        // Retrieves the saved shield volume percentage.
        internal int GetShieldVolume()
        {
            return GetVolume("ShieldVolume");
        }

        // Saves the shield pitch percentage.
        internal void SetShieldPitch(int pitchPercent)
        {
            SaveData("ShieldPitch", pitchPercent.ToString());
        }

        // Retrieves the saved shield pitch percentage.
        internal int GetShieldPitch()
        {
            return int.TryParse(GetData("ShieldPitch"), out int pitchPercent)
                ? Math.Clamp(pitchPercent, 50, 200)
                : 100;
        }

        // Saves the selected shield synthesis style.
        internal void SetShieldStyle(int style)
        {
            SaveData("ShieldStyle", style.ToString());
        }

        // Retrieves the saved shield synthesis style.
        internal int GetShieldStyle()
        {
            if (!OperatingSystem.IsWindows())
                return 0;

            return int.TryParse(GetData("ShieldStyle"), out int style) &&
                   style >= 0 && style < clsShieldSound.StyleNames.Count ? style : 0;
        }

        internal void SetUFORespawnSeconds(int seconds)
        {
            SaveData("UFORespawnSeconds", seconds.ToString());
        }

        internal int GetUFORespawnSeconds()
        {
            return int.TryParse(GetData("UFORespawnSeconds"), out int seconds) &&
                   seconds >= clsUFOSpawnTimer.MinimumSeconds && seconds <= clsUFOSpawnTimer.MaximumSeconds
                ? seconds : clsUFOSpawnTimer.DefaultSeconds;
        }

        internal void SetUFOSpawnCount(int count)
        {
            SaveData("UFOSpawnCount", count.ToString());
        }

        internal int GetUFOSpawnCount()
        {
            return int.TryParse(GetData("UFOSpawnCount"), out int count) &&
                   count >= clsUpdateUFO.MinimumSpawnCount && count <= clsUpdateUFO.MaximumSpawnCount
                ? count : clsUpdateUFO.DefaultSpawnCount;
        }

        // Saves the UFO volume percentage.
        internal void SetUFOVolume(int volumePercent)
        {
            SaveData("UFOVolume", volumePercent.ToString());
        }

        // Retrieves the saved UFO volume percentage.
        internal int GetUFOVolume()
        {
            return GetVolume("UFOVolume");
        }

        // Saves the heartbeat pitch percentage.
        internal void SetHeartbeatPitch(int pitchPercent)
        {
            SaveData("HeartbeatPitch", pitchPercent.ToString());
        }

        // Retrieves the saved heartbeat pitch percentage.
        internal int GetHeartbeatPitch()
        {
            return int.TryParse(GetData("HeartbeatPitch"), out int pitchPercent)
                ? Math.Clamp(pitchPercent, 50, 200)
                : 100;
        }

        // Saves the death-blossom volume percentage.
        internal void SetDeathBlossomVolume(int volumePercent)
        {
            SaveData("DeathBlossomVolume", volumePercent.ToString());
        }

        // Retrieves the saved death-blossom volume percentage.
        internal int GetDeathBlossomVolume()
        {
            string value = GetData("DeathBlossomVolume");
            if (value.Length == 0)
            {
                int volumePercent = GetBulletVolume();
                SetDeathBlossomVolume(volumePercent);
                return volumePercent;
            }

            return int.TryParse(value, out int savedVolume)
                ? Math.Clamp(savedVolume, 0, 100)
                : 100;
        }

        // Saves the explosion volume percentage.
        internal void SetExplosionVolume(int volumePercent)
        {
            SaveData("ExplosionVolume", volumePercent.ToString());
        }

        // Retrieves the saved explosion volume percentage.
        internal int GetExplosionVolume()
        {
            return GetVolume("ExplosionVolume");
        }

        // Saves the explosion clarity percentage.
        internal void SetExplosionClarity(int clarityPercent)
        {
            SaveData("ExplosionClarity", clarityPercent.ToString());
        }

        // Retrieves the saved explosion clarity percentage.
        internal int GetExplosionClarity()
        {
            return int.TryParse(GetData("ExplosionClarity"), out int clarityPercent)
                ? Math.Clamp(clarityPercent, 0, 100)
                : 0;
        }

        // Saves the explosion pitch percentage.
        internal void SetExplosionPitch(int pitchPercent)
        {
            SaveData("ExplosionPitch", pitchPercent.ToString());
        }

        // Retrieves the saved explosion pitch percentage.
        internal int GetExplosionPitch()
        {
            return int.TryParse(GetData("ExplosionPitch"), out int pitchPercent)
                ? Math.Clamp(pitchPercent, 50, 200)
                : 100;
        }

        private int GetVolume(string name)
        {
            string value = GetData(name);
            if (value.Length == 0)
                value = GetData("SoundVolume");

            return int.TryParse(value, out int volumePercent)
                ? Math.Clamp(volumePercent, 0, 100)
                : 100;
        }

        // Stores the idle loop delay in the registry.
        internal void SetIdleDelay(string strValue)
        {
            SaveData("IdleDelay", strValue);
        }

        // Retrieves the idle delay and supplies a parsed integer or zero default.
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

        // Stores the configured game scale in the registry.
        internal void SetGameScale(string strValue)
        {
            SaveData("GameScale", strValue);
        }

        // Retrieves the game scale and supplies a parsed double or one default.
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

        // Stores the ship rotation setting in the registry.
        internal void SetShipRotation(string strValue)
        {
            SaveData("ShipRotation", strValue);
        }

        // Retrieves ship rotation and supplies a parsed double or 2.8 default.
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

        // Stores the ship thrust setting in the registry.
        internal void SetShipThrust(string strValue)
        {
            SaveData("ShipThrust", strValue);
        }

        // Retrieves ship thrust and supplies a parsed double or 16 default.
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

        // Stores the asteroid count setting in the registry.
        internal void SetRockCount(string strValue)
        {
            SaveData("RockCount", strValue);
        }

        // Retrieves asteroid count and supplies a parsed integer or 12 default.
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

        // Stores the asteroid launch angle setting in the registry.
        internal void SetRockAngle(string strValue)
        {
            SaveData("RockAngle", strValue);
        }

        // Retrieves asteroid angle and supplies a parsed double or zero default.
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

        // Stores the minimum asteroid distance in the registry.
        internal void SetRockMinDistance(string strValue)
        {
            SaveData("RockMinDistance", strValue);
        }

        // Retrieves minimum asteroid distance and supplies a parsed double or one default.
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

        // Stores the maximum asteroid distance in the registry.
        internal void SetRockMaxDistance(string strValue)
        {
            SaveData("RockMaxDistance", strValue);
        }

        // Retrieves maximum asteroid distance and supplies a parsed double or three default.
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

        // Stores the minimum asteroid rotation setting in the registry.
        internal void SetRockMinRotation(string strValue)
        {
            SaveData("RockMinRotation", strValue);
        }

        // Retrieves minimum asteroid rotation and supplies a parsed double or zero default.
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

        // Stores the maximum asteroid rotation setting in the registry.
        internal void SetRockMaxRotation(string strValue)
        {
            SaveData("RockMaxRotation", strValue);
        }

        // Retrieves maximum asteroid rotation and supplies a parsed double or one default.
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

        // Stores the bullet delay setting in the registry.
        internal void SetBulletDelay(string strValue)
        {
            SaveData("RockBulletDelay", strValue);
        }

        // Retrieves bullet delay and supplies a parsed integer or 150 millisecond default.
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

        // Stores the death-blossom delay setting in the registry.
        internal void SetDeathBlossomDelay(string strValue)
        {
            SaveData("RockDeathBlossomDelay", strValue);
        }

        // Retrieves death-blossom delay and supplies a parsed integer or 50 millisecond default.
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

        // Stores whether the view should zoom to the ship.
        internal void SetZoomToShip(Boolean strValue)
        {
            SaveData("ZoomToShip", strValue.ToString());
        }

        // Retrieves the zoom-to-ship setting, defaulting to false for missing or false values.
        internal Boolean GetZoomToShip()
        {
            string strValue = GetData("ZoomToShip");

            if (strValue.Length == 0 ||
                strValue == "False") return false;
            return true;
        }

        // Stores whether the game overlay should be shown.
        internal void SetShowOverlay(Boolean strValue)
        {
            SaveData("ShowOverlay", strValue.ToString());
        }

        // Retrieves the overlay setting, defaulting to true for missing or true values.
        internal Boolean GetShowOverlay()
        {
            string strValue = GetData("ShowOverlay");

            if (strValue.Length == 0 ||
                strValue == "True") return true;
            return false;
        }

        // Stores whether collision blocks should be shown.
        internal void SetShowBlocks(Boolean strValue)
        {
            SaveData("ShowBlocks", strValue.ToString());
        }

        // Retrieves the block-display setting, defaulting to true for missing or true values.
        internal Boolean GetShowBlocks()
        {
            string strValue = GetData("ShowBlocks");

            if (strValue.Length == 0 ||
                strValue == "True") return true;
            return false;
        }

        // Stores whether engine bounding boxes should be shown.
        internal void SetShowBoundingBox(Boolean strValue)
        {
            SaveData("ShowBoundingBox", strValue.ToString());
        }

        // Retrieves the bounding-box setting, defaulting to true for missing or true values.
        internal Boolean GetShowBoundingBox()
        {
            string strValue = GetData("ShowBoundingBox");

            if (strValue.Length == 0 ||
                strValue == "True") return true;
            return false;
        }

        internal RockOverlapMode GetRockOverlapMode()
        {
            string saved = GetData("RockOverlapMode");
            if (Enum.TryParse(saved, out RockOverlapMode mode) && Enum.IsDefined(mode))
                return mode;
            return bool.TryParse(GetData("RockDepthTrim"), out bool legacy) && legacy
                ? RockOverlapMode.Trim : RockOverlapMode.None;
        }
        internal void SetRockOverlapMode(RockOverlapMode mode) => SaveData("RockOverlapMode", mode.ToString());
        internal bool GetHideStarsBehindRocks() => bool.TryParse(GetData("HideStarsBehindRocks"), out bool value) && value;
        internal void SetHideStarsBehindRocks(bool value) => SaveData("HideStarsBehindRocks", value.ToString());

        internal bool GetAIEnabled() => bool.TryParse(GetData("AIEnabled"), out bool value) && value;
        internal void SetAIEnabled(bool value) => SaveData("AIEnabled", value.ToString());
        internal bool GetAICenterOnUfo() => bool.TryParse(GetData("AICenterOnUfo"), out bool value) && value;
        internal void SetAICenterOnUfo(bool value) => SaveData("AICenterOnUfo", value.ToString());
        internal bool GetAIFastCenterReturn() => bool.TryParse(GetData("AIFastCenterReturn"), out bool value) && value;
        internal void SetAIFastCenterReturn(bool value) => SaveData("AIFastCenterReturn", value.ToString());
        internal bool GetAIConserveAmmo() => bool.TryParse(GetData("AIConserveAmmo"), out bool value) && value;
        internal void SetAIConserveAmmo(bool value) => SaveData("AIConserveAmmo", value.ToString());
        internal bool GetAIPrioritizeSmallRocks() => bool.TryParse(GetData("AIPrioritizeSmallRocks"), out bool value) && value;
        internal void SetAIPrioritizeSmallRocks(bool value) => SaveData("AIPrioritizeSmallRocks", value.ToString());
        internal bool GetAIOverlay() => bool.TryParse(GetData("AIOverlay"), out bool value) && value;
        internal void SetAIOverlay(bool value) => SaveData("AIOverlay", value.ToString());
        internal bool GetAIDesiredDirection() => bool.TryParse(GetData("AIDesiredDirection"), out bool value) ? value : true;
        internal void SetAIDesiredDirection(bool value) => SaveData("AIDesiredDirection", value.ToString());
        internal bool GetAITargetTracking() => bool.TryParse(GetData("AITargetTracking"), out bool value) ? value : true;
        internal void SetAITargetTracking(bool value) => SaveData("AITargetTracking", value.ToString());
        internal bool GetAIBulletIntersections() => bool.TryParse(GetData("AIBulletIntersections"), out bool value) ? value : true;
        internal void SetAIBulletIntersections(bool value) => SaveData("AIBulletIntersections", value.ToString());
        internal bool GetAIBulletFiringLine() => bool.TryParse(GetData("AIBulletFiringLine"), out bool value) ? value : GetAIBulletIntersections();
        internal void SetAIBulletFiringLine(bool value) => SaveData("AIBulletFiringLine", value.ToString());
        internal bool GetAITargetInterceptMotion() => bool.TryParse(GetData("AITargetInterceptMotion"), out bool value) ? value : GetAIBulletIntersections();
        internal void SetAITargetInterceptMotion(bool value) => SaveData("AITargetInterceptMotion", value.ToString());
        internal bool GetAIThreatIntersections() => bool.TryParse(GetData("AIThreatIntersections"), out bool value) ? value : true;
        internal void SetAIThreatIntersections(bool value) => SaveData("AIThreatIntersections", value.ToString());
        internal bool GetAIDangerZones() => bool.TryParse(GetData("AIDangerZones"), out bool value) && value;
        internal void SetAIDangerZones(bool value) => SaveData("AIDangerZones", value.ToString());
        internal bool GetAIMotionTrails() => bool.TryParse(GetData("AIMotionTrails"), out bool value) && value;
        internal void SetAIMotionTrails(bool value) => SaveData("AIMotionTrails", value.ToString());
        internal bool GetAIEscapeAlternatives() => bool.TryParse(GetData("AIEscapeAlternatives"), out bool value) && value;
        internal void SetAIEscapeAlternatives(bool value) => SaveData("AIEscapeAlternatives", value.ToString());
        internal bool GetAIVelocityArrows() => bool.TryParse(GetData("AIVelocityArrows"), out bool value) && value;
        internal void SetAIVelocityArrows(bool value) => SaveData("AIVelocityArrows", value.ToString());
        internal bool GetAITargetRankings() => bool.TryParse(GetData("AITargetRankings"), out bool value) && value;
        internal void SetAITargetRankings(bool value) => SaveData("AITargetRankings", value.ToString());
        internal bool GetAICenterRings() => bool.TryParse(GetData("AICenterRings"), out bool value) && value;
        internal void SetAICenterRings(bool value) => SaveData("AICenterRings", value.ToString());
        internal bool GetAIEmergencyStatus() => bool.TryParse(GetData("AIEmergencyStatus"), out bool value) && value;
        internal void SetAIEmergencyStatus(bool value) => SaveData("AIEmergencyStatus", value.ToString());
        internal bool GetAIDebug() => bool.TryParse(GetData("AIDebug"), out bool value) && value;
        internal void SetAIDebug(bool value) => SaveData("AIDebug", value.ToString());

        #region "Basic Code"

        // Opens or creates the registry subkey for the AutoRoids application.
        private bool GetGPkey(ref RegistryKey gpKey)
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

            bool rtnValue;
            RegistryKey regBaseKey = null;
            try
            {
                // get the base software key
                regBaseKey = Registry.CurrentUser.OpenSubKey(strBase, true);
                rtnValue = GetSubKey(ref regBaseKey, strGPKey, ref gpKey);
            }
            catch (Exception)
            {
                rtnValue = false;
            }
            finally
            {
                regBaseKey?.Close();
            }

            return rtnValue;
        }

        // Retrieves a palette GUID or creates and stores a new GUID for the requested key.
        private string getGuid(string strKey)
        {
            if (!OperatingSystem.IsWindows())
            {
                return "";
            }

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
                gpKey?.Close();
                return strGuid;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error Saving GUID" + "\n" + ex);
            }
            return "";
        }

        // Adds every subkey name below the supplied registry key to the list.
        private bool GetSubKeyList(ref RegistryKey subkey, ref List<string> lstKeys)
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

            foreach (string item in subkey.GetSubKeyNames())
            {
                lstKeys.Add(item);
            }

            return true;
        }

        // Adds every named value below the supplied registry key to the list.
        private bool GetSubKeyValueList(ref RegistryKey subkey, ref List<string> lstKeys)
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

            foreach (string item in subkey.GetValueNames())
            {
                if (!string.IsNullOrEmpty(item))
                {
                    lstKeys.Add(item);
                }
            }
            return true;
        }

        // Reports whether the registry key contains a value with the supplied name.
        private bool HasValue(ref RegistryKey subkey, string value)
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

            foreach (string item in subkey.GetValueNames())
            {
                if (item == value)
                {
                    return true;
                }
            }
            return false;
        }

        // Deletes a matching subkey value from the named registry subkey.
        private bool DeleteSubKeyName(string strKey, string name)
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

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
                                    break;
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

        // Reports whether the registry key contains a subkey with the supplied name.
        private bool HasSubKey(ref RegistryKey subkey, string value)
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

            foreach (string item in subkey.GetSubKeyNames())
            {
                if (item == value)
                {
                    return true;
                }
            }
            return false;
        }

        // Opens an existing registry subkey or creates and opens a new one.
        private bool GetSubKey(ref RegistryKey key, string strkey, ref RegistryKey rtnKey)
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

            try
            {
                if (!HasSubKey(ref key, strkey))
                {
                    key.CreateSubKey(strkey);
                    rtnKey = key.OpenSubKey(strkey, true);
                    return true;
                }
                else
                {
                    rtnKey = key.OpenSubKey(strkey, true);
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Saves a named setting under the AutoRoids registry program key.
        private void SaveData(string strName, string Value)
        {
            SaveValue(strGPProgramName, strName, Value);
        }

        // Reads a named setting from the AutoRoids registry program key.
        private string GetData(string strName)
        {
            string strValue = GetValue(strGPProgramName, strName);
            return strValue;
        }

        // Writes a named string value into an AutoRoids registry subkey.
        private void SaveValue(string strKey, string myName, string myData)
        {
            if (!OperatingSystem.IsWindows())
            {
                return;
            }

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

        // Reads a named string value from an AutoRoids registry subkey.
        private string GetValue(string strKey, string myName)
        {
            if (!OperatingSystem.IsWindows())
            {
                return "";
            }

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