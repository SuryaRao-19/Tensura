using System;
using System.Collections.Generic;
using System.Linq;

namespace TempestOrigins.Core
{
    public readonly struct ShieldSpec
    {
        public float BlockFraction { get; }
        public float ExtraParrySeconds { get; }
        public float ElementalResist { get; }

        public ShieldSpec(float blockFraction, float extraParrySeconds, float elementalResist)
        {
            BlockFraction = blockFraction;
            ExtraParrySeconds = extraParrySeconds;
            ElementalResist = elementalResist;
        }
    }

    public readonly struct RestoreAmount
    {
        public int Hp { get; }
        public int Mp { get; }

        public RestoreAmount(int hp, int mp)
        {
            Hp = hp;
            Mp = mp;
        }
    }

    public sealed class BuffSnapshot
    {
        public int Hp { get; set; }
        public float Power { get; set; }
        public int Armor { get; set; }
    }

    public sealed class DerivedStats
    {
        public int MaxHp { get; set; }
        public int MaxMp { get; set; }
        public float MaxStamina { get; set; }
        public float PotionScale { get; set; }
        public float Poise { get; set; }
        public float Melee { get; set; }
        public int Armor { get; set; }
        public float Magic { get; set; }
        public float ManaBoost { get; set; }
        public float MpCostScale { get; set; }
        public float MpRegen { get; set; }
        public float StaminaRegen { get; set; }
        public float BlockCostScale { get; set; }
        public float Speed { get; set; }
        public float DashScale { get; set; }
        public float AttackSpeed { get; set; }
        public float DodgeScale { get; set; }
        public float CritChance { get; set; }
        public float BlockFraction { get; set; }
        public float ParryWindow { get; set; }
        public int Stability { get; set; }
        public float MagicResist { get; set; }
        public float FireResist { get; set; }
        public bool IsSlime { get; set; }
        public float AbsorbScale { get; set; }
    }

    /// <summary>
    /// Mutable persistent RPG progression ledger mirroring game/rpg/player_progression.gd.
    /// Combat always recomputes DerivedStats from a fresh snapshot.
    /// </summary>
    public sealed class ProgressionData
    {
        public int Level { get; set; } = 1;
        public int Xp { get; set; }
        public int StatPoints { get; set; }
        public int SkillPoints { get; set; }
        public int Coins { get; set; } = 40;
        public Dictionary<string, int> Cargo { get; set; } = new Dictionary<string, int>();
        public string Chief { get; set; } = string.Empty;

        public Dictionary<string, int> Stats { get; set; } = new Dictionary<string, int>
        {
            ["vitality"] = 0,
            ["strength"] = 0,
            ["agility"] = 0,
            ["magicule"] = 0,
            ["stamina"] = 0
        };

        public Dictionary<string, string> Equipped { get; set; } = new Dictionary<string, string>
        {
            ["weapon"] = "knife",
            ["shield"] = "wood_buckler",
            ["armor"] = "vest",
            ["accessory"] = string.Empty
        };

        public Dictionary<string, int> SkillRanks { get; set; } = new Dictionary<string, int>
        {
            ["water_blade"] = 1,
            ["predator"] = 1
        };

        public List<string> Hotbar { get; set; } = new List<string> { "water_blade", "", "", "", "" };
        public int GluttonyRank { get; set; } = 1;
        public int PotionCharges { get; set; } = 3;
        public int MaxPotionCharges { get; set; } = 3;
        public List<string> ShrinesDiscovered { get; set; } = new List<string> { "sanctuary" };
        public string LastShrine { get; set; } = "sanctuary";
        public List<string> AbsorbedTraits { get; set; } = new List<string>();

        public ProgressionData Clone()
        {
            return new ProgressionData
            {
                Level = Level,
                Xp = Xp,
                StatPoints = StatPoints,
                SkillPoints = SkillPoints,
                Coins = Coins,
                Cargo = new Dictionary<string, int>(Cargo),
                Chief = Chief,
                Stats = new Dictionary<string, int>(Stats),
                Equipped = new Dictionary<string, string>(Equipped),
                SkillRanks = new Dictionary<string, int>(SkillRanks),
                Hotbar = new List<string>(Hotbar),
                GluttonyRank = GluttonyRank,
                PotionCharges = PotionCharges,
                MaxPotionCharges = MaxPotionCharges,
                ShrinesDiscovered = new List<string>(ShrinesDiscovered),
                LastShrine = LastShrine,
                AbsorbedTraits = new List<string>(AbsorbedTraits)
            };
        }
    }

    public static class PlayerProgression
    {
        public const int LevelCap = 50;
        public const int MaxSkillRank = 5;
        public const int StatPointsPerLevel = 3;
        public const int SkillPointsPerLevel = 1;
        public const int MaxXpPerEvent = 1_000_000;

        public static readonly IReadOnlyDictionary<string, ItemCategory[]> SlotCategories =
            new Dictionary<string, ItemCategory[]>
            {
                ["weapon"] = new[] { ItemCategory.Blade },
                ["shield"] = new[] { ItemCategory.Shield },
                ["armor"] = new[] { ItemCategory.Armor },
                ["accessory"] = new[] { ItemCategory.Charm, ItemCategory.Accessory }
            };

        public static readonly IReadOnlyDictionary<string, ShieldSpec> Shields =
            new Dictionary<string, ShieldSpec>
            {
                [""] = new ShieldSpec(0.0f, 0.0f, 0.0f),
                ["wood_buckler"] = new ShieldSpec(0.40f, 0.04f, 0.0f),
                ["iron_shield"] = new ShieldSpec(0.60f, 0.06f, 0.0f),
                ["steel_kite"] = new ShieldSpec(0.75f, 0.09f, 0.10f),
                ["aegis_ward"] = new ShieldSpec(0.85f, 0.12f, 0.20f)
            };

        public static readonly IReadOnlyDictionary<string, float> TierMultipliers =
            new Dictionary<string, float>
            {
                ["normal"] = 1.0f,
                ["elite"] = 1.6f,
                ["rare"] = 2.2f,
                ["boss"] = 3.5f
            };

        public static readonly IReadOnlyDictionary<string, (int Xp, int Coins, string Drop)> KillRewards =
            new Dictionary<string, (int, int, string)>
            {
                ["normal"] = (25, 8, "herb"),
                ["elite"] = (45, 18, "silk"),
                ["rare"] = (120, 60, "crystal"),
                ["boss"] = (240, 90, "scale")
            };

        public static ProgressionData Initial() => new ProgressionData();

        public static int XpToNext(int level)
        {
            if (level >= LevelCap)
                return 0;
            return 45 + 22 * level + 6 * level * level;
        }

        public static int GainXp(ProgressionData p, int amount)
        {
            if (amount <= 0 || p.Level >= LevelCap)
                return 0;

            int before = p.Level;
            p.Xp += Math.Min(amount, MaxXpPerEvent);

            while (p.Level < LevelCap && p.Xp >= XpToNext(p.Level))
            {
                p.Xp -= XpToNext(p.Level);
                p.Level += 1;
                p.StatPoints += StatPointsPerLevel;
                p.SkillPoints += SkillPointsPerLevel;
            }

            if (p.Level == LevelCap)
                p.Xp = 0;

            return p.Level - before;
        }

        public static bool Spend(ProgressionData p, string id, ICollection<string> knownSkills)
        {
            if (p.Stats.ContainsKey(id) && p.StatPoints > 0)
            {
                p.Stats[id] += 1;
                p.StatPoints -= 1;
                return true;
            }

            if (p.SkillPoints < 1)
                return false;
            if (id != "predator" && (knownSkills == null || !knownSkills.Contains(id)))
                return false;

            int currentRank = p.SkillRanks.TryGetValue(id, out var r) ? r : 1;
            if (currentRank >= MaxSkillRank)
                return false;

            p.SkillPoints -= 1;
            p.SkillRanks[id] = currentRank + 1;
            p.GluttonyRank = p.SkillRanks.TryGetValue("predator", out var pred) ? pred : 1;
            return true;
        }

        public static bool Fits(string slot, string itemId)
        {
            if (string.IsNullOrEmpty(slot) || !SlotCategories.TryGetValue(slot, out var allowed))
                return false;
            if (string.IsNullOrEmpty(itemId))
                return true;
            return GoodsCatalog.Items.TryGetValue(itemId, out var def) && allowed.Contains(def.Category);
        }

        public static string Equip(ProgressionData p, IDictionary<string, int> bag, string slot, string itemId)
        {
            itemId = itemId ?? string.Empty;
            if (!Fits(slot, itemId) || (p.Equipped.TryGetValue(slot, out var current) && current == itemId))
                return "Select different gear";

            string old = p.Equipped[slot];
            var take = string.IsNullOrEmpty(itemId) ? GoodsCatalog.EmptyBag : new Dictionary<string, int> { [itemId] = 1 };
            var give = string.IsNullOrEmpty(old) ? GoodsCatalog.EmptyBag : new Dictionary<string, int> { [old] = 1 };
            string error = GoodsCatalog.Exchange(bag, take, give);
            if (error.Length == 0)
                p.Equipped[slot] = itemId;
            return error;
        }

        public static string Trade(
            ProgressionData p,
            IDictionary<string, int> bag,
            ICollection<string> stock,
            string itemId,
            bool sell = false)
        {
            if (!GoodsCatalog.Items.ContainsKey(itemId) || (!sell && (stock == null || !stock.Contains(itemId))))
                return "Unavailable";

            int delta = sell ? GoodsCatalog.Price(itemId, true) : -GoodsCatalog.Price(itemId, false);
            int balance = p.Coins + delta;
            if (balance < 0 || balance > GoodsCatalog.WalletCap)
                return "Insufficient silver or wallet full";

            var take = sell ? new Dictionary<string, int> { [itemId] = 1 } : GoodsCatalog.EmptyBag;
            var give = sell ? GoodsCatalog.EmptyBag : new Dictionary<string, int> { [itemId] = 1 };
            string error = GoodsCatalog.Exchange(bag, take, give);
            if (error.Length == 0)
                p.Coins = balance;
            return error;
        }

        public static DerivedStats ComputeStats(ProgressionData p, string form = "slime", BuffSnapshot buffs = null)
        {
            int vit = p.Stats["vitality"];
            int str = p.Stats["strength"];
            int agi = p.Stats["agility"];
            int mag = p.Stats["magicule"];
            int sta = p.Stats["stamina"];

            string weapon = p.Equipped["weapon"];
            string shieldId = p.Equipped["shield"];
            string armor = p.Equipped["armor"];
            string charm = p.Equipped["accessory"];

            bool human = string.Equals(form, "human", StringComparison.OrdinalIgnoreCase);
            ShieldSpec shield = Shields.TryGetValue(shieldId, out var spec) ? spec : Shields[""];
            int legacyCharmEffect = (charm == "bead" || charm == "pin" || charm == "seal") ? GoodsCatalog.Effect(charm) : 0;

            int charmMp = charm == "mana_crest" ? 25 : charm == "sage_ring" ? 40 : 0;
            float charmStamina = charm == "wolf_boots" ? 20f : 0f;

            return new DerivedStats
            {
                MaxHp = 100 + 12 * vit + (buffs != null ? buffs.Hp : 0),
                MaxMp = 40 + 10 * mag + charmMp,
                MaxStamina = 100f + 2.5f * agi + 8f * sta + charmStamina,
                PotionScale = 1.0f + 0.005f * vit,
                Poise = 1.0f + 0.01f * str,
                Melee = 2.5f * str + GoodsCatalog.Effect(weapon) + (buffs != null ? buffs.Power : 0f),
                Armor = GoodsCatalog.Effect(armor) + (buffs != null ? buffs.Armor : 0),
                Magic = 2.5f * mag + legacyCharmEffect,
                ManaBoost = charm == "mana_crest" ? 1.15f : 1.0f,
                MpCostScale = charm == "sage_ring" ? 0.9f : 1.0f,
                MpRegen = 0.8f * mag + (charm == "sage_ring" ? 1.5f : 0.0f),
                StaminaRegen = 18.0f + 2.0f * sta,
                BlockCostScale = Math.Max(0.15f, 1.0f - 0.01f * sta),
                Speed = 1.0f + 0.02f * agi,
                DashScale = charm == "wolf_boots" ? 1.12f : 1.0f,
                AttackSpeed = (1.0f + 0.02f * agi) * (human && weapon == "katana" ? 1.15f : 1.0f),
                DodgeScale = 1.0f + 0.005f * agi,
                CritChance = human ? 0.10f : 0.0f,
                BlockFraction = shield.BlockFraction,
                ParryWindow = (0.12f + shield.ExtraParrySeconds) * (human ? 1.2f : 1.0f),
                Stability = GoodsCatalog.Effect(shieldId),
                MagicResist = shield.ElementalResist + (human ? 0.0f : 0.20f),
                FireResist = charm == "ember_cloak" ? 0.30f : 0.0f,
                IsSlime = !human,
                AbsorbScale = (human ? 1.0f : 1.25f) * (charm == "gluttony_fang" ? 1.25f : 1.0f)
            };
        }

        public static RestoreAmount RestoreOnKill(DerivedStats stats, int gluttonyRank, string tier)
        {
            float mult = TierMultipliers.TryGetValue(tier, out var t) ? t : 1.0f;
            float factor = stats.AbsorbScale * mult;
            int hp = (int)Math.Round(stats.MaxHp * (0.06f + 0.02f * gluttonyRank) * factor, MidpointRounding.AwayFromZero);
            int mp = (int)Math.Round(stats.MaxMp * (0.10f + 0.03f * gluttonyRank) * factor, MidpointRounding.AwayFromZero);
            return new RestoreAmount(hp, mp);
        }

        /// <summary>
        /// Atomic reward commit on foe defeat (XP, silver, loot or auto-resale if pack full,
        /// absorbed trait discovery, and Gluttony HP/MP restore). Returns empty string on success.
        /// </summary>
        public static (int LevelsGained, int CoinsAdded, string LootLabel, RestoreAmount Restore) CommitKill(
            ProgressionData p,
            IDictionary<string, int> bag,
            DerivedStats stats,
            string tier)
        {
            if (!KillRewards.TryGetValue(tier, out var reward))
                reward = KillRewards["normal"];

            var tempBag = new Dictionary<string, int>(bag);
            int coinsToAdd = reward.Coins;
            string lootLabel = GoodsCatalog.Label(reward.Drop);
            if (GoodsCatalog.Exchange(tempBag, GoodsCatalog.EmptyBag, new Dictionary<string, int> { [reward.Drop] = 1 }).Length > 0)
            {
                coinsToAdd += GoodsCatalog.Price(reward.Drop, true);
                lootLabel = "sold " + lootLabel;
            }

            coinsToAdd = Math.Min(coinsToAdd, GoodsCatalog.WalletCap - p.Coins);
            var next = p.Clone();
            int levels = GainXp(next, reward.Xp);
            next.Coins += coinsToAdd;
            if (!next.AbsorbedTraits.Contains(tier))
                next.AbsorbedTraits.Add(tier);

            var restore = RestoreOnKill(stats, p.GluttonyRank, tier);

            // Commit after all calculations succeed
            bag.Clear();
            foreach (var kv in tempBag)
                bag[kv.Key] = kv.Value;

            p.Level = next.Level;
            p.Xp = next.Xp;
            p.StatPoints = next.StatPoints;
            p.SkillPoints = next.SkillPoints;
            p.Coins = next.Coins;
            p.AbsorbedTraits = next.AbsorbedTraits;

            return (levels, coinsToAdd, lootLabel, restore);
        }

        public static bool Validate(ProgressionData p, ICollection<string> knownSkills, ICollection<string> knownPlaces, int awardedSp = 0)
        {
            if (p == null)
                return false;
            if (p.Level < 1 || p.Level > LevelCap)
                return false;
            if (p.Xp < 0 || p.Xp >= Math.Max(1, XpToNext(p.Level)))
                return false;
            if (p.StatPoints < 0 || p.StatPoints > 147 || p.SkillPoints < 0 || p.SkillPoints > (LevelCap - 1) * SkillPointsPerLevel + awardedSp)
                return false;
            if (p.Coins < 0 || p.Coins > GoodsCatalog.WalletCap)
                return false;
            if (p.GluttonyRank < 1 || p.GluttonyRank > MaxSkillRank)
                return false;
            if (p.MaxPotionCharges < 1 || p.MaxPotionCharges > 9 || p.PotionCharges < 0 || p.PotionCharges > p.MaxPotionCharges)
                return false;
            if (!GoodsCatalog.IsValid(p.Cargo))
                return false;

            if (p.Equipped == null || p.Equipped.Count != SlotCategories.Count)
                return false;
            foreach (var slot in SlotCategories.Keys)
            {
                if (!p.Equipped.TryGetValue(slot, out var eq) || !Fits(slot, eq))
                    return false;
            }

            if (p.Stats == null || p.Stats.Count != 5)
                return false;
            string[] statKeys = { "vitality", "strength", "agility", "magicule", "stamina" };
            int spentStats = p.StatPoints;
            foreach (var key in statKeys)
            {
                if (!p.Stats.TryGetValue(key, out var val) || val < 0 || val > 147)
                    return false;
                spentStats += val;
            }
            if (spentStats > StatPointsPerLevel * (p.Level - 1))
                return false;

            if (p.SkillRanks == null || !p.SkillRanks.TryGetValue("predator", out var predRank))
                return false;
            if (p.GluttonyRank != predRank)
                return false;
            int spentSkills = p.SkillPoints;
            foreach (var kv in p.SkillRanks)
            {
                if (kv.Key != "predator" && (knownSkills == null || !knownSkills.Contains(kv.Key)))
                    return false;
                if (kv.Value < 1 || kv.Value > MaxSkillRank)
                    return false;
                spentSkills += kv.Value - 1;
            }
            if (spentSkills > SkillPointsPerLevel * (p.Level - 1) + awardedSp)
                return false;

            if (p.Hotbar == null || p.Hotbar.Count != 5 || !AreUnique(p.Hotbar, knownSkills, allowBlanks: true))
                return false;
            if (p.Hotbar.All(string.IsNullOrEmpty))
                return false;

            var allowedShrines = new HashSet<string>(knownPlaces ?? Array.Empty<string>()) { "sanctuary" };
            if (p.ShrinesDiscovered == null || !AreUnique(p.ShrinesDiscovered, allowedShrines, allowBlanks: false))
                return false;
            if (string.IsNullOrEmpty(p.LastShrine) || !p.ShrinesDiscovered.Contains(p.LastShrine))
                return false;
            if (p.AbsorbedTraits == null || !AreUnique(p.AbsorbedTraits, new HashSet<string>(TierMultipliers.Keys), allowBlanks: false))
                return false;

            return true;
        }

        private static bool AreUnique(IEnumerable<string> values, ICollection<string> allowed, bool allowBlanks)
        {
            var seen = new HashSet<string>();
            foreach (var value in values)
            {
                if (value == null)
                    return false;
                if (allowBlanks && value.Length == 0)
                    continue;
                if (allowed == null || !allowed.Contains(value) || !seen.Add(value))
                    return false;
            }
            return true;
        }
    }
}
