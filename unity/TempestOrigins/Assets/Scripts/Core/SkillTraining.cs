using System;
using System.Linq;

namespace TempestOrigins.Core
{
    public static class SkillTraining
    {
        public static LoadoutPreset Current(SaveV3Envelope save) => save.Loadouts[save.ActiveLoadoutIndex];

        public static bool Select(SaveV3Envelope save, int index)
        {
            if (index < 0 || index >= save.Loadouts.Count) return false;
            save.ActiveLoadoutIndex = index;
            return true;
        }

        public static bool CanSlot(SkillTreeGraph.Node node) =>
            node != null && node.type != "evolution";

        public static string Toggle(SaveV3Envelope save, SkillTreeGraph tree, string id, bool assist = false)
        {
            var preset = Current(save);
            var node = tree.Find(id);
            if (assist)
            {
                if (!save.PartyUnlocked.Contains(id)) return "Companion unavailable";
            }
            else if (!CanSlot(node) || Rank(save, id) == 0) return "Skill unavailable";
            bool passive = !assist && node.type == "passive";
            var slots = assist ? preset.PartyAssists : passive ? preset.PassivePerks : preset.ActiveSkills;
            int limit = assist ? 2 : passive ? 3 : 6;
            if (slots.Remove(id)) return "";
            if (slots.Count >= limit) return "Full preset. Remove a slot first.";
            slots.Add(id);
            return "";
        }

        public static int Passive(SaveV3Envelope save, string id) =>
            Current(save).PassivePerks.Contains(id) ? Rank(save, id) : 0;

        public static int DevourRank(SaveV3Envelope save) =>
            Rank(save, "predator") + Rank(save, "gluttony_evolve");

        public static float DevourThreshold(SaveV3Envelope save) => 0.35f + 0.05f * Rank(save, "gluttony_evolve");

        public static float Power(SaveV3Envelope save, string id)
        {
            int water = id == "water_blade" || id == "water_burst" ? Passive(save, "water_pressure") : 0;
            return 1f + 0.1f * Math.Max(0, Rank(save, id) - 1) + 0.05f * water;
        }

        public static int Rank(SaveV3Envelope save, string id) =>
            id != null && save.SkillTreeRanks.TryGetValue(id, out int value) ? value : 0;

        // The JSON cost unlocks a node. Each subsequent rank costs one SP,
        // including ranks on free starting skills and Predator samples.
        public static int Cost(SaveV3Envelope save, SkillTreeGraph.Node node) =>
            Rank(save, node.id) == 0 ? node.spCost : 1;

        private static string Gate(SaveV3Envelope save, SkillTreeGraph tree, SkillTreeGraph.Node node)
        {
            foreach (string parent in node.requiresNodes)
                if (Rank(save, parent) == 0) return "Requires " + tree.Find(parent).name;
            string flag = node.requiresFlag;
            if (flag == "" || save.StoryFlags.Contains(flag)) return "";
            // Older cave saves recorded the learned sample or the serpent victory.
            if (flag == "c1_spider_absorbed") return Rank(save, "sticky_thread") > 0 ? "" : "Absorb a cave spider";
            if (flag == "c1_beetle_absorbed") return Rank(save, "body_slam") > 0 ? "" : "Absorb an amber beetle";
            if (flag == "c1_serpent_defeated" && save.StoryFlags.Contains("serpent")) return "";
            return "Requires " + flag.Replace('_', ' ');
        }

        public static string Blocked(SaveV3Envelope save, SkillTreeGraph tree, string id)
        {
            var node = tree.Find(id);
            if (node == null) return "Unknown skill";
            if (Rank(save, id) >= node.maxRank) return "Maximum rank";
            string gate = Gate(save, tree, node);
            if (gate != "") return gate;
            return Cost(save, node) > save.Progression.SkillPoints ? "Insufficient SP" : "";
        }

        public static string Buy(SaveV3Envelope save, SkillTreeGraph tree, string id)
        {
            string error = Blocked(save, tree, id);
            if (error != "") return error;
            int cost = Cost(save, tree.Find(id));
            save.Progression.SkillPoints -= cost;
            save.SkillTreeRanks[id] = Rank(save, id) + 1;
            if (cost > 0)
            {
                save.PurchasedRanks.TryGetValue(id, out int paid);
                save.PurchasedRanks[id] = paid + 1;
            }
            return "";
        }

        public static int Refund(SaveV3Envelope save, SkillTreeGraph tree) =>
            save.PurchasedRanks.Sum(p => p.Value + (Rank(save, p.Key) == p.Value ? tree.Find(p.Key).spCost - 1 : 0));

        public static bool Valid(SaveV3Envelope save, SkillTreeGraph tree)
        {
            if (save.PurchasedRanks == null) return false;
            foreach (var p in save.PurchasedRanks)
                if (p.Value < 1 || p.Value > Rank(save, p.Key) || Gate(save, tree, tree.Find(p.Key)) != "") return false;
            foreach (var pair in save.SkillTreeRanks)
            {
                var node = tree.Find(pair.Key);
                save.PurchasedRanks.TryGetValue(pair.Key, out int paid);
                int baseline = pair.Value - paid;
                // Free ranks cannot be refunded. Legacy saves could only grant mapped skills.
                if (baseline == 0 && node.spCost == 0) return false;
                bool earnedEvolution = pair.Key == "gluttony_evolve" && SeasonSaves.Act(save.ActId) >= 7 &&
                    save.StoryFlags.Contains("c7_orc_disaster_defeated");
                if (baseline > 0 && string.IsNullOrEmpty(node.skillId) && !earnedEvolution) return false;
                bool imported = save.Progression.SkillRanks.TryGetValue(pair.Key, out int prior);
                if (imported ? baseline != prior : baseline > 1) return false;
            }
            int spent = save.Progression.SkillRanks.Values.Sum(rank => rank - 1);
            return spent + Refund(save, tree) + save.Progression.SkillPoints <=
                (save.Progression.Level - 1) * PlayerProgression.SkillPointsPerLevel + SeasonCampaignCatalog.AwardedSp(save);
        }

        public static void Respec(SaveV3Envelope save, SkillTreeGraph tree)
        {
            save.Progression.SkillPoints += Refund(save, tree);
            foreach (var p in save.PurchasedRanks)
            {
                int baseline = Rank(save, p.Key) - p.Value;
                if (baseline == 0) save.SkillTreeRanks.Remove(p.Key);
                else save.SkillTreeRanks[p.Key] = baseline;
            }
            save.PurchasedRanks.Clear();
            foreach (var preset in save.Loadouts)
            {
                preset.ActiveSkills.RemoveAll(id => Rank(save, id) == 0);
                preset.PassivePerks.RemoveAll(id => Rank(save, id) == 0);
            }
        }
    }
}
