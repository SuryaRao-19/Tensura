using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TempestOrigins.Core
{
    public enum BossBattlePhase
    {
        PlayerTurn = 0,
        EnemyTurn = 1,
        Victory = 2,
        Defeat = 3
    }

    public enum DefenseVerdict
    {
        Hit = 0,
        GoodGuard = 1,
        PerfectParry = 2,
        PerfectDodge = 3
    }

    public enum AutoParryMode
    {
        Off = 0,
        Generous = 1,
        AutoBlock = 2
    }

    public sealed class BossAttackDef
    {
        public string id { get; set; } = string.Empty;
        public string name { get; set; } = string.Empty;
        public string ring { get; set; } = "parry_gold";
        public float[] hits { get; set; } = Array.Empty<float>();
        public int damage { get; set; } = 16;
        public string element { get; set; } = "blunt";
        public int breakOnPerfectParry { get; set; } = 1;
        public string telegraphCue { get; set; } = "slash";
        public string statusApplied { get; set; } = string.Empty;
    }

    public sealed class BossPhaseDef
    {
        public int phase { get; set; } = 1;
        public float hpThreshold { get; set; } = 1.0f;
        public string banner { get; set; } = string.Empty;
        public string[] summons { get; set; } = Array.Empty<string>();
        public string appliesAura { get; set; } = string.Empty;
        public string chargeAttack { get; set; } = string.Empty;
        public int chargeTurns { get; set; }
        public BossAttackDef[] attacks { get; set; } = Array.Empty<BossAttackDef>();
    }

    public sealed class BossPartDef
    {
        public string id { get; set; } = "core";
        public string name { get; set; } = "Core";
        public float hpShare { get; set; } = 1.0f;
        public int shields { get; set; } = 4;
        public string[] weaknesses { get; set; } = Array.Empty<string>();
    }

    public sealed class BossDef
    {
        public string id { get; set; } = string.Empty;
        public string name { get; set; } = string.Empty;
        public string act { get; set; } = "c1";
        public string arenaBackdrop { get; set; } = "serpent_pit";
        public string sprite { get; set; } = "black_serpent";
        public int frameW { get; set; } = 96;
        public int frameH { get; set; } = 96;
        public float spriteScale { get; set; } = 2.4f;
        public string bgmTrack { get; set; } = "boss";
        public int maxHp { get; set; } = 400;
        public int shields { get; set; } = 4;
        public int speed { get; set; } = 95;
        public string[] weaknesses { get; set; } = Array.Empty<string>();
        public string[] resistances { get; set; } = Array.Empty<string>();
        public float predatorThreshold { get; set; } = 0.25f;
        public string rewardSkill { get; set; } = string.Empty;
        public int rewardXp { get; set; } = 200;
        public int rewardCoins { get; set; } = 100;
        public string[] rewardDrops { get; set; } = Array.Empty<string>();
        public string specialWinRule { get; set; } = string.Empty;
        public BossPartDef[] parts { get; set; } = Array.Empty<BossPartDef>();
        public BossPhaseDef[] phases { get; set; } = Array.Empty<BossPhaseDef>();

        public static BossDef Load(string json)
        {
            var def = SeasonJson.Read<BossDef>(json);
            if (def == null || string.IsNullOrWhiteSpace(def.id) || def.maxHp <= 0 || def.shields < 1 || def.phases == null || def.phases.Length == 0)
                throw new InvalidDataException("Invalid BossDef schema");

            var validRings = new HashSet<string> { "parry_gold", "dodge_cyan", "unblockable_hex" };
            foreach (var p in def.phases)
            {
                if (p.attacks == null || p.attacks.Length == 0)
                    throw new InvalidDataException($"Boss {def.id} phase {p.phase} has no attacks");
                foreach (var a in p.attacks)
                {
                    if (!validRings.Contains(a.ring))
                        throw new InvalidDataException($"Boss {def.id} invalid ring: {a.ring}");
                    if (a.hits == null || a.hits.Length == 0)
                        throw new InvalidDataException($"Boss {def.id} attack {a.id} has no hit timings");
                }
            }
            return def;
        }
    }

    public sealed class ActionOutcome
    {
        public bool Accepted { get; set; }
        public string Message { get; set; } = string.Empty;
        public int DamageDealt { get; set; }
        public int HealAmount { get; set; }
        public int MpDelta { get; set; }
        public int ShieldsBroken { get; set; }
        public bool TriggeredBreak { get; set; }
        public bool WasWeak { get; set; }
        public bool WasResist { get; set; }
        public string Synergy { get; set; } = string.Empty;
        public string PhaseBanner { get; set; } = string.Empty;
        public bool InstantVictory { get; set; }
        public bool DevouredAura { get; set; }
        public bool AdvancesExtraTurn { get; set; }
    }

    public sealed class DefenseOutcome
    {
        public DefenseVerdict Verdict { get; set; }
        public int DamageTaken { get; set; }
        public int CounterDamage { get; set; }
        public int ShieldsBroken { get; set; }
        public int MpRestored { get; set; }
        public bool TriggeredBreak { get; set; }
        public string Banner { get; set; } = string.Empty;
    }

    public static class ParryTimingMath
    {
        public const float BasePerfectParrySec = 0.095f;
        public const float BaseGoodGuardSec = 0.190f;
        public const float BasePerfectDodgeSec = 0.105f;

        public static (float PerfectParry, float GoodGuard, float PerfectDodge) ComputeWindows(
            int thoughtAccelRank,
            bool guardFocusActive,
            bool isHumanForm,
            AutoParryMode assist)
        {
            float bonus = 0.015f * Math.Max(0, thoughtAccelRank)
                + (isHumanForm ? 0.015f : 0f)
                + (assist == AutoParryMode.Generous ? 0.080f : 0f);
            float mult = guardFocusActive ? 1.50f : 1.0f;

            return (
                (BasePerfectParrySec + bonus) * mult,
                (BaseGoodGuardSec + bonus) * mult,
                (BasePerfectDodgeSec + bonus) * mult);
        }

        public static DefenseVerdict Evaluate(
            string ringType,
            float absErrorSec,
            bool pressedParry,
            bool pressedDodge,
            (float PerfectParry, float GoodGuard, float PerfectDodge) windows,
            AutoParryMode assist)
        {
            if (ringType == "unblockable_hex")
                return DefenseVerdict.Hit;

            if (ringType == "dodge_cyan")
            {
                if (pressedDodge && absErrorSec <= windows.PerfectDodge)
                    return DefenseVerdict.PerfectDodge;
                if (assist == AutoParryMode.AutoBlock)
                    return DefenseVerdict.GoodGuard;
                if (pressedParry && absErrorSec <= windows.GoodGuard)
                    return DefenseVerdict.GoodGuard;
                return DefenseVerdict.Hit;
            }

            // parry_gold
            if (pressedParry && absErrorSec <= windows.PerfectParry)
                return DefenseVerdict.PerfectParry;
            if (pressedParry && absErrorSec <= windows.GoodGuard)
                return DefenseVerdict.GoodGuard;
            if (assist == AutoParryMode.AutoBlock)
                return DefenseVerdict.GoodGuard;
            return DefenseVerdict.Hit;
        }
    }

    /// <summary>
    /// Pure C# deterministic engine for JRPG Choice-Based Boss Battles with
    /// Turn Timeline, Break Shields, Timed Hits, Active Parry/Dodge rings,
    /// Great Sage Analyze, Predator Devour, Party Assists, Form Switching,
    /// Multi-Phase Scripts, and Elemental Synergies.
    /// </summary>
    public sealed class BossBattleEngine
    {
        public BossDef Boss { get; }
        public BossBattlePhase State { get; private set; } = BossBattlePhase.PlayerTurn;
        public int TurnNumber { get; private set; } = 1;

        // Player state
        public int PlayerHp { get; private set; }
        public int PlayerMaxHp { get; private set; }
        public int PlayerMp { get; private set; }
        public int PlayerMaxMp { get; private set; }
        public int AssistPips { get; private set; } = 1;
        public int MaxAssistPips { get; } = 3;
        public string Form { get; private set; } = "slime";
        public bool HumanFormUnlocked { get; }
        public bool GuardFocusActive { get; private set; }
        public bool BarrierActive { get; private set; }
        public bool DodgeBoostActive { get; private set; }
        public bool AnalyzedThisTurn { get; private set; }
        public bool FormShiftedRecently { get; private set; }
        public int PerfectParriesLanded { get; private set; }
        public int BreaksTriggered { get; private set; }

        // Boss state
        public int BossHp { get; private set; }
        public int BossShields { get; private set; }
        public int BossMaxShields { get; private set; }
        public bool BossBroken { get; private set; }
        public int BrokenTurnsRemaining { get; private set; }
        public int CurrentPhaseIndex { get; private set; }
        public bool WeaknessesRevealed { get; private set; }
        public string ActiveAura { get; private set; } = string.Empty;
        public int ChargeCountdown { get; private set; }
        public int CloneCount { get; private set; }
        public readonly HashSet<string> BossStatuses = new HashSet<string>();

        // Progression knobs
        public int BaseMelee { get; }
        public int BaseMagic { get; }
        public int ThoughtAccelRank { get; }
        public int ParryRiposteRank { get; }
        public float DevourThreshold { get; }
        public AutoParryMode AssistMode { get; set; }
        public bool BossDevoured { get; private set; }

        private int _attackCursor;
        private readonly float _enemyDamageScale;

        public BossBattleEngine(
            BossDef boss,
            int playerMaxHp = 120,
            int playerMaxMp = 60,
            int baseMelee = 20,
            int baseMagic = 26,
            string startingForm = "slime",
            bool humanFormUnlocked = false,
            int thoughtAccelRank = 0,
            int parryRiposteRank = 0,
            float devourThreshold = 0.25f,
            float enemyDamageScale = 1.0f,
            AutoParryMode assistMode = AutoParryMode.Off)
        {
            Boss = boss ?? throw new ArgumentNullException(nameof(boss));
            PlayerMaxHp = Math.Max(40, playerMaxHp);
            PlayerHp = PlayerMaxHp;
            PlayerMaxMp = Math.Max(20, playerMaxMp);
            PlayerMp = PlayerMaxMp;
            BaseMelee = Math.Max(8, baseMelee);
            BaseMagic = Math.Max(10, baseMagic);
            Form = startingForm == "human" && humanFormUnlocked ? "human" : "slime";
            HumanFormUnlocked = humanFormUnlocked;
            ThoughtAccelRank = thoughtAccelRank;
            ParryRiposteRank = parryRiposteRank;
            DevourThreshold = Math.Max(boss.predatorThreshold, devourThreshold);
            _enemyDamageScale = Math.Max(0.4f, enemyDamageScale);
            AssistMode = assistMode;

            BossHp = boss.maxHp;
            BossMaxShields = Math.Max(1, boss.shields);
            BossShields = BossMaxShields;
        }

        public bool CanPredatorNow =>
            ActiveAura == "starved" ||
            (Boss.predatorThreshold > 0f && BossHp <= Math.Ceiling(Boss.maxHp * DevourThreshold));

        public List<string> GetUpcomingTurns(int count = 6)
        {
            var list = new List<string>();
            bool playerNext = State == BossBattlePhase.PlayerTurn;
            for (int i = 0; i < count; i++)
            {
                if (playerNext)
                {
                    list.Add("Rimuru");
                    playerNext = false;
                }
                else
                {
                    list.Add(BossBroken && i < 2 ? Boss.id + " (BROKEN)" : Boss.name.Split('—')[0].Trim());
                    playerNext = true;
                }
            }
            return list;
        }

        public BossAttackDef PeekNextBossAttack()
        {
            var phase = Boss.phases[Math.Min(CurrentPhaseIndex, Boss.phases.Length - 1)];
            if (ChargeCountdown == 1 && !string.IsNullOrEmpty(phase.chargeAttack))
            {
                var charged = phase.attacks.FirstOrDefault(a => a.id == phase.chargeAttack);
                if (charged != null) return charged;
            }
            return phase.attacks[_attackCursor % phase.attacks.Length];
        }

        public ActionOutcome PlayerAttack(int timedHitsHit = 1, bool perfectTimedHit = false)
        {
            var r = new ActionOutcome();
            if (State != BossBattlePhase.PlayerTurn) { r.Message = "Not player turn"; return r; }

            ClearTurnFlags();
            float formMult = Form == "human" ? 1.15f : 1.0f;
            float critMult = perfectTimedHit ? 1.25f : 1.0f;
            float boostMult = DodgeBoostActive ? 1.15f : 1.0f;
            DodgeBoostActive = false;

            int raw = (int)Math.Round(BaseMelee * formMult * critMult * boostMult * (0.85f + 0.15f * Math.Max(1, timedHitsHit)));
            string elem = Form == "human" ? "slash" : "blunt";
            ApplyDamageToBoss(raw, elem, perfectTimedHit ? 2 : 1, r);

            AssistPips = Math.Min(MaxAssistPips, AssistPips + 1);
            PlayerMp = Math.Min(PlayerMaxMp, PlayerMp + (perfectTimedHit ? 8 : 5));
            r.MpDelta = perfectTimedHit ? 8 : 5;
            r.Accepted = true;
            r.Message = perfectTimedHit ? "Timed Hit! PERFECT!" : "Strike landed.";
            if (State != BossBattlePhase.Victory) State = BossBattlePhase.EnemyTurn;
            return r;
        }

        public ActionOutcome PlayerSkill(string skillId, string element, int basePower, int mpCost, int breakHits, bool isAoe = false, string appliesStatus = "")
        {
            var r = new ActionOutcome();
            if (State != BossBattlePhase.PlayerTurn) { r.Message = "Not player turn"; return r; }
            if (PlayerMp < mpCost) { r.Message = "Not enough MP!"; return r; }

            ClearTurnFlags();
            PlayerMp -= mpCost;
            r.MpDelta = -mpCost;

            if (isAoe && CloneCount > 0)
            {
                CloneCount = 0;
                r.Message = "Mirage clones shattered!";
            }

            if (skillId == "barrier" || skillId == "recovery_shield" || skillId == "stone_guard" || skillId == "flame_guard")
            {
                BarrierActive = true;
                r.Accepted = true;
                r.Message = "Multilayer Barrier raised!";
                State = BossBattlePhase.EnemyTurn;
                return r;
            }
            if (skillId == "healing_pulse" || skillId == "regeneration")
            {
                int heal = Math.Max(28, (int)Math.Round(PlayerMaxHp * 0.34f));
                PlayerHp = Math.Min(PlayerMaxHp, PlayerHp + heal);
                r.HealAmount = heal;
                r.Accepted = true;
                r.Message = $"Restored {heal} HP!";
                State = BossBattlePhase.EnemyTurn;
                return r;
            }

            float boostMult = DodgeBoostActive ? 1.15f : 1.0f;
            DodgeBoostActive = false;

            string synergy = CheckSynergy(element);
            int raw = (int)Math.Round((BaseMagic + basePower) * boostMult * (synergy != "" ? 1.25f : 1.0f));
            r.Synergy = synergy;

            int extraBreak = synergy == "STORM SHOCK" || synergy == "IGNITE WEB" ? 1 : 0;
            ApplyDamageToBoss(raw, element, Math.Max(1, breakHits) + extraBreak, r);

            if (!string.IsNullOrEmpty(appliesStatus))
                BossStatuses.Add(appliesStatus);
            if (element == "water") BossStatuses.Add("soaked");
            if (element == "poison") BossStatuses.Add("poison");

            r.Accepted = true;
            if (skillId == "shadow_step" || skillId == "thunder_dash")
            {
                r.AdvancesExtraTurn = true;
                r.Message = "Swift step! Extra action ready!";
                if (State != BossBattlePhase.Victory) State = BossBattlePhase.PlayerTurn;
                return r;
            }

            if (string.IsNullOrEmpty(r.Message))
                r.Message = synergy != "" ? $"{synergy}!" : "Skill hit!";
            if (State != BossBattlePhase.Victory) State = BossBattlePhase.EnemyTurn;
            return r;
        }

        public ActionOutcome PlayerAnalyze()
        {
            var r = new ActionOutcome();
            if (State != BossBattlePhase.PlayerTurn) return r;
            WeaknessesRevealed = true;
            AnalyzedThisTurn = true;
            var next = PeekNextBossAttack();
            string ringHint = next.ring == "parry_gold" ? "PARRY [Shift]"
                : next.ring == "dodge_cyan" ? "DODGE [Space]"
                : "UNBLOCKABLE — BREAK or BARRIER!";
            r.Accepted = true;
            r.Message = $"Great Sage: Weak to {string.Join("/", Boss.weaknesses)}. Next: {next.name} ({ringHint})";
            return r;
        }

        public ActionOutcome PlayerPredator()
        {
            var r = new ActionOutcome();
            if (State != BossBattlePhase.PlayerTurn) return r;

            if (ActiveAura == "starved")
            {
                ActiveAura = string.Empty;
                r.DevouredAura = true;
                r.Accepted = true;
                r.ShieldsBroken = 2;
                CrackShields(2, r);
                int heal = (int)(PlayerMaxHp * 0.18f);
                PlayerHp = Math.Min(PlayerMaxHp, PlayerHp + heal);
                r.HealAmount = heal;
                r.Message = "GLUTTONY devoured the Starved aura!";
                State = BossBattlePhase.EnemyTurn;
                return r;
            }

            if (!CanPredatorNow)
            {
                r.Message = $"Weaken below {Math.Round(DevourThreshold * 100)}% HP to devour!";
                return r;
            }

            BossHp = 0;
            BossDevoured = true;
            State = BossBattlePhase.Victory;
            r.Accepted = true;
            r.InstantVictory = true;
            r.Message = $"PREDATOR absorbed {Boss.name}!";
            return r;
        }

        public ActionOutcome PlayerGuardFocus()
        {
            var r = new ActionOutcome();
            if (State != BossBattlePhase.PlayerTurn) return r;
            ClearTurnFlags();
            GuardFocusActive = true;
            int mpGain = Math.Max(8, (int)Math.Round(PlayerMaxMp * 0.15f));
            PlayerMp = Math.Min(PlayerMaxMp, PlayerMp + mpGain);
            r.MpDelta = mpGain;
            r.Accepted = true;
            r.Message = $"Guard Focus! +{mpGain} MP & wider parry window.";
            State = BossBattlePhase.EnemyTurn;
            return r;
        }

        public ActionOutcome PlayerItem(string itemId)
        {
            var r = new ActionOutcome();
            if (State != BossBattlePhase.PlayerTurn) return r;
            ClearTurnFlags();

            if (itemId == "honey" && Boss.specialWinRule == "milim_honey")
            {
                BossHp = 0;
                State = BossBattlePhase.Victory;
                r.Accepted = true;
                r.InstantVictory = true;
                r.Message = "Milim grins and drops her guard for the Honey!";
                return r;
            }
            if (itemId == "mana_brew")
            {
                int mp = (int)(PlayerMaxMp * 0.55f);
                PlayerMp = Math.Min(PlayerMaxMp, PlayerMp + mp);
                r.MpDelta = mp;
                r.Message = $"+{mp} MP restored!";
            }
            else
            {
                int heal = itemId == "salve" ? (int)(PlayerMaxHp * 0.55f) : (int)(PlayerMaxHp * 0.32f);
                PlayerHp = Math.Min(PlayerMaxHp, PlayerHp + heal);
                r.HealAmount = heal;
                r.Message = $"+{heal} HP restored!";
            }

            r.Accepted = true;
            State = BossBattlePhase.EnemyTurn;
            return r;
        }

        public ActionOutcome PlayerAssist(string allyName, string element, int bonusPower)
        {
            var r = new ActionOutcome();
            if (State != BossBattlePhase.PlayerTurn) return r;
            if (AssistPips < 1) { r.Message = "Need 1 Assist Pip!"; return r; }

            ClearTurnFlags();
            AssistPips -= 1;
            if (allyName == "Shuna")
            {
                BarrierActive = true;
                int heal = (int)(PlayerMaxHp * 0.30f);
                PlayerHp = Math.Min(PlayerMaxHp, PlayerHp + heal);
                r.HealAmount = heal;
                r.Message = "Shuna casts Shrine Ward & Heal!";
            }
            else
            {
                ApplyDamageToBoss(BaseMagic + bonusPower + 18, element, 2, r);
                r.Message = $"{allyName} strikes for 2 Shield Break!";
            }
            r.Accepted = true;
            if (State != BossBattlePhase.Victory) State = BossBattlePhase.EnemyTurn;
            return r;
        }

        public ActionOutcome PlayerShiftForm()
        {
            var r = new ActionOutcome();
            if (State != BossBattlePhase.PlayerTurn) return r;
            if (!HumanFormUnlocked) { r.Message = "Human Form unlocks in Act 04."; return r; }
            if (FormShiftedRecently) { r.Message = "Form shift ready next turn."; return r; }

            Form = Form == "slime" ? "human" : "slime";
            FormShiftedRecently = true;
            r.Accepted = true;
            r.Message = Form == "human" ? "Mimic: Human Form!" : "Reverted to Slime Form!";
            return r;
        }

        public BossAttackDef BeginEnemyTurn(out bool skippedBecauseBroken, out string phaseBanner)
        {
            skippedBecauseBroken = false;
            phaseBanner = string.Empty;

            if (State == BossBattlePhase.Victory || State == BossBattlePhase.Defeat)
                return null;

            if (BossBroken)
            {
                BrokenTurnsRemaining--;
                skippedBecauseBroken = true;
                if (BrokenTurnsRemaining <= 0)
                {
                    BossBroken = false;
                    BossShields = BossMaxShields;
                }
                return null;
            }

            if (ChargeCountdown > 0)
                ChargeCountdown--;

            var atk = PeekNextBossAttack();
            _attackCursor++;
            return atk;
        }

        public DefenseOutcome ResolveDefenseHit(BossAttackDef atk, float absErrorSec, bool pressedParry, bool pressedDodge)
        {
            var windows = ParryTimingMath.ComputeWindows(ThoughtAccelRank, GuardFocusActive, Form == "human", AssistMode);
            var verdict = ParryTimingMath.Evaluate(atk.ring, absErrorSec, pressedParry, pressedDodge, windows, AssistMode);
            var outRes = new DefenseOutcome { Verdict = verdict };

            float rawDmg = atk.damage * _enemyDamageScale;
            if (Form == "slime" && atk.element != "slash" && atk.element != "blunt")
                rawDmg *= 0.80f;

            if (verdict == DefenseVerdict.PerfectParry)
            {
                PerfectParriesLanded++;
                int counter = (int)Math.Round(BaseMelee * 0.9f * (1f + 0.2f * ParryRiposteRank));
                int mpBack = 12 + 4 * ParryRiposteRank;
                PlayerMp = Math.Min(PlayerMaxMp, PlayerMp + mpBack);
                AssistPips = Math.Min(MaxAssistPips, AssistPips + 1);
                outRes.CounterDamage = counter;
                outRes.MpRestored = mpBack;
                outRes.Banner = "PERFECT PARRY!";

                var tmp = new ActionOutcome();
                ApplyDamageToBoss(counter, Form == "human" ? "slash" : "blunt", Math.Max(1, atk.breakOnPerfectParry), tmp);
                outRes.ShieldsBroken = tmp.ShieldsBroken;
                outRes.TriggeredBreak = tmp.TriggeredBreak;
                return outRes;
            }

            if (verdict == DefenseVerdict.PerfectDodge)
            {
                DodgeBoostActive = true;
                outRes.MpRestored = 6;
                PlayerMp = Math.Min(PlayerMaxMp, PlayerMp + 6);
                outRes.Banner = "PERFECT DODGE!";
                return outRes;
            }

            if (verdict == DefenseVerdict.GoodGuard)
            {
                rawDmg *= 0.40f;
                outRes.Banner = "GUARD";
            }
            else
            {
                outRes.Banner = atk.ring == "unblockable_hex" ? "CATACLYSM!" : "HIT";
            }

            if (BarrierActive)
            {
                rawDmg *= 0.45f;
                outRes.Banner += " (BARRIER)";
            }

            int finalDmg = Math.Max(1, (int)Math.Round(rawDmg));
            PlayerHp = Math.Max(0, PlayerHp - finalDmg);
            outRes.DamageTaken = finalDmg;

            if (Boss.specialWinRule == "honor_duel" && PlayerHp <= 1)
            {
                PlayerHp = 1;
                State = BossBattlePhase.Victory;
                outRes.Banner = "DUEL CONCLUDED!";
            }
            else if (PlayerHp <= 0)
            {
                State = BossBattlePhase.Defeat;
            }

            return outRes;
        }

        public string CompleteEnemyTurn()
        {
            if (State == BossBattlePhase.Victory || State == BossBattlePhase.Defeat)
                return string.Empty;

            string note = string.Empty;
            if (BossStatuses.Contains("poison") || BossStatuses.Contains("burn"))
            {
                int dot = Math.Max(12, (int)(Boss.maxHp * 0.03f));
                BossHp = Math.Max(1, BossHp - dot);
                note = $"Status DoT -{dot}";
            }
            if (ActiveAura == "starved")
            {
                int regen = Math.Max(20, (int)(Boss.maxHp * 0.04f));
                BossHp = Math.Min(Boss.maxHp, BossHp + regen);
                note = $"Starved aura +{regen} HP! Use Predator!";
            }

            GuardFocusActive = false;
            BarrierActive = false;
            AnalyzedThisTurn = false;
            FormShiftedRecently = false;
            TurnNumber++;
            State = BossBattlePhase.PlayerTurn;
            return note;
        }

        private void ClearTurnFlags()
        {
            AnalyzedThisTurn = false;
        }

        private string CheckSynergy(string element)
        {
            if (BossStatuses.Contains("soaked") && element == "lightning")
            {
                BossStatuses.Remove("soaked");
                return "STORM SHOCK";
            }
            if (BossStatuses.Contains("soaked") && element == "ice")
            {
                BossStatuses.Remove("soaked");
                return "FLASH FREEZE";
            }
            if (BossStatuses.Contains("bound") && element == "fire")
            {
                BossStatuses.Remove("bound");
                return "IGNITE WEB";
            }
            if (BossStatuses.Contains("shred") && (element == "slash" || element == "blunt"))
            {
                BossStatuses.Remove("shred");
                return "REND";
            }
            if (BossStatuses.Contains("poison") && element == "wind")
            {
                return "MIASMA SPREAD";
            }
            return string.Empty;
        }

        private void ApplyDamageToBoss(int raw, string element, int breakHits, ActionOutcome outRes)
        {
            bool weak = Boss.weaknesses != null && Boss.weaknesses.Contains(element);
            bool resist = Boss.resistances != null && Boss.resistances.Contains(element);
            float mult = weak ? 1.50f : resist ? 0.65f : 1.0f;
            if (BossBroken) mult *= 1.60f;
            if (CloneCount > 0) mult *= 0.60f;

            int finalDmg = Math.Max(1, (int)Math.Round(raw * mult));
            BossHp = Math.Max(0, BossHp - finalDmg);
            outRes.DamageDealt = finalDmg;
            outRes.WasWeak = weak;
            outRes.WasResist = resist;

            int crack = weak ? breakHits + 1 : breakHits;
            if (!BossBroken) CrackShields(crack, outRes);

            if (BossHp <= 0)
            {
                State = BossBattlePhase.Victory;
                return;
            }

            // Phase transition check
            float ratio = (float)BossHp / Boss.maxHp;
            for (int i = CurrentPhaseIndex + 1; i < Boss.phases.Length; i++)
            {
                var p = Boss.phases[i];
                if (ratio <= p.hpThreshold)
                {
                    CurrentPhaseIndex = i;
                    _attackCursor = 0;
                    outRes.PhaseBanner = p.banner;
                    if (!string.IsNullOrEmpty(p.appliesAura)) ActiveAura = p.appliesAura;
                    if (p.summons != null && p.summons.Length > 0) CloneCount = p.summons.Length;
                    if (p.chargeTurns > 0) ChargeCountdown = p.chargeTurns;
                }
            }
        }

        private void CrackShields(int amount, ActionOutcome outRes)
        {
            if (amount <= 0 || BossBroken) return;
            BossShields = Math.Max(0, BossShields - amount);
            outRes.ShieldsBroken = amount;
            if (BossShields == 0)
            {
                BossBroken = true;
                BrokenTurnsRemaining = 1;
                ChargeCountdown = 0;
                BreaksTriggered++;
                outRes.TriggeredBreak = true;
                outRes.Message = "BREAK! Boss staggered!";
            }
        }
    }
}
