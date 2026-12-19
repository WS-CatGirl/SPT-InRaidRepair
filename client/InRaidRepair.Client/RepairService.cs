// SPDX-License-Identifier: MIT
// SPDX-FileCopyrightText: 2026 白丝小猫娘 <whitesocks_crs@outlook.com>

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using UnityEngine;

namespace InRaidRepair.Client
{
    public enum RepairMethod
    {
        Free = 0,
        Roubles = 1,
        Kit = 2
    }

    public sealed class RepairQuote
    {
        public Item Item;
        public RepairMethod Method;
        public float RawRestore;
        public float Restored;
        public float DurabilityBefore;
        public float MaxBefore;
        public float DurabilityAfter;
        public float MaxAfter;
        public float MaxLoss;
        public double Price;
        public double KitCost;
        public double BaseXp;
        public double TargetXp;
        public double IntellectXp;
        public double SkillFactor = 1.0;
        public ESkillId TargetSkill = ESkillId.WeaponTreatment;
        public string KitId;
        public string KitName;
        public float KitResourceBefore;
        public float KitResourceAfter;
        public long TotalMoney;
        public float FreeCooldownRemaining;
        public int FreeUsesLeft;
        public bool XpWasCapped;
        public string ErrorKey;
        public bool CanApply { get { return string.IsNullOrEmpty(ErrorKey); } }
    }

    /// <summary>
    /// Single source of truth for all repair rules. Both the live preview and the final settlement call
    /// ComputeQuote, so what the player sees is exactly what is applied.
    /// </summary>
    public static class RepairService
    {
        private static readonly Dictionary<string, float> FreeReadyAt = new Dictionary<string, float>();
        private static readonly Dictionary<string, float> XpByItem = new Dictionary<string, float>();
        private static int _freeTotal;
        private static float _xpTotal;
        private static FieldInfo _profileField;

        public static void ResetRaidState()
        {
            FreeReadyAt.Clear();
            XpByItem.Clear();
            _freeTotal = 0;
            _xpTotal = 0f;
        }

        /// <summary>Item references in the game are rebuilt on raid transitions; a new raid must start clean.</summary>
        public static void ResetStateForTests()
        {
            ResetRaidState();
        }

        public static void Dbg(string message)
        {
            try
            {
                if (Plugin.ConfigManager != null && Plugin.ConfigManager.Data.General.DebugLog)
                {
                    Plugin.Log?.LogInfo("[Repair] " + message);
                }
            }
            catch { }
        }

        // ------------------------------------------------------------------ profile / ownership

        public static Profile GetProfile(ItemUiContext ui)
        {
            if (ui == null) return null;
            try
            {
                if (_profileField == null)
                {
                    _profileField = typeof(ItemUiContext).GetField("_profile",
                        BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                }
                return _profileField != null ? _profileField.GetValue(ui) as Profile : null;
            }
            catch (Exception e)
            {
                Dbg("GetProfile failed: " + e.Message);
                return null;
            }
        }

        public static IEnumerable<Item> GetCarriedItems(Profile profile)
        {
            if (profile == null || profile.Inventory == null || profile.Inventory.Equipment == null)
            {
                return Enumerable.Empty<Item>();
            }
            try { return profile.Inventory.Equipment.GetAllItems(); }
            catch { return Enumerable.Empty<Item>(); }
        }

        public static IEnumerable<Item> GetStashItems(Profile profile)
        {
            if (profile == null || profile.Inventory == null || profile.Inventory.Stash == null)
            {
                return Enumerable.Empty<Item>();
            }
            try { return profile.Inventory.Stash.GetAllItems(); }
            catch { return Enumerable.Empty<Item>(); }
        }

        public static bool IsOwned(Profile profile, Item item)
        {
            if (profile == null || item == null) return false;
            try
            {
                foreach (var owned in GetCarriedItems(profile))
                {
                    if (ReferenceEquals(owned, item)) return true;
                    if (owned != null && owned.Id == item.Id) return true;
                }
            }
            catch { }
            return false;
        }

        // ------------------------------------------------------------------ item classification

        public static bool IsArmorLike(Item item)
        {
            return item is Armor || item is Headwear || item is ArmorPlate;
        }

        public static bool IsSupportedItem(Item item)
        {
            return item is Weapon || IsArmorLike(item);
        }

        public static bool TryGetRepairable(Item item, out RepairableComponent repairable)
        {
            repairable = null;
            if (item == null || !IsSupportedItem(item)) return false;
            try
            {
                if (item.TryGetItemComponent<RepairableComponent>(out repairable) && repairable != null) return true;
            }
            catch { }
            repairable = null;
            return false;
        }

        /// <summary>Weapons use Weapon Treatment; body armor/helmets/plates use Light or Heavy Vests by armor type.</summary>
        public static ESkillId TargetSkill(Item item)
        {
            if (item is Weapon) return ESkillId.WeaponTreatment;
            if (IsArmorLike(item))
            {
                try
                {
                    if (item is ArmoredEquipment armored && armored.Armor != null)
                    {
                        if (armored.Armor.ArmorType == EArmorType.Light) return ESkillId.LightVests;
                        return ESkillId.HeavyVests;
                    }
                    var armor = item.GetItemComponent<ArmorComponent>();
                    if (armor != null && armor.ArmorType == EArmorType.Light) return ESkillId.LightVests;
                }
                catch { }
                return ESkillId.HeavyVests;
            }
            return ESkillId.WeaponTreatment;
        }

        public static bool MatchesKit(RepairKit kit, Item target)
        {
            if (kit == null || target == null) return false;
            try
            {
                var types = kit.RepairStrategyTypes;
                if (types == null) return false;
                if (!kit.CanRepair(target)) return false;
                if (target is Weapon)
                {
                    return types.Contains(ERepairStrategyType.Firearms);
                }
                if (IsArmorLike(target))
                {
                    return types.Contains(ERepairStrategyType.Armor);
                }
                return false;
            }
            catch { return false; }
        }

        public static bool AnyMethodEnabled(ConfigData cfg)
        {
            if (cfg == null || !cfg.General.Enable) return false;
            return cfg.Free.Enabled || cfg.Roubles.Enabled || cfg.Kit.Enabled;
        }

        public static bool CanOfferRepair(Profile profile, Item item, ConfigData cfg)
        {
            if (cfg == null || !AnyMethodEnabled(cfg)) return false;
            if (!IsOwned(profile, item)) return false;
            RepairableComponent rc;
            if (!TryGetRepairable(item, out rc)) return false;
            return rc.MaxDurability - rc.Durability > 0.001f;
        }

        public static List<RepairKit> GetCompatibleKits(Profile profile, Item target, ConfigData cfg)
        {
            var result = new List<RepairKit>();
            if (cfg == null || !cfg.Kit.Enabled || target == null || profile == null) return result;
            try
            {
                foreach (var item in GetCarriedItems(profile))
                {
                    var kit = item as RepairKit;
                    if (kit == null) continue;
                    if (kit.Resource <= 0.001f) continue;
                    if (MatchesKit(kit, target)) result.Add(kit);
                }
            }
            catch { }
            result.Sort((a, b) => b.Resource.CompareTo(a.Resource));
            return result;
        }

        public static RepairMethod FirstEnabledMethod(ConfigData cfg)
        {
            if (cfg.Free.Enabled) return RepairMethod.Free;
            if (cfg.Roubles.Enabled) return RepairMethod.Roubles;
            return RepairMethod.Kit;
        }

        // ------------------------------------------------------------------ skill factor

        public static double ComputeSkillFactor(SkillManager skills, ESkillId targetSkill, ConfigData cfg)
        {
            double relevant = 0;
            double intellect = 0;
            try
            {
                if (skills != null)
                {
                    var skill = skills.GetSkill(targetSkill);
                    if (skill != null) relevant = skill.Level;
                    var intSkill = skills.GetSkill(ESkillId.Intellect);
                    if (intSkill != null) intellect = intSkill.Level;
                }
            }
            catch { }
            double reduction = relevant * cfg.Durability.SkillReductionPerLevel
                               + intellect * cfg.Durability.IntellectReductionPerLevel;
            double cap = Math.Min(Math.Max(cfg.Durability.MaxSkillReduction, 0.0), 0.95);
            if (double.IsNaN(reduction) || reduction < 0) reduction = 0;
            if (reduction > cap) reduction = cap;
            return 1.0 - reduction;
        }

        // ------------------------------------------------------------------ money

        private sealed class MoneyStack
        {
            public Money Item;
            public int Count;
            public bool Carried;
        }

        private static List<MoneyStack> CollectMoney(Profile profile)
        {
            var stacks = new List<MoneyStack>();
            try
            {
                foreach (var item in GetCarriedItems(profile))
                {
                    var money = item as Money;
                    if (money != null && IsRouble(money) && money.StackObjectsCount > 0)
                    {
                        stacks.Add(new MoneyStack { Item = money, Count = money.StackObjectsCount, Carried = true });
                    }
                }
                foreach (var item in GetStashItems(profile))
                {
                    var money = item as Money;
                    if (money != null && IsRouble(money) && money.StackObjectsCount > 0)
                    {
                        stacks.Add(new MoneyStack { Item = money, Count = money.StackObjectsCount, Carried = false });
                    }
                }
            }
            catch { }
            return stacks;
        }

        /// <summary>
        /// Dollars, euros and GP also use the Money item class. Only RUB stacks may pay rouble prices.
        /// </summary>
        private static bool IsRouble(Money money)
        {
            try
            {
                var template = money != null ? money.Template as MoneyTemplate : null;
                return template != null && template.type == ECurrencyType.RUB;
            }
            catch
            {
                return false;
            }
        }

        public static long GetMoneyTotal(Profile profile)
        {
            long total = 0;
            foreach (var s in CollectMoney(profile))
            {
                total += s.Count;
            }
            return total;
        }

        /// <summary>Spend carried physical roubles first, then the stash, splitting stacks/bills as needed.</summary>
        private static bool TrySpendMoney(Profile profile, long amount)
        {
            if (amount <= 0) return true;
            var stacks = CollectMoney(profile);
            long available = 0;
            foreach (var s in stacks) available += s.Count;
            if (available < amount) return false;

            long remaining = amount;
            // Stable sort: all carried stacks first, then stash stacks.
            var ordered = stacks.OrderBy(s => s.Carried ? 0 : 1).ToList();
            foreach (var s in ordered)
            {
                if (remaining <= 0) break;
                int take = (int)Math.Min(remaining, s.Count);
                if (take <= 0) continue;
                try
                {
                    s.Item.StackObjectsCount -= take;
                    if (s.Item.StackObjectsCount <= 0)
                    {
                        bool removed = false;
                        try
                        {
                            if (s.Item.Parent != null)
                            {
                                s.Item.Parent.Remove(s.Item, false);
                                removed = true;
                            }
                        }
                        catch { }
                        if (!removed)
                        {
                            s.Item.StackObjectsCount = 0;
                            try { s.Item.RaiseRefreshEvent(true, false); } catch { }
                        }
                    }
                    else
                    {
                        try { s.Item.RaiseRefreshEvent(true, false); } catch { }
                    }
                    remaining -= take;
                }
                catch (Exception e)
                {
                    Dbg("Money deduction error: " + e.Message);
                }
            }
            return remaining <= 0;
        }

        // ------------------------------------------------------------------ quote

        public static RepairQuote ComputeQuote(Item item, RepairMethod method, float rawRestore, RepairKit kit,
            Profile profile, ConfigData cfg)
        {
            var q = new RepairQuote
            {
                Item = item,
                Method = method,
                RawRestore = Math.Max(0f, rawRestore),
                TargetSkill = TargetSkill(item)
            };
            if (item == null || cfg == null)
            {
                q.ErrorKey = "unsupported";
                return q;
            }
            RepairableComponent rc;
            if (!TryGetRepairable(item, out rc))
            {
                q.ErrorKey = "unsupported";
                return q;
            }
            q.DurabilityBefore = rc.Durability;
            q.MaxBefore = rc.MaxDurability;
            if (q.MaxBefore <= 0.001f)
            {
                q.ErrorKey = "unsupported";
                return q;
            }
            if (!cfg.General.Enable)
            {
                q.ErrorKey = "disabled";
                return q;
            }
            if (method == RepairMethod.Free && !cfg.Free.Enabled) { q.ErrorKey = "free_disabled"; return q; }
            if (method == RepairMethod.Roubles && !cfg.Roubles.Enabled) { q.ErrorKey = "roubles_disabled"; return q; }
            if (method == RepairMethod.Kit && !cfg.Kit.Enabled) { q.ErrorKey = "kit_disabled"; return q; }

            float maxRepair = Math.Max(0f, rc.MaxDurability - rc.Durability);
            if (maxRepair <= 0.001f)
            {
                q.ErrorKey = "full";
                return q;
            }
            float raw = Mathf.Clamp(q.RawRestore, 0f, maxRepair);
            q.RawRestore = raw;
            if (raw <= 0.0001f)
            {
                q.ErrorKey = "zero";
                return q;
            }

            if (method == RepairMethod.Kit)
            {
                if (kit == null)
                {
                    q.ErrorKey = "no_kit";
                    return q;
                }
                q.KitId = kit.Id;
                q.KitName = L.DisplayName(kit);
                q.KitResourceBefore = kit.Resource;
                if (!IsOwned(profile, kit) || !MatchesKit(kit, item))
                {
                    q.ErrorKey = "kit_reselect";
                    return q;
                }
            }

            double skillFactor = ComputeSkillFactor(profile != null ? profile.Skills : null, q.TargetSkill, cfg);
            q.SkillFactor = skillFactor;

            double lossRate = 0.0;
            if (method == RepairMethod.Free) lossRate = cfg.Durability.BaseMaxLossRate * cfg.Free.DurabilityLossMultiplier * skillFactor;
            else if (method == RepairMethod.Roubles) lossRate = cfg.Durability.BaseMaxLossRate * skillFactor;
            if (double.IsNaN(lossRate) || double.IsInfinity(lossRate) || lossRate < 0) lossRate = 0;

            // Floor protects the ORIGINAL template max durability, not the already-reduced current max.
            // Otherwise every repair would lower the floor again and the protection could never hold.
            float originalMax = q.MaxBefore;
            try
            {
                int templateMax = rc.TemplateDurability;
                if (templateMax > 0) originalMax = templateMax;
            }
            catch { }
            double floor = Math.Max(cfg.Durability.MinFloorPoints, originalMax * cfg.Durability.MinRemainingMaxRatio);
            if (floor > q.MaxBefore) floor = q.MaxBefore;
            if (floor < 0) floor = 0;
            double maxAllowedLoss = Math.Max(0.0, q.MaxBefore - floor);
            double actualRestore;
            double loss;
            if (lossRate <= 0.0)
            {
                actualRestore = raw;
                loss = 0.0;
            }
            else
            {
                // The loss is charged on the durability actually restored (A), not on a fixed or
                // nominal figure. At equilibrium with the new max: A = R = (M0 - D0) - k*A,
                // so A = maxRepair / (1 + k). A requested value beyond that ends exactly at the
                // new max and therefore restores the same A (a plateau).
                actualRestore = Math.Min(raw, maxRepair / (1.0 + lossRate));
                loss = actualRestore * lossRate;
                if (loss > maxAllowedLoss)
                {
                    // The durability floor caps the loss. The item cannot end above its new max,
                    // so restrict the restored amount to what fits under the floored maximum.
                    loss = maxAllowedLoss;
                    actualRestore = Math.Min(raw, Math.Max(0.0, maxRepair - loss));
                }
            }
            if (actualRestore < 0) actualRestore = 0;
            if (loss < 0) loss = 0;
            q.MaxAfter = (float)(q.MaxBefore - loss);
            if (q.MaxAfter > q.MaxBefore) q.MaxAfter = q.MaxBefore;
            if (q.MaxAfter < 0) q.MaxAfter = 0;
            q.DurabilityAfter = (float)Math.Min(q.DurabilityBefore + actualRestore, q.MaxAfter);
            if (q.DurabilityAfter < q.DurabilityBefore) q.DurabilityAfter = q.DurabilityBefore;
            q.Restored = q.DurabilityAfter - q.DurabilityBefore;
            q.MaxLoss = q.MaxBefore - q.MaxAfter;
            if (q.Restored <= 0.0001f)
            {
                q.ErrorKey = "zero";
                return q;
            }

            if (method == RepairMethod.Kit)
            {
                double needPerPoint = cfg.Kit.ConsumptionPerDurability * skillFactor;
                q.KitCost = q.Restored * needPerPoint;
                if (double.IsNaN(q.KitCost) || q.KitCost < 0) q.KitCost = 0;
                double resource = kit != null ? kit.Resource : 0f;
                if (q.KitCost > resource + 0.0001)
                {
                    q.ErrorKey = "kit_insufficient";
                    return q;
                }
                q.KitResourceAfter = (float)Math.Max(0.0, resource - q.KitCost);
            }
            else if (method == RepairMethod.Roubles)
            {
                double basePrice = 0;
                try { basePrice = item.Template != null ? item.Template.CreditsPrice : 0; } catch { }
                double price;
                if (basePrice > 0)
                {
                    // Spread the item's base value over its original template durability, not the
                    // already-degraded current max, so a worn item is not charged a higher rate.
                    price = basePrice / Math.Max(1.0, originalMax) * q.Restored * cfg.Roubles.PriceFactor * skillFactor;
                }
                else
                {
                    price = q.Restored * cfg.Roubles.FallbackPricePerPoint * skillFactor;
                }
                if (double.IsNaN(price) || double.IsInfinity(price) || price < 0) price = 0;
                q.Price = Math.Ceiling(Math.Max(0.0, price) - 1e-9);
                q.TotalMoney = GetMoneyTotal(profile);
                if (q.TotalMoney < (long)q.Price)
                {
                    q.ErrorKey = "money_insufficient";
                    return q;
                }
            }

            if (method != RepairMethod.Free && cfg.Xp.Enabled && cfg.Xp.PerDurability > 0)
            {
                double baseXp = q.Restored * cfg.Xp.PerDurability;
                double uncapped = baseXp;
                float usedByItem = 0;
                if (item.Id != null) XpByItem.TryGetValue(item.Id, out usedByItem);
                double itemRemain = Math.Max(0.0, cfg.Xp.PerItemPerRaidCap - usedByItem);
                double raidRemain = Math.Max(0.0, cfg.Xp.PerRaidCap - _xpTotal);
                baseXp = Math.Min(baseXp, Math.Min(itemRemain, raidRemain));
                if (baseXp < 0 || double.IsNaN(baseXp)) baseXp = 0;
                q.BaseXp = baseXp;
                q.TargetXp = baseXp;
                q.IntellectXp = baseXp * Math.Max(0.0, cfg.Xp.IntellectShare);
                q.XpWasCapped = baseXp + 1e-6 < uncapped;
            }

            if (method == RepairMethod.Free)
            {
                float ready;
                if (item.Id != null && FreeReadyAt.TryGetValue(item.Id, out ready))
                {
                    q.FreeCooldownRemaining = Math.Max(0f, ready - Time.time);
                }
                q.FreeUsesLeft = Math.Max(0, cfg.Free.MaxPerRaid - _freeTotal);
                if (q.FreeCooldownRemaining > 0.01f)
                {
                    q.ErrorKey = "cooldown";
                    return q;
                }
                if (_freeTotal >= cfg.Free.MaxPerRaid)
                {
                    q.ErrorKey = "limit";
                    return q;
                }
            }

            return q;
        }

        public static float GetMaxAffordableRaw(Profile profile, Item target, RepairKit kit, ConfigData cfg)
        {
            RepairableComponent rc;
            if (profile == null || cfg == null || kit == null || !TryGetRepairable(target, out rc) || !MatchesKit(kit, target))
            {
                return 0f;
            }
            float maxRepair = Math.Max(0f, rc.MaxDurability - rc.Durability);
            double factor = cfg.Kit.ConsumptionPerDurability
                            * ComputeSkillFactor(profile.Skills, TargetSkill(target), cfg);
            if (factor <= 1e-9) return maxRepair;
            double resource = kit.Resource;
            if (resource <= 0.0001) return 0f;
            double affordable = Math.Min(maxRepair, resource / factor - 0.001);
            if (affordable <= 0.05) return 0f;
            return Mathf.Min(maxRepair, Mathf.Floor((float)affordable * 10f) / 10f);
        }

        // ------------------------------------------------------------------ settlement

        /// <summary>Returns null on success, otherwise an error key. Quote is always populated for the UI.</summary>
        public static string ApplyQuote(Item item, RepairMethod method, float rawRestore, RepairKit kit,
            Profile profile, ConfigData cfg, out RepairQuote quote)
        {
            quote = ComputeQuote(item, method, rawRestore, kit, profile, cfg);
            if (!quote.CanApply) return quote.ErrorKey;
            if (profile == null || !IsOwned(profile, item)) return "unsupported";
            if (quote.Restored <= 0.0001f || quote.DurabilityAfter < quote.DurabilityBefore - 0.0001f)
            {
                return "zero";
            }

            // Re-validate the kit immediately before changing anything.
            RepairKitComponent kitComponent = null;
            if (method == RepairMethod.Kit)
            {
                if (kit == null || kit.Id != quote.KitId) return "kit_reselect";
                if (!IsOwned(profile, kit) || !MatchesKit(kit, item)) return "kit_reselect";
                if (quote.KitCost > kit.Resource + 0.001) return "kit_insufficient";
                kitComponent = kit.RepairKitComponent;
                if (kitComponent == null) return "kit_reselect";
            }

            // Deduct money first. If the total check passed, this cannot run out midway.
            if (method == RepairMethod.Roubles && quote.Price > 0)
            {
                if (!TrySpendMoney(profile, (long)quote.Price))
                {
                    return "money_insufficient";
                }
            }

            // Deduct kit resource.
            if (kitComponent != null)
            {
                kitComponent.Resource = quote.KitResourceAfter;
            }

            // Apply durability and max durability atomically in the model, then refresh views.
            RepairableComponent rc;
            if (!TryGetRepairable(item, out rc))
            {
                return "unsupported";
            }
            rc.MaxDurability = quote.MaxAfter;
            rc.Durability = quote.DurabilityAfter;
            try { item.UpdateAttributes(); } catch { }
            try { item.RaiseRefreshEvent(true, false); } catch { }
            if (method == RepairMethod.Kit && kit != null)
            {
                try { kit.RaiseRefreshEvent(true, false); } catch { }
            }

            if (method == RepairMethod.Free)
            {
                _freeTotal++;
                if (item.Id != null)
                {
                    FreeReadyAt[item.Id] = Time.time + (float)cfg.Free.CooldownSeconds;
                }
            }
            else
            {
                if (quote.TargetXp > 0)
                {
                    AwardSkill(profile, quote.TargetSkill, quote.TargetXp);
                    if (item.Id != null)
                    {
                        float used;
                        XpByItem.TryGetValue(item.Id, out used);
                        XpByItem[item.Id] = used + (float)quote.TargetXp;
                    }
                    _xpTotal += (float)quote.TargetXp;
                }
                if (quote.IntellectXp > 0)
                {
                    AwardSkill(profile, ESkillId.Intellect, quote.IntellectXp);
                }
            }

            Dbg(string.Format("Applied {0} on {1}: raw={2:0.0} restored={3:0.0} dur {4:0.0}->{5:0.0} max {6:0.0}->{7:0.0} price={8} kit={9:0.0} xp={10:0.0}/{11:0.0}",
                method, item.Id, quote.RawRestore, quote.Restored, quote.DurabilityBefore, quote.DurabilityAfter,
                quote.MaxBefore, quote.MaxAfter, quote.Price, quote.KitCost, quote.TargetXp, quote.IntellectXp));
            return null;
        }

        private static void AwardSkill(Profile profile, ESkillId id, double amount)
        {
            if (profile == null || profile.Skills == null || amount <= 0) return;
            try
            {
                var skill = profile.Skills.GetSkill(id);
                if (skill != null)
                {
                    // Reuses the game's own OnTrigger pipeline: Skill.Progress.Complete + effectiveness/bonus + BaseSkill.OnTrigger.
                    skill.OnTrigger(profile.Skills.SkillProgress, (float)amount);
                }
            }
            catch (Exception e)
            {
                Dbg("AwardSkill " + id + " failed: " + e.Message);
            }
        }
    }
}
