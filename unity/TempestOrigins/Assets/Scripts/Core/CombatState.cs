using System;
using System.Collections.Generic;

namespace TempestOrigins.Core
{
    public enum StrikePhase
    {
        Windup,
        Active,
        Recovery,
        Done
    }

    public readonly struct Vec2
    {
        public float X { get; }
        public float Y { get; }

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public static readonly Vec2 Right = new Vec2(1f, 0f);
        public static readonly Vec2 Zero = new Vec2(0f, 0f);

        public float Length() => (float)Math.Sqrt(X * X + Y * Y);

        public Vec2 Normalized()
        {
            float len = Length();
            return len > 1e-6f ? new Vec2(X / len, Y / len) : Zero;
        }

        public float Dot(Vec2 other) => X * other.X + Y * other.Y;

        public Vec2 MoveToward(Vec2 target, float maxDelta)
        {
            float dx = target.X - X;
            float dy = target.Y - Y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            if (dist <= maxDelta || dist < 1e-6f)
                return target;
            return new Vec2(X + dx / dist * maxDelta, Y + dy / dist * maxDelta);
        }

        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.X * s, a.Y * s);
    }

    public sealed class ActionCommand
    {
        public string ActionId { get; }
        public Vec2 Direction { get; }

        public ActionCommand(string actionId, Vec2 direction)
        {
            ActionId = actionId;
            Direction = direction;
        }
    }

    public sealed class StrikeTimeline
    {
        public const float Eps = 0.000001f;

        public static readonly (float Windup, float Active, float Recovery)[] LightCombo =
        {
            (0.10f, 0.08f, 0.18f),
            (0.12f, 0.10f, 0.20f),
            (0.18f, 0.12f, 0.28f)
        };

        public int Serial { get; }
        public string SourceTeam { get; }
        public Vec2 Direction { get; }
        public float Windup { get; }
        public float Active { get; }
        public float Recovery { get; }
        public int Power { get; }
        public float Reach { get; }
        public bool Heavy { get; }
        public bool Predator { get; set; }
        public bool Critical { get; set; }
        public string SkillId { get; set; } = string.Empty;

        public float Elapsed { get; private set; }
        public StrikePhase Phase { get; private set; } = StrikePhase.Windup;

        private readonly HashSet<string> _victims = new HashSet<string>();

        public StrikeTimeline(
            int serial,
            string team,
            Vec2 aim,
            float windup,
            float active,
            float recovery,
            int power,
            float reach,
            bool heavy = false)
        {
            Serial = serial;
            SourceTeam = team;
            Direction = aim.Normalized();
            Windup = windup;
            Active = active;
            Recovery = recovery;
            Power = power;
            Reach = reach;
            Heavy = heavy;
        }

        public static int ComputeDamage(int baseDamage, int attack, float coefficient, int defense, float element = 1.0f, float crit = 1.0f)
        {
            float raw = (baseDamage + attack * coefficient) * 100.0f / (100 + Math.Max(0, defense));
            float clampedElem = Math.Max(0.25f, Math.Min(2.0f, element));
            return Math.Max(1, (int)Math.Round(raw * clampedElem * crit, MidpointRounding.AwayFromZero));
        }

        public void Advance(float delta)
        {
            Elapsed += delta;
            if (Elapsed + Eps >= Windup + Active + Recovery)
                Phase = StrikePhase.Done;
            else if (Elapsed + Eps >= Windup + Active)
                Phase = StrikePhase.Recovery;
            else if (Elapsed + Eps >= Windup)
                Phase = StrikePhase.Active;
        }

        public bool Claim(string victimId, string team)
        {
            if (team == SourceTeam || Phase != StrikePhase.Active || !_victims.Add(victimId))
                return false;
            return true;
        }

        public bool Overlaps(Vec2 offset, float radius)
        {
            float dist = offset.Length();
            if (dist > Reach + radius)
                return false;
            if (dist <= radius)
                return true;
            return Direction.Dot(offset.Normalized()) >= (Heavy ? 0.0f : 0.30f);
        }
    }

    public sealed class EnemyStatusSnapshot
    {
        public float AcidTimer { get; set; }
        public float ShredTimer { get; set; }
        public float SoakedTimer { get; set; }
        public float BoundTimer { get; set; }
        public int VenomHits { get; set; }
        public int ScorchStacks { get; set; }
        public float VenomTime { get; set; }
        public bool IsStaggered { get; set; }
        public float StaggerDuration { get; set; }
    }

    public enum SynergyReaction
    {
        None,
        PredatorCounter,
        CorrodeBreak,
        StormShock,
        IgnitionBurst
    }

    /// <summary>
    /// Port of game/combat/hero_combat.gd and elemental combo/MP rules from combat_flow.gd.
    /// Includes all verified Codex playtest fixes: fresh-press parry gate, PARRY_REARM=0.18s,
    /// poison cannot be parried, and heavy charge holds stamina until release.
    /// </summary>
    public sealed class CombatState
    {
        public const float BufferSeconds = 0.15f;
        public const float DodgeDuration = 0.18f;
        public const float DodgeImmuneDuration = 0.12f;
        public const float DodgeCooldown = 0.65f;
        public const float DefaultParryWindow = 0.12f;
        public const float ParryRearmSeconds = 0.18f;
        public const float StaminaRegenDelay = 0.45f;
        public const float DodgeCost = 22f;
        public const float LightCost = 8f;
        public const float HeavyCost = 18f;
        public const float FullChargeSeconds = 0.50f;
        public const float ComboResetSeconds = 2.60f;

        public DerivedStats Stats { get; set; }
        public int Hp { get; set; } = 100;
        public float Mp { get; set; } = 40f;
        public float MaxMp => Stats != null ? Stats.MaxMp : 40f;
        public float Stamina { get; set; } = 100f;
        public float StaminaDelay { get; set; }
        public float WindBuffTime { get; set; }
        public float SpiritBuffTime { get; set; }

        public StrikeTimeline CurrentStrike { get; private set; }
        public int ComboStep { get; private set; }
        public int ComboHits { get; private set; }
        public float ComboTimer { get; private set; }
        public float ComboWindow { get; private set; }
        public int Sequence { get; private set; }

        public ActionCommand Pending { get; set; }
        public float PendingRemaining { get; private set; }
        public Vec2 Aim { get; private set; } = Vec2.Right;

        public float Charge { get; private set; }
        public bool Charging { get; private set; }
        public bool Held { get; set; }

        public bool Guarding { get; private set; }
        public bool ParryOpen { get; private set; }
        public float GuardRearm { get; private set; }
        public float GuardTime { get; private set; }
        public float GuardCooldown { get; private set; }

        public bool Parried { get; private set; }
        public float CounterWindow { get; private set; }
        public float DashLeft { get; private set; }
        public Vec2 DashVelocity { get; private set; }
        public float Cooldown { get; private set; }
        public float HurtTimer { get; private set; }
        public float GraceTimer { get; private set; }
        public float PoisonTimer { get; private set; }
        public float NextPoisonTick { get; private set; }
        public float SlowTimer { get; private set; }
        public float FlashTimer { get; private set; }
        public float HitstopTimer { get; private set; }
        public Vec2 Push { get; private set; }

        private readonly Func<float> _rng;

        public CombatState(DerivedStats stats = null, Func<float> rng = null)
        {
            Stats = stats;
            _rng = rng;
            if (stats != null)
            {
                Hp = stats.MaxHp;
                Mp = stats.MaxMp;
                Stamina = stats.MaxStamina;
            }
        }

        public int MaxHp => Stats != null ? Stats.MaxHp : 100;

        public bool IsEvading()
        {
            float dodgeScale = Stats != null ? Stats.DodgeScale : 1.0f;
            float immuneWindow = Math.Min(DodgeDuration, DodgeImmuneDuration * dodgeScale);
            return DashLeft > DodgeDuration - immuneWindow + StrikeTimeline.Eps;
        }

        public bool IsPerfectParryOpen()
        {
            float window = Stats != null ? Stats.ParryWindow : DefaultParryWindow;
            return Guarding && ParryOpen && GuardTime < window - StrikeTimeline.Eps;
        }

        public bool PayStamina(float cost)
        {
            if (Stats == null)
                return true;
            if (Stamina < cost)
                return false;
            Stamina -= cost;
            StaminaDelay = StaminaRegenDelay;
            return true;
        }

        public void Queue(ActionCommand command)
        {
            if (command == null)
                return;
            if (command.ActionId == "heavy")
                Held = true;
            if (Pending != null && Pending.ActionId == "dodge" && command.ActionId != "dodge")
                return;
            Pending = command;
            PendingRemaining = BufferSeconds;
        }

        private void StartAttack(Vec2 direction, bool heavy)
        {
            Sequence += 1;
            bool charged = heavy && Charge + StrikeTimeline.Eps >= FullChargeSeconds;
            int idx = (!heavy && ComboWindow > 0f) ? ComboStep : 0;
            var frame = StrikeTimeline.LightCombo[idx];
            int strength = idx == 0 ? 9 : idx == 1 ? 12 : 18;
            float reach = 37f;

            if (heavy)
            {
                frame = (charged ? 0.10f : 0.20f, 0.15f, 0.32f);
                strength = charged ? 38 : 19;
                reach = charged ? 53f : 42f;
            }

            float atkSpeed = Stats != null ? Stats.AttackSpeed : 1.0f;
            CurrentStrike = new StrikeTimeline(
                Sequence,
                "hero",
                direction,
                frame.Windup / atkSpeed,
                frame.Active / atkSpeed,
                frame.Recovery / atkSpeed,
                strength,
                reach,
                heavy);

            CurrentStrike.Predator = CounterWindow > 0f && Parried;
            bool procCrit = Stats != null && Stats.CritChance > 0f && _rng != null && _rng() < Stats.CritChance;
            CurrentStrike.Critical = CounterWindow > 0f || procCrit;

            Parried = false;
            CounterWindow = 0f;
            ComboStep = heavy ? 0 : (idx + 1) % 3;
            ComboWindow = heavy ? 0f : (frame.Windup + frame.Active + frame.Recovery) / atkSpeed + 0.32f;
            Charge = 0f;
            Charging = false;
            Guarding = false;
        }

        public void Step(float delta, bool guardDown, bool fighting = true)
        {
            WindBuffTime = Math.Max(0f, WindBuffTime - delta);
            SpiritBuffTime = Math.Max(0f, SpiritBuffTime - delta);
            StaminaDelay = Math.Max(0f, StaminaDelay - delta);
            ComboTimer = Math.Max(0f, ComboTimer - delta);
            if (ComboTimer <= 0f)
                ComboHits = 0;

            if (Stats != null)
            {
                // Heavy charge deliberately blocks stamina refill until released.
                if (!Guarding && !Charging && StaminaDelay <= StrikeTimeline.Eps)
                {
                    float windMult = WindBuffTime > 0f ? 1.2f : 1.0f;
                    Stamina = Math.Min(Stats.MaxStamina, Stamina + Stats.StaminaRegen * delta * windMult);
                }

                float mpRegen = Stats.MpRegen + (Stats.IsSlime && !fighting ? 1.0f : 0.0f);
                float spiritMult = SpiritBuffTime > 0f ? 1.15f : 1.0f;
                Mp = Math.Min(Stats.MaxMp, Mp + mpRegen * delta * spiritMult);
            }

            Cooldown = Math.Max(0f, Cooldown - delta);
            DashLeft = Math.Max(0f, DashLeft - delta);
            HurtTimer = Math.Max(0f, HurtTimer - delta);
            GraceTimer = Math.Max(0f, GraceTimer - delta);
            GuardCooldown = Math.Max(0f, GuardCooldown - delta);
            GuardRearm = Math.Max(0f, GuardRearm - delta);
            ComboWindow = Math.Max(0f, ComboWindow - delta);
            CounterWindow = Math.Max(0f, CounterWindow - delta);
            SlowTimer = Math.Max(0f, SlowTimer - delta);
            FlashTimer = Math.Max(0f, FlashTimer - delta);
            HitstopTimer = Math.Max(0f, HitstopTimer - delta);
            Push = Push.MoveToward(Vec2.Zero, 850f * delta);

            if (PoisonTimer > 0f)
            {
                PoisonTimer = Math.Max(0f, PoisonTimer - delta);
                NextPoisonTick -= delta;
                if (NextPoisonTick <= StrikeTimeline.Eps)
                {
                    Hp = Math.Max(0, Hp - 2);
                    NextPoisonTick += 0.6f;
                }
            }

            if (CurrentStrike != null)
            {
                CurrentStrike.Advance(delta);
                if (CurrentStrike.Phase == StrikePhase.Done)
                    CurrentStrike = null;
            }

            if (Charging)
            {
                Charge = Math.Min(Charge + delta, FullChargeSeconds);
                if (!Held)
                    StartAttack(Aim, true);
            }

            bool canAct = HurtTimer <= StrikeTimeline.Eps && DashLeft <= StrikeTimeline.Eps;
            bool canGuard = canAct && CurrentStrike == null && !Charging && GuardCooldown <= StrikeTimeline.Eps;
            bool wasGuarding = Guarding;
            GuardTime = Guarding ? GuardTime + delta : 0f;
            float blockFraction = Stats != null ? Stats.BlockFraction : 1.0f;
            Guarding = guardDown && canGuard && blockFraction > 0f;

            if (Guarding && !wasGuarding)
            {
                ParryOpen = GuardRearm <= StrikeTimeline.Eps;
                GuardTime = 0f;
            }
            else if (!Guarding && wasGuarding)
            {
                ParryOpen = false;
                GuardRearm = ParryRearmSeconds;
            }

            float blockCostScale = Stats != null ? Stats.BlockCostScale : 1.0f;
            if (Guarding && !PayStamina(4.0f * delta * blockCostScale))
            {
                Guarding = false;
                ParryOpen = false;
                GuardCooldown = 0.75f;
            }

            if (Pending == null)
                return;

            string action = Pending.ActionId;
            bool canDodge = canAct && action == "dodge" && Cooldown <= StrikeTimeline.Eps &&
                            (CurrentStrike == null || CurrentStrike.Phase == StrikePhase.Recovery);
            if (canDodge && PayStamina(DodgeCost))
            {
                Charging = false;
                Charge = 0f;
                CurrentStrike = null;
                Guarding = false;
                ParryOpen = false;
                DashLeft = DodgeDuration;
                float dashScale = Stats != null ? Stats.DashScale : 1.0f;
                DashVelocity = Pending.Direction.Normalized() * (220f * dashScale);
                Cooldown = DodgeCooldown;
                Pending = null;
            }
            else if (canAct && CurrentStrike == null && !Charging && action != "dodge" &&
                     PayStamina(action == "heavy" ? HeavyCost : LightCost))
            {
                if (action == "heavy")
                {
                    Aim = Pending.Direction;
                    Charging = true;
                    Guarding = false;
                    Charge = 0f;
                }
                else
                {
                    StartAttack(Pending.Direction, false);
                }
                Pending = null;
            }
            else
            {
                PendingRemaining -= delta;
                if (PendingRemaining <= StrikeTimeline.Eps)
                    Pending = null;
            }
        }

        public Vec2 Motion(Vec2 walk, float delta)
        {
            if (DashLeft > StrikeTimeline.Eps)
                return DashVelocity * Math.Min(1f, DashLeft / delta);
            if (HurtTimer > 0f)
                return Push;
            float factor = SlowTimer > 0f ? 0.55f : 1.0f;
            if (CurrentStrike != null || Charging || Guarding)
                factor *= 0.48f;
            float speed = Stats != null ? Stats.Speed : 1.0f;
            return walk * (factor * speed) + Push;
        }

        public string ReceiveHit(int amount, Vec2 origin, bool heavy = false, string status = "")
        {
            if (Hp <= 0 || GraceTimer > StrikeTimeline.Eps)
                return string.Empty;

            if (IsEvading())
            {
                Parried = false;
                CounterWindow = 0.65f;
                return "Perfect dodge";
            }

            // Status damage such as poison cannot trigger parries or Predator Counters.
            if (status != "poison" && IsPerfectParryOpen())
            {
                Parried = Stats != null;
                ParryOpen = false;
                CounterWindow = 0.80f;
                return "Parry";
            }

            string result = string.Empty;
            if (Guarding)
            {
                float blockCostScale = Stats != null ? Stats.BlockCostScale : 1.0f;
                int stability = Stats != null ? Stats.Stability : 0;
                float cost = (amount + 10) * (heavy ? 2 : 1) * blockCostScale * (1.0f - stability * 0.01f);
                if ((heavy && Stats == null) || !PayStamina(cost))
                {
                    Stamina = 0f;
                    GuardCooldown = 0.75f;
                    Guarding = false;
                    result = "Guard break";
                }
                else
                {
                    float block = Stats != null ? Stats.BlockFraction : 0.8f;
                    amount = Math.Max(1, (int)Math.Round(amount * (1.0f - block), MidpointRounding.AwayFromZero));
                    result = "Block";
                }
            }

            bool isSlime = Stats != null && Stats.IsSlime;
            if (!Guarding && (heavy || !isSlime))
            {
                HurtTimer = 0.15f;
                Push = origin.Normalized() * -90.0f;
                CurrentStrike = null;
                Charging = false;
                Charge = 0f;
                ComboWindow = 0f;
            }

            if (!Guarding)
            {
                if (status == "poison" && PoisonTimer <= 0f)
                {
                    PoisonTimer = 1.81f;
                    NextPoisonTick = 0.60f;
                }
                if (status == "web")
                    SlowTimer = 1.40f;
            }

            Hp = Math.Max(0, Hp - amount);
            GraceTimer = 0.50f;
            FlashTimer = 0.12f;
            return result.Length > 0 ? result : $"-{amount}";
        }

        /// <summary>
        /// Port of CombatFlow.landed(): applies melee MP recovery + combo bonus and
        /// triggers elemental synergy reactions (Corrode Break, Storm Shock, Ignition Burst, Predator Counter).
        /// </summary>
        public (int MpRecovered, SynergyReaction Reaction) RegisterHitLanded(StrikeTimeline attack, EnemyStatusSnapshot foe)
        {
            ComboHits += 1;
            ComboTimer = ComboResetSeconds;

            int mpRecovered = 0;
            SynergyReaction reaction = SynergyReaction.None;
            string skillId = attack.SkillId ?? string.Empty;

            if (skillId.Length == 0)
            {
                int comboBonus = Math.Min(4, ComboHits / 3);
                int baseGain = (attack.Predator ? 18 : attack.Critical ? 9 : 6) + comboBonus;
                float manaBoost = Stats != null ? Stats.ManaBoost : 1.0f;
                mpRecovered = (int)Math.Round(baseGain * manaBoost, MidpointRounding.AwayFromZero);
                Mp = Math.Min(MaxMp, Mp + mpRecovered);

                if (attack.Heavy && foe != null && foe.IsStaggered && Stats != null)
                    foe.StaggerDuration *= Stats.Poise;

                if (attack.Predator)
                {
                    reaction = SynergyReaction.PredatorCounter;
                    if (foe != null)
                    {
                        foe.IsStaggered = true;
                        foe.StaggerDuration = Math.Max(foe.StaggerDuration, 0.8f);
                    }
                }
            }

            if (foe == null)
                return (mpRecovered, reaction);

            if (skillId == "acid_shot")
            {
                foe.AcidTimer = 4.0f;
            }
            else if (foe.AcidTimer > 0f && (skillId.Length == 0 || skillId == "body_slam" || skillId == "sword_slash"))
            {
                foe.AcidTimer = 0f;
                foe.ShredTimer = 5.0f;
                reaction = SynergyReaction.CorrodeBreak;
            }
            else if (foe.SoakedTimer > 0f && (skillId == "lightning_arc" || skillId == "thunder_dash"))
            {
                foe.IsStaggered = true;
                foe.StaggerDuration = Math.Max(foe.StaggerDuration, 1.2f);
                reaction = SynergyReaction.StormShock;
            }
            else if ((foe.BoundTimer > 0f || foe.VenomHits > 0) && (skillId == "fire_bolt" || skillId == "flame_tornado"))
            {
                foe.VenomHits = 0;
                foe.ScorchStacks = 3;
                foe.VenomTime = 0.4f;
                reaction = SynergyReaction.IgnitionBurst;
            }

            return (mpRecovered, reaction);
        }
    }
}
