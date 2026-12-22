using System;
using System.Collections.Generic;
using System.IO;
#if UNITY_5_3_OR_NEWER
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
#else
using System.Text.Json;
#endif

namespace TempestOrigins.Core
{
    public static class SeasonJson
    {
#if UNITY_5_3_OR_NEWER
        // Do not append to initialized lists on deserialization.
        private static readonly JsonSerializerSettings Options = new JsonSerializerSettings
        {
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            DateParseHandling = DateParseHandling.None,
            MaxDepth = 32
        };

        public static T Read<T>(string json) => JsonConvert.DeserializeObject<T>(json, Options);
        public static string Write<T>(T value) => JsonConvert.SerializeObject(value, Formatting.Indented, Options);
        public static HashSet<string> Fields(string json)
        {
            var obj = JObject.Parse(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
            var fields = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in obj.Properties()) fields.Add(p.Name);
            if (obj["SchemaVersion"]?.Type != JTokenType.Integer) throw new InvalidDataException("Invalid schema");
            return fields;
        }
#else
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            AllowDuplicateProperties = false, MaxDepth = 32, WriteIndented = true
        };

        public static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
        public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);
        public static HashSet<string> Fields(string json)
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 32, AllowDuplicateProperties = false });
            var fields = new HashSet<string>(StringComparer.Ordinal);
            foreach (var p in doc.RootElement.EnumerateObject()) fields.Add(p.Name);
            return fields;
        }
#endif
    }
}
