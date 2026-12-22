using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
#if UNITY_5_3_OR_NEWER
using Newtonsoft.Json;
#else
using System.Text.Json;
using System.Text.Json.Serialization;
#endif

namespace TempestOrigins.Core
{
    public sealed class SkillDef
    {
#if UNITY_5_3_OR_NEWER
        [JsonProperty("id")]
#else
        [JsonPropertyName("id")]
#endif
        public string Id { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("name")]
#else
        [JsonPropertyName("name")]
#endif
        public string Name { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("kind")]
#else
        [JsonPropertyName("kind")]
#endif
        public string Kind { get; set; } = "active";

#if UNITY_5_3_OR_NEWER
        [JsonProperty("mp")]
#else
        [JsonPropertyName("mp")]
#endif
        public int Mp { get; set; }

#if UNITY_5_3_OR_NEWER
        [JsonProperty("cooldown_seconds")]
#else
        [JsonPropertyName("cooldown_seconds")]
#endif
        public float CooldownSeconds { get; set; }

#if UNITY_5_3_OR_NEWER
        [JsonProperty("power")]
#else
        [JsonPropertyName("power")]
#endif
        public int Power { get; set; }

#if UNITY_5_3_OR_NEWER
        [JsonProperty("unlock_chapter")]
#else
        [JsonPropertyName("unlock_chapter")]
#endif
        public string UnlockChapter { get; set; } = "c1";

#if UNITY_5_3_OR_NEWER
        [JsonProperty("target")]
#else
        [JsonPropertyName("target")]
#endif
        public string Target { get; set; } = "aimed";

#if UNITY_5_3_OR_NEWER
        [JsonProperty("effect_id")]
#else
        [JsonPropertyName("effect_id")]
#endif
        public string EffectId { get; set; } = string.Empty;

        public int EffectivePower(int rank)
        {
            int clamped = Math.Max(1, Math.Min(PlayerProgression.MaxSkillRank, rank));
            float mult = 1.0f + 0.15f * (clamped - 1);
            return (int)Math.Round(Power * mult, MidpointRounding.AwayFromZero);
        }

        public float EffectiveMpCost(DerivedStats stats)
        {
            float scale = stats != null ? stats.MpCostScale : 1.0f;
            return (float)Math.Round(Mp * scale, 1, MidpointRounding.AwayFromZero);
        }
    }

    /// <summary>
    /// Pure C# loader and lookup for Assets/Resources/Data/skills.json (30 skills).
    /// </summary>
    public sealed class SkillCatalog
    {
        private readonly Dictionary<string, SkillDef> _byId;
        public IReadOnlyList<SkillDef> All { get; }

        public SkillCatalog(IEnumerable<SkillDef> skills)
        {
            All = (skills ?? Enumerable.Empty<SkillDef>()).Where(s => s != null && !string.IsNullOrEmpty(s.Id)).ToList();
            _byId = new Dictionary<string, SkillDef>(StringComparer.Ordinal);
            foreach (var s in All)
                _byId[s.Id] = s;
        }

        public SkillDef Get(string id)
        {
            if (string.IsNullOrEmpty(id))
                return null;
            return _byId.TryGetValue(id, out var def) ? def : null;
        }

        public string Title(string id)
        {
            var def = Get(id);
            return def != null ? def.Name : id;
        }

        public static SkillCatalog FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new SkillCatalog(Array.Empty<SkillDef>());
#if UNITY_5_3_OR_NEWER
            var list = JsonConvert.DeserializeObject<List<SkillDef>>(json);
#else
            var list = JsonSerializer.Deserialize<List<SkillDef>>(json);
#endif
            return new SkillCatalog(list);
        }

        public static SkillCatalog LoadFromFile(string path)
        {
            return FromJson(File.ReadAllText(path));
        }
    }
}
