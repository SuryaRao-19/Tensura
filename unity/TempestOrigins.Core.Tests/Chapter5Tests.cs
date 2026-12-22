using System;
using System.Collections.Generic;
using System.IO;
using TempestOrigins.Core;
using Xunit;

namespace TempestOrigins.Core.Tests
{
    public sealed class Chapter5Tests
    {
        private static string ResDir => Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                "TempestOrigins", "Assets", "Resources"));

        [Fact]
        public void Chapter5Rooms_AssetsAndObjectiveChain_Valid()
        {
            Assert.Equal(3, Chapter5Data.RoomOrder.Length);
            foreach (var id in Chapter5Data.RoomOrder)
            {
                var rm = Chapter5Data.Rooms[id];
                Assert.True(rm.WalkablePixel(rm.EntryPx.X, rm.EntryPx.Y));
                Assert.True(File.Exists(Path.Combine(ResDir, "Environments", rm.Backdrop + ".png")),
                    $"Missing Chapter 5 backdrop: {rm.Backdrop}.png");
            }

            foreach (var ogre in new[] { "benimaru", "shuna", "shion", "souei", "hakurou", "kurobe" })
            {
                Assert.True(File.Exists(Path.Combine(ResDir, "Sprites", ogre + ".png")), $"Missing sprite: {ogre}.png");
                Assert.True(File.Exists(Path.Combine(ResDir, "Sprites", ogre + "_n.png")), $"Missing normal: {ogre}_n.png");
            }

            var flags = new HashSet<string>();
            Assert.Contains("Ogre", Chapter5Data.ObjectiveText("ogre_ruins", flags));
            flags.Add("c5_ogre_talk");
            Assert.Contains("Misty Clearing", Chapter5Data.ObjectiveText("ogre_ruins", flags));
            Assert.Contains("Souei", Chapter5Data.ObjectiveText("misty_clearing", flags));
            flags.Add("c5_ambush_seen");
            Assert.Contains("Courtyard", Chapter5Data.ObjectiveText("misty_clearing", flags));
            Assert.Contains("Vanguard", Chapter5Data.ObjectiveText("training_ground", flags));
            flags.Add("c5_ogre_pact");
            Assert.Contains("Tier 3", Chapter5Data.ObjectiveText("training_ground", flags));
        }
    }
}
