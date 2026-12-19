// SPDX-License-Identifier: MIT
// SPDX-FileCopyrightText: 2026 白丝小猫娘 <whitesocks_crs@outlook.com>

using System;
using System.Globalization;
using System.Linq;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using UnityEngine;

namespace InRaidRepair.Client
{
    /// <summary>
    /// Compact IMGUI repair window. It is intentionally drawn with Unity's built-in OnGUI so the mod does not
    /// depend on any UIFactory prefabs or theme assets. All values shown come from RepairService.ComputeQuote.
    /// </summary>
    public static class RepairDialog
    {
        private const int WindowId = unchecked((int)0x49525244); // "IRRD"
        private static readonly Color TextColor = new Color(0.94f, 0.95f, 0.97f, 1f);
        private static readonly Color MutedColor = new Color(0.76f, 0.79f, 0.84f, 1f);
        private static readonly Color GoldColor = new Color(1f, 0.87f, 0.52f, 1f);
        private static readonly Color ErrorColor = new Color(1f, 0.69f, 0.36f, 1f);
        private static readonly Color OkColor = new Color(0.62f, 0.93f, 0.68f, 1f);

        private static bool _open;
        private static Item _item;
        private static Profile _profile;
        private static RepairMethod _method;
        private static string _selectedKitId = string.Empty;
        private static float _rawRestore;
        private static Rect _windowRect;
        private static Vector2 _kitScroll;
        private static string _toastMessage;
        private static float _toastUntil;
        private static string _actionErrorKey;

        private static Font _font;
        private static bool _stylesReady;
        private static bool _stylesChinese;
        private static GUIStyle _windowStyle, _labelStyle, _mutedStyle, _titleStyle, _buttonStyle,
            _selectedButtonStyle, _kitStyle, _kitSelectedStyle, _boxStyle, _toastStyle, _smallStyle,
            _errorStyle, _okStyle;
        private static Texture2D _panelTex, _buttonTex, _buttonHoverTex, _buttonActiveTex, _selectedTex,
            _rowTex;

        public static bool IsOpen { get { return _open; } }

        public static void Close()
        {
            _open = false;
            _item = null;
            _profile = null;
            _selectedKitId = string.Empty;
            _rawRestore = 0f;
            _kitScroll = Vector2.zero;
            _actionErrorKey = null;
        }

        public static void Dispose()
        {
            Close();
            _toastMessage = null;
            DestroyTex(ref _panelTex);
            DestroyTex(ref _buttonTex);
            DestroyTex(ref _buttonHoverTex);
            DestroyTex(ref _buttonActiveTex);
            DestroyTex(ref _selectedTex);
            DestroyTex(ref _rowTex);
            _stylesReady = false;
        }

        private static void DestroyTex(ref Texture2D tex)
        {
            if (tex != null)
            {
                try { UnityEngine.Object.Destroy(tex); } catch { }
                tex = null;
            }
        }

        public static void Toast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            _toastMessage = message;
            _toastUntil = Time.unscaledTime + 4.0f;
        }

        public static void OnUpdate()
        {
            if (!_open) return;
            try
            {
                if (!EFT.InGameStatus.InRaid)
                {
                    Close();
                    return;
                }
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    Close();
                }
            }
            catch (Exception e)
            {
                Plugin.LogErrorThrottled("Dialog.OnUpdate", e);
                Close();
            }
        }

        public static void Open(Item item, RepairMethod method, RepairKit preferredKit = null, float? initialRaw = null)
        {
            try
            {
                var cfg = Plugin.ConfigManager != null ? Plugin.ConfigManager.Data : null;
                if (cfg == null || item == null) return;
                var ui = ItemUiContext.Instance;
                if (ui == null) return;
                var profile = RepairService.GetProfile(ui);
                if (profile == null || !RepairService.CanOfferRepair(profile, item, cfg))
                {
                    Toast(L.T("reason_unsupported"));
                    return;
                }
                _profile = profile;
                _item = item;
                _method = method;
                _actionErrorKey = null;
                _kitScroll = Vector2.zero;

                var kits = RepairService.GetCompatibleKits(profile, item, cfg);
                RepairKit selected = null;
                if (kits.Count > 0)
                {
                    selected = kits[0];
                    if (preferredKit != null)
                    {
                        foreach (var k in kits)
                        {
                            if (ReferenceEquals(k, preferredKit) || k.Id == preferredKit.Id) { selected = k; break; }
                        }
                    }
                }
                _selectedKitId = selected != null ? selected.Id : string.Empty;

                float maxRepair = RepairService.GetMaxRepair(item, method, method == RepairMethod.Kit ? selected : null);
                float raw = initialRaw ?? maxRepair;
                if (method == RepairMethod.Kit)
                {
                    if (selected == null)
                    {
                        // Still show the dialog: the Kit tab explains that there is no usable kit.
                        raw = maxRepair;
                    }
                    else
                    {
                        float affordable = RepairService.GetMaxAffordableRaw(profile, item, selected, cfg);
                        if (affordable <= 0.05f && (initialRaw ?? maxRepair) > 0.05f)
                        {
                            // Right-clicking "Repair kit..." with a nearly empty kit: show the dialog with
                            // the kit-insufficient reason. Dragging such a kit is handled in the patch.
                            raw = maxRepair;
                        }
                        else
                        {
                            raw = Mathf.Min(raw, affordable);
                        }
                    }
                }
                _rawRestore = Mathf.Clamp(raw, 0f, maxRepair);
                float w = Mathf.Min(640f, Screen.width - 40f);
                _windowRect = new Rect((Screen.width - w) / 2f, Mathf.Max(20f, (Screen.height - 560f) / 2f), w, 10f);
                _open = true;
                RepairService.Dbg("Dialog.Open method=" + method + " item=" + L.DisplayName(item));
            }
            catch (Exception e)
            {
                Plugin.LogErrorThrottled("Dialog.Open", e);
            }
        }

        // ------------------------------------------------------------------ styles

        private static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private static void SetBackground(GUIStyle style, Texture2D tex)
        {
            style.normal.background = tex;
            style.hover.background = tex;
            style.active.background = tex;
            style.focused.background = tex;
            style.onNormal.background = tex;
            style.onHover.background = tex;
            style.onActive.background = tex;
            style.onFocused.background = tex;
        }

        private static void SetTextColors(GUIStyle style, Color normal, Color hover, Color active)
        {
            style.normal.textColor = normal;
            style.hover.textColor = hover;
            style.active.textColor = active;
            style.focused.textColor = normal;
            style.onNormal.textColor = normal;
            style.onHover.textColor = hover;
            style.onActive.textColor = active;
            style.onFocused.textColor = normal;
        }

        private static void EnsureStyles()
        {
            if (_stylesReady && _stylesChinese == L.IsChinese) return;
            if (_font == null)
            {
                try
                {
                    _font = Font.CreateDynamicFontFromOSFont(new[]
                    {
                        "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "Arial"
                    }, 16);
                }
                catch { _font = null; }
                if (_font == null) _font = GUI.skin.font;
            }
            if (_panelTex == null) _panelTex = Solid(new Color(0.075f, 0.085f, 0.115f, 0.98f));
            if (_buttonTex == null) _buttonTex = Solid(new Color(0.21f, 0.24f, 0.30f, 1f));
            if (_buttonHoverTex == null) _buttonHoverTex = Solid(new Color(0.30f, 0.34f, 0.42f, 1f));
            if (_buttonActiveTex == null) _buttonActiveTex = Solid(new Color(0.15f, 0.18f, 0.23f, 1f));
            if (_selectedTex == null) _selectedTex = Solid(new Color(0.36f, 0.31f, 0.15f, 1f));
            if (_rowTex == null) _rowTex = Solid(new Color(0.12f, 0.14f, 0.18f, 1f));

            _windowStyle = new GUIStyle(GUI.skin.window);
            _windowStyle.font = _font;
            _windowStyle.fontSize = 16;
            _windowStyle.padding = new RectOffset(20, 20, 38, 18);
            _windowStyle.border = new RectOffset(0, 0, 0, 0);
            _windowStyle.margin = new RectOffset(0, 0, 0, 0);
            _windowStyle.alignment = TextAnchor.UpperLeft;
            SetBackground(_windowStyle, _panelTex);
            SetTextColors(_windowStyle, TextColor, TextColor, TextColor);

            _labelStyle = new GUIStyle(GUI.skin.label);
            _labelStyle.font = _font;
            _labelStyle.fontSize = 15;
            _labelStyle.wordWrap = true;
            _labelStyle.richText = false;
            _labelStyle.alignment = TextAnchor.UpperLeft;
            SetTextColors(_labelStyle, TextColor, TextColor, TextColor);
            _labelStyle.padding = new RectOffset(0, 0, 2, 2);

            _titleStyle = new GUIStyle(_labelStyle);
            _titleStyle.fontSize = 19;
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.normal.textColor = GoldColor;

            _mutedStyle = new GUIStyle(_labelStyle);
            _mutedStyle.fontSize = 13;
            _mutedStyle.normal.textColor = MutedColor;

            _smallStyle = new GUIStyle(_labelStyle);
            _smallStyle.fontSize = 12;
            _smallStyle.normal.textColor = MutedColor;

            _errorStyle = new GUIStyle(_labelStyle);
            _errorStyle.fontSize = 14;
            _errorStyle.fontStyle = FontStyle.Bold;
            _errorStyle.normal.textColor = ErrorColor;

            _okStyle = new GUIStyle(_labelStyle);
            _okStyle.fontSize = 13;
            _okStyle.normal.textColor = OkColor;

            _buttonStyle = new GUIStyle(GUI.skin.button);
            _buttonStyle.font = _font;
            _buttonStyle.fontSize = 14;
            _buttonStyle.alignment = TextAnchor.MiddleCenter;
            _buttonStyle.padding = new RectOffset(10, 10, 7, 7);
            _buttonStyle.border = new RectOffset(0, 0, 0, 0);
            _buttonStyle.margin = new RectOffset(0, 0, 0, 0);
            SetBackground(_buttonStyle, _buttonTex);
            _buttonStyle.hover.background = _buttonHoverTex;
            _buttonStyle.active.background = _buttonActiveTex;
            _buttonStyle.focused.background = _buttonTex;
            SetTextColors(_buttonStyle, TextColor, Color.white, Color.white);

            _selectedButtonStyle = new GUIStyle(_buttonStyle);
            SetBackground(_selectedButtonStyle, _selectedTex);
            _selectedButtonStyle.hover.background = _selectedTex;
            _selectedButtonStyle.active.background = _buttonActiveTex;
            _selectedButtonStyle.focused.background = _selectedTex;
            SetTextColors(_selectedButtonStyle, GoldColor, GoldColor, GoldColor);
            _selectedButtonStyle.fontStyle = FontStyle.Bold;

            _kitStyle = new GUIStyle(_buttonStyle);
            _kitStyle.fontSize = 13;
            _kitStyle.alignment = TextAnchor.MiddleLeft;
            _kitStyle.padding = new RectOffset(8, 8, 5, 5);
            _kitStyle.wordWrap = false;

            _kitSelectedStyle = new GUIStyle(_kitStyle);
            SetBackground(_kitSelectedStyle, _selectedTex);
            _kitSelectedStyle.hover.background = _selectedTex;
            _kitSelectedStyle.active.background = _buttonActiveTex;
            _kitSelectedStyle.focused.background = _selectedTex;
            SetTextColors(_kitSelectedStyle, GoldColor, GoldColor, GoldColor);
            _kitSelectedStyle.fontStyle = FontStyle.Bold;

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.font = _font;
            _boxStyle.fontSize = 14;
            _boxStyle.padding = new RectOffset(10, 10, 8, 8);
            _boxStyle.margin = new RectOffset(0, 0, 4, 4);
            _boxStyle.border = new RectOffset(0, 0, 0, 0);
            SetBackground(_boxStyle, _rowTex);
            SetTextColors(_boxStyle, TextColor, TextColor, TextColor);

            _toastStyle = new GUIStyle(_boxStyle);
            _toastStyle.alignment = TextAnchor.MiddleCenter;
            _toastStyle.fontSize = 14;
            _toastStyle.wordWrap = true;
            _toastStyle.padding = new RectOffset(14, 14, 8, 8);
            _toastStyle.margin = new RectOffset(0, 0, 0, 0);
            SetBackground(_toastStyle, _panelTex);

            _stylesChinese = L.IsChinese;
            _stylesReady = true;
        }

        // ------------------------------------------------------------------ drawing

        public static void Draw()
        {
            EnsureStyles();
            if (_open)
            {
                DrawModal();
            }
            if (!string.IsNullOrEmpty(_toastMessage)) DrawToast();
        }

        private static void DrawToast()
        {
            if (Time.unscaledTime > _toastUntil)
            {
                _toastMessage = null;
                return;
            }
            if (Event.current.type != EventType.Repaint) return;
            float w = Mathf.Min(Screen.width - 40f, 640f);
            float h = Mathf.Max(40f, _toastStyle.CalcHeight(new GUIContent(_toastMessage), w - 28f) + 18f);
            var r = new Rect((Screen.width - w) / 2f, 22f, w, h);
            GUI.Box(r, _toastMessage, _toastStyle);
        }

        private static void DrawModal()
        {
            try
            {
                if (!EFT.InGameStatus.InRaid)
                {
                    Close();
                    return;
                }
                var cfg = Plugin.ConfigManager != null ? Plugin.ConfigManager.Data : null;
                if (cfg == null || _item == null || _profile == null || !RepairService.IsOwned(_profile, _item))
                {
                    Close();
                    return;
                }
                if (!RepairService.IsSupportedItem(_item) || RepairService.GetRepairParts(_item).Count == 0)
                {
                    Close();
                    return;
                }
                GUI.depth = -100;
                var prevColor = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.72f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prevColor;

                string title = L.T("dialog_title") + " — " + L.KindLabel(_item);
                float width = Mathf.Min(640f, Mathf.Max(360f, Screen.width - 40f));
                if (_windowRect.width <= 0f) _windowRect.width = width;
                _windowRect.width = width;
                _windowRect = GUILayout.Window(WindowId, _windowRect, id => DrawWindow(cfg), title, _windowStyle,
                    GUILayout.Width(width));

                // A full-screen button placed BEFORE the window would become the hot control on mouse-down
                // and swallow clicks intended for the window's own buttons. Handle outside clicks after the
                // window has processed the event instead.
                if (_open && Event.current.type == EventType.MouseDown && !_windowRect.Contains(Event.current.mousePosition))
                {
                    Event.current.Use();
                    Close();
                }
            }
            catch (Exception e)
            {
                Plugin.LogErrorThrottled("Dialog.DrawModal", e);
                Close();
            }
        }

        private static void DrawWindow(ConfigData cfg)
        {
            if (!_open || _item == null || _profile == null || !EFT.InGameStatus.InRaid)
            {
                Close();
                return;
            }
            if (!RepairService.IsOwned(_profile, _item))
            {
                Close();
                return;
            }
            float nowDurability, nowMax;
            RepairService.GetGroupDurability(_item, out nowDurability, out nowMax);
            if (nowMax <= 0.001f || RepairService.GetRepairParts(_item).Count == 0)
            {
                Close();
                return;
            }
            if (!IsMethodEnabled(_method, cfg))
            {
                _method = RepairService.FirstEnabledMethod(cfg);
                _actionErrorKey = null;
            }

            // Title line inside the window (keeps the item name visible even if a skin hides the title bar).
            GUILayout.Label(L.DisplayName(_item) + "  ·  " + L.KindLabel(_item), _titleStyle);
            GUILayout.Label(string.Format(CultureInfo.InvariantCulture, "{0}: {1:0.0} / {2:0.0}",
                L.T("durability_now"), nowDurability, nowMax), _mutedStyle);
            GUILayout.Space(4);

            var kits = cfg.Kit.Enabled
                ? RepairService.GetCompatibleKits(_profile, _item, cfg)
                : new System.Collections.Generic.List<RepairKit>();
            RepairKit selected = null;
            if (!string.IsNullOrEmpty(_selectedKitId))
            {
                foreach (var k in kits)
                {
                    if (k.Id == _selectedKitId) { selected = k; break; }
                }
            }
            if (selected == null && kits.Count > 0)
            {
                selected = kits[0];
                _selectedKitId = selected.Id;
            }

            // Method tabs.
            GUILayout.BeginHorizontal();
            if (cfg.Free.Enabled && MethodTab(RepairMethod.Free)) { _method = RepairMethod.Free; _actionErrorKey = null; }
            if (cfg.Roubles.Enabled && MethodTab(RepairMethod.Roubles)) { _method = RepairMethod.Roubles; _actionErrorKey = null; }
            if (cfg.Kit.Enabled && MethodTab(RepairMethod.Kit)) { _method = RepairMethod.Kit; _actionErrorKey = null; }
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
            float maxRepair = RepairService.GetMaxRepair(_item, _method, _method == RepairMethod.Kit ? selected : null);
            _rawRestore = Mathf.Clamp(_rawRestore, 0f, maxRepair);

            if (_method == RepairMethod.Kit)
            {
                GUILayout.Label(L.T("kit_list_title"), _labelStyle);
                if (kits.Count == 0)
                {
                    GUILayout.Label(L.T("kit_none"), _mutedStyle);
                }
                else
                {
                    float listH = Mathf.Min(4, kits.Count) * 34f + 4f;
                    _kitScroll = GUILayout.BeginScrollView(_kitScroll, false, false, GUILayout.Height(listH));
                    foreach (var k in kits)
                    {
                        bool isSel = selected != null && k.Id == selected.Id;
                        string row = string.Format(CultureInfo.InvariantCulture, L.T("kit_row"),
                            L.DisplayName(k), k.Resource, k.MaxRepairResource);
                        if (GUILayout.Button(row, isSel ? _kitSelectedStyle : _kitStyle, GUILayout.Height(32f)))
                        {
                            selected = k;
                            _selectedKitId = k.Id;
                            _actionErrorKey = null;
                            float afford = RepairService.GetMaxAffordableRaw(_profile, _item, selected, cfg);
                            if (afford > 0.05f && _rawRestore > afford) _rawRestore = afford;
                        }
                    }
                    GUILayout.EndScrollView();
                }
                GUILayout.Space(2);
            }

            // Slider + quick presets.
            float percent = maxRepair > 0.001f ? _rawRestore / maxRepair * 100f : 0f;
            GUILayout.Label(string.Format(CultureInfo.InvariantCulture, L.T("restore_label"), _rawRestore, percent), _labelStyle);
            if (maxRepair > 0.001f)
            {
                float newRaw = GUILayout.HorizontalSlider(_rawRestore, 0f, maxRepair);
                newRaw = Mathf.Clamp(Mathf.Round(newRaw * 10f) / 10f, 0f, maxRepair);
                if (Mathf.Abs(newRaw - _rawRestore) > 0.0001f)
                {
                    _rawRestore = newRaw;
                    _actionErrorKey = null;
                }
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(L.T("quick_25"), _buttonStyle, GUILayout.Height(28f))) SetRaw(maxRepair * 0.25f, maxRepair);
                if (GUILayout.Button(L.T("quick_50"), _buttonStyle, GUILayout.Height(28f))) SetRaw(maxRepair * 0.50f, maxRepair);
                if (GUILayout.Button(L.T("quick_75"), _buttonStyle, GUILayout.Height(28f))) SetRaw(maxRepair * 0.75f, maxRepair);
                if (GUILayout.Button(L.T("quick_100"), _buttonStyle, GUILayout.Height(28f))) SetRaw(maxRepair, maxRepair);
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(4);

            // Recompute after all interactive controls so the preview reflects this event immediately.
            var quote = RepairService.ComputeQuote(_item, _method, _rawRestore, selected, _profile, cfg);
            DrawPreview(quote, cfg);

            // Status / reasons.
            if (!string.IsNullOrEmpty(_actionErrorKey))
            {
                GUILayout.Label(string.Format(L.T("reason_apply_failed"), ReasonText(_actionErrorKey, quote, cfg)), _errorStyle);
            }
            else if (quote.ErrorKey != null)
            {
                GUILayout.Label(ReasonText(quote.ErrorKey, quote, cfg), _errorStyle);
            }
            else
            {
                GUILayout.Label(L.T("ready"), _okStyle);
            }
            GUILayout.Space(6);

            bool closeRequested = false;
            GUILayout.BeginHorizontal();
            bool prevEnabled = GUI.enabled;
            GUI.enabled = quote.CanApply;
            if (GUILayout.Button(L.T("apply"), _selectedButtonStyle, GUILayout.Height(36f), GUILayout.Width(220f)))
            {
                TryApply(cfg, quote, selected);
            }
            GUI.enabled = prevEnabled;
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(L.T("cancel"), _buttonStyle, GUILayout.Height(36f), GUILayout.Width(120f)))
            {
                closeRequested = true;
            }
            GUILayout.EndHorizontal();

            // Let the player drag the window from its top edge/title area.
            if (Event.current.type == EventType.MouseDrag && _windowRect.Contains(Event.current.mousePosition))
            {
                // no-op: GUI.Window handles title-bar dragging itself
            }
            if (closeRequested) Close();
        }

        private static bool IsMethodEnabled(RepairMethod method, ConfigData cfg)
        {
            if (cfg == null) return false;
            switch (method)
            {
                case RepairMethod.Free: return cfg.Free.Enabled;
                case RepairMethod.Roubles: return cfg.Roubles.Enabled;
                case RepairMethod.Kit: return cfg.Kit.Enabled;
                default: return false;
            }
        }

        private static bool MethodTab(RepairMethod method)
        {
            string key = method == RepairMethod.Free ? "method_free" :
                (method == RepairMethod.Roubles ? "method_roubles" : "method_kit");
            bool selected = _method == method;
            return GUILayout.Button(L.T(key), selected ? _selectedButtonStyle : _buttonStyle,
                GUILayout.Height(32f), GUILayout.Width(150f));
        }

        private static void SetRaw(float value, float maxRepair)
        {
            if (_item == null || _profile == null || Plugin.ConfigManager == null) return;
            float v = Mathf.Clamp(Mathf.Round(value * 10f) / 10f, 0f, maxRepair);
            if (_method == RepairMethod.Kit)
            {
                var kits = RepairService.GetCompatibleKits(_profile, _item, Plugin.ConfigManager.Data);
                RepairKit selected = null;
                foreach (var k in kits) if (k.Id == _selectedKitId) { selected = k; break; }
                if (selected != null)
                {
                    float afford = RepairService.GetMaxAffordableRaw(_profile, _item, selected, Plugin.ConfigManager.Data);
                    if (afford > 0.05f && v > afford) v = afford;
                }
            }
            _rawRestore = v;
            _actionErrorKey = null;
        }

        private static void DrawPreview(RepairQuote q, ConfigData cfg)
        {
            if (q == null || q.Restored <= 0.0001f) return;
            GUILayout.BeginVertical(_boxStyle);
            GUILayout.Label(string.Format(CultureInfo.InvariantCulture, L.T("preview_after"),
                q.DurabilityAfter, q.MaxAfter), _labelStyle);
            if (q.Parts != null && q.Parts.Count > 1)
            {
                foreach (var part in q.Parts)
                {
                    if (part == null || part.Item == null || part.Restored <= 0.05f) continue;
                    GUILayout.Label(string.Format(CultureInfo.InvariantCulture, L.T("preview_part"),
                        L.DisplayName(part.Item), part.Restored, part.MaxLoss), _mutedStyle);
                }
            }
            GUILayout.Label(string.Format(CultureInfo.InvariantCulture, L.T("preview_actual"), q.Restored), _labelStyle);
            if (q.Method == RepairMethod.Kit)
            {
                GUILayout.Label(string.Format(CultureInfo.InvariantCulture, L.T("preview_kitcost"), q.KitCost), _labelStyle);
            }
            else
            {
                GUILayout.Label(string.Format(CultureInfo.InvariantCulture, L.T("preview_maxloss"), q.MaxLoss), _labelStyle);
                if (q.Method == RepairMethod.Roubles)
                {
                    GUILayout.Label(string.Format(CultureInfo.InvariantCulture, L.T("preview_price"),
                        q.Price.ToString("N0", CultureInfo.InvariantCulture)), _labelStyle);
                }
                else
                {
                    GUILayout.Label(L.T("preview_free"), _labelStyle);
                }
            }
            if (q.Method == RepairMethod.Free)
            {
                GUILayout.Label(L.T("preview_xp_free"), _labelStyle);
                if (q.ErrorKey == null || q.ErrorKey == "cooldown" || q.ErrorKey == "limit")
                {
                    string info;
                    if (q.FreeCooldownRemaining > 0.01f)
                    {
                        info = string.Format(CultureInfo.InvariantCulture, L.T("free_info"),
                            q.FreeCooldownRemaining, q.FreeUsesLeft);
                    }
                    else
                    {
                        info = string.Format(CultureInfo.InvariantCulture, L.T("free_ready"), q.FreeUsesLeft);
                    }
                    GUILayout.Label(info, _mutedStyle);
                }
            }
            else
            {
                string xp = string.Format(CultureInfo.InvariantCulture, L.T("preview_xp"),
                    L.SkillLabel(q.TargetSkill), q.TargetXp, q.IntellectXp);
                if (q.XpWasCapped)
                {
                    xp += L.IsChinese ? "（经验上限，已达上限）" : " (XP cap reached)";
                }
                GUILayout.Label(xp, _labelStyle);
            }
            GUILayout.EndVertical();
        }

        public static string ReasonText(string key, RepairQuote q, ConfigData cfg)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            switch (key)
            {
                case "disabled": return L.T("reason_disabled");
                case "free_disabled": return L.T("reason_free_disabled");
                case "roubles_disabled": return L.T("reason_roubles_disabled");
                case "kit_disabled": return L.T("reason_kit_disabled");
                case "full": return L.T("reason_full");
                case "zero": return L.T("reason_zero");
                case "unsupported": return L.T("reason_unsupported");
                case "cooldown":
                    return string.Format(CultureInfo.InvariantCulture, L.T("reason_cooldown"), q != null ? q.FreeCooldownRemaining : 0f);
                case "limit":
                    return string.Format(CultureInfo.InvariantCulture, L.T("reason_limit"), cfg != null ? cfg.Free.MaxPerRaid : 0);
                case "no_kit": return L.T("reason_no_kit");
                case "kit_reselect": return L.T("reason_kit_reselect");
                case "kit_insufficient": return L.T("reason_kit_insufficient");
                case "kit_none_selected": return L.T("reason_kit_none_selected");
                case "money_insufficient":
                    if (q == null) return L.T("reason_money_insufficient");
                    return string.Format(CultureInfo.InvariantCulture, L.T("reason_money_insufficient"),
                        q.Price.ToString("N0", CultureInfo.InvariantCulture),
                        q.TotalMoney.ToString("N0", CultureInfo.InvariantCulture));
                default: return key;
            }
        }

        private static void TryApply(ConfigData cfg, RepairQuote quote, RepairKit selected)
        {
            try
            {
                RepairQuote fresh;
                string err = RepairService.ApplyQuote(_item, _method, _rawRestore, selected, _profile, cfg, out fresh);
                if (err != null)
                {
                    _actionErrorKey = err;
                    return;
                }
                string name = L.DisplayName(_item);
                string toast;
                if (_method == RepairMethod.Free)
                {
                    toast = string.Format(CultureInfo.InvariantCulture, L.T("toast_free"), name, fresh.Restored, fresh.MaxLoss);
                }
                else if (_method == RepairMethod.Kit)
                {
                    toast = string.Format(CultureInfo.InvariantCulture, L.T("toast_kit"), name, fresh.Restored, fresh.KitCost);
                }
                else
                {
                    toast = string.Format(CultureInfo.InvariantCulture, L.T("toast_repaired"), name, fresh.Restored,
                        fresh.MaxLoss, fresh.Price.ToString("N0", CultureInfo.InvariantCulture));
                }
                Close();
                Toast(toast);
            }
            catch (Exception e)
            {
                Plugin.LogErrorThrottled("Dialog.TryApply", e);
                _actionErrorKey = "unsupported";
            }
        }
    }
}
