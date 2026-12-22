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
    public enum GameDifficulty
    {
        Story = 0,
        Normal = 1,
        Hard = 2
    }

    public sealed class GameSettingsData
    {
        public float MasterVolume { get; set; } = 0.8f;
        public bool Muted { get; set; }
        public bool ScreenShake { get; set; } = true;
        public bool DamageNumbers { get; set; } = true;
        public GameDifficulty Difficulty { get; set; } = GameDifficulty.Normal;

        public float EnemyDamageMultiplier()
        {
            switch (Difficulty)
            {
                case GameDifficulty.Story: return 0.70f;
                case GameDifficulty.Hard: return 1.35f;
                default: return 1.0f;
            }
        }

        public float EnemyHpMultiplier()
        {
            switch (Difficulty)
            {
                case GameDifficulty.Story: return 0.75f;
                case GameDifficulty.Hard: return 1.30f;
                default: return 1.0f;
            }
        }

        public void Clamp()
        {
            MasterVolume = Math.Max(0f, Math.Min(1f, MasterVolume));
            if (Difficulty < GameDifficulty.Story || Difficulty > GameDifficulty.Hard)
                Difficulty = GameDifficulty.Normal;
        }
    }

    public readonly struct StatDeltaLine
    {
        public string Label { get; }
        public float Before { get; }
        public float Delta { get; }
        public bool IsImprovement { get; }

        public StatDeltaLine(string label, float before, float delta, bool isImprovement)
        {
            Label = label;
            Before = before;
            Delta = delta;
            IsImprovement = isImprovement;
        }

        public override string ToString()
        {
            string sign = Delta >= 0f ? "+" : "";
            return $"{Label}   {Before:0.##}  ({sign}{Delta:0.##})";
        }
    }

    /// <summary>
    /// Pure C# settings persistence and equipment stat-diff calculator.
    /// </summary>
    public static class GameSettingsService
    {
        public static GameSettingsData Load(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return new GameSettingsData();
            try
            {
                string json = File.ReadAllText(path);
#if UNITY_5_3_OR_NEWER
                var data = JsonConvert.DeserializeObject<GameSettingsData>(json);
#else
                var data = JsonSerializer.Deserialize<GameSettingsData>(json);
#endif
                if (data == null) return new GameSettingsData();
                data.Clamp();
                return data;
            }
            catch
            {
                return new GameSettingsData();
            }
        }

        public static bool Save(string path, GameSettingsData data)
        {
            if (data == null || string.IsNullOrEmpty(path)) return false;
            try
            {
                data.Clamp();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
#if UNITY_5_3_OR_NEWER
                string json = JsonConvert.SerializeObject(data, Formatting.Indented);
#else
                string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
#endif
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static List<StatDeltaLine> CompareGear(ProgressionData p, string slot, string candidateItemId, string form, BuffSnapshot buffs = null)
        {
            var result = new List<StatDeltaLine>();
            if (p == null || !PlayerProgression.Fits(slot, candidateItemId ?? string.Empty))
                return result;

            var trial = p.Clone();
            trial.Equipped[slot] = candidateItemId ?? string.Empty;

            var oldS = PlayerProgression.ComputeStats(p, form, buffs);
            var newS = PlayerProgression.ComputeStats(trial, form, buffs);

            void Check(string label, float before, float after, bool lowerIsBetter = false)
            {
                float d = after - before;
                if (Math.Abs(d) < 0.005f) return;
                result.Add(new StatDeltaLine(label, before, d, lowerIsBetter ? d < 0f : d > 0f));
            }

            Check("Max HP", oldS.MaxHp, newS.MaxHp);
            Check("Max MP", oldS.MaxMp, newS.MaxMp);
            Check("Stamina", oldS.MaxStamina, newS.MaxStamina);
            Check("Melee", oldS.Melee, newS.Melee);
            Check("Armor", oldS.Armor, newS.Armor);
            Check("Magic", oldS.Magic, newS.Magic);
            Check("Block %", oldS.BlockFraction * 100f, newS.BlockFraction * 100f);
            Check("Parry s", oldS.ParryWindow, newS.ParryWindow);
            Check("Stability", oldS.Stability, newS.Stability);
            Check("Atk Spd", oldS.AttackSpeed, newS.AttackSpeed);
            Check("MP Cost", oldS.MpCostScale, newS.MpCostScale, lowerIsBetter: true);
            Check("Absorb", oldS.AbsorbScale, newS.AbsorbScale);
            Check("Fire Res %", oldS.FireResist * 100f, newS.FireResist * 100f);
            Check("Magic Res %", oldS.MagicResist * 100f, newS.MagicResist * 100f);
            return result;
        }
    }
}
