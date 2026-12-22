using System;
using System.Collections.Generic;

namespace TempestOrigins.Core
{
    public enum SkillExecutionKind
    {
        Projectile,
        SelfHeal,
        SelfBuff,
        AoENova,
        DashStrike,
        PredatorDevour
    }

    public static class SkillBehaviorEngine
    {
        private static readonly HashSet<string> NovaIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "flame_tornado", "black_lightning", "dark_flame", "hell_flare", "megiddo"
        };

        private static readonly HashSet<string> HealIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "regeneration", "recovery_shield"
        };

        private static readonly HashSet<string> DashIds = new HashSet<string>(StringComparer.Ordinal)
        {
            "thunder_dash", "shadow_step", "body_slam"
        };

        public static SkillExecutionKind Classify(SkillDef def)
        {
            if (def == null) return SkillExecutionKind.Projectile;
            string id = def.Id ?? string.Empty;
            if (id == "predator" || id == "gluttony") return SkillExecutionKind.PredatorDevour;
            if (HealIds.Contains(id)) return SkillExecutionKind.SelfHeal;
            if (NovaIds.Contains(id)) return SkillExecutionKind.AoENova;
            if (DashIds.Contains(id)) return SkillExecutionKind.DashStrike;
            if (string.Equals(def.Target, "self", StringComparison.OrdinalIgnoreCase)) return SkillExecutionKind.SelfBuff;
            return SkillExecutionKind.Projectile;
        }

        /// <summary>
        /// Elemental matchup multiplier so switching skills matters against each boss.
        /// </summary>
        public static float ElementalMultiplier(string skillId, string foeKey)
        {
            string s = (skillId ?? string.Empty).ToLowerInvariant();
            string f = (foeKey ?? string.Empty).ToLowerInvariant();

            if (f.Contains("ifrit") && (s.Contains("water") || s.Contains("ice"))) return 1.45f;
            if (f.Contains("ifrit") && s.Contains("fire")) return 0.70f;
            if (f.Contains("serpent") && (s.Contains("fire") || s.Contains("lightning"))) return 1.35f;
            if (f.Contains("wolf") && s.Contains("fire")) return 1.35f;
            if (f.Contains("orc") && (s.Contains("acid") || s.Contains("flame") || s.Contains("lightning"))) return 1.30f;
            if (f.Contains("crystal") && (s.Contains("body_slam") || s.Contains("lightning"))) return 1.35f;
            return 1.0f;
        }

        public static int ComputeSkillHeal(SkillDef def, int rank, DerivedStats stats)
        {
            int raw = def != null ? def.EffectivePower(rank) : 20;
            float scale = stats != null ? stats.PotionScale : 1.0f;
            return Math.Max(10, (int)Math.Round(raw * 1.4f * scale, MidpointRounding.AwayFromZero));
        }

        public static string StatusAppliedBy(string skillId)
        {
            switch (skillId)
            {
                case "water_blade": return "soaked";
                case "acid_shot": return "acid";
                case "sticky_thread":
                case "steel_thread": return "bound";
                case "poison_breath": return "poison";
                default: return string.Empty;
            }
        }
    }
}
