using System;
using System.Collections.Generic;
using System.Linq;

namespace TempestOrigins.Core
{
    public sealed class FoeSpawnDef
    {
        public string Key { get; }
        public string Label { get; }
        public string Tier { get; }
        public int MaxHp { get; }
        public int FrameW { get; }
        public int FrameH { get; }
        public float Scale { get; }
        public int WalkFrames { get; }
        public float X { get; }
        public float Y { get; }

        public FoeSpawnDef(
            string key, string label, string tier, int maxHp,
            int frameW, int frameH, float scale, int walkFrames,
            float x, float y)
        {
            Key = key;
            Label = label;
            Tier = tier;
            MaxHp = maxHp;
            FrameW = frameW;
            FrameH = frameH;
            Scale = scale;
            WalkFrames = walkFrames;
            X = x;
            Y = y;
        }
    }

    public sealed class ZoneCatalogDef
    {
        public string Id { get; }
        public string Title { get; }
        public string EnvironmentKey { get; }
        public float TintR { get; }
        public float TintG { get; }
        public float TintB { get; }
        public float GlobalIntensity { get; }
        public string NpcKey { get; }
        public bool HasPoisonPool { get; }
        public bool HasVeldoraSeal { get; }
        public float ClampMinX { get; }
        public float ClampMaxX { get; }
        public float ClampMinY { get; }
        public float ClampMaxY { get; }
        public IReadOnlyList<FoeSpawnDef> Spawns { get; }

        public ZoneCatalogDef(
            string id, string title, string environmentKey,
            float tintR, float tintG, float tintB, float globalIntensity,
            string npcKey, bool hasPoisonPool, bool hasVeldoraSeal,
            float clampMinX, float clampMaxX, float clampMinY, float clampMaxY,
            IReadOnlyList<FoeSpawnDef> spawns)
        {
            Id = id;
            Title = title;
            EnvironmentKey = environmentKey;
            TintR = tintR;
            TintG = tintG;
            TintB = tintB;
            GlobalIntensity = globalIntensity;
            NpcKey = npcKey;
            HasPoisonPool = hasPoisonPool;
            HasVeldoraSeal = hasVeldoraSeal;
            ClampMinX = clampMinX;
            ClampMaxX = clampMaxX;
            ClampMinY = clampMinY;
            ClampMaxY = clampMaxY;
            Spawns = spawns ?? Array.Empty<FoeSpawnDef>();
        }
    }

    /// <summary>
    /// Pure C# catalog defining the 6 connected playable zones (incl. Tempest Square hub),
    /// unique NPC/enemy sprite keys, multi-foe packs, room bounds, and lock-on cycling.
    /// </summary>
    public static class EncounterCatalog
    {
        public static readonly IReadOnlyList<ZoneCatalogDef> Zones = new[]
        {
            new ZoneCatalogDef(
                "sanctuary", "Storm Dragon Cave", "cave_pool",
                0.68f, 0.66f, 0.84f, 0.44f, "", hasPoisonPool: true, hasVeldoraSeal: false,
                -6.8f, 6.8f, -3.5f, 3.3f,
                new[]
                {
                    new FoeSpawnDef("crystal_stalker", "Cave Crystal Beetle", "normal", 105, 64, 64, 1.08f, 4, 4.1f, -0.2f)
                }),
            new ZoneCatalogDef(
                "tempest_square", "Tempest Square", "tempest_square",
                0.78f, 0.80f, 0.88f, 0.56f, "gobta", hasPoisonPool: false, hasVeldoraSeal: false,
                -6.8f, 6.8f, -3.4f, 3.2f,
                Array.Empty<FoeSpawnDef>()),
            new ZoneCatalogDef(
                "cave_entry", "Forest Clearing", "cave_entry",
                0.66f, 0.70f, 0.86f, 0.45f, "gobta", hasPoisonPool: false, hasVeldoraSeal: false,
                -6.8f, 6.8f, -3.5f, 3.2f,
                new[]
                {
                    new FoeSpawnDef("direwolf", "Jura Direwolf", "elite", 130, 80, 64, 1.12f, 4, 3.9f, 0.8f),
                    new FoeSpawnDef("direwolf", "Pack Scout", "normal", 95, 80, 64, 0.98f, 4, 4.6f, -1.2f)
                }),
            new ZoneCatalogDef(
                "veldora_chamber", "Veldora's Seal", "veldora_chamber",
                0.62f, 0.72f, 0.90f, 0.46f, "", hasPoisonPool: false, hasVeldoraSeal: true,
                -6.6f, 6.6f, -3.4f, 3.1f,
                new[]
                {
                    new FoeSpawnDef("crystal_stalker", "Crystal Stalker", "rare", 165, 64, 64, 1.22f, 4, 3.2f, -0.1f)
                }),
            new ZoneCatalogDef(
                "cave_depths", "Crystal Depths", "cave_depths",
                0.62f, 0.68f, 0.88f, 0.43f, "benimaru", hasPoisonPool: true, hasVeldoraSeal: false,
                -6.9f, 6.9f, -3.6f, 3.4f,
                new[]
                {
                    new FoeSpawnDef("black_serpent", "Black Serpent", "boss", 220, 96, 96, 1.32f, 4, 3.0f, 0.2f),
                    new FoeSpawnDef("direwolf", "Shadow Fang", "normal", 105, 80, 64, 1.00f, 4, 4.3f, -1.3f)
                }),
            new ZoneCatalogDef(
                "serpent_pit", "Ember Crucible", "serpent_pit",
                0.84f, 0.60f, 0.56f, 0.48f, "", hasPoisonPool: false, hasVeldoraSeal: false,
                -6.7f, 6.7f, -3.4f, 3.2f,
                new[]
                {
                    new FoeSpawnDef("ifrit", "Ifrit, Lord of Flame", "boss", 260, 96, 96, 1.38f, 4, 3.1f, -0.1f)
                })
        };

        public static IReadOnlyList<string> AllZoneIds => Zones.Select(z => z.Id).ToList();

        public static int IndexOf(string zoneId)
        {
            for (int i = 0; i < Zones.Count; i++)
                if (Zones[i].Id == zoneId) return i;
            return 0;
        }

        /// <summary>
        /// Deterministically cycles lock-on across living target indices. Returns -1 when none alive.
        /// </summary>
        public static int CycleLockTarget(int currentIndex, IReadOnlyList<bool> aliveFlags)
        {
            if (aliveFlags == null || aliveFlags.Count == 0)
                return -1;
            int n = aliveFlags.Count;
            int start = currentIndex < 0 ? 0 : (currentIndex + 1) % n;
            for (int offset = 0; offset < n; offset++)
            {
                int idx = (start + offset) % n;
                if (aliveFlags[idx])
                    return idx;
            }
            return -1;
        }
    }
}
