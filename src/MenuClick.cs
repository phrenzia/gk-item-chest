using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace GKItemChest
{
    /// <summary>
    /// Click an ingredient in a crafting, cooking or building menu to get it. A click tops you up to what the recipe needs;
    /// when you already have enough it adds that much again. Big items (logs, stone) go to the area's stockpile.
    /// </summary>
    [HarmonyPatch]
    static class MenuClick
    {
        static readonly AccessTools.FieldRef<CraftItemGUI, BaseItemCellGUI[]> Cells = AccessTools.FieldRefAccess<CraftItemGUI, BaseItemCellGUI[]>("_ingredients");
        static int _frame = -1;
        static bool _handled;

        static bool LeftClick => Plugin.CfgMenuClick.Value && !BaseGUI.for_gamepad && UICamera.currentTouchID == -1;

        /// <summary>The game listens on one part of the cell only; big icons use another part.</summary>
        [HarmonyPatch(typeof(CraftItemGUI), nameof(CraftItemGUI.Draw)), HarmonyPostfix]
        static void Listen(CraftItemGUI __instance)
        {
            var cells = Cells(__instance);
            if (cells == null) return;
            for (int i = 0; i < cells.Length; i++)
            {
                int index = i;
                foreach (var t in cells[i].GetComponentsInChildren<UIEventTrigger>(true))
                    t.onPress.Add(new EventDelegate(() => { Press(__instance, index); }));
            }
        }

        [HarmonyPatch(typeof(CraftItemGUI), "OnIngredientPressed"), HarmonyPrefix]
        static bool Pressed(CraftItemGUI __instance, int ingredient_index) => !Press(__instance, ingredient_index);

        /// <summary>A click on an ingredient never starts the recipe itself.</summary>
        [HarmonyPatch(typeof(CraftItemGUI), nameof(CraftItemGUI.OnItemAction)), HarmonyPrefix]
        static bool RowClick(CraftItemGUI __instance)
        {
            if (!LeftClick) return true;
            var over = UICamera.hoveredObject;
            var cells = Cells(__instance);
            return over == null || cells == null || !cells.Any(c => c != null && c.item != null && c.gameObject.activeInHierarchy && over.transform.IsChildOf(c.transform));
        }

        /// <summary>True when the click was used up here; false leaves it to the game.</summary>
        static bool Press(CraftItemGUI row, int index)
        {
            if (!LeftClick) return false;
            if (_frame == Time.frameCount) return _handled; // one click can reach us twice
            _frame = Time.frameCount;
            _handled = false;
            try { _handled = Take(row, index); }
            catch (Exception e) { Plugin.Log.LogWarning("menu click: " + e); }
            return _handled;
        }

        static bool Take(CraftItemGUI row, int index)
        {
            var cells = Cells(row);
            if (cells == null || index >= cells.Length || row.current_craft == null) return false;
            var cell = cells[index];
            var need = cell.item;
            if (need == null || need.IsEmpty() || need.value <= 0 || !cell.gameObject.activeInHierarchy) return false;

            // recipes can name a family ("onion"): take the variant the cell shows
            string id = cell.item_id;
            var def = GameBalance.me.GetDataOrNull<ItemDefinition>(id);
            if (def == null)
            {
                var variants = GameBalance.me.GetItemsOfBaseName(id);
                if (variants != null && variants.Count > 0) def = GameBalance.me.GetDataOrNull<ItemDefinition>(id = variants[0]);
            }
            var player = MainGame.me.player;
            if (!Catalog.Usable(def)) { Plugin.Instance.Toast("This one can't be added from here"); return true; }

            var stock = GlobalCraftControlGUI.is_global_control_active ? GUIElements.me.craft.multi_inventory : player.GetMultiInventoryForInteraction();
            if (!def.is_big && !stock.all.Any(i => i != null && i.data == player.data))
            {
                Plugin.Instance.Toast("Your bag doesn't count here: you're too far from this station");
                return true;
            }

            bool family = need.is_multiquality && !row.current_craft.IsMultiqualityOutput() && need.multiquality_items.Count > 1;
            int have = family ? need.multiquality_items.Sum(q => stock.GetTotalCount(q)) : stock.GetTotalCount(id);
            int total = cells.Where(c => c != null && c.item != null && c.gameObject.activeSelf && c.item_id == cell.item_id).Sum(c => c.item.value);
            bool enough = have >= total;
            // the opened view of a starred dish: with enough in stock the click still opens the game's own picker
            if (enough && row.full_detailed_view && row.current_craft.IsMultiqualityOutput()) return false;
            int want = enough ? need.value : total - have;

            string name = def.GetItemName(true);
            int got = def.is_big ? ToStockpile(row, id, want) : Plugin.Instance.AddToBag(id, def, want);
            if (got > 0) { try { Sounds.PlaySound("gui_item_pickup"); } catch { } Refresh(row); }
            string where = def.is_big ? " to the stockpile" : "";
            Plugin.Instance.Toast(got >= want ? "Added " + got + " x " + name + where
                : (def.is_big ? "No stockpile room here for " + name : "Inventory full") + (got > 0 ? ": added " + got + " of " + want : ""));
            return true;
        }

        /// <summary>Big items are never kept in the bag: they go where the game itself would store them in this area.</summary>
        static int ToStockpile(CraftItemGUI row, string id, int want)
        {
            var modes = MainGame.me.build_mode_logics;
            var zone = modes.IsBuilding() && modes.cur_build_zone != null ? modes.cur_build_zone : null;
            if (zone == null)
            {
                var station = row.craft_gui_interface?.GetCrafteryWGO();
                if (station != null) zone = station.GetMyWorldZone();
            }
            if (zone == null) return 0;
            // only stores made for this item, never a person: a big item inside the player's bag would be an invisible used slot
            int left = want;
            foreach (var store in zone.GetZoneWGOs().ToList())
            {
                if (left <= 0) break;
                if (store == null || store.is_player || store.obj_def == null || !store.obj_def.open_in_multiinventory) continue;
                if (!store.obj_def.can_insert_items.Contains(id)) continue;
                int before = left;
                while (left > 0 && store.CanInsertItem(new Item(id, 1)) && store.data.CanAddCount(id, true) > 0 && store.AddToInventory(new Item(id, 1))) left--;
                if (left < before) store.Redraw(); // show the new pile
            }
            return want - left;
        }

        static bool _stale;

        static void RedrawShown(CraftGUI window)
        {
            foreach (var r in window.list_items)
                if (r != null && r.gameObject.activeInHierarchy && r.current_craft != null) r.Redraw();
        }

        [HarmonyPatch(typeof(CraftGUI), "SwitchTab"), HarmonyPostfix]
        static void TabOpened(CraftGUI __instance)
        {
            if (!_stale || !__instance.is_shown) return;
            try { RedrawShown(__instance); } catch (Exception e) { Plugin.Log.LogWarning("menu tab: " + e.Message); }
        }

        [HarmonyPatch(typeof(CraftGUI), nameof(CraftGUI.Hide)), HarmonyPostfix]
        static void Closed() => _stale = false;

        static void Refresh(CraftItemGUI row)
        {
            var window = GUIElements.me.craft;
            if (window.is_shown && window.list_items.Contains(row))
            {
                RedrawShown(window);
                _stale = true; // rows on the other tabs are redrawn when their tab is opened
            }
            else row.Redraw();

            if (row.craft_gui_interface is ResurrectionGUI raise && raise.is_shown)
            {
                bool can = raise.CanCraft(null);
                raise.resurrect_btn.isEnabled = can;
                raise.resurrect_btn.SetState(can ? UIButtonColor.State.Normal : UIButtonColor.State.Disabled, true);
            }
            TooltipsManager.Redraw();
        }
    }
}
