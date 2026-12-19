// SPDX-License-Identifier: MIT
// SPDX-FileCopyrightText: 2026 白丝小猫娘 <whitesocks_crs@outlook.com>

using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using EFT;
using HarmonyLib;
using UnityEngine;

namespace InRaidRepair.Client
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.whitesocks.inraidrepair.client";
        public const string PluginName = "InRaidRepair";
        public const string PluginVersion = "1.0.0";

        public static Plugin Instance { get; private set; }
        public static ManualLogSource Log { get; private set; }
        public static ModConfig ConfigManager { get; private set; }

        private Harmony _harmony;
        private bool _lastInRaid;
        private float _nextConfigPoll;
        private static float _lastErrorLogTime;
        private static string _lastErrorSignature;

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            try
            {
                string dir = null;
                try { dir = Path.GetDirectoryName(Info.Location); } catch { }
                if (string.IsNullOrEmpty(dir))
                {
                    try { dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location); } catch { }
                }
                if (string.IsNullOrEmpty(dir)) dir = ".";

                ConfigManager = new ModConfig(Config, dir, s => Logger.LogInfo(s));
                ConfigManager.Initialize();
                L.Refresh(ConfigManager.Data.General.Language);

                _harmony = new Harmony(PluginGuid);
                try
                {
                    _harmony.PatchAll(Assembly.GetExecutingAssembly());
                    Logger.LogInfo("[InRaidRepair] Harmony patches applied.");
                }
                catch (Exception e)
                {
                    Logger.LogError("[InRaidRepair] Harmony patch failure: " + e);
                }
                _lastInRaid = EFT.InGameStatus.InRaid;
                Logger.LogInfo("[InRaidRepair] v" + PluginVersion + " loaded. Config: " + ConfigManager.JsonPath);
            }
            catch (Exception e)
            {
                Logger.LogError("[InRaidRepair] Awake failed: " + e);
            }
        }

        /// <summary>Called by ModConfig after JSON hot reload or an F12 setting change.</summary>
        public void ApplyRuntimeConfig()
        {
            try
            {
                if (ConfigManager != null) L.Refresh(ConfigManager.Data.General.Language);
            }
            catch (Exception e)
            {
                LogErrorThrottled("ApplyRuntimeConfig", e);
            }
        }

        private void Update()
        {
            try
            {
                float now = Time.unscaledTime;
                if (now >= _nextConfigPoll)
                {
                    _nextConfigPoll = now + 0.5f;
                    if (ConfigManager != null) ConfigManager.PollJson();
                }

                bool inRaid = EFT.InGameStatus.InRaid;
                if (inRaid != _lastInRaid)
                {
                    _lastInRaid = inRaid;
                    if (inRaid)
                    {
                        // New raid: cooldowns, free uses and XP caps must start clean.
                        RepairService.ResetRaidState();
                    }
                    else
                    {
                        RepairDialog.Close();
                        RepairService.ResetRaidState();
                    }
                }

                if (RepairDialog.IsOpen) RepairDialog.OnUpdate();
            }
            catch (Exception e)
            {
                LogErrorThrottled("Update", e);
            }
        }

        private void OnGUI()
        {
            if (ConfigManager == null) return;
            try
            {
                RepairDialog.Draw();
            }
            catch (Exception e)
            {
                LogErrorThrottled("OnGUI", e);
                try { RepairDialog.Close(); } catch { }
            }
        }

        private void OnDestroy()
        {
            try { if (_harmony != null) _harmony.UnpatchSelf(); } catch { }
            try { RepairDialog.Dispose(); } catch { }
        }

        public static void LogErrorThrottled(string where, Exception e)
        {
            try
            {
                string sig = where + ":" + e.GetType().Name + ":" + e.Message;
                float now = Time.unscaledTime;
                if (sig == _lastErrorSignature && now - _lastErrorLogTime < 5f) return;
                _lastErrorSignature = sig;
                _lastErrorLogTime = now;
                if (Log != null) Log.LogError("[InRaidRepair] " + where + " error: " + e);
            }
            catch { }
        }
    }
}
