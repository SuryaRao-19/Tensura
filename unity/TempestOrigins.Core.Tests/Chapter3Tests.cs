using System;
using System.Collections.Generic;
using System.IO;
using TempestOrigins.Core;
using Xunit;

namespace TempestOrigins.Core.Tests
{
    public sealed class Chapter3Tests
    {
        private static string ResDir => Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                "TempestOrigins", "Assets", "Resources"));

        [Fact]
        public void Chapter3Rooms_AssetsAndObjectiveChain_Valid()
        {
            Assert.Equal(4, Chapter3Data.RoomOrder.Length);
            foreach (var id in Chapter3Data.RoomOrder)
            {
                var rm = Chapter3Data.Rooms[id];
                Assert.True(rm.WalkablePixel(rm.EntryPx.X, rm.EntryPx.Y));
                Assert.True(File.Exists(Path.Combine(ResDir, "Environments", rm.Backdrop + ".png")),
                    $"Missing Chapter 3 backdrop: {rm.Backdrop}.png");
            }

            Assert.True(File.Exists(Path.Combine(ResDir, "Sprites", "kaijin.png")));
            Assert.True(File.Exists(Path.Combine(ResDir, "Sprites", "kaijin_n.png")));

            var flags = new HashSet<string>();
            Assert.Contains("Dwargon Gate", Chapter3Data.ObjectiveText("trade_road", flags));
            flags.Add("c3_gate");
            Assert.Contains("Smithy", Chapter3Data.ObjectiveText("dwargon_gate", flags));
            flags.Add("c3_kaijin");
            Assert.Contains("Sealed Mine", Chapter3Data.ObjectiveText("dwargon_smithy", flags));
            flags.Add("c3_ore");
            Assert.Contains("Armorsaurus", Chapter3Data.ObjectiveText("dwargon_mine", flags));
            flags.Add("c3_dwargon_arrived");
            Assert.Contains("Chapter 3 Complete", Chapter3Data.ObjectiveText("dwargon_mine", flags));
        }
    }
}
