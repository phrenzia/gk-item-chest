using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace GKItemChest
{
    /// <summary>
    /// A chest slot right of the hotbar. Click it to open a window with every item in the game,
    /// grouped into tabs; click an item to put it in your inventory.
    /// </summary>
    [BepInPlugin("gkitemchest.chest", "GK Item Chest", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource Log;
        public static Plugin Instance;
        public static bool WindowOpen, OverSlot;
        public static ConfigEntry<bool> CfgMenuClick;

        ConfigEntry<bool> _dump;
        Rect _toolbar, _slot;
        float _nextMeasure, _toastUntil;
        string _toast;
        readonly ChestWindow _window = new ChestWindow();

        void Awake()
        {
            Log = Logger;
            Instance = this;
            CfgMenuClick = Config.Bind("General", "ClickIngredients", true, "Click an ingredient in a crafting, cooking or building menu to add it to your inventory.");
            _dump = Config.Bind("Debug", "DumpItems", false, "Write every item id, type and name to BepInEx/item_chest_items.txt once the game data is loaded.");
            new Harmony("gkitemchest.chest").PatchAll();
            Log.LogInfo("GK Item Chest 0.1.0 loaded.");
        }

        static bool InGame => MainGame.game_started && MainGame.me != null && MainGame.me.player != null && MainGame.me.save != null;

        bool _dumped, _lures;

        void Update()
        {
            if (_dump.Value && !_dumped && GameBalance.me != null && GameBalance.me.items_data != null && GameBalance.me.items_data.Count > 0)
            {
                _dumped = true;
                try { Catalog.Dump(Path.Combine(Paths.BepInExRootPath, "item_chest_items.txt")); } catch (Exception e) { Log.LogWarning("dump: " + e.Message); }
            }

            if (!_lures && GameBalance.me != null && GameBalance.me.items_data != null && GameBalance.me.items_data.Count > 0)
            {
                _lures = true;
                try { Catalog.EnableLures(); } catch (Exception e) { Log.LogWarning("lures: " + e.Message); }
            }

            if (!InGame) { WindowOpen = false; OverSlot = false; _nextSlotCheck = 0f; return; }
            if (WindowOpen && (Input.GetKeyDown(KeyCode.Escape) || !BaseGUI.all_guis_closed)) Close();
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            OverSlot = BaseGUI.all_guis_closed && _slot.Contains(m);
            FreeHiddenSlots();
        }

        public void Close() { WindowOpen = false; GUIUtility.keyboardControl = 0; IconArt.Forget(); }

        void OnGUI()
        {
            if (!InGame) return;
            if (!BaseGUI.all_guis_closed) { GUI.depth = -60; DrawToast(GameArt.UiK, true); return; }
            GUI.depth = -60;
            if (Time.unscaledTime >= _nextMeasure)
            {
                _nextMeasure = Time.unscaledTime + 1f;
                try { _toolbar = Hud.ScreenRectOf(GUIElements.me.hud.toolbar.keyboard.transform); } catch { _toolbar = Rect.zero; }
            }

            var old = GUI.matrix;
            try
            {
                if (WindowOpen)
                {
                    float js = Mathf.Min(Screen.width / ChestWindow.VW, Screen.height / ChestWindow.VH);
                    float ox = Mathf.Round((Screen.width - ChestWindow.VW * js) / 2f), oy = Mathf.Round((Screen.height - ChestWindow.VH * js) / 2f);
                    GUI.matrix = Matrix4x4.TRS(new Vector3(ox, oy, 0), Quaternion.identity, new Vector3(js, js, 1));
                    GameArt.TextBoost = 1.5f;
                    GameArt.RefK = 1080f / ChestWindow.VH;
                    _window.Draw(this);
                    GameArt.TextBoost = 1f; GameArt.RefK = 0f;
                    GUI.matrix = old;
                }

                if (_toolbar.width < 10) { _slot = Rect.zero; return; }
                float k = GameArt.UiK;
                Hud.Slots(_toolbar, k, out float size, out float gap);
                _slot = new Rect(_toolbar.xMax + gap, _toolbar.y + (_toolbar.height - size) / 2f, size, size);
                DrawSlot(k);
                DrawToast(k);
            }
            finally { GUI.matrix = old; GameArt.TextBoost = 1f; GameArt.RefK = 0f; }
        }

        void DrawSlot(float k)
        {
            var r = _slot;
            bool hover = r.Contains(Event.current.mousePosition) && !WindowOpen;
            Look.Fill(r, WindowOpen ? Look.Title : Look.Hex("17120D"));
            Look.Fill(new Rect(r.x + 3 * k, r.y + 3 * k, r.width - 6 * k, r.height - 6 * k), hover ? Look.Hex("4A4238") : Look.Hex("2E2924"));
            Look.Fill(new Rect(r.x + 3 * k, r.y + 3 * k, r.width - 6 * k, 2 * k), Look.Hex("6C6253"));

            var tex = ChestArt.Get();
            var area = new Rect(r.x + 6 * k, r.y + 6 * k, r.width - 12 * k, r.height - 12 * k);
            float scale = Mathf.Max(1f, Mathf.Floor(Mathf.Min(area.width / ChestArt.W, area.height / ChestArt.H)));
            GUI.DrawTexture(new Rect(Mathf.Round(area.center.x - ChestArt.W * scale / 2f), Mathf.Round(area.center.y - ChestArt.H * scale / 2f), ChestArt.W * scale, ChestArt.H * scale), tex);

            if (hover) Look.Tooltip("Item chest", "Click to add any item to your inventory");

            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
            {
                e.Use();
                if (WindowOpen) Close(); else { WindowOpen = true; Catalog.Build(); }
                try { Sounds.PlaySound("gui_click"); } catch { }
            }
        }

        public void Toast(string t) { _toast = t; _toastUntil = Time.unscaledTime + 2.2f; }

        void DrawToast(float k, bool inMenu = false)
        {
            if (_toast == null || Time.unscaledTime >= _toastUntil) return;
            int fs = Mathf.RoundToInt(14 * k);
            float w = Look.TextW(_toast, fs, FontStyle.Bold) + 40 * k, h = Look.LineH(fs, FontStyle.Bold) + 22 * k;
            var r = new Rect(Screen.width / 2f - w / 2f, inMenu ? 24 * k : _toolbar.y - h - 40 * k, w, h);
            Look.Window(r);
            Look.Label(r, _toast, fs, Look.Yellow, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        const int MaxBig = 5; // big items land on the ground one by one: keep a click from burying the player
        float _nextSlotCheck;

        /// <summary>Crates, logs and other big items are carried overhead. The inventory screen never draws them, so one that
        /// ends up inside (older versions of this mod put them there) is an invisible used slot. Drop those at the player's
        /// feet, and clear blank entries, which also count as used.</summary>
        void FreeHiddenSlots()
        {
            if (Time.unscaledTime < _nextSlotCheck) return;
            bool first = _nextSlotCheck == 0f;
            _nextSlotCheck = Time.unscaledTime + 3f;
            if (first || !BaseGUI.all_guis_closed) return; // let the save settle first
            var player = MainGame.me.player;
            var inv = player.data?.inventory;
            if (inv == null) return;

            int blanks = inv.RemoveAll(i => i == null || i.IsEmpty());
            var hidden = inv.Where(i => i.definition != null && i.definition.is_big && !i.definition.player_cant_throw_out).ToList();
            int slots = 0;
            foreach (var it in hidden)
            {
                try
                {
                    while (it.value > 1) { player.DropItem(new Item(it.id, 1)); it.value--; }
                    player.DropItem(new Item(it) { value = 1 });
                    inv.RemoveAll(x => ReferenceEquals(x, it));
                    slots++;
                }
                catch (Exception e) { Log.LogWarning("free slot " + it.id + ": " + e.Message); break; }
            }
            if (blanks + slots == 0) return;
            Log.LogInfo("Freed " + (blanks + slots) + " hidden slots (" + blanks + " blank): " + string.Join(", ", hidden.Select(i => i.id)) + ". Now " + inv.Count + "/" + player.data.inventory_size + " used.");
            Toast("Freed " + (blanks + slots) + " hidden inventory slots" + (slots > 0 ? ": big items are at your feet" : ""));
        }

        /// <summary>Adds what fits, and returns how many that was. Nothing is dropped.</summary>
        public int AddToBag(string id, ItemDefinition def, int count)
        {
            var player = MainGame.me.player;
            int left = count, stack = Math.Max(1, def.stack_count);
            while (left > 0)
            {
                int n = Math.Min(Math.Min(stack, left), player.data.CanAddCount(id, true));
                if (n <= 0 || !player.AddToInventory(new Item(id, n))) break;
                left -= n;
            }
            return count - left;
        }

        /// <summary>Puts items in the player's inventory; whatever doesn't fit is dropped at their feet.</summary>
        public void Give(Catalog.Entry it, int count)
        {
            var player = MainGame.me.player;
            count = Catalog.PerClick(it.Def, count);
            bool big = it.Def.is_big; // carried overhead, never kept in the inventory
            if (big) count = Math.Min(count, MaxBig);
            int stack = big ? 1 : Math.Max(1, it.Def.stack_count);
            int left = count, dropped = 0;
            while (left > 0)
            {
                int n = Math.Min(stack, left);
                bool ok = false;
                if (!big) try { ok = player.AddToInventory(new Item(it.Id, n)); } catch (Exception e) { Log.LogWarning("add " + it.Id + ": " + e.Message); }
                if (!ok && it.Id == Happiness.Id)
                {
                    // picked up from the ground it goes straight to the camp, and anything over the limit is lost: keep it out of the world
                    Toast(count == left ? "Inventory full" : "Inventory full: added " + (count - left) + " x " + it.Name);
                    return;
                }
                if (!ok)
                {
                    try { player.DropItem(new Item(it.Id, n)); dropped += n; } catch (Exception e) { Log.LogWarning("drop " + it.Id + ": " + e.Message); }
                }
                left -= n;
            }
            try { Sounds.PlaySound("gui_item_pickup"); } catch { }
            Toast(big ? "Dropped " + dropped + " x " + it.Name + " at your feet"
                : dropped > 0 ? "Inventory full: dropped " + dropped + " x " + it.Name + " at your feet"
                              : "Added " + count + " x " + it.Name);
        }
    }

    /// <summary>While the chest window is open (or the mouse is on its slot) the game doesn't get clicks or keys.</summary>
    [HarmonyPatch]
    static class InputBlock
    {
        static bool Blocked(GameKey key) => Plugin.WindowOpen || (Plugin.OverSlot && (key == GameKey.LeftClick || key == GameKey.RightClick));

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetKeyDown)), HarmonyPrefix]
        static bool KeyDown(GameKey key, ref bool __result) { if (!Blocked(key)) return true; __result = false; return false; }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetKey)), HarmonyPrefix]
        static bool Key(GameKey key, ref bool __result) { if (!Blocked(key)) return true; __result = false; return false; }

        // typing in the search box shouldn't walk the Keeper around
        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetDirection)), HarmonyPrefix]
        static bool Dir(ref Vector2 __result) { if (!Plugin.WindowOpen) return true; __result = Vector2.zero; return false; }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetDirection2)), HarmonyPrefix]
        static bool Dir2(ref Vector2 __result) { if (!Plugin.WindowOpen) return true; __result = Vector2.zero; return false; }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.AnyKeyDown)), HarmonyPrefix]
        static bool Any(ref bool __result) { if (!Plugin.WindowOpen) return true; __result = false; return false; }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.AnyClick)), HarmonyPrefix]
        static bool Click(ref bool __result) { if (!Plugin.WindowOpen && !Plugin.OverSlot) return true; __result = false; return false; }
    }
}
