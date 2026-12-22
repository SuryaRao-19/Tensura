using System;
using System.Collections.Generic;
using System.IO;
using TempestOrigins.Core;
using Xunit;

namespace TempestOrigins.Core.Tests
{
    public sealed class Chapter2Tests
    {
        private static string ResDir => Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                "TempestOrigins", "Assets", "Resources"));

        [Fact]
        public void Chapter2Rooms_AndObjectiveChain_WorkCleanly()
        {
            Assert.Equal(3, Chapter2Data.RoomOrder.Length);
            foreach (var id in Chapter2Data.RoomOrder)
            {
                Assert.True(Chapter2Data.Rooms.ContainsKey(id));
                var rm = Chapter2Data.Rooms[id];
                Assert.True(rm.WalkablePixel(rm.EntryPx.X, rm.EntryPx.Y));
                Assert.False(rm.WalkablePixel(2f, 2f));
                Assert.True(File.Exists(Path.Combine(ResDir, "Environments", rm.Backdrop + ".png")),
                    $"Missing Chapter 2 backdrop: {rm.Backdrop}.png");
                Assert.NotEmpty(Chapter2Data.Obstacles(id));
                Assert.NotEmpty(Chapter2Data.Lights(id));
                Assert.NotEmpty(Chapter2Data.Echoes(id));
            }

            // Verify creek blocks north/south but wooden bridge lets player cross!
            var trailObs = Chapter2Data.Obstacles("jura_path");
            var northCreek = RoomCollision.Resolve(new Vec2(584f, 120f), 14f, trailObs, 44f, 724f, 44f, 468f);
            Assert.NotEqual(584f, northCreek.X);
            var bridgeCross = RoomCollision.Resolve(new Vec2(584f, 260f), 14f, trailObs, 44f, 724f, 44f, 468f);
            Assert.Equal(584f, bridgeCross.X);

            var flags = new HashSet<string>();
            Assert.Contains("scouts", Chapter2Data.ObjectiveText("jura_path", flags));
            Assert.Equal(3, Chapter2Data.Enemies("jura_path", flags).Count);
            flags.Add("c2_scouts");
            Assert.Contains("east", Chapter2Data.ObjectiveText("jura_path", flags));

            Assert.Contains("Rigurd", Chapter2Data.ObjectiveText("goblin_village", flags));
            flags.Add("c2_rigurd");
            Assert.Contains("raiders", Chapter2Data.ObjectiveText("goblin_village", flags));
            Assert.Equal(2, Chapter2Data.Enemies("goblin_village", flags).Count);
            flags.Add("c2_ambush");
            Assert.Contains("barricade", Chapter2Data.ObjectiveText("goblin_village", flags));
            flags.Add("c2_barricade");
            Assert.Contains("Direwolf Glade", Chapter2Data.ObjectiveText("goblin_village", flags));

            Assert.Contains("Direwolf Alpha", Chapter2Data.ObjectiveText("wolf_glade", flags));
            flags.Add("c2_ranga_named");
            Assert.Contains("Chapter 2 Complete", Chapter2Data.ObjectiveText("wolf_glade", flags));
        }

        [Fact]
        public void PolishAssets_AudioBgmsAndExtractedSpritesExist()
        {
            foreach (var bgm in new[] { "bgm_menu", "bgm_cave", "bgm_village", "bgm_boss", "bgm_finale" })
            {
                Assert.True(File.Exists(Path.Combine(ResDir, "Audio", bgm + ".wav")),
                    $"Missing BGM WAV: {bgm}.wav");
            }

            foreach (var sp in new[] { "rigurd", "gazel", "gabiru", "ranga" })
            {
                Assert.True(File.Exists(Path.Combine(ResDir, "Sprites", sp + ".png")),
                    $"Missing sprite: {sp}.png");
                Assert.True(File.Exists(Path.Combine(ResDir, "Sprites", sp + "_n.png")),
                    $"Missing normal map: {sp}_n.png");
            }

            foreach (var prop in new[] { "echo_crystal", "water_bolt", "web_trap", "slash_arc", "shrine_pedestal" })
            {
                Assert.True(File.Exists(Path.Combine(ResDir, "Props", prop + ".png")),
                    $"Missing combat prop: {prop}.png");
            }
        }
    }
}
