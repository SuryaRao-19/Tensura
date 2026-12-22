using System;
using System.Collections.Generic;
using System.Linq;

namespace TempestOrigins.Core
{
    public sealed class SeasonMenu
    {
        public static readonly string[] Titles = {
            "Second Life", "Storm Dragon Cave", "Village of the Weak", "Armed Nation of Dwargon",
            "Flame and Mask", "Six Ogre Survivors", "Marshland Alliance", "The Orc Disaster",
            "Birth of Tempest", "Tyrant of Destruction", "Calamity of the Sky", "Shizu's Wish"
        };
        private static readonly Dictionary<string, int> Debut = new Dictionary<string, int>
        {
            ["rimuru_slime"] = 0, ["great_sage"] = 0, ["veldora"] = 1,
            ["gobta"] = 2, ["rigurd"] = 2, ["ranga"] = 2,
            ["kaijin"] = 3, ["gazel"] = 3, ["rimuru_human"] = 4, ["ifrit"] = 4, ["shizu"] = 4,
            ["shuna"] = 5, ["shion"] = 5, ["benimaru"] = 5, ["souei"] = 5, ["hakurou"] = 5,
            ["kurobe"] = 5, ["gabiru"] = 6, ["treyni"] = 6, ["gelmud"] = 6, ["geld_orc"] = 7,
            ["vesta"] = 3, ["milim"] = 9, ["phobio"] = 9, ["youm"] = 9,
            ["yuuki"] = 11, ["fuze"] = 11, ["kenya"] = 11, ["gale"] = 11, ["ryota"] = 11,
            ["alice"] = 11, ["chloe"] = 11, ["ramiris"] = 11, ["beretta"] = 11
        };

        private readonly SaveV3Envelope[] replaySources;
        public SeasonStore.Slot[] Slots { get; }
        public SeasonStore.Slot Latest { get; }
        public int Highest { get; }
        public string Portrait { get; }
        public string[] Portraits { get; }
        public string[] Art { get; }
        public string[] Weaknesses { get; }
        public string[] Memories { get; }

        public SeasonMenu(SeasonStore store)
        {
            var index = store.Index();
            Slots = index.Skip(1).ToArray();
            var valid = index.Where(s => s.Data != null).ToArray();
            Latest = valid.Where(s => Playable(s.Data))
                .OrderByDescending(s => s.Data.SavedAtUtc, StringComparer.Ordinal).ThenBy(s => s.Id == 0 ? 4 : s.Id).FirstOrDefault();
            replaySources = valid.OrderByDescending(s => s.Data.SavedAtUtc, StringComparer.Ordinal)
                .Select(s => s.Data).ToArray();
            Highest = valid.Select(s => SeasonSaves.Act(s.Data.ActId)).DefaultIfEmpty(0).Max();
            bool human = valid.Any(s => s.Data.HumanFormUnlocked && SeasonSaves.Act(s.Data.ActId) >= 4);
            Portrait = human ? "rimuru_human" : "rimuru_slime";
            Portraits = AnimePortraitCatalog.Roster.Where(k => Debut.TryGetValue(k, out int act) &&
                Highest >= act && (k != "rimuru_human" || human)).ToArray();
            string[] Collect(Func<SaveV3Envelope, IEnumerable<string>> get) =>
                valid.SelectMany(s => get(s.Data)).Distinct().OrderBy(x => x, StringComparer.Ordinal).ToArray();
            Art = Collect(s => s.UnlockedCGs);
            Weaknesses = Collect(s => s.DiscoveredWeaknesses);
            Memories = Collect(s => s.CrossingMemories.Concat(s.CollectedEchoes).Concat(s.CompletedQuests));
        }

        public static bool Playable(SaveV3Envelope save) => save != null &&
            (save.ActId == "prologue" || save.ActId == "c1");

        public bool CanReplay(int act) => act >= 0 && act <= Highest && act <= 1;

        public SaveV3Envelope Replay(int act, string difficulty)
        {
            if (!CanReplay(act)) throw new InvalidOperationException("Act unavailable");
            // Replays may skip lines read in the newest qualifying slot, without
            // sharing any mutable state or carrying over the story's decisions.
            var source = replaySources.FirstOrDefault(s => SeasonSaves.Act(s.ActId) >= act);
            return ReplayCopy(act, difficulty, source?.ReadDialogue);
        }

        public static SaveV3Envelope ReplayCopy(int act, string difficulty, IEnumerable<string> read)
        {
            if (act < 0 || act > 1) throw new ArgumentOutOfRangeException(nameof(act));
            var run = SeasonSaves.New(0, difficulty);
            if (read != null) run.ReadDialogue.UnionWith(read);
            if (act == 1)
            {
                run.ActId = "c1";
                run.ZoneId = "cave_entry";
                run.StoryFlags.Add("awake");
            }
            return run;
        }

        public static string Describe(SeasonStore.Slot slot)
        {
            var data = slot.Data;
            if (data == null) return slot.Exists ? "Unreadable save" : "Empty";
            int act = SeasonSaves.Act(data.ActId);
            int minutes = data.PlaytimeSeconds / 60;
            return $"{act:00}   {Titles[act]}    /    Lv {data.Progression.Level}    /    {data.Difficulty}    /    {minutes/60}h {minutes%60:00}m"
                + (slot.Restored ? "    RESTORED .bak" : "");
        }
    }
}
