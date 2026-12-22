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
