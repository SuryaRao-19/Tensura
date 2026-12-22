using System;
using System.Collections.Generic;
using System.Linq;

namespace TempestOrigins.Core
{
    public sealed class SeasonActDef
    {
        public int Index { get; }
        public string Id { get; }
        public string Title { get; }
        public string Episodes { get; }
        public string Backdrop { get; }
        public string DialogueFile { get; }
        public string OpeningDialogueId { get; }
        public string ClosingDialogueId { get; }
        public string BossId { get; }
        public string FlagOnComplete { get; }
        public bool UnlocksHumanForm { get; }
        public bool UnlocksGluttony { get; }
        public int StrongholdTier { get; }
        public string[] RecruitsParty { get; }
        public string[] AllowedCast { get; }
        public int RewardXp { get; }
        public int RewardCoins { get; }
        public int RewardSp { get; }

        public SeasonActDef(
            int index, string id, string title, string episodes, string backdrop,
            string dialogueFile, string openingDialogueId, string closingDialogueId,
            string bossId, string flagOnComplete,
            bool unlocksHumanForm = false, bool unlocksGluttony = false, int strongholdTier = 1,
            string[] recruitsParty = null, string[] allowedCast = null,
            int rewardXp = 220, int rewardCoins = 120, int rewardSp = 2)
        {
            Index = index;
            Id = id;
            Title = title;
            Episodes = episodes;
            Backdrop = backdrop;
            DialogueFile = dialogueFile;
            OpeningDialogueId = openingDialogueId;
            ClosingDialogueId = closingDialogueId;
            BossId = bossId;
            FlagOnComplete = flagOnComplete;
            UnlocksHumanForm = unlocksHumanForm;
            UnlocksGluttony = unlocksGluttony;
            StrongholdTier = strongholdTier;
            RecruitsParty = recruitsParty ?? Array.Empty<string>();
            AllowedCast = allowedCast ?? Array.Empty<string>();
            RewardXp = rewardXp;
            RewardCoins = rewardCoins;
            RewardSp = rewardSp;
        }
    }

    /// <summary>
    /// Complete Season 1 (Episodes 1–24, Acts 00–11) campaign registry.
    /// Pure C# 9 — zero UnityEngine dependencies.
    /// </summary>
    public static class SeasonCampaignCatalog
    {
        public static readonly IReadOnlyList<SeasonActDef> Acts = new[]
        {
            new SeasonActDef(0, "prologue", "Second Life", "Ep 1a", "modern_world", "prologue", "prologue_intro", "prologue_awaken", "", "awake", strongholdTier: 1, allowedCast: new[] { "rimuru_slime", "great_sage" }, rewardXp: 0, rewardCoins: 0, rewardSp: 0),
            new SeasonActDef(1, "c1", "Storm Dragon Cave", "Ep 1b–2", "veldora_chamber", "c1", "arrival_cave_entry", "quiet", "black_serpent", "pact", strongholdTier: 1, allowedCast: new[] { "rimuru_slime", "great_sage", "veldora" }, rewardXp: 240, rewardCoins: 100, rewardSp: 2),
            new SeasonActDef(2, "c2", "Village of the Weak", "Ep 3–4", "tempest_square", "c2", "c2_open", "c2_close", "direwolf_alpha", "c2_ranga_named", strongholdTier: 2, recruitsParty: new[] { "ranga" }, allowedCast: new[] { "rimuru_slime", "great_sage", "rigurd", "gobta", "ranga" }, rewardXp: 280, rewardCoins: 130, rewardSp: 2),
            new SeasonActDef(3, "c3", "Armed Nation of Dwargon", "Ep 4–6", "cave_entry", "c3", "c3_open", "c3_close", "armorsaurus", "c3_dwargon_arrived", strongholdTier: 2, allowedCast: new[] { "rimuru_slime", "great_sage", "gobta", "kaijin", "vesta", "gazel" }, rewardXp: 340, rewardCoins: 180, rewardSp: 2),
            new SeasonActDef(4, "c4", "Flame and Mask", "Ep 6–8", "veldora_chamber", "c4", "c4_open", "c4_close", "ifrit", "c4_shizu_farewell", unlocksHumanForm: true, strongholdTier: 2, allowedCast: new[] { "rimuru_slime", "rimuru_human", "great_sage", "shizu", "ifrit" }, rewardXp: 420, rewardCoins: 220, rewardSp: 3),
            new SeasonActDef(5, "c5", "Six Ogre Survivors", "Ep 9–10", "tempest_square", "c5", "c5_open", "c5_close", "ogre_vanguard", "c5_ogre_pact", strongholdTier: 3, recruitsParty: new[] { "benimaru", "shuna", "shion", "souei", "hakurou" }, allowedCast: new[] { "rimuru_human", "rimuru_slime", "great_sage", "benimaru", "shuna", "shion", "souei", "hakurou", "kurobe" }, rewardXp: 460, rewardCoins: 240, rewardSp: 3),
            new SeasonActDef(6, "c6", "Marshland Alliance", "Ep 11–12", "cave_pool", "c6", "c6_open", "c6_close", "gabiru", "c6_marsh_alliance", strongholdTier: 3, allowedCast: new[] { "rimuru_human", "great_sage", "treyni", "gabiru", "souei", "gelmud" }, rewardXp: 440, rewardCoins: 220, rewardSp: 2),
            new SeasonActDef(7, "c7", "The Orc Disaster", "Ep 13–14", "cave_depths", "c7", "c7_open", "c7_close", "orc_disaster", "c7_orc_disaster_defeated", unlocksGluttony: true, strongholdTier: 3, recruitsParty: new[] { "geld_orc" }, allowedCast: new[] { "rimuru_human", "great_sage", "benimaru", "shion", "ranga", "gelmud", "geld_orc" }, rewardXp: 680, rewardCoins: 340, rewardSp: 4),
            new SeasonActDef(8, "c8", "Birth of Tempest & Sword King", "Ep 15–16", "tempest_square", "c8", "c8_open", "c8_close", "gazel", "c8_gazel_duel", strongholdTier: 4, allowedCast: new[] { "rimuru_human", "great_sage", "gazel", "vesta", "rigurd", "kaijin" }, rewardXp: 540, rewardCoins: 280, rewardSp: 3),
            new SeasonActDef(9, "c9", "Tyrant of Destruction (Milim)", "Ep 16–18", "tempest_square", "c9", "c9_open", "c9_close", "milim", "c9_milim_friend", strongholdTier: 4, allowedCast: new[] { "rimuru_human", "rimuru_slime", "great_sage", "milim", "shion", "youm", "phobio" }, rewardXp: 600, rewardCoins: 320, rewardSp: 3),
            new SeasonActDef(10, "c10", "Calamity of the Sky (Charybdis)", "Ep 18–20", "veldora_chamber", "c10", "c10_open", "c10_close", "charybdis", "c10_charybdis_defeated", strongholdTier: 4, allowedCast: new[] { "rimuru_human", "great_sage", "milim", "phobio", "treyni", "benimaru", "ranga", "youm" }, rewardXp: 780, rewardCoins: 420, rewardSp: 4),
            new SeasonActDef(11, "c11", "Shizu's Wish — Engrasia & Spirits", "Ep 20–24", "veldora_chamber", "c11", "c11_open", "c11_close", "elemental_colossus", "c11_s1_complete", strongholdTier: 4, allowedCast: new[] { "rimuru_human", "great_sage", "yuuki", "fuze", "kenya", "gale", "ryota", "alice", "chloe", "ramiris", "beretta" }, rewardXp: 900, rewardCoins: 500, rewardSp: 5)
        };

        public static SeasonActDef Get(int index) =>
            index >= 0 && index < Acts.Count ? Acts[index] : Acts[0];

        public static SeasonActDef GetById(string id) =>
            Acts.FirstOrDefault(a => a.Id == id);

        // A story flag can also come from legacy saves or dialogue. Count only
        // one-time awards actually issued by the campaign, never the flag alone.
        public static int AwardedSp(SaveV3Envelope save) =>
            Acts.Where(a => a.Index <= SeasonSaves.Act(save.ActId) &&
                save.StoryFlags.Contains(a.FlagOnComplete) && save.StoryFlags.Contains("rewarded_" + a.Id))
                .Sum(a => a.RewardSp);

        public static SaveV3Envelope ChapterReplay(int index, string difficulty)
        {
            if (index < 2 || index >= Acts.Count) throw new ArgumentOutOfRangeException(nameof(index));
            var run = SeasonMenu.ReplayCopy(1, difficulty, null);
            // Match the compulsory cave sample rewards. The optional serpent
            // and all future chapter gates remain locked.
            run.SkillTreeRanks["body_slam"] = run.SkillTreeRanks["sticky_thread"] = 1;
            run.Loadouts[0].ActiveSkills.AddRange(new[] { "body_slam", "sticky_thread" });
            for (int i = 1; i < index; i++) ApplyActCompletion(run, Acts[i]);
            run.ZoneId = Acts[index].Backdrop;
            return run;
        }

        public static void ApplyActCompletion(SaveV3Envelope save, SeasonActDef act)
        {
            if (save == null || act == null) return;
            save.StoryFlags.Add(act.FlagOnComplete);
            if (act.Id == "c4") save.StoryFlags.Add("c4_ifrit_defeated");
            if (act.UnlocksHumanForm) save.HumanFormUnlocked = true;
            if (act.UnlocksGluttony)
            {
                save.StoryFlags.Add("c7_orc_disaster_defeated");
                save.SkillTreeRanks["gluttony_evolve"] = Math.Max(1, save.SkillTreeRanks.TryGetValue("gluttony_evolve", out int r) ? r : 0);
            }
            if (act.StrongholdTier > save.StrongholdTier)
                save.StrongholdTier = act.StrongholdTier;

            foreach (var ally in act.RecruitsParty)
                if (!save.PartyUnlocked.Contains(ally)) save.PartyUnlocked.Add(ally);

            if (save.StoryFlags.Add("rewarded_" + act.Id))
            {
                PlayerProgression.GainXp(save.Progression, act.RewardXp);
                save.Progression.Coins = Math.Min(GoodsCatalog.WalletCap, save.Progression.Coins + act.RewardCoins);
                save.Progression.SkillPoints += act.RewardSp;
            }

            if (act.Index + 1 < Acts.Count)
            {
                var next = Acts[act.Index + 1];
                if (SeasonSaves.Act(save.ActId) < next.Index)
                    save.ActId = next.Id;
            }
            else
            {
                save.StoryFlags.Add("season1_complete");
            }
        }
    }
}
