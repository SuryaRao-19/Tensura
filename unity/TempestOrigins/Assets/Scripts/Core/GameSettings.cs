using System;
using System.Collections.Generic;
using System.IO;

namespace TempestOrigins.Core
{
    public enum GameDifficulty
    {
        Story = 0,
        Normal = 1,
        Hard = 2,
        DemonLord = 3
    }

    public enum ParryAssist { Off, Generous, AutoBlock }

    public sealed class GameSettingsData
    {
        public float MasterVolume { get; set; } = 0.8f;
        public float MusicVolume { get; set; } = 1f;
        public float EffectsVolume { get; set; } = 1f;
        public float VoiceVolume { get; set; } = 1f;
        public bool ReducedMotion { get; set; }
        public bool HighContrast { get; set; }
        public bool TelegraphShapes { get; set; }
        public int SubtitlePercent { get; set; } = 100;
        public int WindowMode { get; set; }
        public int ResolutionIndex { get; set; }
        public bool VerticalSync { get; set; } = true;
        public int FrameCap { get; set; } = 60;
        public bool Bloom { get; set; } = true;
        public ParryAssist Assist { get; set; }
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
                case GameDifficulty.DemonLord: return 1.65f;
                default: return 1.0f;
            }
        }

        public float EnemyHpMultiplier()
        {
            switch (Difficulty)
            {
                case GameDifficulty.Story: return 0.75f;
                case GameDifficulty.Hard: return 1.30f;
                case GameDifficulty.DemonLord: return 1.55f;
                default: return 1.0f;
            }
        }

        public void Clamp()
        {
            float Gain(float n) => float.IsNaN(n) || float.IsInfinity(n) ? 0f : Math.Max(0f, Math.Min(1f, n));
            MasterVolume = Gain(MasterVolume);
            MusicVolume = Gain(MusicVolume);
            EffectsVolume = Gain(EffectsVolume);
            VoiceVolume = Gain(VoiceVolume);
            if (Assist < ParryAssist.Off || Assist > ParryAssist.AutoBlock) Assist = ParryAssist.Off;
            if (WindowMode < 0 || WindowMode > 2) WindowMode = 0;
            if (ResolutionIndex < 0 || ResolutionIndex > 4) ResolutionIndex = 0;
            if (FrameCap != 30 && FrameCap != 60 && FrameCap != 120 && FrameCap != -1) FrameCap = 60;
            if (SubtitlePercent < 80 || SubtitlePercent > 130) SubtitlePercent = 100;
            if (Difficulty < GameDifficulty.Story || Difficulty > GameDifficulty.DemonLord)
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
            if (string.IsNullOrEmpty(path)) return new GameSettingsData();
            return ReadSettings(path) ?? ReadSettings(path + ".bak") ?? new GameSettingsData();
        }

        private static GameSettingsData ReadSettings(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var data = SeasonJson.Read<GameSettingsData>(File.ReadAllText(path));
                data?.Clamp();
                return data;
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException)) { return null; }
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
                SeasonStore.AtomicWrite(path, SeasonJson.Write(data), tmp => ReadSettings(tmp) != null,
                    ReadSettings(path) != null);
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
