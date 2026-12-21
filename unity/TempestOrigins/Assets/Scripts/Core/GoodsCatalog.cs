using System;
using System.Collections.Generic;
using System.Linq;

namespace TempestOrigins.Core
{
    public enum ItemCategory
    {
        Material = 0,
        Provision = 1,
        Blade = 2,
        Armor = 3,
        Charm = 4,
        Decor = 5,
        Shield = 6,
        ManaBrew = 7,
        Accessory = 8
    }

    public enum ItemQuality
    {
        Common = 0,
        Fine = 1,
        Rare = 2
    }

    public sealed class ItemDef
    {
        public string Id { get; }
        public string Label { get; }
        public int BuyPrice { get; }
        public ItemCategory Category { get; }
        public ItemQuality Quality { get; }
        public int Effect { get; }

        public ItemDef(string id, string label, int buyPrice, ItemCategory category, ItemQuality quality, int effect)
        {
            Id = id;
            Label = label;
            BuyPrice = buyPrice;
            Category = category;
            Quality = quality;
            Effect = effect;
        }
    }

    public sealed class RecipeDef
    {
        public string OutputId { get; }
        public string Station { get; }
        public IReadOnlyDictionary<string, int> Ingredients { get; }

        public RecipeDef(string outputId, string station, IReadOnlyDictionary<string, int> ingredients)
        {
            OutputId = outputId;
            Station = station;
            Ingredients = ingredients;
        }
    }

    /// <summary>
    /// Port of game/inventory/goods.gd — fixed zero-arbitrage quotes (sell == buy / 2)
    /// and atomic inventory exchange. Never mutates the live bag on failure.
    /// </summary>
    public static class GoodsCatalog
    {
        public const int StackLimit = 99;
        public const int DefaultSlots = 40;
        public const int WalletCap = 999999;

        public static readonly IReadOnlyDictionary<string, ItemDef> Items = new Dictionary<string, ItemDef>
        {
            // Materials (0)
            ["wood"] = new ItemDef("wood", "Cedar", 5, ItemCategory.Material, ItemQuality.Common, 0),
            ["stone"] = new ItemDef("stone", "Stone", 4, ItemCategory.Material, ItemQuality.Common, 0),
            ["ore"] = new ItemDef("ore", "Iron ore", 9, ItemCategory.Material, ItemQuality.Common, 0),
            ["herb"] = new ItemDef("herb", "Hipokute", 7, ItemCategory.Material, ItemQuality.Common, 0),
            ["grain"] = new ItemDef("grain", "Barley", 3, ItemCategory.Material, ItemQuality.Common, 0),
            ["fish"] = new ItemDef("fish", "River trout", 7, ItemCategory.Material, ItemQuality.Common, 0),
            ["flax"] = new ItemDef("flax", "Flax", 6, ItemCategory.Material, ItemQuality.Common, 0),
            ["clay"] = new ItemDef("clay", "Clay", 5, ItemCategory.Material, ItemQuality.Common, 0),
            ["hide"] = new ItemDef("hide", "Hide", 10, ItemCategory.Material, ItemQuality.Common, 0),
            ["salt"] = new ItemDef("salt", "Rock salt", 5, ItemCategory.Material, ItemQuality.Common, 0),
            ["coal"] = new ItemDef("coal", "Charcoal", 6, ItemCategory.Material, ItemQuality.Common, 0),
            ["water"] = new ItemDef("water", "Spring water", 2, ItemCategory.Material, ItemQuality.Common, 0),
            ["resin"] = new ItemDef("resin", "Pine resin", 7, ItemCategory.Material, ItemQuality.Common, 0),
            ["fruit"] = new ItemDef("fruit", "Wild plum", 4, ItemCategory.Material, ItemQuality.Common, 0),
            ["honey"] = new ItemDef("honey", "Honey", 8, ItemCategory.Material, ItemQuality.Fine, 0),
            ["reed"] = new ItemDef("reed", "Marsh reed", 5, ItemCategory.Material, ItemQuality.Common, 0),
            ["crystal"] = new ItemDef("crystal", "Spirit quartz", 17, ItemCategory.Material, ItemQuality.Fine, 0),
            ["silk"] = new ItemDef("silk", "Spider silk", 13, ItemCategory.Material, ItemQuality.Fine, 0),
            ["scale"] = new ItemDef("scale", "Marsh scale", 16, ItemCategory.Material, ItemQuality.Fine, 0),
            ["bloom"] = new ItemDef("bloom", "Moonflower", 18, ItemCategory.Material, ItemQuality.Rare, 0),
            ["plank"] = new ItemDef("plank", "Planed board", 10, ItemCategory.Material, ItemQuality.Common, 0),
            ["ingot"] = new ItemDef("ingot", "Iron bar", 22, ItemCategory.Material, ItemQuality.Fine, 0),
            ["cloth"] = new ItemDef("cloth", "Linen", 12, ItemCategory.Material, ItemQuality.Common, 0),
            ["brick"] = new ItemDef("brick", "Kiln brick", 10, ItemCategory.Material, ItemQuality.Common, 0),
            ["cord"] = new ItemDef("cord", "Reed cord", 9, ItemCategory.Material, ItemQuality.Common, 0),
            ["steel"] = new ItemDef("steel", "Tempered steel", 46, ItemCategory.Material, ItemQuality.Fine, 0),
            ["ink"] = new ItemDef("ink", "Blue ink", 15, ItemCategory.Material, ItemQuality.Fine, 0),
            ["oil"] = new ItemDef("oil", "Resin oil", 13, ItemCategory.Material, ItemQuality.Fine, 0),

            // Provisions (1)
            ["bread"] = new ItemDef("bread", "Flatbread", 8, ItemCategory.Provision, ItemQuality.Common, 12),
            ["stew"] = new ItemDef("stew", "Trout stew", 14, ItemCategory.Provision, ItemQuality.Common, 21),
            ["tea"] = new ItemDef("tea", "Plum tea", 10, ItemCategory.Provision, ItemQuality.Common, 15),
            ["salve"] = new ItemDef("salve", "Herbal salve", 9, ItemCategory.Provision, ItemQuality.Common, 15),
            ["potion"] = new ItemDef("potion", "Healing potion", 26, ItemCategory.Provision, ItemQuality.Fine, 40),
            ["tonic"] = new ItemDef("tonic", "Moon tonic", 44, ItemCategory.Provision, ItemQuality.Rare, 75),

            // Blades (2)
            ["knife"] = new ItemDef("knife", "Scout knife", 30, ItemCategory.Blade, ItemQuality.Common, 3),
            ["sword"] = new ItemDef("sword", "Iron sword", 54, ItemCategory.Blade, ItemQuality.Fine, 6),
            ["katana"] = new ItemDef("katana", "Steel blade", 102, ItemCategory.Blade, ItemQuality.Rare, 10),
            ["rune_blade"] = new ItemDef("rune_blade", "Etched blade", 132, ItemCategory.Blade, ItemQuality.Rare, 14),

            // Armor (3)
            ["vest"] = new ItemDef("vest", "Hide vest", 29, ItemCategory.Armor, ItemQuality.Common, 2),
            ["mail"] = new ItemDef("mail", "Ring mail", 56, ItemCategory.Armor, ItemQuality.Fine, 4),
            ["plate"] = new ItemDef("plate", "Scale coat", 110, ItemCategory.Armor, ItemQuality.Rare, 7),
            ["ward"] = new ItemDef("ward", "Warded coat", 140, ItemCategory.Armor, ItemQuality.Rare, 9),

            // Charms (4)
            ["bead"] = new ItemDef("bead", "Glass bead", 17, ItemCategory.Charm, ItemQuality.Common, 1),
            ["pin"] = new ItemDef("pin", "Silver pin", 30, ItemCategory.Charm, ItemQuality.Fine, 2),
            ["seal"] = new ItemDef("seal", "River seal", 47, ItemCategory.Charm, ItemQuality.Rare, 4),

            // Decor (5)
            ["fence"] = new ItemDef("fence", "Cedar fence", 19, ItemCategory.Decor, ItemQuality.Common, 1),
            ["flag"] = new ItemDef("flag", "Indigo flag", 26, ItemCategory.Decor, ItemQuality.Fine, 2),
            ["lamp"] = new ItemDef("lamp", "Oil lantern", 35, ItemCategory.Decor, ItemQuality.Fine, 3),
            ["pot"] = new ItemDef("pot", "Glazed pot", 24, ItemCategory.Decor, ItemQuality.Common, 4),
            ["garland"] = new ItemDef("garland", "Silk garland", 43, ItemCategory.Decor, ItemQuality.Rare, 5),

            // Mana & Stamina Brews (7)
            ["mana_tonic"] = new ItemDef("mana_tonic", "Mana Potion", 24, ItemCategory.ManaBrew, ItemQuality.Common, 45),
            ["mana_elixir"] = new ItemDef("mana_elixir", "Spirit Elixir", 48, ItemCategory.ManaBrew, ItemQuality.Fine, 85),
            ["stamina_brew"] = new ItemDef("stamina_brew", "Wind Brew", 18, ItemCategory.ManaBrew, ItemQuality.Common, 60),

            // Shields (6) — Effect is guard stability
            ["wood_buckler"] = new ItemDef("wood_buckler", "Cedar Buckler", 28, ItemCategory.Shield, ItemQuality.Common, 10),
            ["iron_shield"] = new ItemDef("iron_shield", "Iron Shield", 58, ItemCategory.Shield, ItemQuality.Fine, 22),
            ["steel_kite"] = new ItemDef("steel_kite", "Magic-Steel Shield", 112, ItemCategory.Shield, ItemQuality.Rare, 36),
            ["aegis_ward"] = new ItemDef("aegis_ward", "Tempest Aegis", 165, ItemCategory.Shield, ItemQuality.Rare, 50),

            // Accessories (8)
            ["mana_crest"] = new ItemDef("mana_crest", "Mana Crest", 45, ItemCategory.Accessory, ItemQuality.Fine, 25),
            ["sage_ring"] = new ItemDef("sage_ring", "Sage's Band", 88, ItemCategory.Accessory, ItemQuality.Rare, 40),
            ["gluttony_fang"] = new ItemDef("gluttony_fang", "Predator Fang", 72, ItemCategory.Accessory, ItemQuality.Rare, 25),
            ["ember_cloak"] = new ItemDef("ember_cloak", "Flame-Ward Charm", 64, ItemCategory.Accessory, ItemQuality.Fine, 30),
            ["wolf_boots"] = new ItemDef("wolf_boots", "Storm Anklet", 68, ItemCategory.Accessory, ItemQuality.Fine, 20)
        };

        public static readonly IReadOnlyDictionary<string, RecipeDef> Recipes = new Dictionary<string, RecipeDef>
        {
            ["plank"] = new RecipeDef("plank", "workshop", new Dictionary<string, int> { ["wood"] = 2 }),
            ["cloth"] = new RecipeDef("cloth", "workshop", new Dictionary<string, int> { ["flax"] = 2 }),
            ["brick"] = new RecipeDef("brick", "workshop", new Dictionary<string, int> { ["clay"] = 2 }),
            ["cord"] = new RecipeDef("cord", "workshop", new Dictionary<string, int> { ["reed"] = 2 }),
            ["ingot"] = new RecipeDef("ingot", "smithy", new Dictionary<string, int> { ["ore"] = 2, ["coal"] = 1 }),
            ["steel"] = new RecipeDef("steel", "smithy", new Dictionary<string, int> { ["ingot"] = 2, ["coal"] = 1 }),
            ["ink"] = new RecipeDef("ink", "research", new Dictionary<string, int> { ["resin"] = 1, ["herb"] = 1, ["water"] = 1 }),
            ["oil"] = new RecipeDef("oil", "workshop", new Dictionary<string, int> { ["resin"] = 2 }),
            ["bread"] = new RecipeDef("bread", "tavern", new Dictionary<string, int> { ["grain"] = 2, ["water"] = 1 }),
            ["stew"] = new RecipeDef("stew", "tavern", new Dictionary<string, int> { ["fish"] = 1, ["salt"] = 1, ["grain"] = 1 }),
            ["tea"] = new RecipeDef("tea", "tavern", new Dictionary<string, int> { ["fruit"] = 2, ["water"] = 1 }),
            ["salve"] = new RecipeDef("salve", "infirmary", new Dictionary<string, int> { ["herb"] = 1, ["water"] = 1 }),
            ["potion"] = new RecipeDef("potion", "infirmary", new Dictionary<string, int> { ["salve"] = 2, ["honey"] = 1 }),
            ["tonic"] = new RecipeDef("tonic", "research", new Dictionary<string, int> { ["potion"] = 1, ["bloom"] = 1 }),
            ["knife"] = new RecipeDef("knife", "smithy", new Dictionary<string, int> { ["ingot"] = 1, ["wood"] = 2 }),
            ["sword"] = new RecipeDef("sword", "smithy", new Dictionary<string, int> { ["ingot"] = 2, ["plank"] = 1 }),
            ["katana"] = new RecipeDef("katana", "smithy", new Dictionary<string, int> { ["sword"] = 1, ["steel"] = 1, ["coal"] = 1 }),
            ["rune_blade"] = new RecipeDef("rune_blade", "research", new Dictionary<string, int> { ["katana"] = 1, ["crystal"] = 1, ["ink"] = 1 }),
            ["vest"] = new RecipeDef("vest", "workshop", new Dictionary<string, int> { ["hide"] = 2, ["cloth"] = 1 }),
            ["mail"] = new RecipeDef("mail", "smithy", new Dictionary<string, int> { ["vest"] = 1, ["ingot"] = 1, ["coal"] = 1 }),
            ["plate"] = new RecipeDef("plate", "smithy", new Dictionary<string, int> { ["mail"] = 1, ["steel"] = 1, ["scale"] = 1 }),
            ["ward"] = new RecipeDef("ward", "research", new Dictionary<string, int> { ["plate"] = 1, ["crystal"] = 1, ["ink"] = 1 }),
            ["bead"] = new RecipeDef("bead", "workshop", new Dictionary<string, int> { ["stone"] = 3, ["resin"] = 1 }),
            ["pin"] = new RecipeDef("pin", "smithy", new Dictionary<string, int> { ["bead"] = 1, ["ore"] = 2 }),
            ["seal"] = new RecipeDef("seal", "research", new Dictionary<string, int> { ["pin"] = 1, ["crystal"] = 1 }),
            ["fence"] = new RecipeDef("fence", "workshop", new Dictionary<string, int> { ["plank"] = 2 }),
            ["flag"] = new RecipeDef("flag", "workshop", new Dictionary<string, int> { ["cloth"] = 2, ["wood"] = 1 }),
            ["lamp"] = new RecipeDef("lamp", "workshop", new Dictionary<string, int> { ["oil"] = 1, ["ingot"] = 1 }),
            ["pot"] = new RecipeDef("pot", "workshop", new Dictionary<string, int> { ["brick"] = 2, ["resin"] = 1 }),
            ["garland"] = new RecipeDef("garland", "workshop", new Dictionary<string, int> { ["silk"] = 3, ["fruit"] = 1 })
        };

        public static string Label(string id)
        {
            if (string.IsNullOrEmpty(id) || !Items.TryGetValue(id, out var def))
                return "None";
            return def.Label;
        }

        public static int Price(string id, bool resale = false)
        {
            if (!Items.TryGetValue(id, out var def))
                throw new ArgumentException("Unknown item id: " + id, nameof(id));
            return resale ? def.BuyPrice / 2 : def.BuyPrice;
        }

        public static int Effect(string id)
        {
            if (string.IsNullOrEmpty(id) || !Items.TryGetValue(id, out var def))
                return 0;
            return def.Effect;
        }

        public static bool IsValid(IReadOnlyDictionary<string, int> items, int slots = DefaultSlots)
        {
            if (items == null || items.Count > slots)
                return false;
            foreach (var kv in items)
            {
                if (string.IsNullOrEmpty(kv.Key) || !Items.ContainsKey(kv.Key))
                    return false;
                if (kv.Value < 1 || kv.Value > StackLimit)
                    return false;
            }
            return true;
        }

        public static string FormatBill(IReadOnlyDictionary<string, int> items)
        {
            return string.Join(" + ", items.Select(kv => $"{kv.Value} {Label(kv.Key)}"));
        }

        /// <summary>
        /// Atomic inventory swap: consumes <paramref name="take"/> then adds <paramref name="give"/>.
        /// Returns empty string on success; never mutates <paramref name="bag"/> on failure.
        /// </summary>
        public static string Exchange(
            IDictionary<string, int> bag,
            IReadOnlyDictionary<string, int> take,
            IReadOnlyDictionary<string, int> give,
            int slots = DefaultSlots)
        {
            take = take ?? EmptyBag;
            give = give ?? EmptyBag;

            if (!IsValid(take, 50) || !IsValid(give, 50))
                return "Invalid quantity";

            var next = new Dictionary<string, int>(bag);
            foreach (var kv in take)
            {
                int current = next.TryGetValue(kv.Key, out var have) ? have : 0;
                if (current < kv.Value)
                    return $"Need {kv.Value} {Label(kv.Key)}";
                int remaining = current - kv.Value;
                if (remaining == 0)
                    next.Remove(kv.Key);
                else
                    next[kv.Key] = remaining;
            }

            foreach (var kv in give)
            {
                int current = next.TryGetValue(kv.Key, out var have) ? have : 0;
                int updated = current + kv.Value;
                if (updated > StackLimit)
                    return Label(kv.Key) + " stack full";
                next[kv.Key] = updated;
            }

            if (next.Count > slots)
                return "No free slot";

            bag.Clear();
            foreach (var kv in next)
                bag[kv.Key] = kv.Value;

            return string.Empty;
        }

        public static readonly IReadOnlyDictionary<string, int> EmptyBag = new Dictionary<string, int>();
    }
}
