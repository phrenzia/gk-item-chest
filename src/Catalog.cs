using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace GKItemChest
{
    /// <summary>Every real item in the game, with its name, icon and the tab it belongs in.</summary>
    public static class Catalog
    {
        public class Entry
        {
            public string Id, Name, Tab;
            public ItemDefinition Def;
            public Sprite Icon;
        }

        public static readonly string[] Tabs = { "All", "Building", "Gathered", "Food", "Alchemy", "Graves & Bodies", "Books & Paper", "Tools & Gear", "Fishing", "Other" };

        public static List<Entry> All = new List<Entry>();
        static bool _built;

        /// <summary>Lures the game has art, names and fishing odds for, but never hands out (it marks them "not used").
        /// The gold lure is left out: the fishing screen does not take it as bait.</summary>
        static readonly string[] Lures = { "bait_steel", "bait_gem" };

        /// <summary>Makes the lures ordinary items. Done as soon as the game data is there, before a save is loaded.</summary>
        public static void EnableLures()
        {
            foreach (var id in Lures)
            {
                var d = GameBalance.me.GetDataOrNull<ItemDefinition>(id);
                if (d == null) { Plugin.Log.LogWarning("Lure not found: " + id); continue; }
                d.not_used = false;
                if (!d.has_durability && d.stack_count < 30) d.stack_count = 30; // like maggots and moths
                Plugin.Log.LogInfo("Lure ready: " + id + " (" + d.type + ", stack " + d.stack_count + (d.has_durability ? ", wears by " + d.durability_decrease_on_use_speed + " per cast" : "") + ").");
            }
        }

        /// <summary>How many one click really adds: a lure that wears down lasts many casts and takes a slot each, so one at a time.</summary>
        public static int PerClick(ItemDefinition d, int amount) => d.type == ItemDefinition.ItemType.Bait && d.has_durability ? 1 : amount;

        /// <summary>In the Fishing tab lures and bait come first, then rods, then fish.</summary>
        public static int Rank(Entry e) => e.Id.StartsWith("bait_") ? 0 : e.Def.type == ItemDefinition.ItemType.Bait ? 1 : e.Def.type == ItemDefinition.ItemType.FishingRod ? 2 : 3;

        public static void Build()
        {
            if (_built && All.Count > 0) return;
            var list = new List<Entry>();
            var seen = new HashSet<string>();
            foreach (var d in GameBalance.me.items_data)
            {
                try
                {
                    if (!Usable(d)) continue;
                    var spr = EasySpritesCollection.GetSprite(d.GetIcon(), true);
                    if (spr == null) continue;
                    string name = d.GetItemName(true);
                    if (string.IsNullOrEmpty(name) || name.StartsWith("[")) continue;
                    if (name == d.id) name = Pretty(d.id); // no translation: tidy the id instead of hiding the item
                    if (!seen.Add(d.id)) continue;
                    list.Add(new Entry { Id = d.id, Name = name, Def = d, Icon = spr, Tab = TabOf(d) });
                }
                catch { }
            }
            All = list.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
            _built = true;
            Plugin.Log.LogInfo("Item chest: " + All.Count + " items, " + All.Count(e => e.Tab == "Fishing") + " for fishing.");
        }

        public static bool Usable(ItemDefinition d)
        {
            if (d == null || string.IsNullOrEmpty(d.id) || d.not_used && d.type != ItemDefinition.ItemType.FishingRod || d.is_placeholder) return false;
            int t = (int)d.type;
            if (t < 0 || t >= 10000) return false; // most real items are type None (0)
            if (d.type == ItemDefinition.ItemType.Hand || d.type == ItemDefinition.ItemType.Body) return false;
            return true;
        }

        static string Pretty(string id)
        {
            int c = id.IndexOf(':');
            string s = (c > 0 && c < id.Length - 1 && !char.IsDigit(id[c + 1]) ? id.Substring(c + 1) : id);
            int q = s.LastIndexOf(':'); if (q > 0) s = s.Substring(0, q);
            s = s.Replace('_', ' ').Trim();
            return s.Length == 0 ? id : char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        static bool Has(string id, params string[] keys) { foreach (var k in keys) if (id.Contains(k)) return true; return false; }

        static bool Starts(string id, params string[] keys) { foreach (var k in keys) if (id.StartsWith(k)) return true; return false; }

        /// <summary>Sorted by the game's own id prefixes (checked against the full item list).</summary>
        public static string TabOf(ItemDefinition d)
        {
            string id = d.id.ToLowerInvariant();
            int t = (int)d.type;
            if (t == 50 || t == 60 || t == 61 || Starts(id, "rat_", "b_", "box_")) return "Other";
            if (t == 31 || t == 6 || Starts(id, "fish_")) return "Fishing";
            if (Starts(id, "butterfly", "maggot", "moth")) return "Gathered";
            if ((t >= 1 && t <= 10) || t == 12 || t == 13 || t == 20 || t == 400 || Starts(id, "bag_", "axe_", "pickaxe_", "shovel_", "sword", "broken_sword", "hammer_", "armor_", "chisel")) return "Tools & Gear";
            if ((t >= 101 && t <= 103) || (t >= 200 && t <= 300)
                || Starts(id, "grave_", "body", "skull", "bone", "flesh", "fat", "blood", "skin", "brain", "heart", "intestine", "lungs", "organs", "scalp", "tongue", "eye", "muscle", "soul_", "embalm", "funeral_urn", "pail_blood", "goo_blood", "skroll_skin", "nails_bloody", "preservative"))
                return "Graves & Bodies";
            if (Starts(id, "paper", "book", "story", "notes", "chapter", "cover", "pen", "ink", "flyer", "scroll", "techbook", "pail_wet_paper", "aphorisms", "permission", "bank_check")
                || id.EndsWith("_paint")) return "Books & Paper";
            if (Starts(id, "meal:", "snack:", "dessert:", "dinner:", "bottle_", "cup_", "pail_apple", "pail_berry", "pail_grape", "fillet", "raw_meat", "packet_meat", "egg", "dough", "butter", "cheese",
                       "jug_milk", "flour", "foodstuff", "tavern_food", "taste_booster", "sauce", "nori", "fork_salty", "hop_honey", "goo_salt", "potion_berries"))
                return "Food";
            if (Starts(id, "fruit:", "flw_", "shr_", "jelly_slug", "seedling", "hiccup_grass", "golden_apple", "magic_pumpkin", "bat_wing", "spider_web", "crop_waste", "honey", "beeswax", "bee", "water", "pail_water", "peat")
                || id.Contains("_seed") || id.Contains("_crop")) return "Gathered";
            if (Starts(id, "alchemy_", "goo_", "powder_", "pot_", "drop_", "acid", "alkali", "glue", "ash", "seed_oil", "death_emulsion", "memory_", "zombie_juise", "tanning_agent", "infusion", "flask_")
                || id.Contains("elixir")) return "Alchemy";
            if (Starts(id, "wood", "stick", "flitch", "firewood", "carved_wood", "stone", "marble", "clay", "coal", "sand", "glass", "nails", "ore_", "1h_ore", "ingot", "nugget", "rope", "roof_tile", "lifestone",
                       "whetstone", "detail", "jewelry_detail", "bijouterie", "graphite", "sulfur", "pyrite", "ceramic", "lense", "spike", "repair_", "polishing_paste", "faceted_", "silk", "tr_brick", "tr_clay", "tr_door_hinge"))
                return "Building";
            return "Other";
        }

        /// <summary>Quality stars for "item:2"-style variants (0 when the item has none).</summary>
        public static int Stars(string id)
        {
            int c = id.LastIndexOf(':');
            if (c < 0 || c == id.Length - 1) return 0;
            return int.TryParse(id.Substring(c + 1), out int n) && n >= 1 && n <= 3 ? n : 0;
        }
        public static void Dump(string path)
        {
            var sb = new StringBuilder();
            foreach (var d in GameBalance.me.items_data)
            {
                string name = "", icon = "", ok = "";
                try { name = d.GetItemName(true); } catch { }
                try { icon = d.GetIcon(); ok = EasySpritesCollection.GetSprite(icon, true) != null ? "spr" : "nospr"; } catch { }
                sb.AppendLine(d.id + "\t" + d.type + "\t" + (d.not_used ? "unused" : "") + "\t" + name + "\t" + icon + "\t" + ok + "\t" + TabOf(d) + "\tstack=" + d.stack_count);
            }
            File.WriteAllText(path, sb.ToString());
            Plugin.Log.LogInfo("Item chest: dumped " + GameBalance.me.items_data.Count + " items to " + path);
        }
    }
}
