using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TempestOrigins.Core;
using UnityEngine;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Owns persistent RPG session state, catalogs, Stronghold buffs, and atomic SaveModel v2 I/O.
    /// Extracted from TempestSandboxBootstrap so all screens share one source of truth.
    /// </summary>
    public sealed class GameSessionController
    {
        public ProgressionData Progression { get; private set; }
        public StrongholdState Stronghold { get; } = new StrongholdState();
        public CombatState Combat { get; private set; }
        public Dictionary<string, int> Bag { get; private set; } = new Dictionary<string, int>();
        public SkillCatalog Skills { get; }
        public WorldDataCatalog WorldData { get; }

        public string Form { get; set; } = "slime";
        public string LastZoneId { get; set; } = "sanctuary";
        public bool HasExistingSave { get; private set; }
        public bool UsedBackupOnLoad { get; private set; }
        public bool VeldoraPactClaimed { get; set; }
        public bool IfritDefeated { get; set; }
        public bool OrcDefeated { get; set; }
        public bool BlackSerpentDefeated { get; set; }
        public bool HumanFormUnlocked { get; set; }
        public int StoryBeatIndex { get; set; }
        public int KillsCount { get; set; }
        public int SynergiesTriggered { get; set; }

        public List<string> KnownSkills { get; } = new List<string>
        {
            "water_blade", "acid_shot", "body_slam", "lightning_arc", "fire_bolt"
        };

        public HashSet<string> CompletedQuests { get; } = new HashSet<string>(StringComparer.Ordinal);
        public HashSet<string> ClaimedNpcGifts { get; } = new HashSet<string>(StringComparer.Ordinal);

        private readonly string _savePath;

        public GameSessionController(string savePath, SkillCatalog skills, WorldDataCatalog worldData)
        {
            _savePath = savePath;
            Skills = skills;
            WorldData = worldData;
            LoadOrInitialize();
        }

        public void LoadOrInitialize()
        {
            var places = EncounterCatalog.AllZoneIds.ToList();
            var loaded = SaveModel.LoadWithFallback(_savePath, places);
            if (loaded.Envelope != null)
            {
                var env = loaded.Envelope;
                HasExistingSave = true;
                UsedBackupOnLoad = loaded.UsedBackup;
                Progression = env.Progression;
                Form = env.Form == "human" ? "human" : "slime";
                LastZoneId = string.IsNullOrEmpty(env.LastZoneId) ? "sanctuary" : env.LastZoneId;
                Bag = new Dictionary<string, int>(Progression.Cargo);

                Stronghold.Built.Clear();
                if (env.BuiltBuildings != null)
                    foreach (var b in env.BuiltBuildings) Stronghold.Built.Add(b);

                CompletedQuests.Clear();
                if (env.CompletedQuests != null)
                    foreach (var q in env.CompletedQuests) CompletedQuests.Add(q);

                ClaimedNpcGifts.Clear();
                if (env.ClaimedNpcGifts != null)
                    foreach (var g in env.ClaimedNpcGifts) ClaimedNpcGifts.Add(g);

                VeldoraPactClaimed = env.VeldoraPactClaimed;
                IfritDefeated = env.IfritDefeated;
                OrcDefeated = env.OrcDefeated;
                BlackSerpentDefeated = env.BlackSerpentDefeated;
                HumanFormUnlocked = env.HumanFormUnlocked;
                StoryBeatIndex = env.StoryBeatIndex;
                KillsCount = env.KillsCount;
                SynergiesTriggered = env.SynergiesTriggered;

                Combat = new CombatState(ComputeCurrentStats(), () => UnityEngine.Random.value);
                RecomputeCombatStats(fillPools: true);
                return;
            }

            ResetNewJourney();
        }

        public void ResetNewJourney()
        {
            Progression = PlayerProgression.Initial();
            Progression.Hotbar = new List<string> { "water_blade", "acid_shot", "body_slam", "lightning_arc", "fire_bolt" };
            Progression.ShrinesDiscovered = EncounterCatalog.AllZoneIds.ToList();
            Form = "slime";
            LastZoneId = "sanctuary";
            Bag = new Dictionary<string, int>
            {
                ["salve"] = 2,
                ["mana_tonic"] = 2,
                ["iron_shield"] = 1,
                ["katana"] = 1
            };
            Stronghold.Built.Clear();
            CompletedQuests.Clear();
            ClaimedNpcGifts.Clear();
            VeldoraPactClaimed = false;
            IfritDefeated = false;
            OrcDefeated = false;
            BlackSerpentDefeated = false;
            HumanFormUnlocked = false;
            StoryBeatIndex = 0;
            KillsCount = 0;
            SynergiesTriggered = 0;

            Combat = new CombatState(ComputeCurrentStats(), () => UnityEngine.Random.value);
            RecomputeCombatStats(fillPools: true);
        }

        public DerivedStats ComputeCurrentStats()
        {
            var derived = PlayerProgression.ComputeStats(Progression, Form, Stronghold.ToBuffs());
            derived.MaxMp += Stronghold.TotalBonusMp();
            return derived;
        }

        public void RecomputeCombatStats(bool fillPools = false)
        {
            Combat.Stats = ComputeCurrentStats();
            if (fillPools)
            {
                Combat.Hp = Combat.MaxHp;
                Combat.Mp = Combat.MaxMp;
                Combat.Stamina = Combat.Stats.MaxStamina;
            }
            else
            {
                Combat.Hp = Mathf.Min(Combat.Hp, Combat.MaxHp);
                Combat.Mp = Mathf.Min(Combat.Mp, Combat.MaxMp);
                Combat.Stamina = Mathf.Min(Combat.Stamina, Combat.Stats.MaxStamina);
            }
        }

        public bool CommitSave()
        {
            var places = EncounterCatalog.AllZoneIds.ToList();
            Progression.Cargo = new Dictionary<string, int>(Bag);
            var env = new SaveEnvelope
            {
                Form = Form,
                LastZoneId = LastZoneId,
                KnownSkills = new List<string>(KnownSkills),
                BuiltBuildings = Stronghold.Built.ToList(),
                CompletedQuests = CompletedQuests.ToList(),
                ClaimedNpcGifts = ClaimedNpcGifts.ToList(),
                VeldoraPactClaimed = VeldoraPactClaimed,
                IfritDefeated = IfritDefeated,
                OrcDefeated = OrcDefeated,
                BlackSerpentDefeated = BlackSerpentDefeated,
                HumanFormUnlocked = HumanFormUnlocked,
                StoryBeatIndex = StoryBeatIndex,
                KillsCount = KillsCount,
                SynergiesTriggered = SynergiesTriggered,
                Progression = Progression.Clone()
            };
            string err = SaveModel.SaveAtomic(_savePath, env, places);
            if (!string.IsNullOrEmpty(err))
            {
                Debug.LogWarning("[GameSessionController] Save failed: " + err);
                return false;
            }
            HasExistingSave = true;
            return true;
        }
    }
}
