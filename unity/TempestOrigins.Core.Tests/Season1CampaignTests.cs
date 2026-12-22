using System;
using System.IO;
using System.Linq;
using TempestOrigins.Core;
using Xunit;

namespace TempestOrigins.Core.Tests
{
    public sealed class Season1CampaignTests
    {
        private static string DataDir => Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                "TempestOrigins", "Assets", "Resources", "Data"));

        private static string PortraitDir => Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                "TempestOrigins", "Assets", "Resources", "AnimePortraits"));

        [Fact]
        public void AllTwelveActs_HaveValidDialoguesBossesAndPortraits()
        {
            Assert.Equal(12, SeasonCampaignCatalog.Acts.Count);
            foreach (var act in SeasonCampaignCatalog.Acts)
            {
                string dPath = Path.Combine(DataDir, "dialogues", act.DialogueFile + ".json");
                Assert.True(File.Exists(dPath), $"Missing dialogue JSON for {act.Id}");
                var graph = DialogueGraph.Load(File.ReadAllText(dPath), act.Id);
                Assert.NotEmpty(graph.conversations);

                if (act.Index >= 2)
                {
                    Assert.NotNull(graph.Get(act.OpeningDialogueId));
                    Assert.NotNull(graph.Get(act.ClosingDialogueId));
                }

                if (!string.IsNullOrEmpty(act.BossId))
                {
                    string bPath = Path.Combine(DataDir, "bosses", act.BossId + ".json");
                    Assert.True(File.Exists(bPath), $"Missing boss JSON for {act.Id}: {act.BossId}");
                    var boss = BossDef.Load(File.ReadAllText(bPath));
                    Assert.Equal(act.BossId, boss.id);
                }

                foreach (var key in act.AllowedCast)
                {
                    Assert.True(File.Exists(Path.Combine(PortraitDir, key, "neutral.png")),
                        $"Missing neutral portrait for {key} in {act.Id}");
                }
            }
        }

        [Fact]
        public void ActCompletion_UnlocksHumanFormOgresGluttonyAndSeason1Finale()
        {
            var save = SeasonSaves.New(1, "Normal");
            Assert.False(save.HumanFormUnlocked);
            Assert.Equal(1, save.StrongholdTier);

            SeasonCampaignCatalog.ApplyActCompletion(save, SeasonCampaignCatalog.Get(2));
            Assert.Contains("ranga", save.PartyUnlocked);
            Assert.Equal(2, save.StrongholdTier);

            SeasonCampaignCatalog.ApplyActCompletion(save, SeasonCampaignCatalog.Get(4));
            Assert.True(save.HumanFormUnlocked);
            Assert.Contains("c4_ifrit_defeated", save.StoryFlags);

            SeasonCampaignCatalog.ApplyActCompletion(save, SeasonCampaignCatalog.Get(5));
            Assert.Contains("benimaru", save.PartyUnlocked);
            Assert.Contains("shuna", save.PartyUnlocked);
            Assert.Equal(3, save.StrongholdTier);

            SeasonCampaignCatalog.ApplyActCompletion(save, SeasonCampaignCatalog.Get(7));
            Assert.Contains("c7_orc_disaster_defeated", save.StoryFlags);
            Assert.True(save.SkillTreeRanks["gluttony_evolve"] >= 1);

            SeasonCampaignCatalog.ApplyActCompletion(save, SeasonCampaignCatalog.Get(11));
            Assert.Contains("season1_complete", save.StoryFlags);
        }

        [Fact]
        public void MilimHoneyGambit_AndCharybdisMultiPart_LoadAndResolve()
        {
            var milim = BossDef.Load(File.ReadAllText(Path.Combine(DataDir, "bosses", "milim.json")));
            var engine = new BossBattleEngine(milim, playerMaxHp: 180);
            var honeyWin = engine.PlayerItem("honey");
            Assert.True(honeyWin.InstantVictory);
            Assert.Equal(BossBattlePhase.Victory, engine.State);

            var charybdis = BossDef.Load(File.ReadAllText(Path.Combine(DataDir, "bosses", "charybdis.json")));
            Assert.Equal(3, charybdis.parts.Length);
        }
    }
}
