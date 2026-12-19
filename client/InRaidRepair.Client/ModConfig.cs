// SPDX-License-Identifier: MIT
// SPDX-FileCopyrightText: 2026 白丝小猫娘 <whitesocks_crs@outlook.com>

using System;
using System.IO;
using BepInEx.Configuration;
using Newtonsoft.Json;

namespace InRaidRepair.Client
{
    public sealed class GeneralSettings
    {
        public bool Enable = true;
        public string Language = "auto";
        public bool DebugLog = false;
    }

    public sealed class FreeSettings
    {
        public bool Enabled = true;
        public double DurabilityLossMultiplier = 2.0;
        public double CooldownSeconds = 180.0;
        public int MaxPerRaid = 3;
    }

    public sealed class RoublesSettings
    {
        public bool Enabled = true;
        public double PriceFactor = 0.30;
        public double FallbackPricePerPoint = 150.0;
    }

    public sealed class DurabilitySettings
    {
        public double BaseMaxLossRate = 0.03;
        public double MinRemainingMaxRatio = 0.10;
        public double MinFloorPoints = 1.0;
        public double SkillReductionPerLevel = 0.01;
        public double IntellectReductionPerLevel = 0.0025;
        public double MaxSkillReduction = 0.50;
    }

    public sealed class KitSettings
    {
        public bool Enabled = true;
        public double ConsumptionPerDurability = 1.0;
    }

    public sealed class XpSettings
    {
        public bool Enabled = true;
        public double PerDurability = 1.0;
        public double IntellectShare = 0.20;
        public double PerItemPerRaidCap = 10.0;
        public double PerRaidCap = 30.0;
    }

    public sealed class ConfigData
    {
        public GeneralSettings General = new GeneralSettings();
        public FreeSettings Free = new FreeSettings();
        public RoublesSettings Roubles = new RoublesSettings();
        public DurabilitySettings Durability = new DurabilitySettings();
        public KitSettings Kit = new KitSettings();
        public XpSettings Xp = new XpSettings();
    }

    /// <summary>
    /// Dual-source configuration: the JSON file is the shareable source of truth, while every value is also
    /// bound to a BepInEx ConfigEntry so the in-game ConfigurationManager (F12) can edit it. Changes made in
    /// either place are pushed to the other within about half a second; all gameplay reads values on demand.
    /// </summary>
    public sealed class ModConfig
    {
        private readonly ConfigFile _cfg;
        private readonly string _jsonPath;
        private readonly Action<string> _log;

        private ConfigEntry<bool> _enable;
        private ConfigEntry<string> _language;
        private ConfigEntry<bool> _debug;
        private ConfigEntry<bool> _freeEnabled;
        private ConfigEntry<double> _freeLossMult;
        private ConfigEntry<double> _freeCooldown;
        private ConfigEntry<int> _freeMax;
        private ConfigEntry<bool> _roublesEnabled;
        private ConfigEntry<double> _priceFactor;
        private ConfigEntry<double> _fallbackPrice;
        private ConfigEntry<double> _baseLossRate;
        private ConfigEntry<double> _minMaxRatio;
        private ConfigEntry<double> _minFloor;
        private ConfigEntry<double> _skillReduction;
        private ConfigEntry<double> _intReduction;
        private ConfigEntry<double> _maxReduction;
        private ConfigEntry<bool> _kitEnabled;
        private ConfigEntry<double> _kitRate;
        private ConfigEntry<bool> _xpEnabled;
        private ConfigEntry<double> _xpPerDur;
        private ConfigEntry<double> _xpIntShare;
        private ConfigEntry<double> _xpItemCap;
        private ConfigEntry<double> _xpRaidCap;

        private bool _suppress;
        private DateTime _lastWriteUtc;
        private long _lastLength;
        private bool _hasLastError;
        private string _lastErrorSignature;

        public ConfigData Data { get; private set; } = new ConfigData();
        public string JsonPath => _jsonPath;

        public ModConfig(ConfigFile cfg, string pluginDirectory, Action<string> log)
        {
            _cfg = cfg;
            _jsonPath = Path.Combine(pluginDirectory, "config.json");
            _log = log;
        }

        public void Initialize()
        {
            LoadJsonIfPresent();
            Normalize(Data);
            BindAll();
            ApplyToEntries();
            HookChanges();
            if (!File.Exists(_jsonPath))
            {
                SaveJson();
            }
            else
            {
                RememberSignature();
            }
            try { _cfg.Save(); } catch (Exception e) { _log?.Invoke("[Config] Save cfgl failed: " + e.Message); }
        }

        private ConfigEntry<T> Bind<T>(string section, string key, T value, string description)
        {
            return _cfg.Bind(section, key, value, description);
        }

        private void BindAll()
        {
            var g = "General";
            var f = "FreeRepair";
            var r = "Roubles";
            var d = "Durability";
            var k = "RepairKit";
            var x = "Experience";
            _enable = Bind(g, "Enable", Data.General.Enable, "Master switch for the whole mod.");
            _language = Bind(g, "Language", Data.General.Language, "UI language: auto, zh or en. auto follows the game language.");
            _debug = Bind(g, "DebugLog", Data.General.DebugLog, "Write verbose repair diagnostics to the BepInEx log.");
            _freeEnabled = Bind(f, "Enabled", Data.Free.Enabled, "Allow free repairs.");
            _freeLossMult = Bind(f, "DurabilityLossMultiplier", Data.Free.DurabilityLossMultiplier, "Max-durability loss multiplier for free repairs.");
            _freeCooldown = Bind(f, "CooldownSeconds", Data.Free.CooldownSeconds, "Per-item cooldown after a free repair, in seconds.");
            _freeMax = Bind(f, "MaxPerRaid", Data.Free.MaxPerRaid, "Maximum free repairs per raid.");
            _roublesEnabled = Bind(r, "Enabled", Data.Roubles.Enabled, "Allow rouble-paid repairs.");
            _priceFactor = Bind(r, "PriceFactor", Data.Roubles.PriceFactor, "Price factor applied to the item's base price share.");
            _fallbackPrice = Bind(r, "FallbackPricePerPoint", Data.Roubles.FallbackPricePerPoint, "Price per durability point when the item has no base price.");
            _baseLossRate = Bind(d, "BaseMaxLossRate", Data.Durability.BaseMaxLossRate, "Base max-durability loss per restored point.");
            _minMaxRatio = Bind(d, "MinRemainingMaxRatio", Data.Durability.MinRemainingMaxRatio, "The max durability can never be reduced below this ratio of the original max.");
            _minFloor = Bind(d, "MinFloorPoints", Data.Durability.MinFloorPoints, "Absolute lower bound of the original max durability floor, in points.");
            _skillReduction = Bind(d, "SkillReductionPerLevel", Data.Durability.SkillReductionPerLevel, "Cost/loss reduction per level of the relevant skill.");
            _intReduction = Bind(d, "IntellectReductionPerLevel", Data.Durability.IntellectReductionPerLevel, "Additional cost/loss reduction per Intellect level.");
            _maxReduction = Bind(d, "MaxSkillReduction", Data.Durability.MaxSkillReduction, "Combined skill/intellect reduction cap (0.5 = 50%).");
            _kitEnabled = Bind(k, "Enabled", Data.Kit.Enabled, "Allow repair-kit repairs (including drag-and-drop).");
            _kitRate = Bind(k, "ConsumptionPerDurability", Data.Kit.ConsumptionPerDurability, "Repair-kit resource consumed per restored durability point before skill reduction.");
            _xpEnabled = Bind(x, "Enabled", Data.Xp.Enabled, "Grant skill experience for paid and kit repairs.");
            _xpPerDur = Bind(x, "PerDurability", Data.Xp.PerDurability, "Base experience per restored durability point.");
            _xpIntShare = Bind(x, "IntellectShare", Data.Xp.IntellectShare, "Share of base experience also granted to Intellect.");
            _xpItemCap = Bind(x, "PerItemPerRaidCap", Data.Xp.PerItemPerRaidCap, "Base experience cap per item per raid.");
            _xpRaidCap = Bind(x, "PerRaidCap", Data.Xp.PerRaidCap, "Base experience cap per raid.");
        }

        private void HookChanges()
        {
            // ConfigEntry<T>.SettingChanged is generic-typed; the ConfigFile event covers every bound entry.
            _cfg.SettingChanged += OnFileSettingChanged;
        }

        private void OnFileSettingChanged(object sender, SettingChangedEventArgs e)
        {
            if (_suppress) return;
            try
            {
                CollectFromEntries();
                SaveJson();
                if (Plugin.Instance != null) Plugin.Instance.ApplyRuntimeConfig();
            }
            catch (Exception ex) { _log?.Invoke("[Config] Failed to apply in-game setting change: " + ex.Message); }
        }

        private void CollectFromEntries()
        {
            var d = Data;
            d.General.Enable = _enable.Value;
            d.General.Language = _language.Value;
            d.General.DebugLog = _debug.Value;
            d.Free.Enabled = _freeEnabled.Value;
            d.Free.DurabilityLossMultiplier = _freeLossMult.Value;
            d.Free.CooldownSeconds = _freeCooldown.Value;
            d.Free.MaxPerRaid = _freeMax.Value;
            d.Roubles.Enabled = _roublesEnabled.Value;
            d.Roubles.PriceFactor = _priceFactor.Value;
            d.Roubles.FallbackPricePerPoint = _fallbackPrice.Value;
            d.Durability.BaseMaxLossRate = _baseLossRate.Value;
            d.Durability.MinRemainingMaxRatio = _minMaxRatio.Value;
            d.Durability.MinFloorPoints = _minFloor.Value;
            d.Durability.SkillReductionPerLevel = _skillReduction.Value;
            d.Durability.IntellectReductionPerLevel = _intReduction.Value;
            d.Durability.MaxSkillReduction = _maxReduction.Value;
            d.Kit.Enabled = _kitEnabled.Value;
            d.Kit.ConsumptionPerDurability = _kitRate.Value;
            d.Xp.Enabled = _xpEnabled.Value;
            d.Xp.PerDurability = _xpPerDur.Value;
            d.Xp.IntellectShare = _xpIntShare.Value;
            d.Xp.PerItemPerRaidCap = _xpItemCap.Value;
            d.Xp.PerRaidCap = _xpRaidCap.Value;
            Normalize(d);
        }

        private void ApplyToEntries()
        {
            _suppress = true;
            try
            {
                var d = Data;
                _enable.Value = d.General.Enable;
                _language.Value = d.General.Language;
                _debug.Value = d.General.DebugLog;
                _freeEnabled.Value = d.Free.Enabled;
                _freeLossMult.Value = d.Free.DurabilityLossMultiplier;
                _freeCooldown.Value = d.Free.CooldownSeconds;
                _freeMax.Value = d.Free.MaxPerRaid;
                _roublesEnabled.Value = d.Roubles.Enabled;
                _priceFactor.Value = d.Roubles.PriceFactor;
                _fallbackPrice.Value = d.Roubles.FallbackPricePerPoint;
                _baseLossRate.Value = d.Durability.BaseMaxLossRate;
                _minMaxRatio.Value = d.Durability.MinRemainingMaxRatio;
                _minFloor.Value = d.Durability.MinFloorPoints;
                _skillReduction.Value = d.Durability.SkillReductionPerLevel;
                _intReduction.Value = d.Durability.IntellectReductionPerLevel;
                _maxReduction.Value = d.Durability.MaxSkillReduction;
                _kitEnabled.Value = d.Kit.Enabled;
                _kitRate.Value = d.Kit.ConsumptionPerDurability;
                _xpEnabled.Value = d.Xp.Enabled;
                _xpPerDur.Value = d.Xp.PerDurability;
                _xpIntShare.Value = d.Xp.IntellectShare;
                _xpItemCap.Value = d.Xp.PerItemPerRaidCap;
                _xpRaidCap.Value = d.Xp.PerRaidCap;
            }
            finally { _suppress = false; }
        }

        private static double Clamp(double value, double min, double max)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return min;
            return value < min ? min : (value > max ? max : value);
        }

        private static int Clamp(int value, int min, int max)
        {
            return value < min ? min : (value > max ? max : value);
        }

        private static void Normalize(ConfigData d)
        {
            if (d.General == null) d.General = new GeneralSettings();
            if (d.Free == null) d.Free = new FreeSettings();
            if (d.Roubles == null) d.Roubles = new RoublesSettings();
            if (d.Durability == null) d.Durability = new DurabilitySettings();
            if (d.Kit == null) d.Kit = new KitSettings();
            if (d.Xp == null) d.Xp = new XpSettings();

            var lang = (d.General.Language ?? "auto").Trim().ToLowerInvariant();
            if (lang != "auto" && lang != "zh" && lang != "en") lang = "auto";
            d.General.Language = lang;

            d.Free.DurabilityLossMultiplier = Clamp(d.Free.DurabilityLossMultiplier, 0.0, 100.0);
            d.Free.CooldownSeconds = Clamp(d.Free.CooldownSeconds, 0.0, 86400.0);
            d.Free.MaxPerRaid = Clamp(d.Free.MaxPerRaid, 0, 10000);

            d.Roubles.PriceFactor = Clamp(d.Roubles.PriceFactor, 0.0, 100.0);
            d.Roubles.FallbackPricePerPoint = Clamp(d.Roubles.FallbackPricePerPoint, 0.0, 100000000.0);

            d.Durability.BaseMaxLossRate = Clamp(d.Durability.BaseMaxLossRate, 0.0, 10.0);
            d.Durability.MinRemainingMaxRatio = Clamp(d.Durability.MinRemainingMaxRatio, 0.0, 1.0);
            d.Durability.MinFloorPoints = Clamp(d.Durability.MinFloorPoints, 0.0, 1000000.0);
            d.Durability.SkillReductionPerLevel = Clamp(d.Durability.SkillReductionPerLevel, 0.0, 1.0);
            d.Durability.IntellectReductionPerLevel = Clamp(d.Durability.IntellectReductionPerLevel, 0.0, 1.0);
            d.Durability.MaxSkillReduction = Clamp(d.Durability.MaxSkillReduction, 0.0, 0.95);

            d.Kit.ConsumptionPerDurability = Clamp(d.Kit.ConsumptionPerDurability, 0.0001, 100000.0);
            d.Xp.PerDurability = Clamp(d.Xp.PerDurability, 0.0, 100000.0);
            d.Xp.IntellectShare = Clamp(d.Xp.IntellectShare, 0.0, 100.0);
            d.Xp.PerItemPerRaidCap = Clamp(d.Xp.PerItemPerRaidCap, 0.0, 100000000.0);
            d.Xp.PerRaidCap = Clamp(d.Xp.PerRaidCap, 0.0, 100000000.0);
        }

        private void LoadJsonIfPresent()
        {
            if (!File.Exists(_jsonPath)) return;
            try
            {
                var text = File.ReadAllText(_jsonPath);
                var loaded = JsonConvert.DeserializeObject<ConfigData>(text);
                if (loaded != null) Data = loaded;
                _log?.Invoke("[Config] Loaded JSON settings from " + _jsonPath);
            }
            catch (Exception e)
            {
                _log?.Invoke("[Config] config.json is invalid, keeping defaults: " + e.Message);
            }
        }

        /// <summary>Called from Plugin.Update about twice a second; picks up external JSON edits.</summary>
        public void PollJson()
        {
            if (!File.Exists(_jsonPath)) return;
            try
            {
                var fi = new FileInfo(_jsonPath);
                var len = fi.Length;
                var utc = fi.LastWriteTimeUtc;
                if (utc == _lastWriteUtc && len == _lastLength) return;
                var sig = utc.Ticks + ":" + len;
                var text = File.ReadAllText(_jsonPath);
                var loaded = JsonConvert.DeserializeObject<ConfigData>(text);
                if (loaded == null) return;
                _lastWriteUtc = utc;
                _lastLength = len;
                _hasLastError = false;
                Data = loaded;
                Normalize(Data);
                ApplyToEntries();
                try { _cfg.Save(); } catch { }
                if (Plugin.Instance != null) Plugin.Instance.ApplyRuntimeConfig();
                _log?.Invoke("[Config] Reloaded config.json (hot).");
            }
            catch (Exception e)
            {
                var sig = e.GetType().Name + ":" + e.Message;
                if (!_hasLastError || _lastErrorSignature != sig)
                {
                    _hasLastError = true;
                    _lastErrorSignature = sig;
                    _log?.Invoke("[Config] config.json reload failed (will retry): " + e.Message);
                }
            }
        }

        private void RememberSignature()
        {
            try
            {
                var fi = new FileInfo(_jsonPath);
                _lastWriteUtc = fi.LastWriteTimeUtc;
                _lastLength = fi.Length;
            }
            catch { }
        }

        public void SaveJson()
        {
            try
            {
                Normalize(Data);
                var text = JsonConvert.SerializeObject(Data, Formatting.Indented);
                var tmp = _jsonPath + ".tmp";
                File.WriteAllText(tmp, text);
                if (File.Exists(_jsonPath)) File.Delete(_jsonPath);
                File.Move(tmp, _jsonPath);
                RememberSignature();
            }
            catch (Exception e)
            {
                _log?.Invoke("[Config] Failed to write config.json: " + e.Message);
            }
        }
    }
}
