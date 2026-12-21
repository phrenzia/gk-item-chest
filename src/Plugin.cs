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

        ConfigEntry<bool> _dump;
        Rect _toolbar, _slot;
        float _nextMeasure, _toastUntil;
        string _toast;
        readonly ChestWindow _window = new ChestWindow();

        void Awake()
        {
            Log = Logger;
            Instance = this;
            _dump = Config.Bind("Debug", "DumpItems", false, "Write every item id, type and name to BepInEx/item_chest_items.txt once the game data is loaded.");
            new Harmony("gkitemchest.chest").PatchAll();
            Log.LogInfo("GK Item Chest 0.1.0 loaded.");
        }

        static bool InGame => MainGame.game_started && MainGame.me != null && MainGame.me.player != null && MainGame.me.save != null;

        bool _dumped;

        void Update()
        {
            if (_dump.Value && !_dumped && GameBalance.me != null && GameBalance.me.items_data != null && GameBalance.me.items_data.Count > 0)
            {
                _dumped = true;
                try { Catalog.Dump(Path.Combine(Paths.BepInExRootPath, "item_chest_items.txt")); } catch (Exception e) { Log.LogWarning("dump: " + e.Message); }
            }

            if (!InGame) { WindowOpen = false; OverSlot = false; return; }
            if (WindowOpen && (Input.GetKeyDown(KeyCode.Escape) || !BaseGUI.all_guis_closed)) Close();
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            OverSlot = BaseGUI.all_guis_closed && _slot.Contains(m);
        }

        public void Close() { WindowOpen = false; GUIUtility.keyboardControl = 0; }

        void OnGUI()
        {
            if (!InGame || !BaseGUI.all_guis_closed) return;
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
                    float ox = (Screen.width - ChestWindow.VW * js) / 2f, oy = (Screen.height - ChestWindow.VH * js) / 2f;
                    GUI.matrix = Matrix4x4.TRS(new Vector3(ox, oy, 0), Quaternion.identity, new Vector3(js, js, 1));
                    GameArt.TextBoost = 1.5f;
                    _window.Draw(this);
                    GameArt.TextBoost = 1f;
                    GUI.matrix = old;
                }

                if (_toolbar.width < 10) { _slot = Rect.zero; return; }
                float k = Screen.height / 1080f;
                float size = Mathf.Round(_toolbar.height * 0.7f), gap = 14 * k;
                _slot = new Rect(_toolbar.xMax + gap, _toolbar.y + (_toolbar.height - size) / 2f, size, size);
                DrawSlot(k);
                DrawToast(k);
            }
            finally { GUI.matrix = old; GameArt.TextBoost = 1f; }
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

        void DrawToast(float k)
        {
            if (_toast == null || Time.unscaledTime >= _toastUntil) return;
            float w = Look.TextW(_toast, 14, FontStyle.Bold) + 40 * k, h = Look.LineH(14, FontStyle.Bold) + 22 * k;
            var r = new Rect(Screen.width / 2f - w / 2f, _toolbar.y - h - 40 * k, w, h);
            Look.Window(r);
            Look.Label(r, _toast, 14, Look.Yellow, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        /// <summary>Puts items in the player's inventory; whatever doesn't fit is dropped at their feet.</summary>
        public void Give(Catalog.Entry it, int count)
        {
            var player = MainGame.me.player;
            int stack = Math.Max(1, it.Def.stack_count);
            int left = count, dropped = 0;
            while (left > 0)
            {
                int n = Math.Min(stack, left);
                bool ok = false;
                try { ok = player.AddToInventory(new Item(it.Id, n)); } catch (Exception e) { Log.LogWarning("add " + it.Id + ": " + e.Message); }
                if (!ok)
                {
                    try { player.DropItem(new Item(it.Id, n)); dropped += n; } catch (Exception e) { Log.LogWarning("drop " + it.Id + ": " + e.Message); }
                }
                left -= n;
            }
            try { Sounds.PlaySound("gui_item_pickup"); } catch { }
            Toast(dropped > 0 ? "Inventory full: dropped " + dropped + " x " + it.Name + " at your feet"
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
