using System;
using System.Collections.Generic;
using System.Linq;

namespace TempestOrigins.Core
{
    public enum ShrinePage
    {
        Rest = 0,
        Attributes = 1,
        SkillRanks = 2,
        Travel = 3,
        Equipment = 4,
        Satchel = 5,
        Apothecary = 6,
        Blacksmith = 7,
        ArcaneCharms = 8,
        RoadsideTrader = 9,
        Sell = 10,
        CodexAndBonds = 11
    }

    /// <summary>
    /// Engine-agnostic 12-page Shrine / Merchant / Equipment / Codex ledger mirroring
    /// game/rpg/rest_shrine.gd with transactional rollback when save commit fails.
    /// </summary>
    public sealed class RestShrineService
    {
        public static readonly IReadOnlyList<string> PageTitles = new[]
        {
            "Rest shrine", "Attributes", "Skill ranks", "Travel", "Equipment", "Satchel",
            "Apothecary", "Blacksmith", "Arcane charms", "Roadside trader", "Sell", "Codex & bonds"
        };

        public static readonly IReadOnlyList<IReadOnlyList<string>> StallStock = new IReadOnlyList<string>[]
        {
            new[] { "salve", "potion", "tonic", "mana_tonic", "mana_elixir", "stamina_brew", "stew", "tea" },
            new[] { "knife", "sword", "vest", "mail", "wood_buckler", "iron_shield", "ore", "coal" },
            new[] { "mana_crest", "gluttony_fang", "ember_cloak", "wolf_boots", "sage_ring" },
            new[] { "herb", "bread", "mana_tonic", "stamina_brew", "wood_buckler" }
        };

        private static readonly string[] RoadsideRotations = { "silk", "crystal", "scale", "bloom" };

        public static IReadOnlyList<string> GetStock(
            ShrinePage page,
            string place,
            int level,
            bool hasSmithy = false,
            bool hasResearch = false)
        {
            int idx = (int)page - (int)ShrinePage.Apothecary;
            if (idx < 0 || idx >= StallStock.Count)
                return Array.Empty<string>();

            var list = new List<string>(StallStock[idx]);
            if (page == ShrinePage.Blacksmith && hasSmithy)
            {
                list.AddRange(new[] { "katana", "plate", "steel_kite", "ingot" });
                if (hasResearch)
                    list.AddRange(new[] { "rune_blade", "ward", "aegis_ward", "steel" });
            }
            if (page == ShrinePage.RoadsideTrader)
            {
                int hash = place != null ? place.GetHashCode() : 0;
                int rot = ((hash + level) % 4 + 4) % 4;
                list.Add(RoadsideRotations[rot]);
            }
            return list;
        }

        public static string RestAndRefill(
            ProgressionData p,
            string siteId,
            CombatState combat,
            Func<bool> commitSave)
        {
            var before = p.Clone();
            p.PotionCharges = p.MaxPotionCharges;
            if (!string.IsNullOrEmpty(siteId) && !p.ShrinesDiscovered.Contains(siteId))
                p.ShrinesDiscovered.Add(siteId);
            if (!string.IsNullOrEmpty(siteId))
                p.LastShrine = siteId;

            if (commitSave != null && !commitSave())
            {
                RestoreSnapshot(p, before);
                return "Save failed. Changes rolled back.";
            }

            if (combat != null)
            {
                combat.Hp = combat.MaxHp;
                combat.Mp = combat.MaxMp;
                if (combat.Stats != null)
                    combat.Stamina = combat.Stats.MaxStamina;
            }
            return "Saved";
        }

        public static string BuyOrSell(
            ProgressionData p,
            IDictionary<string, int> bag,
            IReadOnlyList<string> stock,
            string itemId,
            bool sell,
            Func<bool> commitSave)
        {
            var beforeP = p.Clone();
            var beforeBag = new Dictionary<string, int>(bag);

            string err = PlayerProgression.Trade(p, bag, stock.ToList(), itemId, sell);
            if (err.Length > 0)
                return err;

            if (commitSave != null && !commitSave())
            {
                RestoreSnapshot(p, beforeP);
                bag.Clear();
                foreach (var kv in beforeBag)
                    bag[kv.Key] = kv.Value;
                return "Save failed. Changes rolled back.";
            }

            return "Saved";
        }

        public static string EquipGear(
            ProgressionData p,
            IDictionary<string, int> bag,
            string slot,
            string itemId,
            Func<bool> commitSave)
        {
            var beforeP = p.Clone();
            var beforeBag = new Dictionary<string, int>(bag);

            string err = PlayerProgression.Equip(p, bag, slot, itemId);
            if (err.Length > 0)
                return err;

            if (commitSave != null && !commitSave())
            {
                RestoreSnapshot(p, beforeP);
                bag.Clear();
                foreach (var kv in beforeBag)
                    bag[kv.Key] = kv.Value;
                return "Save failed. Changes rolled back.";
            }

            return "Saved";
        }

        public static string ConsumeProvision(ProgressionData p, IDictionary<string, int> bag, CombatState combat, string itemId)
        {
            if (itemId == "charge")
            {
                if (p.PotionCharges <= 0 || combat.Hp >= combat.MaxHp)
                    return "Rest to refill or recover after taking damage";
                p.PotionCharges -= 1;
                ApplyConsumableEffect(combat, "charge");
                return string.Empty;
            }

            string err = GoodsCatalog.Exchange(bag, new Dictionary<string, int> { [itemId] = 1 }, GoodsCatalog.EmptyBag);
            if (err.Length > 0)
                return err;

            ApplyConsumableEffect(combat, itemId);
            return string.Empty;
        }

        private static void ApplyConsumableEffect(CombatState combat, string itemId)
        {
            if (combat == null)
                return;

            switch (itemId)
            {
                case "mana_tonic":
                    combat.Mp = Math.Min(combat.MaxMp, combat.Mp + GoodsCatalog.Effect(itemId));
                    break;
                case "mana_elixir":
                    combat.Mp = Math.Min(combat.MaxMp, combat.Mp + GoodsCatalog.Effect(itemId));
                    combat.SpiritBuffTime = 20f;
                    break;
                case "stamina_brew":
                    if (combat.Stats != null)
                        combat.Stamina = Math.Min(combat.Stats.MaxStamina, combat.Stamina + 60f);
                    combat.WindBuffTime = 20f;
                    break;
                default:
                    float scale = combat.Stats != null ? combat.Stats.PotionScale : 1.0f;
                    int raw = itemId == "charge" ? 40 : GoodsCatalog.Effect(itemId);
                    combat.Hp = Math.Min(combat.MaxHp, combat.Hp + (int)Math.Round(raw * scale, MidpointRounding.AwayFromZero));
                    break;
            }
        }

        private static void RestoreSnapshot(ProgressionData target, ProgressionData source)
        {
            target.Level = source.Level;
            target.Xp = source.Xp;
            target.StatPoints = source.StatPoints;
            target.SkillPoints = source.SkillPoints;
            target.Coins = source.Coins;
            target.Cargo = new Dictionary<string, int>(source.Cargo);
            target.Chief = source.Chief;
            target.Stats = new Dictionary<string, int>(source.Stats);
            target.Equipped = new Dictionary<string, string>(source.Equipped);
            target.SkillRanks = new Dictionary<string, int>(source.SkillRanks);
            target.Hotbar = new List<string>(source.Hotbar);
            target.GluttonyRank = source.GluttonyRank;
            target.PotionCharges = source.PotionCharges;
            target.MaxPotionCharges = source.MaxPotionCharges;
            target.ShrinesDiscovered = new List<string>(source.ShrinesDiscovered);
            target.LastShrine = source.LastShrine;
            target.AbsorbedTraits = new List<string>(source.AbsorbedTraits);
        }
    }
}
