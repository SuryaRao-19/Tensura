using System;
using System.IO;
using TempestOrigins.Core;
using Xunit;

namespace TempestOrigins.Core.Tests
{
    public sealed class BossBattleTests
    {
        private static string BossDir => Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                "TempestOrigins", "Assets", "Resources", "Data", "bosses"));

        [Fact]
        public void AllShippedBossJsons_ParseAndPassSchemaInvariants()
        {
            foreach (var id in new[] { "black_serpent", "ifrit", "orc_disaster", "gazel" })
            {
                string path = Path.Combine(BossDir, id + ".json");
                Assert.True(File.Exists(path), $"Missing boss JSON: {path}");
                var def = BossDef.Load(File.ReadAllText(path));
                Assert.Equal(id, def.id);
                Assert.True(def.maxHp > 0);
                Assert.True(def.shields >= 1);
                Assert.NotEmpty(def.phases);
            }
        }

        [Fact]
        public void ActiveParry_AndPerfectDodge_GrantRewardsAndCrackShields()
        {
            var ifrit = BossDef.Load(File.ReadAllText(Path.Combine(BossDir, "ifrit.json")));
            var engine = new BossBattleEngine(ifrit, playerMaxHp: 150, baseMelee: 24, baseMagic: 30, thoughtAccelRank: 2, parryRiposteRank: 1);

            var whip = ifrit.phases[0].attacks[0]; // parry_gold
            var res = engine.ResolveDefenseHit(whip, absErrorSec: 0.04f, pressedParry: true, pressedDodge: false);
            Assert.Equal(DefenseVerdict.PerfectParry, res.Verdict);
            Assert.Equal(0, res.DamageTaken);
            Assert.True(res.CounterDamage > 0);
            Assert.True(res.ShieldsBroken >= 1);
            Assert.Equal(16, res.MpRestored);
            Assert.Equal(1, engine.PerfectParriesLanded);

            var wave = ifrit.phases[0].attacks[1]; // dodge_cyan
            var dodgeRes = engine.ResolveDefenseHit(wave, absErrorSec: 0.05f, pressedParry: false, pressedDodge: true);
            Assert.Equal(DefenseVerdict.PerfectDodge, dodgeRes.Verdict);
            Assert.Equal(0, dodgeRes.DamageTaken);
            Assert.True(engine.DodgeBoostActive);

            // Unblockable cannot be parried
            var flare = ifrit.phases[2].attacks[0]; // unblockable_hex
            var hexRes = engine.ResolveDefenseHit(flare, absErrorSec: 0.00f, pressedParry: true, pressedDodge: true);
            Assert.Equal(DefenseVerdict.Hit, hexRes.Verdict);
            Assert.True(hexRes.DamageTaken > 0);
        }

        [Fact]
        public void ElementalSynergy_AndBreakStagger_CancelChargeAndAmplifyDamage()
        {
            var serpent = BossDef.Load(File.ReadAllText(Path.Combine(BossDir, "black_serpent.json")));
            var engine = new BossBattleEngine(serpent, playerMaxHp: 140, playerMaxMp: 80, baseMagic: 30);

            var soaked = engine.PlayerSkill("water_blade", "water", 18, 4, 1);
            Assert.True(soaked.Accepted);
            Assert.Contains("soaked", engine.BossStatuses);
            engine.CompleteEnemyTurn();

            var shock = engine.PlayerSkill("lightning_arc", "lightning", 28, 10, 2);
            Assert.Equal("STORM SHOCK", shock.Synergy);
            Assert.True(shock.WasWeak);
            Assert.True(shock.TriggeredBreak);
            Assert.True(engine.BossBroken);

            var nextAtk = engine.BeginEnemyTurn(out bool skipped, out _);
            Assert.True(skipped);
            Assert.Null(nextAtk);
        }

        [Fact]
        public void OrcDisaster_StarvedAura_IsDevouredByPredator()
        {
            var orc = BossDef.Load(File.ReadAllText(Path.Combine(BossDir, "orc_disaster.json")));
            var engine = new BossBattleEngine(orc, playerMaxHp: 180, playerMaxMp: 90, baseMelee: 120, baseMagic: 220);

            // Push into Phase 2 (<58% HP) to activate Starved aura
            engine.PlayerSkill("flame_tornado", "fire", 260, 10, 2);
            Assert.Equal("starved", engine.ActiveAura);
            Assert.True(engine.CanPredatorNow);
            engine.CompleteEnemyTurn();

            var devour = engine.PlayerPredator();
            Assert.True(devour.DevouredAura);
            Assert.Equal(string.Empty, engine.ActiveAura);
        }

        [Fact]
        public void AutoBlockAssist_AndGuardFocus_WidenDefenseGrace()
        {
            var windowsBase = ParryTimingMath.ComputeWindows(0, false, false, AutoParryMode.Off);
            var windowsFocus = ParryTimingMath.ComputeWindows(2, true, true, AutoParryMode.Generous);
            Assert.True(windowsFocus.PerfectParry > windowsBase.PerfectParry);

            var verdict = ParryTimingMath.Evaluate("parry_gold", 0.50f, false, false, windowsBase, AutoParryMode.AutoBlock);
            Assert.Equal(DefenseVerdict.GoodGuard, verdict);
        }
    }
}
