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
    public sealed class ChapterDef
    {
#if UNITY_5_3_OR_NEWER
        [JsonProperty("id")]
#else
        [JsonPropertyName("id")]
#endif
        public string Id { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("title")]
#else
        [JsonPropertyName("title")]
#endif
        public string Title { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("minutes")]
#else
        [JsonPropertyName("minutes")]
#endif
        public int Minutes { get; set; }

#if UNITY_5_3_OR_NEWER
        [JsonProperty("entry_map")]
#else
        [JsonPropertyName("entry_map")]
#endif
        public string EntryMap { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("climax")]
#else
        [JsonPropertyName("climax")]
#endif
        public string Climax { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("beats")]
#else
        [JsonPropertyName("beats")]
#endif
        public string Beats { get; set; } = string.Empty;
    }

    public sealed class SideQuestDef
    {
#if UNITY_5_3_OR_NEWER
        [JsonProperty("id")]
#else
        [JsonPropertyName("id")]
#endif
        public string Id { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("title")]
#else
        [JsonPropertyName("title")]
#endif
        public string Title { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("speaker")]
#else
        [JsonPropertyName("speaker")]
#endif
        public string Speaker { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("gate")]
#else
        [JsonPropertyName("gate")]
#endif
        public string Gate { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("map")]
#else
        [JsonPropertyName("map")]
#endif
        public string MapId { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("action")]
#else
        [JsonPropertyName("action")]
#endif
        public string Action { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("hint")]
#else
        [JsonPropertyName("hint")]
#endif
        public string Hint { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("opening")]
#else
        [JsonPropertyName("opening")]
#endif
        public string Opening { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("choices")]
#else
        [JsonPropertyName("choices")]
#endif
        public List<string> Choices { get; set; } = new List<string>();

#if UNITY_5_3_OR_NEWER
        [JsonProperty("outcomes")]
#else
        [JsonPropertyName("outcomes")]
#endif
        public List<string> Outcomes { get; set; } = new List<string>();

#if UNITY_5_3_OR_NEWER
        [JsonProperty("reward")]
#else
        [JsonPropertyName("reward")]
#endif
        public string Reward { get; set; } = string.Empty;
    }

    public sealed class MapDef
    {
#if UNITY_5_3_OR_NEWER
        [JsonProperty("id")]
#else
        [JsonPropertyName("id")]
#endif
        public string Id { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("chapter")]
#else
        [JsonPropertyName("chapter")]
#endif
        public string Chapter { get; set; } = string.Empty;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("width_tiles")]
#else
        [JsonPropertyName("width_tiles")]
#endif
        public int WidthTiles { get; set; }

#if UNITY_5_3_OR_NEWER
        [JsonProperty("height_tiles")]
#else
        [JsonPropertyName("height_tiles")]
#endif
        public int HeightTiles { get; set; }
    }

    public sealed class WorldDef
    {
#if UNITY_5_3_OR_NEWER
        [JsonProperty("tile_size")]
#else
        [JsonPropertyName("tile_size")]
#endif
        public int TileSize { get; set; } = 16;

#if UNITY_5_3_OR_NEWER
        [JsonProperty("maps")]
#else
        [JsonPropertyName("maps")]
#endif
        public List<MapDef> Maps { get; set; } = new List<MapDef>();
    }

    /// <summary>
    /// Engine-agnostic loader for chapters.json, quests.json, and world.json.
    /// </summary>
    public sealed class WorldDataCatalog
    {
        public IReadOnlyList<ChapterDef> Chapters { get; }
        public IReadOnlyList<SideQuestDef> Quests { get; }
        public WorldDef World { get; }

        public WorldDataCatalog(
            IEnumerable<ChapterDef> chapters,
            IEnumerable<SideQuestDef> quests,
            WorldDef world)
        {
            Chapters = (chapters ?? Enumerable.Empty<ChapterDef>()).ToList();
            Quests = (quests ?? Enumerable.Empty<SideQuestDef>()).ToList();
            World = world ?? new WorldDef();
        }

        public ChapterDef GetChapter(string id) => Chapters.FirstOrDefault(c => c.Id == id);
        public SideQuestDef GetQuest(string id) => Quests.FirstOrDefault(q => q.Id == id);
        public MapDef GetMap(string id) => World.Maps.FirstOrDefault(m => m.Id == id);

        public static WorldDataCatalog FromJson(string chaptersJson, string questsJson, string worldJson)
        {
            var chapters = DeserializeList<ChapterDef>(chaptersJson);
            var quests = DeserializeList<SideQuestDef>(questsJson);
            var world = DeserializeOne<WorldDef>(worldJson);
            return new WorldDataCatalog(chapters, quests, world);
        }

        public static WorldDataCatalog LoadFromDirectory(string dataDir)
        {
            string chapters = File.ReadAllText(Path.Combine(dataDir, "chapters.json"));
            string quests = File.ReadAllText(Path.Combine(dataDir, "quests.json"));
            string world = File.ReadAllText(Path.Combine(dataDir, "world.json"));
            return FromJson(chapters, quests, world);
        }

        private static List<T> DeserializeList<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return new List<T>();
#if UNITY_5_3_OR_NEWER
            return JsonConvert.DeserializeObject<List<T>>(json) ?? new List<T>();
#else
            return JsonSerializer.Deserialize<List<T>>(json) ?? new List<T>();
#endif
        }

        private static T DeserializeOne<T>(string json) where T : class, new()
        {
            if (string.IsNullOrWhiteSpace(json))
                return new T();
#if UNITY_5_3_OR_NEWER
            return JsonConvert.DeserializeObject<T>(json) ?? new T();
#else
            return JsonSerializer.Deserialize<T>(json) ?? new T();
#endif
        }
    }
}
