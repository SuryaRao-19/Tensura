using System;
using System.Collections.Generic;
using System.IO;
using TempestOrigins.Core;
using Xunit;

namespace TempestOrigins.Core.Tests
{
    public sealed class Chapter4Tests
    {
        private static string ResDir => Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                "TempestOrigins", "Assets", "Resources"));

        [Fact]
        public void Chapter4Rooms_AssetsAndObjectiveChain_Valid()
        {
            Assert.Equal(3, Chapter4Data.RoomOrder.Length);
            foreach (var id in Chapter4Data.RoomOrder)
            {
                var rm = Chapter4Data.Rooms[id];
                Assert.True(rm.WalkablePixel(rm.EntryPx.X, rm.EntryPx.Y));
                Assert.True(File.Exists(Path.Combine(ResDir, "Environments", rm.Backdrop + ".png")),
                    $"Missing Chapter 4 backdrop: {rm.Backdrop}.png");
            }

            Assert.True(File.Exists(Path.Combine(ResDir, "Sprites", "shizu.png")));
            Assert.True(File.Exists(Path.Combine(ResDir, "Sprites", "shizu_n.png")));

            var flags = new HashSet<string>();
            Assert.Contains("Shizu", Chapter4Data.ObjectiveText("forest_camp", flags));
            flags.Add("c4_shizu_talk");
            Assert.Contains("trail", Chapter4Data.ObjectiveText("forest_camp", flags));
            Assert.Contains("Ifrit", Chapter4Data.ObjectiveText("ifrit_arena", flags));
            flags.Add("c4_shizu_farewell");
            Assert.Contains("Human Form", Chapter4Data.ObjectiveText("ifrit_arena", flags));
        }
    }
}
