using System;
using System.IO;
using System.Linq;
using TempestOrigins.Core;
using Xunit;
using static TempestOrigins.Core.SkillTraining;

namespace TempestOrigins.Core.Tests
{
    public sealed class SkillTrainingTests
    {
        private static string Data(string id) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory,
            "../../../../TempestOrigins/Assets/Resources/Data", id + ".json"));
        private static readonly SkillCatalog Skills = SkillCatalog.FromJson(Data("skills"));
        private static readonly SkillTreeGraph Tree = SkillTreeGraph.Load(Data("skill_tree"), Skills);
        private readonly SaveV3Envelope save = SeasonSaves.New(1);

        private void Fund(int sp)
        {
            save.Progression.Level = sp + 1;
            save.Progression.SkillPoints = sp;
        }

        private void Reject(string id)
        {
            string before = SeasonJson.Write(save);
            Assert.NotEmpty(Buy(save, Tree, id));
            Assert.Equal(before, SeasonJson.Write(save));
        }

        [Fact]
        public void PresetsHaveIndependentTypedSlotsAndRespectLimits()
        {
            Fund(24);
            save.ActId = "c4";
            save.PartyUnlocked.AddRange(new[] { "ranga", "gobta", "shizu" });
            save.StoryFlags.Add("c4_ifrit_defeated");
            foreach (var id in new[] { "acid_shot", "water_pressure", "magic_sense", "weakness_scan",
                "parallel_calc", "stomach_expand", "wind_cutter", "regeneration" })
                Assert.Empty(Buy(save, Tree, id));
            foreach (var id in new[] { "acid_shot", "magic_sense", "predator", "great_sage", "wind_cutter",
                "water_pressure", "weakness_scan", "stomach_expand" })
                Assert.Empty(Toggle(save, Tree, id));
            Assert.Equal(6, Current(save).ActiveSkills.Count);
            Assert.Equal(3, Current(save).PassivePerks.Count);
            Assert.NotEmpty(Toggle(save, Tree, "parallel_calc"));
            Assert.NotEmpty(Toggle(save, Tree, "regeneration"));
            Assert.NotEmpty(Toggle(save, Tree, "black_flame"));
            Assert.Empty(Toggle(save, Tree, "gobta", true));
            Assert.Empty(Toggle(save, Tree, "ranga", true));
            Assert.NotEmpty(Toggle(save, Tree, "shizu", true));
            Assert.NotEmpty(Toggle(save, Tree, "shion", true));
            Assert.False(Select(save, 3));
            Assert.Equal(1.05f, Power(save, "water_blade"));
            Assert.True(Select(save, 2));
            Assert.Equal(1f, Power(save, "water_blade"));
            Assert.Single(Current(save).ActiveSkills);
            Assert.True(SeasonSaves.Valid(save, 1, Tree));
            Respec(save, Tree);
            Assert.Empty(save.Loadouts[0].PassivePerks);
            Assert.Equal(2, save.Loadouts[0].PartyAssists.Count);
            Assert.True(SeasonSaves.Valid(save, 1, Tree));
            Current(save).PassivePerks.Add("water_blade");
            Assert.False(SeasonSaves.Valid(save, 1, Tree));
        }

        [Fact]
        public void NewSamplesAutoEquipJustOnceAcrossChapterCheckpoints()
        {
            var chapter = SeasonSaves.ToChapter(save);
            chapter.LearnedSkills.Add("body_slam");
            var next = SeasonSaves.FromChapter(chapter, 1, save);
            Assert.Contains("body_slam", Current(next).ActiveSkills);
            Assert.Empty(Toggle(next, Tree, "body_slam"));
            var again = SeasonSaves.FromChapter(chapter, 1, next);
            Assert.DoesNotContain("body_slam", Current(again).ActiveSkills);
            Assert.Equal(1, Rank(again, "body_slam"));
        }

        [Fact]
        public void RejectsMissingPriceAndMalformedPositions()
        {
            foreach (var damage in new Action<SkillTreeGraph.Node>[] {
                n => n.pos = new[] { 1 }, n => n.spCost = -1, n => n.requiresFlag = null })
            {
                var copy = SeasonJson.Read<SkillTreeGraph>(Data("skill_tree"));
                damage(copy.nodes.First());
                Assert.Throws<InvalidDataException>(() => SkillTreeGraph.Load(SeasonJson.Write(copy), Skills));
            }
        }

        [Fact]
        public void FreeSampleRequiresAbsorptionAndSurvivesRefund()
        {
            Reject("body_slam");
            Reject("unknown");
            Reject("acid_shot");
            save.StoryFlags.Add("c1_beetle_absorbed");
            Assert.Empty(Buy(save, Tree, "body_slam"));
            Reject("body_slam");
            Fund(4);
            for (int rank = 2; rank <= 5; rank++)
            {
                Assert.Empty(Buy(save, Tree, "body_slam"));
                Assert.Equal(rank, Rank(save, "body_slam"));
            }
            Reject("body_slam");
            Assert.True(SeasonSaves.Valid(save, 1, Tree));
            Respec(save, Tree);
            Respec(save, Tree);
            Assert.Equal(1, Rank(save, "body_slam"));
            Assert.Equal(4, save.Progression.SkillPoints);
        }

        [Fact]
        public void EvolutionNeedsBothParentsAndStoryThenRefundsExactCosts()
        {
            Fund(12);
            save.ActId = "c7";
            save.StoryFlags.UnionWith(new[] { "c4_shizu_farewell", "c5_ogre_pact" });
            Assert.Empty(Buy(save, Tree, "enhanced_absorption"));
            Assert.Empty(Buy(save, Tree, "mimic_human"));
            Reject("gluttony_evolve");
            Assert.Empty(Buy(save, Tree, "corrosion"));
            Reject("gluttony_evolve");
            save.StoryFlags.Add("c7_orc_disaster_defeated");
            for (int i = 0; i < 5; i++) Assert.Empty(Buy(save, Tree, "gluttony_evolve"));
            Assert.Equal(0, save.Progression.SkillPoints);
            Assert.Equal(6, DevourRank(save));
            Assert.Equal(0.6f, DevourThreshold(save));
            Assert.NotEmpty(Toggle(save, Tree, "gluttony_evolve"));
            Assert.Equal(12, Refund(save, Tree));
            var copy = SeasonJson.Read<SaveV3Envelope>(SeasonJson.Write(save));
            Assert.True(SeasonSaves.Valid(copy, 1, Tree));
            Respec(copy, Tree);
            Assert.Equal(12, copy.Progression.SkillPoints);
            Assert.Equal(1, Rank(copy, "predator"));
            Assert.Equal(0, Rank(copy, "gluttony_evolve"));
            Assert.True(SeasonSaves.Valid(copy, 1, Tree));
        }

        [Fact]
        public void RejectsDoubleSpentPointsAndForgedRefunds()
        {
            Fund(1);
            Assert.Empty(Buy(save, Tree, "acid_shot"));
            save.Progression.SkillPoints++;
            Assert.False(SeasonSaves.Valid(save, 1, Tree));
            save.Progression.SkillPoints--;
            save.PurchasedRanks["acid_shot"]++;
            Assert.False(SeasonSaves.Valid(save, 1, Tree));
        }
    }
}
