using System;
using System.Collections.Generic;
using System.IO;
using TempestOrigins.Core;
using Xunit;

namespace TempestOrigins.Core.Tests
{
    public sealed class Chapter6Tests
    {
        private static string ResDir => Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                "TempestOrigins", "Assets", "Resources"));

        [Fact]
        public void Chapter6Rooms_AssetsAndObjectiveChain_Valid()
        {
            Assert.Equal(3, Chapter6Data.RoomOrder.Length);
            foreach (var id in Chapter6Data.RoomOrder)
            {
                var rm = Chapter6Data.Rooms[id];
                Assert.True(rm.WalkablePixel(rm.EntryPx.X, rm.EntryPx.Y));
                Assert.True(File.Exists(Path.Combine(ResDir, "Environments", rm.Backdrop + ".png")),
                    $"Missing Chapter 6 backdrop: {rm.Backdrop}.png");
            }

            foreach (var npc in new[] { "treyni", "gelmud", "gabiru", "souei" })
            {
                Assert.True(File.Exists(Path.Combine(ResDir, "Sprites", npc + ".png")), $"Missing sprite: {npc}.png");
                Assert.True(File.Exists(Path.Combine(ResDir, "Sprites", npc + "_n.png")), $"Missing normal: {npc}_n.png");
            }

            var flags = new HashSet<string>();
            Assert.Contains("Treyni", Chapter6Data.ObjectiveText("marsh_gate", flags));
            flags.Add("c6_treyni_talk");
            Assert.Contains("Reedbank", Chapter6Data.ObjectiveText("marsh_gate", flags));
            Assert.Contains("Gelmud", Chapter6Data.ObjectiveText("shadow_reedbank", flags));
            flags.Add("c6_gelmud_seen");
            Assert.Contains("Causeway", Chapter6Data.ObjectiveText("shadow_reedbank", flags));
            Assert.Contains("Gabiru", Chapter6Data.ObjectiveText("lizard_camp", flags));
            flags.Add("c6_marsh_alliance");
            Assert.Contains("Alliance", Chapter6Data.ObjectiveText("lizard_camp", flags));
        }
    }
}
