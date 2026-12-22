using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using TempestOrigins.Core;
using Xunit;
using static TempestOrigins.Core.AnimePortraitCatalog;

namespace TempestOrigins.Core.Tests
{
    public sealed class PortraitTests
    {
        [Fact]
        public void SeasonExpressionsAreDistinctRgbaTexturesWithUniqueUnityIds()
        {
            var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../TempestOrigins/Assets/Resources"));
            var leads = "rimuru_slime rimuru_human veldora great_sage shizu ifrit benimaru shuna shion milim ramiris".Split(' ');
            var moods = "neutral smile smug_laugh determined shocked angry sad_worried thinking".Split(' ');
            var hashes = new HashSet<string>();
            var ids = new HashSet<string>();
            void CheckMeta(string path)
            {
                string meta = File.ReadAllText(path + ".meta");
                string guid = meta.Split('\n').Single(s => s.StartsWith("guid: ")).Substring(6).Trim();
                Assert.True(Guid.TryParseExact(guid, "N", out _) && ids.Add(guid), path);
                if (path.EndsWith(".png"))
                {
                    Assert.Contains("alphaIsTransparency: 1", meta);
                    Assert.Contains("nPOTScale: 0", meta);
                }
            }

            Assert.Equal(Entries.Keys.OrderBy(k => k), Roster.OrderBy(k => k));
            foreach (var key in Roster)
            {
                CheckMeta(Path.Combine(root, ResourcePrefix, key));
                IEnumerable<string> expected = leads.Contains(key) ? moods : new[] { "neutral" };
                if (key == "shizu" || key == "rimuru_human") expected = expected.Append("masked");
                Assert.Equal(expected, ExpressionsFor(key));
                foreach (string pose in expected)
                {
                    string path = LoadExpression(key, pose, s => s, out string badge);
                    Assert.Equal(ResourcePrefix + key + "/" + pose, path);
                    Assert.Empty(badge);
                    string file = Path.Combine(root, path + ".png");
                    CheckMeta(file);
                    byte[] data = File.ReadAllBytes(file);
                    Assert.True(hashes.Add(Convert.ToHexString(SHA256.HashData(data))), path);
                    Assert.Equal("89504E470D0A1A0A0000000D49484452", Convert.ToHexString(data, 0, 16));
                    Assert.Equal(768, BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(16)));
                    Assert.Equal(768, BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(20)));
                    Assert.Equal(8, data[24]);
                    Assert.Equal(6, data[25]);
                }
            }
            Assert.Equal(113, hashes.Count);
        }

        [Theory]
        [InlineData("sad_worried", "Sad / worried")]
        [InlineData("smug_laugh", "Smug laugh")]
        [InlineData("angry", "Angry")]
        public void MissingPoseUsesNeutralThenOldPaintingAndLabelsOnlyAnActualFallback(string pose, string label)
        {
            const string key = "AnimePortraits/ranga";
            var paths = new List<string>();
            string available = key + "/neutral";
            string Fetch(string path) { paths.Add(path); return path == available ? path : null; }
            Assert.Equal(available, LoadExpression("ranga", pose, Fetch, out var badge));
            Assert.Equal(label, badge);
            Assert.Equal(new[] { key + "/" + pose, available }, paths);
            available = key;
            Assert.Equal(key, LoadExpression("ranga", pose, Fetch, out badge));
            Assert.Equal(label, badge);
            available = null;
            Assert.Null(LoadExpression("ranga", pose, Fetch, out badge));
            Assert.Empty(badge);
        }

        [Fact]
        public void RestrictsResourcePathsAndMaskVariants()
        {
            Assert.Null(LoadExpression("../shizu", "neutral", s => s, out _));
            Assert.Equal("AnimePortraits/shizu/neutral", LoadExpression("shizu", "../angry", s => s, out var badge));
            Assert.Empty(badge);
            Assert.False(ValidExpression("rimuru_slime", "masked"));
            foreach (var key in new[] { "shizu", "rimuru_human" })
            {
                Assert.True(ValidExpression(key, "unmasked"));
                Assert.Equal(ResourcePrefix + key + "/neutral", LoadExpression(key, "unmasked", s => s, out badge));
                Assert.Empty(badge);
            }
            foreach (string key in Roster.Except(LegacyRoster))
                Assert.Equal(key, KeyFor(Entries[key].Name));
        }
    }
}
