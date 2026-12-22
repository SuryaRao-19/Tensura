using System.Collections.Generic;

namespace TempestOrigins.Core
{
    public sealed class LoadoutPreset
    {
        public string Name { get; set; } = "Default";
        public List<string> ActiveSkills { get; set; } = new List<string>();   // max 6
        public List<string> PassivePerks { get; set; } = new List<string>();   // max 3
        public List<string> PartyAssists { get; set; } = new List<string>();   // max 2
    }

    public sealed class SaveV3Envelope
    {
        public int SchemaVersion { get; set; } = 3;
        public int SlotId { get; set; } = 1; // 1..3 (0 = autosave)
        public string SavedAtUtc { get; set; } = string.Empty;
        public int PlaytimeSeconds { get; set; }
        public string Difficulty { get; set; } = "Normal";
        public string ActId { get; set; } = "prologue";
        public string ZoneId { get; set; } = "modern_world";
        public string SpawnMarker { get; set; } = "E";
        public string Form { get; set; } = "slime";
        public bool HumanFormUnlocked { get; set; }
        public int StrongholdTier { get; set; } = 1;

        public HashSet<string> ReadDialogue { get; set; } = new HashSet<string>();
        public HashSet<string> StoryFlags { get; set; } = new HashSet<string>();
        public HashSet<string> CrossingMemories { get; set; } = new HashSet<string>();
        public HashSet<string> CompletedQuests { get; set; } = new HashSet<string>();
        public HashSet<string> CollectedEchoes { get; set; } = new HashSet<string>();
        public HashSet<string> UnlockedCGs { get; set; } = new HashSet<string>();
        public HashSet<string> DiscoveredWeaknesses { get; set; } = new HashSet<string>();

        public Dictionary<string, int> SkillTreeRanks { get; set; } = new Dictionary<string, int>();
        // Number of refundable ranks above the imported or story-granted baseline.
        public Dictionary<string, int> PurchasedRanks { get; set; } = new Dictionary<string, int>();
        public int ActiveLoadoutIndex { get; set; }
        public List<LoadoutPreset> Loadouts { get; set; } = new List<LoadoutPreset>();

        public List<string> PartyUnlocked { get; set; } = new List<string>();
        public Dictionary<string, int> PartyAffinity { get; set; } = new Dictionary<string, int>();
        public ProgressionData Progression { get; set; } = PlayerProgression.Initial();

        // These legacy rewards and counters have no equivalent in the new loadout.
        public HashSet<string> VisitedRooms { get; set; } = new HashSet<string>();
        public HashSet<string> ClaimedEnemies { get; set; } = new HashSet<string>();
        public HashSet<string> ClaimedNpcGifts { get; set; } = new HashSet<string>();
        public HashSet<string> BuiltBuildings { get; set; } = new HashSet<string>();
        public int KillsCount { get; set; }
        public int SynergiesTriggered { get; set; }
    }
}
