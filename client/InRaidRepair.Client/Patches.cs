// SPDX-License-Identifier: MIT
// SPDX-FileCopyrightText: 2026 白丝小猫娘 <whitesocks_crs@outlook.com>

using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace InRaidRepair.Client
{
    /// <summary>
    /// Adds repair entries to the menu's own ContextInteractions object. The native menu rebuilds its
    /// buttons from this object whenever a redraw occurs; adding a button after Show() (the old approach)
    /// got the button destroyed on the first redraw, which is why the entry sometimes disappeared.
    /// DynamicContextInteraction is rendered by InteractionButtonsContainer after the normal interactions.
    /// </summary>
    internal static class RepairMenuInjector
    {
        internal static void Inject(ItemUiContext ui, ItemContext itemContext, ContextInteractions<EItemInfoButton> interactions)
        {
            try
            {
                var cfg = Plugin.ConfigManager != null ? Plugin.ConfigManager.Data : null;
                if (cfg == null || !cfg.General.Enable || !EFT.InGameStatus.InRaid) return;
                if (ui == null || itemContext == null || interactions == null) return;
                if (!(interactions is InventoryItemContextInteractions)) return;
                Item item = itemContext.Item;
                if (item == null) return;
                var profile = RepairService.GetProfile(ui);
                if (profile == null || !RepairService.CanOfferRepair(profile, item, cfg)) return;

                var dict = interactions._dynamicInteractions;
                if (dict == null) return;
                int before = dict.Count;
                TryAdd(dict, item, RepairMethod.Free, "sub_free", "irr_repair_free", cfg.Free.Enabled);
                TryAdd(dict, item, RepairMethod.Roubles, "sub_roubles", "irr_repair_roubles", cfg.Roubles.Enabled);
                TryAdd(dict, item, RepairMethod.Kit, "sub_kit", "irr_repair_kit", cfg.Kit.Enabled);
                if (dict.Count > before)
                    RepairService.Dbg("Dynamic repair entries injected for " + L.DisplayName(item) + " (+" + (dict.Count - before) + ")");
            }
            catch (Exception e)
            {
                Plugin.LogErrorThrottled("Inject menu interactions", e);
            }
        }

        private static void TryAdd(Dictionary<string, DynamicContextInteraction> dict, Item item, RepairMethod method,
            string localizationKey, string id, bool enabled)
        {
            if (!enabled) return;
            string label = L.T(localizationKey);
            if (string.IsNullOrEmpty(label) || dict.ContainsKey(label)) return;
            Item captured = item;
            Action callback = () =>
            {
                try
                {
                    RepairDialog.Open(captured, method);
                }
                catch (Exception e)
                {
                    Plugin.LogErrorThrottled("Menu repair click", e);
                }
            };
            dict.Add(label, new DynamicContextInteraction(id, label, callback, null));
        }
    }

    [HarmonyPatch(typeof(ItemUiContext), nameof(ItemUiContext.GetItemContextInteractions))]
    internal static class ItemUiContext_GetItemContextInteractions_Patch
    {
        private static void Postfix(ItemUiContext __instance, ItemContext itemContext, ContextInteractions<EItemInfoButton> __result)
        {
            RepairMenuInjector.Inject(__instance, itemContext, __result);
        }
    }

    /// <summary>Resolves the item view actually under the cursor when a repair kit is dropped.</summary>
    internal static class RepairDragTargeting
    {
        private static readonly List<RaycastResult> Hits = new List<RaycastResult>();

        internal static ItemView Resolve(PointerEventData eventData, RepairKit kit, Profile profile, ConfigData cfg)
        {
            if (eventData == null || kit == null || profile == null || cfg == null) return null;
            var candidates = new List<ItemView>();

            // OnEndDrag is also invoked from Update()/OnApplicationFocus() with a stored event. In those
            // paths pointerEnter can be null or point at a stale object, so also inspect the raycasts.
            AddView(candidates, eventData.pointerEnter);
            AddView(candidates, eventData.pointerCurrentRaycast.gameObject);
            var es = EventSystem.current;
            if (es != null)
            {
                RaycastAt(es, eventData.position, candidates);
                Vector3 mouse = Input.mousePosition;
                if ((mouse.x - eventData.position.x) * (mouse.x - eventData.position.x) +
                    (mouse.y - eventData.position.y) * (mouse.y - eventData.position.y) > 0.25f)
                {
                    RaycastAt(es, new Vector2(mouse.x, mouse.y), candidates);
                }
            }

            ItemView firstUsable = null;
            for (int i = 0; i < candidates.Count; i++)
            {
                ItemView view = candidates[i];
                if (view == null || view.ItemContext == null) continue;
                Item target = view.ItemContext.Item;
                if (target == null || ReferenceEquals(target, kit) || target is RepairKit) continue;
                if (firstUsable == null) firstUsable = view;
                if (!RepairService.CanOfferRepair(profile, target, cfg)) continue;
                if (!RepairService.MatchesKit(kit, target)) continue;
                return view;
            }
            return firstUsable;
        }

        private static void RaycastAt(EventSystem es, Vector2 position, List<ItemView> candidates)
        {
            if (position.x < 0f || position.y < 0f || position.x > Screen.width || position.y > Screen.height) return;
            Hits.Clear();
            var pointer = new PointerEventData(es) { position = position };
            es.RaycastAll(pointer, Hits);
            for (int i = 0; i < Hits.Count; i++)
            {
                RaycastResult hit = Hits[i];
                AddView(candidates, hit.gameObject);
            }
        }

        private static void AddView(List<ItemView> candidates, GameObject go)
        {
            if (go == null) return;
            ItemView view = go.GetComponentInParent<ItemView>();
            if (view == null || !view.isActiveAndEnabled) return;
            if (view.ItemContext == null || view.ItemContext.Item == null) return;
            if (candidates.Contains(view)) return;
            candidates.Add(view);
        }
    }

    [HarmonyPatch(typeof(ItemView), nameof(ItemView.ProcessItem))]
    internal static class ItemView_ProcessItem_KitPatch
    {
        private static bool Prefix(DragItemContext dragItemContext, PointerEventData eventData)
        {
            try
            {
                var cfg = Plugin.ConfigManager != null ? Plugin.ConfigManager.Data : null;
                if (cfg == null || !cfg.General.Enable || !cfg.Kit.Enabled || !EFT.InGameStatus.InRaid) return true;
                if (dragItemContext == null || eventData == null) return true;
                var kit = dragItemContext.Item as RepairKit;
                if (kit == null) return true;

                var ui = ItemUiContext.Instance;
                if (ui == null) return true;
                var profile = RepairService.GetProfile(ui);
                if (profile == null) return true;
                if (!RepairService.IsOwned(profile, kit)) return true;

                ItemView targetView = RepairDragTargeting.Resolve(eventData, kit, profile, cfg);
                if (targetView == null) return true;
                Item target = targetView.ItemContext.Item;
                if (target == null) return true;
                if (!RepairService.CanOfferRepair(profile, target, cfg)) return true;
                if (!RepairService.MatchesKit(kit, target)) return true;

                RepairableComponent rc;
                if (!RepairService.TryGetRepairable(target, out rc)) return true;
                float maxRepair = Mathf.Max(0f, rc.MaxDurability - rc.Durability);
                var quote = RepairService.ComputeQuote(target, RepairMethod.Kit, maxRepair, kit, profile, cfg);
                if (quote.CanApply)
                {
                    // Dragging a kit onto a compatible item repairs it immediately and completely by default.
                    dragItemContext.DragCancelled();
                    RepairQuote applied;
                    string err = RepairService.ApplyQuote(target, RepairMethod.Kit, maxRepair, kit, profile, cfg, out applied);
                    if (err == null)
                    {
                        RepairDialog.Toast(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                            L.T("toast_kit"), L.DisplayName(target), applied.Restored, applied.KitCost));
                    }
                    else
                    {
                        RepairDialog.Toast(string.Format(L.T("reason_apply_failed"),
                            RepairDialog.ReasonText(err, applied, cfg)));
                    }
                    RepairService.Dbg("Drag full repair attempted for " + L.DisplayName(target) + ", err=" + (err ?? "ok"));
                    return false;
                }
                if (quote.ErrorKey == "kit_insufficient")
                {
                    dragItemContext.DragCancelled();
                    float affordable = RepairService.GetMaxAffordableRaw(profile, target, kit, cfg);
                    if (affordable > 0.05f)
                    {
                        // Not enough points for a full repair: open the slider capped at the affordable amount.
                        RepairDialog.Open(target, RepairMethod.Kit, kit, affordable);
                    }
                    else
                    {
                        RepairDialog.Toast(RepairDialog.ReasonText("kit_insufficient", quote, cfg));
                    }
                    RepairService.Dbg("Drag kit insufficient for " + L.DisplayName(target) + ", affordable=" + affordable);
                    return false;
                }
                return true;
            }
            catch (Exception e)
            {
                Plugin.LogErrorThrottled("ProcessItem prefix", e);
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(ItemView), "CanInteract", new[] { typeof(DragItemContext) })]
    internal static class ItemView_CanInteract_KitPatch
    {
        private static void Postfix(ItemView __instance, DragItemContext dragItemContext, ref bool __result)
        {
            if (__result) return;
            try
            {
                var cfg = Plugin.ConfigManager != null ? Plugin.ConfigManager.Data : null;
                if (cfg == null || !cfg.General.Enable || !cfg.Kit.Enabled || !EFT.InGameStatus.InRaid) return;
                if (__instance == null || dragItemContext == null) return;
                var kit = dragItemContext.Item as RepairKit;
                if (kit == null) return;
                var target = __instance.Item;
                if (target == null) return;
                var ui = ItemUiContext.Instance;
                if (ui == null) return;
                var profile = RepairService.GetProfile(ui);
                if (profile == null) return;
                if (!RepairService.IsOwned(profile, kit)) return;
                if (!RepairService.CanOfferRepair(profile, target, cfg)) return;
                if (RepairService.MatchesKit(kit, target)) __result = true;
            }
            catch (Exception e)
            {
                Plugin.LogErrorThrottled("CanInteract postfix", e);
            }
        }
    }
}
