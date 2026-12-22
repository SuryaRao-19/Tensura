using System;
using System.IO;
using System.Linq;
using TempestOrigins.Core;
using Xunit;

namespace TempestOrigins.Core.Tests
{
    public sealed class SeasonMenuTests : IDisposable
    {
        private readonly string dir = Directory.CreateTempSubdirectory().FullName;
        private static readonly string Project = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../TempestOrigins"));
        private readonly SeasonStore store;

        public SeasonMenuTests()
        {
            string Json(string name) => File.ReadAllText(Path.Combine(Project, "Assets/Resources/Data", name + ".json"));
            store = new SeasonStore(dir, SkillTreeGraph.Load(Json("skill_tree"), SkillCatalog.FromJson(Json("skills"))));
        }
        public void Dispose() => Directory.Delete(dir, true);

        private SaveV3Envelope Put(int slot, int act, bool human = false)
        {
            var data = SeasonSaves.New(slot, "Hard");
            data.ActId = act == 0 ? "prologue" : "c" + act;
            data.ZoneId = act == 0 ? "modern_world" : act == 1 ? "cave_entry" : "tempest_square";
            data.HumanFormUnlocked = human;
            Assert.Equal("", store.Save(data));
            return data;
        }

        [Fact]
        public void FreshProfileHasThreeEmptySlotsAndNoSpoilers()
        {
            var menu = new SeasonMenu(store);
            Assert.Null(menu.Latest);
            Assert.Equal(new[] { 1,2,3 }, menu.Slots.Select(s => s.Id));
            Assert.All(menu.Slots, s => Assert.Equal("Empty", SeasonMenu.Describe(s)));
            Assert.Equal(12, SeasonMenu.Titles.Length);
            Assert.Equal("rimuru_slime", menu.Portrait);
            Assert.DoesNotContain("veldora", menu.Portraits);
            Assert.False(menu.CanReplay(-1));
            Assert.False(menu.CanReplay(1));
        }

        [Theory]
        [InlineData(0, 2)]
        [InlineData(1, 3)]
        [InlineData(2, 6)]
        [InlineData(3, 9)]
        [InlineData(4, 12)]
        [InlineData(5, 18)]
        [InlineData(6, 21)]
        [InlineData(7, 22)]
        [InlineData(8, 22)]
        [InlineData(9, 25)]
        [InlineData(10, 25)]
        [InlineData(11, 34)]
        public void PortraitsRespectDebuts(int act, int total)
        {
            Put(1, act, act >= 4);
            var menu = new SeasonMenu(store);
            Assert.Equal(total, menu.Portraits.Length);
            Assert.Equal(act >= 3, menu.Portraits.Contains("vesta"));
            foreach (var id in new[] { "milim", "phobio", "youm" })
                Assert.Equal(act >= 9, menu.Portraits.Contains(id));
            foreach (var id in new[] { "yuuki", "fuze", "kenya", "gale", "ryota", "alice", "chloe", "ramiris", "beretta" })
                Assert.Equal(act == 11, menu.Portraits.Contains(id));
            Assert.Equal(act >= 4 ? "rimuru_human" : "rimuru_slime", menu.Portrait);
            if (act < 2) Assert.DoesNotContain(menu.Portraits, x => x == "shuna" || x == "gobta" || x == "ranga" || x == "rimuru_human");
        }

        [Fact]
        public void LaterActNeverGetsRewrittenByChapterOne()
        {
            Put(3, 1);
            Put(1, 7);
            var menu = new SeasonMenu(store);
            Assert.Equal(3, menu.Latest.Id);
            Assert.Equal(7, menu.Highest);
            Assert.DoesNotContain("rimuru_human", menu.Portraits);
            Assert.Throws<InvalidOperationException>(() => menu.Replay(7, "Hard"));
            Assert.Throws<InvalidDataException>(() => SeasonSaves.ToChapter(menu.Slots[0].Data));
        }

        [Fact]
        public void ChapterReplayDoesNotAliasSlotOrAutosave()
        {
            Put(0, 0);
            var source = Put(1, 1);
            source.StoryFlags.Add("exit");
            Assert.Equal("", store.Save(source));
            var before = Directory.GetFiles(dir).Select(File.ReadAllText).ToList();
            var menu = new SeasonMenu(store);
            Assert.Equal(1, menu.Latest.Id);
            var replay = menu.Replay(1, "Normal");
            Assert.Equal("cave_entry", replay.ZoneId);
            Assert.Contains("awake", replay.StoryFlags);
            Assert.DoesNotContain("exit", replay.StoryFlags);
            var chapter = SeasonSaves.ToChapter(replay);
            chapter.Progression.Coins = 1;
            var updated = SeasonSaves.FromChapter(chapter, 0, replay);
            Assert.Equal(1, updated.Progression.Coins);
            Assert.NotEqual(1, source.Progression.Coins);
            Assert.Equal(before, Directory.GetFiles(dir).Select(File.ReadAllText));
        }

        [Fact]
        public void RecoveryBadgeAndCorruptionAreDistinct()
        {
            Put(2, 1);
            Put(2, 1);
            File.WriteAllText(store.FileFor(2), "!");
            File.WriteAllText(store.FileFor(3), "!");
            var menu = new SeasonMenu(store);
            Assert.Equal(2, menu.Latest.Id);
            Assert.Contains("RESTORED .bak", SeasonMenu.Describe(menu.Latest));
            Assert.Equal("Unreadable save", SeasonMenu.Describe(menu.Slots[2]));
        }

        [Fact]
        public void GalleryOnlyCombinesUniqueUnlocksAcrossValidSlots()
        {
            foreach (int id in new[] { 1, 2 })
            {
                var data = Put(id, 1);
                data.CrossingMemories.Add("umbrella");
                data.UnlockedCGs.Add("sunrise");
                data.DiscoveredWeaknesses.Add("serpent");
                Assert.Equal("", store.Save(data));
            }
            var menu = new SeasonMenu(store);
            Assert.Equal("umbrella", Assert.Single(menu.Memories));
            Assert.Equal("sunrise", Assert.Single(menu.Art));
            Assert.Equal("serpent", Assert.Single(menu.Weaknesses));
        }

        [Fact]
        public void SettingsPersistAndRejectOutOfRangeValues()
        {
            string path = Path.Combine(dir, "settings.json");
            var s = new GameSettingsData {
                Difficulty = GameDifficulty.DemonLord, Assist = ParryAssist.Generous, ResolutionIndex = 4,
                WindowMode = 1, SubtitlePercent = 120, HighContrast = true, ReducedMotion = true, MusicVolume = 0.4f,
                EffectsVolume = 0.3f, VoiceVolume = 0.2f, FrameCap = 120, VerticalSync = false, TelegraphShapes = true
            };
            Assert.True(GameSettingsService.Save(path, s));
            Assert.Equal(SeasonJson.Write(s), SeasonJson.Write(GameSettingsService.Load(path)));
            Assert.True(s.EnemyDamageMultiplier() > 1.35f && s.EnemyHpMultiplier() > 1.3f);
            s.MusicVolume = float.NaN;
            s.WindowMode = s.FrameCap = s.SubtitlePercent = s.ResolutionIndex = 999;
            s.Assist = (ParryAssist)999;
            s.Clamp();
            Assert.Equal(0, s.WindowMode);
            Assert.Equal(60, s.FrameCap);
            Assert.Equal(100, s.SubtitlePercent);
            Assert.Equal(0, s.ResolutionIndex);
            Assert.Equal(ParryAssist.Off, s.Assist);
            Assert.Equal(0, s.MusicVolume);
        }

        [Fact]
        public void BuildOrderKeepsLegacyScenesAndMenuUsesRetainedUi()
        {
            var list = File.ReadLines(Path.Combine(Project,"ProjectSettings/EditorBuildSettings.asset"))
                .Where(line => line.Contains("path: Assets/Scenes/")).Select(Path.GetFileNameWithoutExtension);
            Assert.Equal(new[] { "Boot", "MainMenu", "WorldStage", "Chapter2", "Chapter3", "Chapter4", "Chapter5", "Chapter6", "Chapter7", "ActStage", "BossBattle", "Chapter1", "Sanctuary" }, list);
            foreach (var scene in new[] { "Boot", "MainMenu", "WorldStage", "Chapter2", "Chapter3", "Chapter4", "Chapter5", "Chapter6", "Chapter7", "ActStage", "BossBattle" })
                Assert.True(File.Exists(Path.Combine(Project, "Assets/Scenes", scene + ".unity")));
            foreach (var menu in new[] { "MainMenu", "MenuOptions", "MenuCanvas", "MenuBackdrop" })
                Assert.DoesNotContain("OnGUI(", File.ReadAllText(Path.Combine(Project, "Assets/Scripts/Runtime", menu + ".cs")));
        }

        [Fact]
        public void SettingsRecoveryNeverRotatesCorruptPrimaryOverGoodBackup()
        {
            var path = Path.Combine(dir, "settings.json");
            var settings = new GameSettingsData { MusicVolume = 0.4f, HighContrast = true };
            Assert.True(GameSettingsService.Save(path, settings));
            settings.MusicVolume = 0.1f;
            Assert.True(GameSettingsService.Save(path, settings));
            File.WriteAllText(path, "broken");
            var restored = GameSettingsService.Load(path);
            Assert.Equal(0.4f, restored.MusicVolume);
            Assert.True(restored.HighContrast);
            Assert.True(GameSettingsService.Save(path, restored));
            File.Delete(path);
            Assert.Equal(0.4f, GameSettingsService.Load(path).MusicVolume);
        }

        [Fact]
        public void NewSceneRootsReferenceTheCorrectMonoScripts()
        {
            foreach (var pair in new[] { ("Boot", "GameKernel"), ("MainMenu", "MainMenu"), ("WorldStage", "WorldStage") })
            {
                string guid = File.ReadLines(Path.Combine(Project, "Assets/Scripts/Runtime", pair.Item2 + ".cs.meta"))
                    .Single(line => line.StartsWith("guid: "));
                var scene = File.ReadLines(Path.Combine(Project, "Assets/Scenes", pair.Item1 + ".unity"));
                Assert.Contains(guid, scene.Single(line => line.Contains("m_Script:")));
            }
        }

        [Fact]
        public void OfflineMixerHasAllThreeChannels()
        {
            string mixer = File.ReadAllText(Path.Combine(Project, "Assets/Resources/TempestAudio.mixer"));
            foreach (var channel in new[] { "Master", "Effects", "Voice", "Music" })
                Assert.Contains("m_Name: " + channel, mixer);
        }
    }
}
