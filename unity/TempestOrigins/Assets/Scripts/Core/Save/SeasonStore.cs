using System;
using System.IO;
using System.Linq;
using System.Text;

namespace TempestOrigins.Core
{
    public sealed class SeasonStore
    {
        public sealed class Slot
        {
            public int Id { get; }
            public SaveV3Envelope Data { get; }
            public bool Restored { get; }
            public bool Exists { get; }
            public Slot(int id, SaveV3Envelope data, bool backup, bool exists)
            {
                Id = id;
                Data = data;
                Restored = backup;
                Exists = exists;
            }
        }

        // The extra legacy counters are optional on other conforming v3 saves.
        private static readonly string[] Required = {
            "SlotId", "SavedAtUtc", "PlaytimeSeconds", "Difficulty", "ActId", "ZoneId", "SpawnMarker",
            "Form", "HumanFormUnlocked", "StrongholdTier", "StoryFlags", "CrossingMemories", "CompletedQuests",
            "CollectedEchoes", "UnlockedCGs", "DiscoveredWeaknesses", "SkillTreeRanks", "ActiveLoadoutIndex",
            "Loadouts", "PartyUnlocked", "PartyAffinity", "Progression"
        };

        private readonly string root;
        private readonly SkillTreeGraph tree;
        private sealed class Header { public int SchemaVersion { get; set; } }
        public SeasonStore(string directory, SkillTreeGraph graph)
        {
            root = directory ?? throw new ArgumentNullException(nameof(directory));
            tree = graph ?? throw new ArgumentNullException(nameof(graph));
        }

        public string FileFor(int slot)
        {
            if (slot < 0 || slot > 3) throw new ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(root, "season1_slot" + slot + ".json");
        }

        private SaveV3Envelope TryRead(string path, int slot, bool chapter = false)
        {
            if (!File.Exists(path)) return null;
            try
            {
                if (new FileInfo(path).Length > 4194304) return null;
                string json = File.ReadAllText(path);
                var keys = SeasonJson.Fields(json);
                if (!keys.Contains("SchemaVersion") || !keys.Contains("Progression")) return null;
                int version = SeasonJson.Read<Header>(json).SchemaVersion;
                SaveV3Envelope d;
                if (chapter)
                {
                    if (version != 1 || !keys.Contains("RoomId")) return null;
                    d = SeasonSaves.FromChapter(SeasonJson.Read<Chapter1SaveData>(json), slot);
                }
                else if (version == 1 || version == 2)
                {
                    if (!keys.Contains("KnownSkills") && !keys.Contains("LastZoneId")) return null;
                    d = SeasonSaves.FromLegacy(SeasonJson.Read<SaveEnvelope>(json), slot);
                }
                else
                {
                    if (version != 3 || !Required.All(keys.Contains)) return null;
                    d = SeasonJson.Read<SaveV3Envelope>(json);
                    if (string.IsNullOrEmpty(d?.SavedAtUtc)) return null;
                    // P1–P4 saves granted Great Sage through dialogue only.
                    if (!keys.Contains("PurchasedRanks") && d.SkillTreeRanks != null && !d.SkillTreeRanks.ContainsKey("great_sage"))
                        d.SkillTreeRanks.Add("great_sage", 1);
                }
                return SeasonSaves.Valid(d, slot, tree) ? d : null;
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException)) { return null; }
        }

        public Slot Read(int slot)
        {
            string path = FileFor(slot);
            var primary = TryRead(path, slot);
            if (primary != null) return new Slot(slot, primary, false, true);
            var backup = TryRead(path + ".bak", slot);
            return new Slot(slot, backup, backup != null, File.Exists(path) || File.Exists(path + ".bak"));
        }

        public Slot[] Index() => Enumerable.Range(0, 4).Select(Read).ToArray();

        public string ImportFirstBoot()
        {
            // Never replace an existing or unreadable slot, even with a valid legacy file.
            foreach (var legacy in new[] { "chapter1_save.json", "tempest_unity_save.json" })
            {
                string path = Path.Combine(root, legacy);
                if (!File.Exists(path) && !File.Exists(path + ".bak")) continue;
                int id = legacy == "chapter1_save.json" || (!File.Exists(Path.Combine(root, "chapter1_save.json"))
                    && !File.Exists(Path.Combine(root, "chapter1_save.json.bak"))) ? 1 : 2;
                if (Read(id).Exists) continue;
                var data = TryRead(path, id, legacy == "chapter1_save.json") ?? TryRead(path + ".bak", id, legacy == "chapter1_save.json");
                if (data == null) return "Cannot read " + legacy + ". Original retained.";
                string error = Save(data);
                if (error != "") return error;
            }
            return "";
        }

        public string Save(SaveV3Envelope data)
        {
            if (data == null || !SeasonSaves.Valid(data, data.SlotId, tree)) return "Invalid checkpoint";
            var copy = SeasonJson.Read<SaveV3Envelope>(SeasonJson.Write(data));
            copy.SavedAtUtc = DateTime.UtcNow.ToString("O");
            string path = FileFor(copy.SlotId);
            try
            {
                AtomicWrite(path, SeasonJson.Write(copy), tmp => TryRead(tmp, copy.SlotId) != null,
                    TryRead(path, copy.SlotId) != null);
                data.SavedAtUtc = copy.SavedAtUtc;
                return "";
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return ex.Message;
            }
        }

        public static void AtomicWrite(string path, string json, Func<string, bool> verify, bool rotate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string tmp = path + ".tmp";
            try
            {
                var bytes = new UTF8Encoding(false).GetBytes(json);
                using (var file = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    file.Write(bytes, 0, bytes.Length);
                    file.Flush(true);
                }
                if (!verify(tmp)) throw new IOException("Checkpoint verification failed");
                // A corrupt primary must never displace the sole healthy backup.
                if (File.Exists(path)) File.Replace(tmp, path, rotate ? path + ".bak" : null);
                else File.Move(tmp, path);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
    }
}
