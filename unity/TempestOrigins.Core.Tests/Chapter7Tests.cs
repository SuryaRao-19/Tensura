using System;
using System.Collections.Generic;
using System.IO;
using TempestOrigins.Core;
using Xunit;

namespace TempestOrigins.Core.Tests
{
    public sealed class Chapter7Tests
    {
        private static string ResDir => Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                "TempestOrigins", "Assets", "Resources"));

        [Fact]
        public void Chapter7Rooms_AssetsAndObjectiveChain_Valid()
        {
            Assert.Equal(3, Chapter7Data.RoomOrder.Length);
            foreach (var id in Chapter7Data.RoomOrder)
            {
                var rm = Chapter7Data.Rooms[id];
                Assert.True(rm.WalkablePixel(rm.EntryPx.X, rm.EntryPx.Y));
                Assert.True(File.Exists(Path.Combine(ResDir, "Environments", rm.Backdrop + ".png")),
                    $"Missing Chapter 7 backdrop: {rm.Backdrop}.png");
            }

            foreach (var npc in new[] { "geld_orc", "orc_scout", "orc_disaster", "gelmud" })
            {
                Assert.True(File.Exists(Path.Combine(ResDir, "Sprites", npc + ".png")), $"Missing sprite: {npc}.png");
                Assert.True(File.Exists(Path.Combine(ResDir, "Sprites", npc + "_n.png")), $"Missing normal: {npc}_n.png");
            }

            var flags = new HashSet<string>();
            Assert.Contains("Benimaru", Chapter7Data.ObjectiveText("marsh_frontline", flags));
            flags.Add("c7_rally");
            Assert.Contains("War-Road", Chapter7Data.ObjectiveText("marsh_frontline", flags));
            Assert.Contains("Orc vanguard", Chapter7Data.ObjectiveText("orc_march", flags));
            flags.Add("c7_scouts");
            Assert.Contains("Crater", Chapter7Data.ObjectiveText("orc_march", flags));
            Assert.Contains("Orc Disaster", Chapter7Data.ObjectiveText("orc_battlefield", flags));
            flags.Add("c7_orc_disaster_defeated");
            Assert.Contains("GLUTTONY", Chapter7Data.ObjectiveText("orc_battlefield", flags));
        }
    }
}
