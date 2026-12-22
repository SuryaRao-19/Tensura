using System;
using System.Collections.Generic;
using System.IO;
#if UNITY_5_3_OR_NEWER
using Newtonsoft.Json;
#else
using System.Text.Json;
#endif

namespace TempestOrigins.Core
{
    public sealed class SaveEnvelope
    {
        public int SchemaVersion { get; set; } = SaveModel.CurrentSchemaVersion;
        public string SavedAtUtc { get; set; } = string.Empty;
        public string Form { get; set; } = "slime";
        public List<string> KnownSkills { get; set; } = new List<string> { "water_blade" };
        public List<string> BuiltBuildings { get; set; } = new List<string>();
        public ProgressionData Progression { get; set; } = PlayerProgression.Initial();
    }

    /// <summary>
    /// Atomic JSON save/load with .bak backup and strict validation rollback.
    /// Uses Newtonsoft.Json inside Unity 6 and System.Text.Json in standalone .NET tests.
    /// </summary>
    public static class SaveModel
    {
        public const int CurrentSchemaVersion = 1;

        public static string Serialize(SaveEnvelope envelope)
        {
#if UNITY_5_3_OR_NEWER
            return JsonConvert.SerializeObject(envelope, Formatting.Indented);
#else
            return JsonSerializer.Serialize(envelope, new JsonSerializerOptions { WriteIndented = true });
#endif
        }

        public static SaveEnvelope Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;
#if UNITY_5_3_OR_NEWER
            return JsonConvert.DeserializeObject<SaveEnvelope>(json);
#else
            return JsonSerializer.Deserialize<SaveEnvelope>(json);
#endif
        }

        public static string SaveAtomic(
            string path,
            SaveEnvelope envelope,
            ICollection<string> knownPlaces)
        {
            if (envelope == null || envelope.Progression == null)
                return "Invalid save payload";
            if (!PlayerProgression.Validate(envelope.Progression, envelope.KnownSkills, knownPlaces))
                return "Save validation failed";

            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            envelope.SchemaVersion = CurrentSchemaVersion;
            envelope.SavedAtUtc = DateTime.UtcNow.ToString("O");

            string json = Serialize(envelope);
            string tmpPath = path + ".tmp";
            string bakPath = path + ".bak";

            try
            {
                File.WriteAllText(tmpPath, json);
                if (File.Exists(path))
                {
                    if (File.Exists(bakPath))
                        File.Delete(bakPath);
                    File.Copy(path, bakPath, overwrite: true);
                    File.Delete(path);
                }
                File.Move(tmpPath, path);
                return string.Empty;
            }
            catch (Exception ex)
            {
                if (File.Exists(tmpPath))
                {
                    try { File.Delete(tmpPath); } catch { /* best effort cleanup */ }
                }
                return ex.Message;
            }
        }

        public static (SaveEnvelope Envelope, bool UsedBackup, string Error) LoadWithFallback(
            string path,
            ICollection<string> knownPlaces)
        {
            var primary = TryLoadFile(path, knownPlaces);
            if (primary.Envelope != null)
                return (primary.Envelope, false, string.Empty);

            string bakPath = path + ".bak";
            if (File.Exists(bakPath))
            {
                var backup = TryLoadFile(bakPath, knownPlaces);
                if (backup.Envelope != null)
                    return (backup.Envelope, true, string.Empty);
            }

            return (null, false, primary.Error);
        }

        private static (SaveEnvelope Envelope, string Error) TryLoadFile(string path, ICollection<string> knownPlaces)
        {
            if (!File.Exists(path))
                return (null, "Save file not found");
            try
            {
                string json = File.ReadAllText(path);
                var envelope = Deserialize(json);
                if (envelope == null || envelope.Progression == null)
                    return (null, "Corrupt save envelope");
                if (envelope.SchemaVersion != CurrentSchemaVersion)
                    return (null, "Unsupported save schema version");
                if (!PlayerProgression.Validate(envelope.Progression, envelope.KnownSkills, knownPlaces))
                    return (null, "Save failed progression validation");
                return (envelope, string.Empty);
            }
            catch (Exception ex)
            {
                return (null, ex.Message);
            }
        }
    }
}
