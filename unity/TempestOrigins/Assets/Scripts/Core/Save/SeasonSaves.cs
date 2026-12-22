using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace TempestOrigins.Core
{
    public static class SeasonSaves
    {
        public static readonly string[] Difficulties = { "Story", "Normal", "Hard", "Demon Lord" };
        private static readonly HashSet<string> Zones = new HashSet<string>(Chapter1Data.Rooms.Keys)
            { "modern_world", "tempest_square", "sanctuary", "serpent_pit" };

        public static int Act(string id)
        {
            if (id == "prologue") return 0;
            for (int i = 1; i <= 11; i++) if (id == "c" + i) return i;
            return -1;
        }

        public static SaveV3Envelope New(int slot, string difficulty = "Normal")
        {
            var data = new SaveV3Envelope { SlotId = slot, Difficulty = difficulty };
            data.SkillTreeRanks["water_blade"] = 1;
            data.SkillTreeRanks["predator"] = 1;
            data.SkillTreeRanks["great_sage"] = 1;
            for (int i = 1; i <= 3; i++)
                data.Loadouts.Add(new LoadoutPreset { Name = "Preset " + i, ActiveSkills = new List<string> { "water_blade" } });
            return data;
        }

        private static void Learn(SaveV3Envelope data, IEnumerable<string> skills)
        {
            foreach (string id in skills)
                if (!data.SkillTreeRanks.ContainsKey(id)) data.SkillTreeRanks.Add(id, 1);
            foreach (var pair in data.Progression.SkillRanks)
                data.SkillTreeRanks[pair.Key] = Math.Max(pair.Value,
                    data.SkillTreeRanks.TryGetValue(pair.Key, out var rank) ? rank : 1);
        }

        public static SaveV3Envelope FromLegacy(SaveEnvelope old, int slot)
        {
            if (!SaveModel.MigrateToCurrent(old)) throw new InvalidDataException("Unsupported save");
            var data = New(slot);
            data.ZoneId = old.LastZoneId;
            data.ActId = StoryScript.GetBeat(old.StoryBeatIndex).ChapterId;
            if (data.ActId == "epilogue") data.ActId = "c8";
            if (old.StoryBeatIndex == 0 && old.LastZoneId != "modern_world")
                data.ActId = old.LastZoneId == "tempest_square" ? "c2" : "c1";
            if (old.OrcDefeated && Act(data.ActId) < 7) data.ActId = "c7";
            if ((old.HumanFormUnlocked || old.IfritDefeated) && Act(data.ActId) < 4) data.ActId = "c4";
            data.Form = old.Form;
            data.HumanFormUnlocked = old.HumanFormUnlocked;
            data.Progression = old.Progression.Clone();
            data.SavedAtUtc = old.SavedAtUtc;
            data.CompletedQuests.UnionWith(old.CompletedQuests);
            data.BuiltBuildings.UnionWith(old.BuiltBuildings);
            data.ClaimedNpcGifts.UnionWith(old.ClaimedNpcGifts);
            data.KillsCount = old.KillsCount;
            data.SynergiesTriggered = old.SynergiesTriggered;
            if (old.VeldoraPactClaimed) data.StoryFlags.Add("pact");
            if (old.IfritDefeated) data.StoryFlags.Add("c4_ifrit_defeated");
            if (old.OrcDefeated) data.StoryFlags.Add("c7_orc_disaster_defeated");
            if (old.BlackSerpentDefeated) data.StoryFlags.Add("serpent");
            Learn(data, old.KnownSkills);
            data.Loadouts[0].ActiveSkills = old.KnownSkills.Distinct().Take(6).ToList();
            return data;
        }

        public static SaveV3Envelope FromChapter(Chapter1SaveData chapter, int slot, SaveV3Envelope prior = null)
        {
            if (chapter?.SchemaVersion != 1 || !Chapter1Data.Rooms.ContainsKey(chapter.RoomId))
                throw new InvalidDataException("Invalid chapter checkpoint");
            var data = prior == null ? New(slot) : SeasonJson.Read<SaveV3Envelope>(SeasonJson.Write(prior));
            data.ActId = chapter.PrologueComplete ? "c1" : "prologue";
            data.ZoneId = chapter.PrologueComplete ? chapter.RoomId : "modern_world";
            data.PlaytimeSeconds = chapter.PlaytimeSeconds;
            data.Progression = chapter.Progression.Clone();
            data.StoryFlags.UnionWith(chapter.Flags);
            data.CrossingMemories.UnionWith(chapter.Memories);
            data.CollectedEchoes.UnionWith(chapter.Echoes);
            data.ClaimedEnemies.UnionWith(chapter.ClaimedEnemies);
            data.VisitedRooms.UnionWith(chapter.VisitedRooms);
            if (prior != null)
            {
                var slots = SkillTraining.Current(data).ActiveSkills;
                foreach (var skill in chapter.LearnedSkills)
                    if ((skill == "body_slam" || skill == "sticky_thread") && !data.SkillTreeRanks.ContainsKey(skill)
                        && slots.Count < 6 && !slots.Contains(skill)) slots.Add(skill);
            }
            Learn(data, chapter.LearnedSkills);
            if (prior == null) data.Loadouts[0].ActiveSkills = chapter.LearnedSkills.Distinct().Take(6).ToList();
            return data;
        }

        public static Chapter1SaveData ToChapter(SaveV3Envelope data)
        {
            if (Act(data.ActId) < 0 || Act(data.ActId) > 1) throw new InvalidDataException("Later Act");
            return new Chapter1SaveData
            {
                RoomId = Chapter1Data.Rooms.ContainsKey(data.ZoneId) ? data.ZoneId : "cave_entry",
                PrologueComplete = data.ActId == "c1", PlaytimeSeconds = data.PlaytimeSeconds,
                Progression = data.Progression.Clone(), Flags = data.StoryFlags.ToList(),
                Memories = data.CrossingMemories.ToList(), Echoes = data.CollectedEchoes.ToList(),
                LearnedSkills = data.SkillTreeRanks.Keys.Where(id => id != "predator" && id != "great_sage").ToList(), ClaimedEnemies = data.ClaimedEnemies.ToList(),
                VisitedRooms = data.VisitedRooms.ToList()
            };
        }

        private static bool Id(string value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 128 && !value.Any(char.IsControl);
        private static bool ListOk(ICollection<string> ids, int max = 4096) =>
            ids != null && ids.Count <= max && ids.All(Id) && ids.Count == ids.Distinct().Count();

        public static bool Valid(SaveV3Envelope d, int slot, SkillTreeGraph tree)
        {
            if (d?.SchemaVersion != 3 || d.SlotId != slot || slot < 0 || slot > 3 || d.PlaytimeSeconds < 0
                || !Difficulties.Contains(d.Difficulty) || Act(d.ActId) < 0 || !Zones.Contains(d.ZoneId) || !Id(d.SpawnMarker)
                || (d.Form != "slime" && d.Form != "human") || (d.Form == "human" && !d.HumanFormUnlocked)
                || (d.HumanFormUnlocked && Act(d.ActId) < 4) || d.StrongholdTier < 1 || d.StrongholdTier > Math.Max(3, SeasonCampaignCatalog.Get(Act(d.ActId)).StrongholdTier)
                || d.KillsCount < 0 || d.SynergiesTriggered < 0 || d.SavedAtUtc == null
                || (d.SavedAtUtc != "" && !DateTime.TryParseExact(d.SavedAtUtc, "O", CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out _))) return false;
            foreach (var set in new[] { d.StoryFlags, d.CrossingMemories, d.CompletedQuests, d.CollectedEchoes,
                d.UnlockedCGs, d.DiscoveredWeaknesses, d.VisitedRooms, d.ClaimedEnemies, d.ClaimedNpcGifts, d.BuiltBuildings })
                if (!ListOk(set)) return false;
            if (!ListOk(d.ReadDialogue, DialogueSession.LinesPerSave)
                || d.ReadDialogue.Any(k => k.Length != 16 || !k.All(Uri.IsHexDigit))) return false;
            if (!ListOk(d.PartyUnlocked) || d.PartyAffinity == null || (Act(d.ActId) < 2 && d.PartyUnlocked.Count > 0)
                || d.PartyAffinity.Any(k => !d.PartyUnlocked.Contains(k.Key) || k.Value < 0)
                || d.SkillTreeRanks == null || d.SkillTreeRanks.Any(k => !tree.Allows(k.Key, k.Value))
                || d.Loadouts == null || d.Loadouts.Count != 3 || d.ActiveLoadoutIndex < 0 || d.ActiveLoadoutIndex >= 3) return false;
            foreach (var p in d.Loadouts)
                if (p == null || !Id(p.Name) || !ListOk(p.ActiveSkills, 6) || !ListOk(p.PassivePerks, 3)
                    || !ListOk(p.PartyAssists, 2) || !p.ActiveSkills.Concat(p.PassivePerks).All(d.SkillTreeRanks.ContainsKey)
                    || p.ActiveSkills.Any(id => tree.Find(id).type == "passive" || !SkillTraining.CanSlot(tree.Find(id)))
                    || p.PassivePerks.Any(id => tree.Find(id).type != "passive")
                    || !p.PartyAssists.All(d.PartyUnlocked.Contains)) return false;
            return d.Progression != null && PlayerProgression.Validate(d.Progression, d.SkillTreeRanks.Keys, Zones, SeasonCampaignCatalog.AwardedSp(d))
                && SkillTraining.Valid(d, tree)
                && d.Progression.SkillRanks.All(k => d.SkillTreeRanks.TryGetValue(k.Key, out int rank) && rank >= k.Value);
        }
    }
}
