using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TempestOrigins.Core;
using Xunit;
using static TempestOrigins.Core.DialogueGraph;

namespace TempestOrigins.Core.Tests
{
    public sealed class DialogueTests
    {
        private static readonly string Resources = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            "../../../../TempestOrigins/Assets/Resources"));
        private static string Json(string act) => File.ReadAllText(Path.Combine(Resources, "Data/dialogues", act + ".json"));
        private static DialogueGraph Graph(string act = "c1") => Load(Json(act), act);
        private static DialogueSession Fresh() => new DialogueSession(new HashSet<string>());

        [Theory]
        [InlineData("prologue", 3, 18)]
        [InlineData("c1", 8, 31)]
        public void RealConversationsPlayThroughAndUseLocalArt(string act, int count, int lines)
        {
            var graph = Graph(act);
            var session = Fresh();
            Assert.Equal(count, graph.conversations.Length);
            foreach (var scene in graph.conversations)
            {
                Assert.Same(scene, graph.Get(scene.id));
                if (scene.cg != "")
                    Assert.True(File.Exists(Path.Combine(Resources, "Environments", scene.cg + ".png")));
                session.Begin(scene);
                for (int i = 0; i < scene.nodes.Length; i++)
                {
                    var node = scene.nodes[i];
                    if (node.portrait != "")
                        Assert.True(File.Exists(Path.Combine(Resources, "AnimePortraits", node.portrait + ".png")));
                    Assert.Equal(i, session.Index);
                    Assert.Equal(0, session.Visible);
                    session.Advance();
                    Assert.Equal(node.text.Length, session.Visible);
                    Assert.Equal(node.text, session.History.Last().Text);
                    if (session.CanChoose) session.Choose(0);
                    else session.Advance();
                }
                Assert.True(session.Finished);
            }
            Assert.Equal(lines, session.History.Count(x => x.Speaker != "Your choice"));
        }

        [Theory]
        [InlineData(0, "family_response", "family")]
        [InlineData(1, "party_response", "")]
        public void AutoAndSkipCannotAcceptTheNamingChoice(int index, string target, string flag)
        {
            var graph = Graph();
            var session = Fresh();
            var choice = graph.Get("name_choice");
            session.Begin(choice);
            session.Choose(index);
            Assert.False(session.Finished);
            session.Advance();
            session.Begin(choice);
            Assert.True(session.WasRead);
            session.ToggleAuto();
            session.Tick(5, true);
            session.Tick(10, false);
            session.Advance();
            session.Choose(-1);
            session.Choose(2);
            Assert.True(session.CanChoose);
            session.Move(-1);
            Assert.Equal(1, session.Selection);
            session.Move(1);
            Assert.Equal(0, session.Selection);
            session.Choose(index);
            session.Choose(1-index);
            Assert.True(session.Finished);
            Assert.Equal(index, session.Selection);
            Assert.Equal("Your choice", session.History.Last().Speaker);
            var selected = session.Current.choices[session.Selection];
            Assert.Equal(target, selected.nextId);
            Assert.Equal(flag, selected.setFlag);
            session.Begin(graph.Get(selected.nextId));
            Assert.False(session.WasRead);
            Assert.Equal("Veldora", session.Line.speaker);
            Assert.Contains(graph.Get("plan").nodes, n => n.text.Contains("Rimuru Tempest"));
        }

        [Fact]
        public void AutoWaitsForReadingAndDoesNotSkipAnUnreadLine()
        {
            var session = Fresh();
            var scene = Graph().Get("dragon");
            session.Begin(scene);
            session.Advance();
            session.Begin(scene);
            session.ToggleAuto();
            session.Tick(0.13, true);
            Assert.Equal(1, session.Index);
            Assert.False(session.WasRead);
            session.Tick(0.13, true);
            Assert.InRange(session.Visible, 1, 6);
            session.Tick(10, true);
            session.Tick(10, true);
            Assert.True(session.Revealed);
            Assert.Equal(1, session.Index);
            session.Tick(0.5, false);
            Assert.Equal(1, session.Index);
            session.Tick(10, false);
            Assert.Equal(2, session.Index);
            Assert.Equal(0, session.Visible);
        }

        [Fact]
        public void BacklogAndHidePauseRevealAndBlockAllInput()
        {
            var session = Fresh();
            session.Begin(Graph().Get("name_choice"));
            session.Tick(0.25, false);
            int visible = session.Visible;
            session.ToggleLog();
            session.ToggleHide();
            session.ToggleAuto();
            session.Advance();
            session.Tick(10, true);
            Assert.True(session.LogOpen);
            Assert.False(session.Auto);
            Assert.False(session.Hidden);
            Assert.Equal(visible, session.Visible);
            Assert.Empty(session.History);
            session.ToggleLog();
            session.Advance();
            session.ToggleHide();
            session.ToggleLog();
            session.Move(1);
            session.Choose(0);
            Assert.False(session.LogOpen);
            Assert.Equal(0, session.Selection);
            Assert.False(session.Finished);
            session.ToggleHide();
            session.Choose(1);
            Assert.True(session.Finished);
            session.Advance();
            Assert.Equal(2, session.History.Count);
        }

        [Fact]
        public void HistoryIsChronologicalBoundedAndDoesNotRevealPartialLines()
        {
            var session = Fresh();
            var lines = Enumerable.Range(0, 130).Select(i => new Chapter1Line("Echo", "Note " + i)).ToArray();
            session.Begin(Conversation.Adapt("c1","echo",lines,Array.Empty<string>()));
            for (int i = 0; i < 129; i++) { session.Advance(); session.Advance(); }
            session.ToggleLog();
            Assert.Equal(DialogueSession.HistoryLimit, session.History.Count);
            Assert.Equal("Note 9", session.History.First().Text);
            Assert.Equal("Note 128", session.History.Last().Text);
            for (int i = 0; i < 60; i++) session.Scroll(1);
            Assert.Equal(session.Pages-1, session.Page);
            for (int i = 0; i < 60; i++) session.Scroll(-1);
            Assert.Equal(0, session.Page);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        [InlineData(120)]
        public void RevealRateIsIndependentOfFramerateAndKeepsGraphemesIntact(int rate)
        {
            var session = Fresh();
            var line = new Chapter1Line("Echo", "a\u0301🌀" + new string('z', 100));
            session.Begin(Conversation.Adapt("c1", "echo", new[] {line}, Array.Empty<string>()));
            foreach (double invalid in new[] { -10d, 0d, double.PositiveInfinity, double.NaN }) session.Tick(invalid, false);
            Assert.Equal(0, session.Visible);
            for (int i = 0; i < rate; i++)
            {
                session.Tick(1d / rate, false);
                Assert.DoesNotContain(session.Visible, new[] { 1, 3 });
            }
            Assert.InRange(session.Visible, 37, 38);
        }

        [Fact]
        public void LegacyMemoryArrivalHintsAndEchoVariantsStayPlayable()
        {
            var session = Fresh();
            var variants = Chapter1Data.PrologueMemories.Values.Concat(Chapter1Data.Arrival.Values)
                .Concat(new[] { Chapter1Data.HerbLines, Chapter1Data.BuildQuietAfterSeal(false),
                    Chapter1Data.BuildQuietAfterSeal(true) });
            foreach (var lines in variants)
            {
                session.Begin(Conversation.Adapt("c1", "live", lines, Array.Empty<string>()));
                for (int i = 0; i < lines.Length; i++)
                {
                    Assert.Equal(lines[i].Text, session.Line.text);
                    session.Advance();
                    session.Advance();
                }
                Assert.True(session.Finished);
            }
            foreach (var pair in Chapter1Data.EchoNotes.Values)
            {
                var lines = new[] { new Chapter1Line("Echo", pair.Note), new Chapter1Line("Slime", pair.Reply, "rimuru_slime") };
                session.Begin(Conversation.Adapt("c1", "echo", lines, Array.Empty<string>()));
                Assert.False(session.WasRead);
                session.Advance();
            }
        }

        [Fact]
        public void ReadFlagsStayPerSlotSurviveSaveAndDefaultToEmptyOnOlderV3()
        {
            var dir = Directory.CreateTempSubdirectory();
            try
            {
                string Resource(string key) => File.ReadAllText(Path.Combine(Resources, "Data", key + ".json"));
                var store = new SeasonStore(dir.FullName, SkillTreeGraph.Load(Resource("skill_tree"), SkillCatalog.FromJson(Resource("skills"))));
                var slot = SeasonSaves.New(1);
                var scene = Graph("prologue").Get("prologue_intro");
                var session = new DialogueSession(slot.ReadDialogue);
                session.Begin(scene);
                session.Tick(0.05, false);
                Assert.Empty(slot.ReadDialogue);
                session.Advance();
                Assert.Single(slot.ReadDialogue);
                var checkpoint = SeasonSaves.FromChapter(SeasonSaves.ToChapter(slot), 1, slot);
                Assert.Equal("", store.Save(checkpoint));
                var replay = new SeasonMenu(store).Replay(0, "Normal");
                Assert.Equal(slot.ReadDialogue, replay.ReadDialogue);
                replay.ReadDialogue.Clear();
                Assert.Single(store.Read(1).Data.ReadDialogue);
                var loaded = new DialogueSession(store.Read(1).Data.ReadDialogue);
                loaded.Begin(scene);
                Assert.True(loaded.WasRead);
                loaded.Tick(0.2, true);
                Assert.False(loaded.WasRead);
                var other = new DialogueSession(SeasonSaves.New(2).ReadDialogue);
                other.Begin(scene);
                Assert.False(other.WasRead);
                var file = store.FileFor(1);
                var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file)).AsObject();
                Assert.True(json.Remove("ReadDialogue"));
                File.WriteAllText(file, json.ToJsonString());
                Assert.Empty(store.Read(1).Data.ReadDialogue);
                slot.ReadDialogue.Add("bad");
                Assert.NotEmpty(store.Save(slot));
            }
            finally { dir.Delete(true); }
        }

        [Theory]
        [InlineData(2, 0)]
        [InlineData(3, 2)]
        [InlineData(4, 3)]
        public void TopicGridNavigatesOnlyAvailableReplies(int count, int afterDown)
        {
            var session = Fresh();
            var labels = new[] { "Prison", "The long wait", "Friendship", "Later" }.Take(count).ToArray();
            session.Begin(Conversation.Adapt("c1", "talk", new[] { new Chapter1Line("Slime","Wait...","rimuru_slime") }, labels));
            session.Advance();
            session.Move(1);
            session.MoveRow(1);
            Assert.Equal(afterDown, session.Selection);
            session.Choose(session.Selection);
            Assert.Equal(labels[afterDown], session.History.Last().Text);
        }

        [Fact]
        public void ChapterReplayStartsAtTheCaveWithNoSavedChoices()
        {
            var read = new HashSet<string> { "1234567890abcdef" };
            var run = SeasonMenu.ReplayCopy(1, "Hard", read);
            Assert.Equal("c1", run.ActId);
            Assert.Equal("awake", Assert.Single(run.StoryFlags));
            Assert.Equal("Hard", run.Difficulty);
            Assert.Equal(0, run.SlotId);
            Assert.NotSame(run.ReadDialogue, read);
            Assert.Throws<ArgumentOutOfRangeException>(() => SeasonMenu.ReplayCopy(2, "Normal", read));
        }

        [Fact]
        public void InvalidGraphsCannotStageLaterCastBadPathsOrBrokenBranches()
        {
            string json = Json("c1");
            Assert.Throws<InvalidDataException>(() => Load(json, "prologue"));
            foreach (var bad in new Action<DialogueGraph>[] {
                g => g.Get("dragon").nodes[0].portrait = "shuna",
                g => g.Get("dragon").nodes[1].portrait = "rimuru_human",
                g => g.Get("dragon").nodes[0].portrait = "gobta",
                g => g.Get("dragon").nodes[0].portrait = "direwolf",
                g => g.Get("prison").nodes[2].side = "right",
                g => g.Get("prison").nodes[0].expression = "absent",
                g => g.Get("prison").nodes[0].motion = "absent",
                g => g.Get("prison").nodes[0].voice = null,
                g => g.Get("prison").nodes[0].text = "  ",
                g => g.Get("prison").nodes = Array.Empty<Node>(),
                g => g.Get("prison").cg = "../outside",
                g => g.Get("friend").id = "dragon",
                g => g.Get("name_choice").choices[0].nextId = "unknown",
                g => g.Get("name_choice").choices[0].nextId = "name_choice",
                g => g.Get("name_choice").choices[0].label = g.Get("name_choice").choices[1].label,
                g => g.Get("name_choice").choices[1].setFlag = "bad flag",
                g => g.Get("name_choice").choices = null
            })
            {
                var graph = Graph();
                bad(graph);
                Assert.Throws<InvalidDataException>(() => Load(SeasonJson.Write(graph), "c1"));
            }
        }
    }
}
