using System;
using DLCRefugees;
using HarmonyLib;
using UnityEngine;

namespace GKItemChest
{
    /// <summary>
    /// Refugee Happiness is an item inside the game, but it normally only exists at the camp: the game never gives it to you, so it
    /// has no "use". Taken from the item chest it just sat in the bag. This lets you use it from there: it adds as much of the stack
    /// as the camp has room for (its Camp Quality is the limit) and leaves the rest in your bag.
    /// </summary>
    static class Happiness
    {
        public const string Id = RefugeesCampEngine.CAMP_HAPPINESS_ITEM_NAME;

        [HarmonyPatch(typeof(GameBalance), nameof(GameBalance.LoadGameBalance))]
        static class MakeUsable
        {
            static void Postfix()
            {
                var d = GameBalance.me?.GetDataOrNull<ItemDefinition>(Id);
                if (d == null) return;
                d.can_be_used = true;
                d.autouse = false; // only when you ask for it
            }
        }

        [HarmonyPatch(typeof(WorldGameObject), nameof(WorldGameObject.UseItemFromInventory))]
        static class Use
        {
            static bool Prefix(WorldGameObject __instance, Item item, Vector3? effect_bubble_pos, Item use_from_bag, ref GameRes __result)
            {
                if (item == null || item.id != Id) return true;
                __result = new GameRes();
                try { Add(__instance, item, effect_bubble_pos ?? __instance.bubble_pos, use_from_bag); }
                catch (Exception e) { Plugin.Log.LogWarning("happiness: " + e); }
                return false;
            }
        }

        static void Add(WorldGameObject player, Item item, Vector3 at, Item bag)
        {
            var camp = MainGame.me.save.refugees_camp_data;
            if (camp == null || !camp.is_camp_living
                || WorldMap.GetWorldGameObjectByCustomTag(RefugeesCampEngine.CAMP_PROGRESS_OBJ_CUSTOM_TAG, true) == null)
            {
                EffectBubblesManager.ShowImmediately(at, "There is no refugee camp to use this on");
                return;
            }

            var engine = RefugeesCampEngine.instance;
            // reading the camp's score also makes the game bring its own happiness count up to date
            int max = Mathf.FloorToInt(engine.camp_zone.GetTotalQuality());
            int before = engine.GetTotalHappiness();
            int n = Mathf.Min(max - before, item.value);
            if (n <= 0)
            {
                EffectBubblesManager.ShowImmediately(at, "(refugee_happiness) is full: " + before + "/" + max);
                return;
            }

            if (!player.data.RemoveItem(item.id, n, bag)) return;
            engine.UpdateRefugeeCampValues(n);
            int now = engine.GetTotalHappiness();
            int added = Mathf.Clamp(now - before, 0, n);
            if (added < n) player.AddToInventory(Id, n - added); // whatever the camp didn't take comes back
            GUIElements.me.hud.toolbar.Redraw(); // the count on the hotbar, as the game does after any use
            try { Sounds.PlaySound("pickup"); } catch { }
            EffectBubblesManager.ShowImmediately(at, "+" + added + " (refugee_happiness)  " + now + "/" + max);
            Plugin.Log.LogInfo("Refugee happiness +" + added + ": " + before + " -> " + now + " of " + max + ".");
        }
    }
}
