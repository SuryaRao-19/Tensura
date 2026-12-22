using System;
using System.Collections.Generic;
using System.Linq;

namespace TempestOrigins.Core
{
    public sealed class BuildingDef
    {
        public string Id { get; }
        public string Name { get; }
        public string Benefit { get; }
        public int SilverCost { get; }
        public int BonusHp { get; }
        public float BonusPower { get; }
        public int BonusArmor { get; }
        public int BonusMaxCharges { get; }
        public int BonusMp { get; }

        public BuildingDef(
            string id, string name, string benefit, int silverCost,
            int bonusHp = 0, float bonusPower = 0f, int bonusArmor = 0,
            int bonusMaxCharges = 0, int bonusMp = 0)
        {
            Id = id;
            Name = name;
            Benefit = benefit;
            SilverCost = silverCost;
            BonusHp = bonusHp;
            BonusPower = bonusPower;
            BonusArmor = bonusArmor;
            BonusMaxCharges = bonusMaxCharges;
            BonusMp = bonusMp;
        }
    }

    /// <summary>
    /// Dimraeth-style Stronghold-as-Progression-Engine: expedition silver upgrades
    /// permanent Tempest buildings that feed directly into DerivedStats and Potion Charges.
    /// </summary>
    public sealed class StrongholdState
    {
        public static readonly IReadOnlyList<BuildingDef> Catalog = new[]
        {
            new BuildingDef("smithy", "Tempest Forge", "+4 Melee Power · unlocks steel gear", 45, bonusPower: 4f),
            new BuildingDef("herb_farm", "Hipokute Farm", "+1 Max Potion Charge", 35, bonusMaxCharges: 1),
            new BuildingDef("residence", "Timber Watchtower", "+25 Max HP · +3 Armor", 40, bonusHp: 25, bonusArmor: 3),
            new BuildingDef("research", "Sage Research Hall", "+20 Max MP · unlocks arcane gear", 60, bonusMp: 20)
        };

        public HashSet<string> Built { get; } = new HashSet<string>(StringComparer.Ordinal);

        public bool Has(string id) => !string.IsNullOrEmpty(id) && Built.Contains(id);

        public BuildingDef Get(string id) => Catalog.FirstOrDefault(b => b.Id == id);

        public string Build(string id, ProgressionData progression)
        {
            var def = Get(id);
            if (def == null)
                return "Unknown structure";
            if (Built.Contains(id))
                return "Already built";
            if (progression == null || progression.Coins < def.SilverCost)
                return $"Need {def.SilverCost} S";

            progression.Coins -= def.SilverCost;
            Built.Add(id);

            if (def.BonusMaxCharges > 0)
            {
                progression.MaxPotionCharges = Math.Min(9, progression.MaxPotionCharges + def.BonusMaxCharges);
                progression.PotionCharges = Math.Min(progression.MaxPotionCharges, progression.PotionCharges + def.BonusMaxCharges);
            }
            return string.Empty;
        }

        public BuffSnapshot ToBuffs()
        {
            var buffs = new BuffSnapshot();
            foreach (var def in Catalog)
            {
                if (!Built.Contains(def.Id)) continue;
                buffs.Hp += def.BonusHp;
                buffs.Power += def.BonusPower;
                buffs.Armor += def.BonusArmor;
            }
            return buffs;
        }

        public int TotalBonusMp()
        {
            int mp = 0;
            foreach (var def in Catalog)
                if (Built.Contains(def.Id)) mp += def.BonusMp;
            return mp;
        }
    }

    /// <summary>
    /// Souls-lite Poise / Stagger meter: light hits chip, heavy/parry/synergies shatter.
    /// </summary>
    public sealed class PoiseMeter
    {
        public float MaxPoise { get; }
        public float Current { get; private set; }
        public float RecoverDelay { get; private set; }

        public PoiseMeter(float maxPoise)
        {
            MaxPoise = Math.Max(10f, maxPoise);
            Current = MaxPoise;
        }

        public bool ApplyDamage(float amount)
        {
            if (amount <= 0f) return false;
            Current = Math.Max(0f, Current - amount);
            RecoverDelay = 2.6f;
            if (Current <= 0.001f)
            {
                Current = MaxPoise;
                return true; // Poise broken! Trigger stagger.
            }
            return false;
        }

        public void Tick(float dt)
        {
            if (RecoverDelay > 0f)
            {
                RecoverDelay = Math.Max(0f, RecoverDelay - dt);
                return;
            }
            Current = Math.Min(MaxPoise, Current + MaxPoise * 0.25f * dt);
        }

        public float Fraction => Current / MaxPoise;
    }

    /// <summary>
    /// Delayed white "rally/lag" bar fraction used behind HP bars for crisp impact readability.
    /// </summary>
    public sealed class LagBar
    {
        public float Value { get; private set; } = 1f;
        private float _hold;

        public void SetTarget(float targetFrac, float dt, float drainSpeed = 0.65f)
        {
            targetFrac = Math.Max(0f, Math.Min(1f, targetFrac));
            if (targetFrac >= Value)
            {
                Value = targetFrac;
                _hold = 0f;
                return;
            }
            if (_hold <= 0f)
                _hold = 0.22f;
            else
                _hold = Math.Max(0f, _hold - dt);

            if (_hold <= 0f)
                Value = Math.Max(targetFrac, Value - drainSpeed * dt);
        }

        public void Reset(float frac = 1f)
        {
            Value = Math.Max(0f, Math.Min(1f, frac));
            _hold = 0f;
        }
    }
}
