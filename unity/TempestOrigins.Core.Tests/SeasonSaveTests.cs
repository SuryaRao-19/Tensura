using System;
using System.IO;
using System.Linq;
using TempestOrigins.Core;
using Xunit;

namespace TempestOrigins.Core.Tests
{
    public sealed class SeasonSaveTests : IDisposable
    {
        private static string Data(string file) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
            "../../../../TempestOrigins/Assets/Resources/Data", file + ".json"));
        private static readonly SkillCatalog Skills = SkillCatalog.FromJson(Data("skills"));
        private static readonly SkillTreeGraph Tree = SkillTreeGraph.Load(Data("skill_tree"), Skills);
        private readonly string dir = Directory.CreateTempSubdirectory().FullName;
        private readonly SeasonStore store;
        public SeasonSaveTests() => store = new SeasonStore(dir, Tree);
        public void Dispose() => Directory.Delete(dir, true);

        [Theory]
        [InlineData(1, 0, "c1")]
        [InlineData(2, 5, "c2")]
        [InlineData(2, 10, "c5")]
        [InlineData(2, 13, "c8")]
        public void MigratesInOrder(int version, int beat, string act)
        {
            var old = new SaveEnvelope { SchemaVersion = version, StoryBeatIndex = beat, LastZoneId = "cave_pool",
                KnownSkills = Skills.All.Take(8).Select(x => x.Id).ToList(), VeldoraPactClaimed = true };
            old.CompletedQuests.Add("cave");
            old.KnownSkills.Add("water_blade");
            old.Progression.Coins = 109;
            File.WriteAllText(store.FileFor(2), SaveModel.Serialize(old));
            var d = store.Read(2).Data;
            Assert.NotNull(d);
            Assert.Equal(act, d.ActId);
            Assert.Equal("cave_pool", d.ZoneId);
            Assert.Equal(109, d.Progression.Coins);
            Assert.Equal(old.KnownSkills.Distinct().Take(6), d.Loadouts[0].ActiveSkills);
            Assert.All(old.KnownSkills, id => Assert.Equal(1, d.SkillTreeRanks[id]));
            Assert.Contains("cave", d.CompletedQuests);
            Assert.Contains("pact", d.StoryFlags);
            Assert.Equal("", store.Save(d));
            Assert.Equal(3, store.Read(2).Data.SchemaVersion);
        }

        [Fact]
        public void ImportsBothLegacyFilesOnceAndPreservesChapterState()
        {
            string path = Path.Combine(dir, "chapter1_save.json");
            var data = new Chapter1SaveData { RoomId = "cave_depths", PrologueComplete = true, PlaytimeSeconds = 212 };
            data.ClaimedEnemies.Add("keeper");
            data.Echoes.Add("echo");
            data.Memories.Add("dinner");
            data.Flags.Add("awake");
            data.VisitedRooms.Add("cave_pool");
            data.LearnedSkills.Add("body_slam");
            File.WriteAllText(path + ".bak", Chapter1SaveStore.Serialize(data));
            File.WriteAllText(path, "{");
            File.WriteAllText(Path.Combine(dir, "tempest_unity_save.json"), SaveModel.Serialize(
                new SaveEnvelope { HumanFormUnlocked = true, Form = "human", IfritDefeated = true }));
            Assert.Equal("", store.ImportFirstBoot());
            Assert.True(store.Read(2).Data.HumanFormUnlocked);
            var save = store.Read(1).Data;
            var checkpoint = SeasonSaves.ToChapter(save);
            Assert.Equal(Chapter1SaveStore.Serialize(data), Chapter1SaveStore.Serialize(checkpoint));
            checkpoint.PlaytimeSeconds++;
            Assert.Equal("", store.Save(SeasonSaves.FromChapter(checkpoint, 1, save)));
            Assert.Equal("", store.ImportFirstBoot());
            Assert.Equal(213, store.Read(1).Data.PlaytimeSeconds);
            Assert.Equal("{", File.ReadAllText(path));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void RestoredBackupSurvivesNextWrite(int id)
        {
            var save = SeasonSaves.New(id);
            Assert.Equal("", store.Save(save));
            var path = store.FileFor(id);
            var original = File.ReadAllText(path);
            save.PlaytimeSeconds = 33;
            Assert.Equal("", store.Save(save));
            File.WriteAllText(path, "{");
            var recovered = store.Read(id);
            Assert.True(recovered.Restored);
            Assert.Equal(0, recovered.Data.PlaytimeSeconds);
            Assert.Equal("", store.Save(recovered.Data));
            Assert.Equal(original, File.ReadAllText(path + ".bak"));
            Assert.False(store.Read(id).Restored);
            Assert.False(File.Exists(path + ".tmp"));
        }

        [Theory]
        [InlineData("null")]
        [InlineData("{}")]
        [InlineData("{\"SchemaVersion\":3,\"Progression\":{}}")]
        [InlineData("{\"SchemaVersion\":4,\"Progression\":{}}")]
        [InlineData("{\"SchemaVersion\":1,\"RoomId\":\"cave_entry\",\"Progression\":{}}")]
        public void RejectsPartialOrWrongFormat(string json)
        {
            File.WriteAllText(store.FileFor(2), json);
            Assert.True(store.Read(2).Exists);
            Assert.Null(store.Read(2).Data);
        }

        [Fact]
        public void InvalidMutationsAndDiskFailurePreservePrimary()
        {
            var d = SeasonSaves.New(1);
            string path = store.FileFor(1);
            Assert.Equal("", store.Save(d));
            string before = File.ReadAllText(path);
            foreach (var change in new Action<SaveV3Envelope>[] {
                s => s.SlotId = 4, s => s.Form = "human", s => s.ActiveLoadoutIndex = -1,
                s => s.Progression.Coins = -1, s => s.Loadouts[1] = null, s => s.ZoneId = "invalid",
                s => s.SkillTreeRanks["water_blade"] = 0, s => s.SkillTreeRanks["missing"] = 1,
                s => s.SkillTreeRanks["pain_null"] = 4, s => s.Loadouts[0].ActiveSkills.Add("water_blade"),
                s => s.PartyUnlocked.Add("ranga"), s => s.Loadouts[1].PartyAssists.Add("ranga"),
                s => s.CrossingMemories = null })
            {
                var bad = SeasonSaves.New(1);
                change(bad);
                Assert.NotEmpty(store.Save(bad));
            }
            Directory.CreateDirectory(path + ".tmp");
            Assert.NotEmpty(store.Save(d));
            Assert.Equal(before, File.ReadAllText(path));
            Assert.False(File.Exists(path + ".bak"));
            File.Copy(path, store.FileFor(2));
            Assert.Null(store.Read(2).Data);
        }

        [Fact]
        public void ValidatesRealDagAndRejectsBadEdgesIdsTypesRanksAndCoverage()
        {
            Assert.Equal(47, Tree.nodes.Length);
            Assert.Equal(30, Skills.All.Count);
            foreach (var change in new Action<SkillTreeGraph>[] {
                g => g.nodes[0].requiresNodes = new[] { "missing" },
                g => g.nodes[0].requiresNodes = new[] { g.nodes[1].id },
                g => g.nodes[0].maxRank = 6, g => g.nodes[1].id = g.nodes[0].id,
                g => g.nodes[0].type = "invalid", g => g.nodes[0].skillId = "missing",
                g => g.nodes.First(n => n.id == "water_blade").skillId = "",
                g => g.branches[1].id = g.branches[0].id })
            {
                var graph = SeasonJson.Read<SkillTreeGraph>(Data("skill_tree"));
                change(graph);
                Assert.Throws<InvalidDataException>(() => SkillTreeGraph.Load(SeasonJson.Write(graph), Skills));
            }
        }
    }
}
