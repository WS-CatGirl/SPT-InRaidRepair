// SPDX-License-Identifier: MIT
// SPDX-FileCopyrightText: 2026 白丝小猫娘 <whitesocks_crs@outlook.com>

using System;
using EFT;
using EFT.InventoryLogic;

namespace InRaidRepair.Client
{
    /// <summary>Small built-in zh/en dictionary. The language is chosen from config, defaulting to the game language.</summary>
    public static class L
    {
        public static bool IsChinese { get; private set; } = true;

        public static void Refresh(string languageSetting)
        {
            try
            {
                var setting = (languageSetting ?? "auto").Trim().ToLowerInvariant();
                if (setting == "zh") { IsChinese = true; return; }
                if (setting == "en") { IsChinese = false; return; }
                string culture = null;
                try { culture = LocalizationManager.Instance?.Culture; } catch { }
                IsChinese = !string.IsNullOrEmpty(culture) && culture.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            }
            catch { IsChinese = true; }
        }

        public static string T(string key)
        {
            switch (key)
            {
                case "menu_repair": return IsChinese ? "修复…" : "Repair…";
                case "sub_free": return IsChinese ? "免费修理…" : "Free repair…";
                case "sub_roubles": return IsChinese ? "卢布修理…" : "Rouble repair…";
                case "sub_kit": return IsChinese ? "维修套组…" : "Repair kit…";
                case "dialog_title": return IsChinese ? "战局内维修" : "In-raid repair";
                case "method_free": return IsChinese ? "免费" : "Free";
                case "method_roubles": return IsChinese ? "卢布" : "Roubles";
                case "method_kit": return IsChinese ? "维修套件" : "Repair kit";
                case "durability_now": return IsChinese ? "当前耐久 / 上限" : "Durability / max";
                case "restore_label": return IsChinese ? "修复量：+{0:0.0} 耐久（{1:0}%）" : "Restore: +{0:0.0} durability ({1:0}%)";
                case "quick_25": return IsChinese ? "25%" : "25%";
                case "quick_50": return IsChinese ? "50%" : "50%";
                case "quick_75": return IsChinese ? "75%" : "75%";
                case "quick_100": return IsChinese ? "最大" : "Max";
                case "preview_after": return IsChinese ? "修复后：耐久 {0:0.0} / 上限 {1:0.0}" : "After: durability {0:0.0} / max {1:0.0}";
                case "preview_actual": return IsChinese ? "实际恢复：+{0:0.0}" : "Actual restore: +{0:0.0}";
                case "preview_part": return IsChinese ? "  · {0}: +{1:0.0} 耐久，上限 -{2:0.0}" : "  · {0}: +{1:0.0} durability, max -{2:0.0}";
                case "preview_maxloss": return IsChinese ? "耐久上限损耗：-{0:0.0}" : "Max durability loss: -{0:0.0}";
                case "preview_price": return IsChinese ? "花费：{0} ₽" : "Cost: {0} ₽";
                case "preview_free": return IsChinese ? "花费：0 ₽（免费）" : "Cost: 0 ₽ (free)";
                case "preview_kitcost": return IsChinese ? "套件消耗：{0:0.0} 点" : "Kit resource used: {0:0.0}";
                case "preview_xp": return IsChinese ? "经验：{0} +{1:0.0}，智力 +{2:0.0}" : "XP: {0} +{1:0.0}, Intellect +{2:0.0}";
                case "preview_xp_free": return IsChinese ? "经验：免费修理不给予经验" : "XP: free repairs grant no experience";
                case "skill_weapon": return IsChinese ? "武器保养" : "Weapon treatment";
                case "skill_light": return IsChinese ? "轻甲" : "Light vests";
                case "skill_heavy": return IsChinese ? "重甲" : "Heavy vests";
                case "kit_list_title": return IsChinese ? "选择携带的维修套件：" : "Choose a carried repair kit:";
                case "kit_row": return IsChinese ? "{0}  [剩余 {1:0.0} / {2}]" : "{0}  [resource {1:0.0} / {2}]";
                case "kit_none": return IsChinese ? "没有可用的维修套件（需为对应类型且仍有耐久点）" : "No compatible repair kit with resource available";
                case "free_info": return IsChinese ? "免费冷却：{0:0}s，本局剩余次数：{1}" : "Free cooldown: {0:0}s, free uses left this raid: {1}";
                case "free_ready": return IsChinese ? "免费修理已就绪（本局剩余 {0} 次）" : "Free repair ready ({0} uses left this raid)";
                case "apply": return IsChinese ? "确认修理" : "Apply repair";
                case "cancel": return IsChinese ? "取消" : "Cancel";
                case "ready": return IsChinese ? "预览无误，可确认。" : "Looks good — ready to apply.";
                case "reason_disabled": return IsChinese ? "总开关已关闭（配置改动立即生效）。" : "Master switch is off in config.";
                case "reason_free_disabled": return IsChinese ? "配置中已禁用免费修理。" : "Free repair is disabled in config.";
                case "reason_roubles_disabled": return IsChinese ? "配置中已禁用卢布修理。" : "Rouble repair is disabled in config.";
                case "reason_kit_disabled": return IsChinese ? "配置中已禁用维修套件修理。" : "Repair-kit repair is disabled in config.";
                case "reason_full": return IsChinese ? "该物品耐久已满。" : "Durability is already full.";
                case "reason_zero": return IsChinese ? "请把滑块向右拖，选择要恢复的耐久。" : "Drag the slider to choose how much to restore.";
                case "reason_unsupported": return IsChinese ? "该物品不能用维修套件修复，或物品不在自己的携带栏中。" : "This item is not supported or is not carried by you.";
                case "reason_cooldown": return IsChinese ? "免费修理冷却中：还需 {0:0}s。也可以换用卢布或维修套件。" : "Free repair on cooldown: {0:0}s remaining. Try roubles or a kit instead.";
                case "reason_limit": return IsChinese ? "本局免费修理次数已用完（上限 {0}）。" : "No free repairs left this raid (limit {0}).";
                case "reason_no_kit": return IsChinese ? "没有可用的维修套件。" : "No compatible repair kit available.";
                case "reason_kit_insufficient": return IsChinese ? "该维修套件点数不足，请减少修复量或换一个套件。" : "Not enough kit resource — lower the restore amount or pick another kit.";
                case "reason_money_insufficient": return IsChinese ? "卢布不足：需要 {0} ₽，身上与仓库合计 {1} ₽。" : "Not enough roubles: need {0} ₽, carried + stash {1} ₽.";
                case "reason_kit_none_selected": return IsChinese ? "请选择一个维修套件。" : "Select a repair kit.";
                case "reason_kit_reselect": return IsChinese ? "套件已不可用，请重新选择。" : "The selected kit is no longer usable — pick another.";
                case "reason_apply_failed": return IsChinese ? "修理未能完成：{0}" : "Repair failed: {0}";
                case "toast_repaired": return IsChinese ? "已修复 {0}：+{1:0.0} 耐久，上限 -{2:0.0}，花费 {3} ₽" : "Repaired {0}: +{1:0.0} durability, max -{2:0.0}, cost {3} ₽";
                case "toast_free": return IsChinese ? "已免费修复 {0}：+{1:0.0} 耐久，上限 -{2:0.0}" : "Free repair of {0}: +{1:0.0} durability, max -{2:0.0}";
                case "toast_kit": return IsChinese ? "已用维修套件修复 {0}：+{1:0.0} 耐久，消耗套件 {2:0.0} 点" : "Kit-repaired {0}: +{1:0.0} durability, kit -{2:0.0}";
                case "kind_armor": return IsChinese ? "护甲" : "Body armor";
                case "kind_helmet": return IsChinese ? "头盔" : "Helmet";
                case "kind_plate": return IsChinese ? "防弹插板" : "Ballistic plate";
                case "kind_face": return IsChinese ? "面具/面罩" : "Face cover";
                case "kind_weapon": return IsChinese ? "枪械" : "Firearm";
                case "kind_unknown": return IsChinese ? "物品" : "Item";
                default: return key;
            }
        }

        public static string KindLabel(Item item)
        {
            if (item is Headwear) return T("kind_helmet");
            if (item is FaceCover) return T("kind_face");
            if (item is ArmorPlate) return T("kind_plate");
            if (item is Armor) return T("kind_armor");
            if (item is Weapon) return T("kind_weapon");
            return T("kind_unknown");
        }

        public static string DisplayName(Item item)
        {
            if (item == null) return "?";
            try
            {
                var n = item.Name;
                var loc = n?.Localized();
                if (!string.IsNullOrEmpty(loc)) return loc;
                var s = item.ShortName;
                var sl = s?.Localized();
                if (!string.IsNullOrEmpty(sl)) return sl;
                if (!string.IsNullOrEmpty(n)) return n;
            }
            catch { }
            return item.Id ?? "?";
        }

        public static string SkillLabel(ESkillId id)
        {
            if (id == ESkillId.WeaponTreatment) return T("skill_weapon");
            if (id == ESkillId.LightVests) return T("skill_light");
            return T("skill_heavy");
        }
    }
}
