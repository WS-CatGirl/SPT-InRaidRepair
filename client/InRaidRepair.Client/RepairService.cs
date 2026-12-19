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
        public List<RepairPartQuote> Parts = new List<RepairPartQuote>();
    }

    public sealed class RepairPartQuote
    {
        public Item Item;
        public RepairableComponent Repairable;
        public float DurabilityBefore;
        public float MaxBefore;
        public float DurabilityAfter;
        public float MaxAfter;
        public float Restored;
        public float MaxLoss;
        public double Price;
        public double KitCost;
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
            return item is Armor || item is Headwear || item is ArmorPlate || item is FaceCover;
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

        /// <summary>
        /// Armor and helmets are repaired as a set: the item itself plus every damaged RepairableComponent
        /// inside it (insert plates, attached face covers and other add-ons). A firearm is repaired on its own.
        /// </summary>
        public static List<RepairableComponent> GetRepairParts(Item item)
        {
            return CollectRepairComponents(item, true);
        }

        private static List<RepairableComponent> CollectRepairComponents(Item item, bool onlyDamaged)
        {
            var list = new List<RepairableComponent>();
            if (item == null || !IsSupportedItem(item)) return list;
            try
            {
                if (!(item is Weapon))
                {
                    try
                    {
                        foreach (var rc in item.GetItemComponentsInChildren<RepairableComponent>())
                        {
                            AddPart(list, rc, onlyDamaged);
                        }
                    }
                    catch { }
                }
                if (list.Count == 0 || item is Weapon)
                {
                    RepairableComponent direct;
                    if (item.TryGetItemComponent<RepairableComponent>(out direct)) AddPart(list, direct, onlyDamaged);
                }
            }
            catch { }
            return list;
        }

        private static void AddPart(List<RepairableComponent> list, RepairableComponent rc, bool onlyDamaged)
        {
            if (rc == null || rc.Item == null) return;
            foreach (var existing in list)
            {
                if (ReferenceEquals(existing, rc)) return;
                if (existing.Item != null && rc.Item != null && existing.Item.Id == rc.Item.Id) return;
            }
            if (onlyDamaged && rc.MaxDurability - rc.Durability <= 0.0001f) return;
            list.Add(rc);
        }

        public static void GetGroupDurability(Item item, out float durability, out float maximum)
        {
            durability = 0f;
            maximum = 0f;
            foreach (var rc in CollectRepairComponents(item, false))
            {
                durability += rc.Durability;
                maximum += rc.MaxDurability;
            }
        }

        /// <summary>Total missing durability of the parts that the chosen method/kit can repair.</summary>
        public static float GetMaxRepair(Item target, RepairMethod method, RepairKit kit)
        {
            float total = 0f;
            foreach (var rc in GetRepairParts(target))
            {
                if (method == RepairMethod.Kit && kit != null && !MatchesKit(kit, rc.Item)) continue;
                total += Mathf.Max(0f, rc.MaxDurability - rc.Durability);
            }
            return total;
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
            return GetRepairParts(item).Count > 0;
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
                    if (GetMaxRepair(target, RepairMethod.Kit, kit) > 0.001f) result.Add(kit);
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
            if (item == null || cfg == null || !IsSupportedItem(item))
            {
                q.ErrorKey = "unsupported";
                return q;
            }
            GetGroupDurability(item, out q.DurabilityBefore, out q.MaxBefore);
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

            var damaged = GetRepairParts(item);
            if (damaged.Count == 0)
            {
                q.ErrorKey = "full";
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
                if (!IsOwned(profile, kit))
                {
                    q.ErrorKey = "kit_reselect";
                    return q;
                }
            }
            var parts = new List<RepairableComponent>();
            float maxRepair = 0f;
            foreach (var candidate in damaged)
            {
                if (method == RepairMethod.Kit && !MatchesKit(kit, candidate.Item)) continue;
                parts.Add(candidate);
                maxRepair += Mathf.Max(0f, candidate.MaxDurability - candidate.Durability);
            }
            if (maxRepair <= 0.001f)
            {
                q.ErrorKey = method == RepairMethod.Kit ? "kit_reselect" : "full";
                return q;
            }
            float raw = Mathf.Clamp(q.RawRestore, 0f, maxRepair);
            q.RawRestore = raw;
            if (raw <= 0.0001f)
            {
                q.ErrorKey = "zero";
                return q;
            }

            double skillFactor = ComputeSkillFactor(profile != null ? profile.Skills : null, q.TargetSkill, cfg);
            q.SkillFactor = skillFactor;

            double lossRate = 0.0;
            if (method == RepairMethod.Free) lossRate = cfg.Durability.BaseMaxLossRate * cfg.Free.DurabilityLossMultiplier * skillFactor;
            else if (method == RepairMethod.Roubles) lossRate = cfg.Durability.BaseMaxLossRate * skillFactor;
            if (double.IsNaN(lossRate) || double.IsInfinity(lossRate) || lossRate < 0) lossRate = 0;
            double needPerPoint = cfg.Kit.ConsumptionPerDurability * skillFactor;
            if (double.IsNaN(needPerPoint) || double.IsInfinity(needPerPoint) || needPerPoint < 0) needPerPoint = 0;

            // A slider value is a budget of durability points shared by all damaged parts. Parts with
            // more missing durability receive proportionally more; the last one absorbs rounding.
            // Every part has its own template floor and loss calculation, so a plate can never fall
            // below its own floor because a larger armor was repaired at the same time.
            double unallocated = raw;
            double priceSum = 0.0;
            double kitCostSum = 0.0;
            float totalRestored = 0f;
            float totalMaxLoss = 0f;
            for (int i = 0; i < parts.Count; i++)
            {
                RepairableComponent rc = parts[i];
                double available = Math.Max(0.0, rc.MaxDurability - rc.Durability);
                double share = i == parts.Count - 1 ? Math.Max(0.0, unallocated) : raw * available / maxRepair;
                if (share > available) share = available;
                if (share > unallocated) share = Math.Max(0.0, unallocated);
                unallocated -= share;

                float originalMax = rc.MaxDurability;
                try
                {
                    int templateMax = rc.TemplateDurability;
                    if (templateMax > 0) originalMax = templateMax;
                }
                catch { }
                double floor = Math.Max(cfg.Durability.MinFloorPoints, originalMax * cfg.Durability.MinRemainingMaxRatio);
                if (floor > rc.MaxDurability) floor = rc.MaxDurability;
                if (floor < 0) floor = 0;
                double maxAllowedLoss = Math.Max(0.0, rc.MaxDurability - floor);
                double actualRestore;
                double loss;
                if (lossRate <= 0.0)
                {
                    actualRestore = share;
                    loss = 0.0;
                }
                else
                {
                    actualRestore = Math.Min(share, available / (1.0 + lossRate));
                    loss = actualRestore * lossRate;
                    if (loss > maxAllowedLoss)
                    {
                        loss = maxAllowedLoss;
                        actualRestore = Math.Min(share, Math.Max(0.0, available - loss));
                    }
                }
                if (actualRestore < 0) actualRestore = 0;
                if (loss < 0) loss = 0;
                float partMaxAfter = (float)(rc.MaxDurability - loss);
                if (partMaxAfter > rc.MaxDurability) partMaxAfter = rc.MaxDurability;
                if (partMaxAfter < 0) partMaxAfter = 0;
                float partDurabilityAfter = (float)Math.Min(rc.Durability + actualRestore, partMaxAfter);
                if (partDurabilityAfter < rc.Durability) partDurabilityAfter = rc.Durability;
                float partRestored = partDurabilityAfter - rc.Durability;
                if (partRestored <= 0.0001f) continue;

                var part = new RepairPartQuote
                {
                    Item = rc.Item,
                    Repairable = rc,
                    DurabilityBefore = rc.Durability,
                    MaxBefore = rc.MaxDurability,
                    DurabilityAfter = partDurabilityAfter,
                    MaxAfter = partMaxAfter,
                    Restored = partRestored,
                    MaxLoss = rc.MaxDurability - partMaxAfter
                };
                if (method == RepairMethod.Kit)
                {
                    double kc = partRestored * needPerPoint;
                    if (double.IsNaN(kc) || double.IsInfinity(kc) || kc < 0) kc = 0;
                    part.KitCost = kc;
                    kitCostSum += kc;
                }
                else if (method == RepairMethod.Roubles)
                {
                    double basePrice = 0;
                    try { basePrice = rc.Item != null && rc.Item.Template != null ? rc.Item.Template.CreditsPrice : 0; } catch { }
                    double price;
                    if (basePrice > 0)
                    {
                        // Spread each part's base value over its own original template durability.
                        price = basePrice / Math.Max(1.0, originalMax) * part.Restored * cfg.Roubles.PriceFactor * skillFactor;
                    }
                    else
                    {
                        price = part.Restored * cfg.Roubles.FallbackPricePerPoint * skillFactor;
                    }
                    if (double.IsNaN(price) || double.IsInfinity(price) || price < 0) price = 0;
                    part.Price = price;
                    priceSum += price;
                }
                q.Parts.Add(part);
                totalRestored += part.Restored;
                totalMaxLoss += part.MaxLoss;
            }
            q.Restored = totalRestored;
            q.MaxLoss = totalMaxLoss;
            q.MaxAfter = q.MaxBefore - q.MaxLoss;
            if (q.MaxAfter > q.MaxBefore) q.MaxAfter = q.MaxBefore;
            if (q.MaxAfter < 0) q.MaxAfter = 0;
            q.DurabilityAfter = q.DurabilityBefore + q.Restored;
            if (q.DurabilityAfter > q.MaxAfter) q.DurabilityAfter = q.MaxAfter;
            if (q.DurabilityAfter < q.DurabilityBefore) q.DurabilityAfter = q.DurabilityBefore;
            q.Restored = q.DurabilityAfter - q.DurabilityBefore;
            if (q.Restored <= 0.0001f)
            {
                q.ErrorKey = "zero";
                return q;
            }

            if (method == RepairMethod.Kit)
            {
                q.KitCost = kitCostSum;
                double resource = kit != null ? kit.Resource : 0;
                if (q.KitCost > resource + 0.0001)
                {
                    q.ErrorKey = "kit_insufficient";
                    return q;
                }
                q.KitResourceAfter = (float)Math.Max(0.0, resource - q.KitCost);
            }
            else if (method == RepairMethod.Roubles)
            {
                q.Price = Math.Ceiling(Math.Max(0.0, priceSum) - 1e-9);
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
            if (profile == null || cfg == null || kit == null)
            {
                return 0f;
            }
            float maxRepair = GetMaxRepair(target, RepairMethod.Kit, kit);
            if (maxRepair <= 0.001f) return 0f;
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
                if (!IsOwned(profile, kit)) return "kit_reselect";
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

            // Apply every part's durability/max durability, then refresh the affected item views.
            if (quote.Parts == null || quote.Parts.Count == 0) return "zero";
            foreach (var part in quote.Parts)
            {
                RepairableComponent rc = part.Repairable;
                if (rc == null || part.Item == null) return "unsupported";
                if (rc.MaxDurability < part.MaxAfter - 0.01f || rc.Durability < part.DurabilityBefore - 0.01f)
                {
                    return "kit_reselect";
                }
                rc.MaxDurability = part.MaxAfter;
                rc.Durability = part.DurabilityAfter;
                try { part.Item.UpdateAttributes(); } catch { }
                try { part.Item.RaiseRefreshEvent(true, false); } catch { }
            }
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

            Dbg(string.Format("Applied {0} on {1}: raw={2:0.0} restored={3:0.0} dur {4:0.0}->{5:0.0} max {6:0.0}->{7:0.0} price={8} kit={9:0.0} xp={10:0.0}/{11:0.0} parts={12}",
                method, item.Id, quote.RawRestore, quote.Restored, quote.DurabilityBefore, quote.DurabilityAfter,
                quote.MaxBefore, quote.MaxAfter, quote.Price, quote.KitCost, quote.TargetXp, quote.IntellectXp, quote.Parts.Count));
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
