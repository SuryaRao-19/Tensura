using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TempestOrigins.Core;
using Xunit;

namespace TempestOrigins.Core.Tests
{
    public sealed class CoreTests
    {
        private static readonly string[] KnownSkills =
        {
            "water_blade", "acid_shot", "body_slam", "sword_slash",
            "lightning_arc", "thunder_dash", "fire_bolt", "flame_tornado"
        };

        private static readonly string[] KnownPlaces = { "cave_entry", "goblin_village", "dwargon_gate" };

        [Fact]
        public void XpCurveAndMultiLevelUp_AwardsExactPointsAndCapsAt50()
        {
            var p = PlayerProgression.Initial();
            Assert.Equal(73, PlayerProgression.XpToNext(1)); // 45 + 22 + 6
            Assert.Equal(0, PlayerProgression.XpToNext(PlayerProgression.LevelCap));

            int gained = PlayerProgression.GainXp(p, 73 + 113 + 10);
            Assert.Equal(2, gained);
            Assert.Equal(3, p.Level);
            Assert.Equal(10, p.Xp);
            Assert.Equal(6, p.StatPoints);
            Assert.Equal(2, p.SkillPoints);

            PlayerProgression.GainXp(p, 1_000_000);
            Assert.Equal(PlayerProgression.LevelCap, p.Level);
            Assert.Equal(0, p.Xp);
            Assert.Equal(0, PlayerProgression.GainXp(p, 500));
        }

        [Fact]
        public void Spend_AttributesAndSkillRanks_SyncsGluttonyRankAndEnforcesCap()
        {
            var p = PlayerProgression.Initial();
            PlayerProgression.GainXp(p, 5000);

            Assert.True(PlayerProgression.Spend(p, "vitality", KnownSkills));
            Assert.Equal(1, p.Stats["vitality"]);

            Assert.False(PlayerProgression.Spend(p, "unknown_skill", KnownSkills));

            for (int i = 0; i < 4; i++)
                Assert.True(PlayerProgression.Spend(p, "predator", KnownSkills));
            Assert.Equal(5, p.SkillRanks["predator"]);
            Assert.Equal(5, p.GluttonyRank);
            Assert.False(PlayerProgression.Spend(p, "predator", KnownSkills));
        }

        [Fact]
        public void ComputeStats_SlimeVsHumanPerks_AndKatanaBonus()
        {
            var p = PlayerProgression.Initial();
            p.Equipped["weapon"] = "katana";
            p.Equipped["shield"] = "aegis_ward";
            p.Equipped["accessory"] = "mana_crest";

            var slime = PlayerProgression.ComputeStats(p, "slime");
            var human = PlayerProgression.ComputeStats(p, "human");

            Assert.True(slime.IsSlime);
            Assert.Equal(1.25f * 1.0f, slime.AbsorbScale, 3);
            Assert.Equal(0.40f, slime.MagicResist, 3);
            Assert.Equal(0.0f, slime.CritChance, 3);
            Assert.Equal(65, slime.MaxMp);
            Assert.Equal(1.15f, slime.ManaBoost, 3);

            Assert.False(human.IsSlime);
            Assert.Equal(0.10f, human.CritChance, 3);
            Assert.Equal(1.15f, human.AttackSpeed, 3);
            Assert.True(human.ParryWindow > slime.ParryWindow);
        }

        [Fact]
        public void GluttonyRestore_AppliesSlimeAndFangMultipliers()
        {
            var p = PlayerProgression.Initial();
            p.Equipped["accessory"] = "gluttony_fang";

            var slimeStats = PlayerProgression.ComputeStats(p, "slime");
            var humanStats = PlayerProgression.ComputeStats(p, "human");

            var slimeGain = PlayerProgression.RestoreOnKill(slimeStats, gluttonyRank: 1, tier: "boss");
            var humanGain = PlayerProgression.RestoreOnKill(humanStats, gluttonyRank: 1, tier: "boss");

            Assert.True(slimeGain.Hp > humanGain.Hp);
            Assert.True(slimeGain.Mp > humanGain.Mp);
            // Normal Slime w/ fang: max_hp=100, (0.06+0.02)*1.25*1.25*1.0 = 0.125 -> 13 HP
            var normalSlime = PlayerProgression.RestoreOnKill(slimeStats, gluttonyRank: 1, tier: "normal");
            Assert.Equal(13, normalSlime.Hp);
        }

        [Fact]
        public void GoodsCatalog_ZeroArbitrageAndAtomicExchange()
        {
            Assert.True(GoodsCatalog.Items.Count >= 62);
            foreach (var kv in GoodsCatalog.Items)
            {
                int buy = GoodsCatalog.Price(kv.Key, resale: false);
                int sell = GoodsCatalog.Price(kv.Key, resale: true);
                Assert.Equal(buy / 2, sell);
                Assert.True(sell < buy);
            }

            var bag = new Dictionary<string, int> { ["herb"] = 1 };
            string err = GoodsCatalog.Exchange(
                bag,
                new Dictionary<string, int> { ["herb"] = 2 },
                new Dictionary<string, int> { ["salve"] = 1 });
            Assert.NotEqual(string.Empty, err);
            Assert.Equal(1, bag["herb"]);
            Assert.False(bag.ContainsKey("salve"));

            // Consuming final stack frees slot before checking slot limit
            string ok = GoodsCatalog.Exchange(
                bag,
                new Dictionary<string, int> { ["herb"] = 1 },
                new Dictionary<string, int> { ["salve"] = 1 },
                slots: 1);
            Assert.Equal(string.Empty, ok);
            Assert.False(bag.ContainsKey("herb"));
            Assert.Equal(1, bag["salve"]);
        }

        [Fact]
        public void CommitKill_LiquidatesDropWhenBagFullAndTracksAbsorbedTraits()
        {
            var p = PlayerProgression.Initial();
            var stats = PlayerProgression.ComputeStats(p, "slime");
            var fullBag = new Dictionary<string, int>();
            var items = GoodsCatalog.Items.Keys.Where(k => k != "herb").Take(GoodsCatalog.DefaultSlots).ToList();
            foreach (var id in items)
                fullBag[id] = 1;

            int beforeCoins = p.Coins;
            var result = PlayerProgression.CommitKill(p, fullBag, stats, "normal");

            Assert.Equal("sold Hipokute", result.LootLabel);
            Assert.Equal(8 + GoodsCatalog.Price("herb", resale: true), result.CoinsAdded);
            Assert.Equal(beforeCoins + result.CoinsAdded, p.Coins);
            Assert.Contains("normal", p.AbsorbedTraits);
            Assert.Equal(GoodsCatalog.DefaultSlots, fullBag.Count);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        public void Combat_ParryRearmAndNoPoisonParry_At30And60Hz(int tickRate)
        {
            float dt = 1.0f / tickRate;
            var p = PlayerProgression.Initial();
            var hero = new CombatState(PlayerProgression.ComputeStats(p, "slime"));

            // Start guarding -> fresh press opens parry window
            hero.Step(dt, guardDown: true);
            Assert.True(hero.IsPerfectParryOpen());

            // Standing in poison must NEVER trigger Parry or Predator Counter
            string poisonOutcome = hero.ReceiveHit(4, Vec2.Right, heavy: false, status: "poison");
            Assert.NotEqual("Parry", poisonOutcome);
            Assert.False(hero.Parried);

            // Drop guard -> parry window goes on rearm cooldown for 0.18s
            hero.Step(dt, guardDown: false);
            hero.Step(dt, guardDown: true);
            Assert.False(hero.IsPerfectParryOpen());

            // Release for > 0.55s (clears both PARRY_REARM = 0.18s and post-hit GraceTimer = 0.50s)
            hero.Step(dt, guardDown: false);
            for (int i = 0; i < (int)Math.Ceiling(0.55f / dt); i++)
                hero.Step(dt, guardDown: false);
            hero.Step(dt, guardDown: true);
            Assert.True(hero.IsPerfectParryOpen());

            // Direct attack triggers Parry and arms Predator Counter
            string directOutcome = hero.ReceiveHit(10, Vec2.Right, heavy: false, status: "");
            Assert.Equal("Parry", directOutcome);
            Assert.True(hero.Parried);
            Assert.True(hero.CounterWindow > 0f);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(60)]
        public void Combat_HeavyChargeHoldsStaminaUntilRelease_At30And60Hz(int tickRate)
        {
            float dt = 1.0f / tickRate;
            var p = PlayerProgression.Initial();
            var hero = new CombatState(PlayerProgression.ComputeStats(p, "slime"));

            hero.Queue(new ActionCommand("heavy", Vec2.Right));
            for (int i = 0; i < tickRate * 2; i++)
                hero.Step(dt, guardDown: false);

            Assert.True(hero.Charging);
            Assert.Equal(CombatState.FullChargeSeconds, hero.Charge, 4);
            Assert.Equal(82.0f, hero.Stamina, 3); // 100 - 18 heavy cost, no refill while held

            hero.Held = false;
            hero.Step(dt, guardDown: false);
            Assert.NotNull(hero.CurrentStrike);
            Assert.True(hero.CurrentStrike.Heavy);
            Assert.Equal(38, hero.CurrentStrike.Power);
        }

        [Fact]
        public void Combat_SynergiesAndComboMpRecovery()
        {
            var p = PlayerProgression.Initial();
            p.Equipped["accessory"] = "mana_crest";
            var hero = new CombatState(PlayerProgression.ComputeStats(p, "slime")) { Mp = 0f };
            var foe = new EnemyStatusSnapshot();

            // 3 consecutive melee hits award combo MP bonus
            for (int i = 0; i < 3; i++)
            {
                var melee = new StrikeTimeline(i + 1, "hero", Vec2.Right, 0.1f, 0.1f, 0.1f, 9, 37f);
                var hit = hero.RegisterHitLanded(melee, foe);
                Assert.True(hit.MpRecovered > 0);
            }
            Assert.Equal(3, hero.ComboHits);
            Assert.True(hero.Mp >= 21f);

            // Acid -> Melee triggers Corrode Break
            var acid = new StrikeTimeline(10, "hero", Vec2.Right, 0.1f, 0.1f, 0.1f, 10, 40f) { SkillId = "acid_shot" };
            hero.RegisterHitLanded(acid, foe);
            Assert.Equal(4.0f, foe.AcidTimer, 3);
            var slam = new StrikeTimeline(11, "hero", Vec2.Right, 0.1f, 0.1f, 0.1f, 12, 40f) { SkillId = "body_slam" };
            Assert.Equal(SynergyReaction.CorrodeBreak, hero.RegisterHitLanded(slam, foe).Reaction);
            Assert.Equal(5.0f, foe.ShredTimer, 3);

            // Soaked -> Lightning Arc triggers Storm Shock
            foe.SoakedTimer = 3.0f;
            var bolt = new StrikeTimeline(12, "hero", Vec2.Right, 0.1f, 0.1f, 0.1f, 14, 40f) { SkillId = "lightning_arc" };
            Assert.Equal(SynergyReaction.StormShock, hero.RegisterHitLanded(bolt, foe).Reaction);
            Assert.True(foe.IsStaggered);

            // Bound -> Fire Bolt triggers Ignition Burst
            foe.BoundTimer = 2.0f;
            var fire = new StrikeTimeline(13, "hero", Vec2.Right, 0.1f, 0.1f, 0.1f, 14, 40f) { SkillId = "fire_bolt" };
            Assert.Equal(SynergyReaction.IgnitionBurst, hero.RegisterHitLanded(fire, foe).Reaction);
            Assert.Equal(3, foe.ScorchStacks);
        }

        [Fact]
        public void RestShrineService_RollsBackTradeAndEquipOnSaveFailure()
        {
            var p = PlayerProgression.Initial();
            var bag = new Dictionary<string, int>();
            var stock = RestShrineService.GetStock(ShrinePage.Apothecary, "goblin_village", p.Level);

            string err = RestShrineService.BuyOrSell(p, bag, stock, "salve", sell: false, () => false);
            Assert.Equal("Save failed. Changes rolled back.", err);
            Assert.Equal(40, p.Coins);
            Assert.Empty(bag);

            // Successful buy then failed equip
            err = RestShrineService.BuyOrSell(p, bag, stock, "salve", sell: false, () => true);
            Assert.Equal("Saved", err);
            Assert.Equal(31, p.Coins);
            Assert.Equal(1, bag["salve"]);

            bag["iron_shield"] = 1;
            err = RestShrineService.EquipGear(p, bag, "shield", "iron_shield", () => false);
            Assert.Equal("Save failed. Changes rolled back.", err);
            Assert.Equal("wood_buckler", p.Equipped["shield"]);
            Assert.Equal(1, bag["iron_shield"]);
        }

        [Fact]
        public void SaveModel_AtomicWriteAndCorruptFallbackToBackup()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "tempest_origins_test_" + Guid.NewGuid().ToString("N"));
            string savePath = Path.Combine(tempDir, "save.json");
            try
            {
                var env = new SaveEnvelope { KnownSkills = new List<string>(KnownSkills) };
                Assert.Equal(string.Empty, SaveModel.SaveAtomic(savePath, env, KnownPlaces));

                // Second write creates .bak of the valid v1 save
                env.Progression.Coins = 123;
                Assert.Equal(string.Empty, SaveModel.SaveAtomic(savePath, env, KnownPlaces));
                Assert.True(File.Exists(savePath + ".bak"));

                // Corrupt primary file -> must fall back cleanly to valid backup
                File.WriteAllText(savePath, "{ broken json");
                var loaded = SaveModel.LoadWithFallback(savePath, KnownPlaces);
                Assert.NotNull(loaded.Envelope);
                Assert.True(loaded.UsedBackup);
                Assert.Equal(40, loaded.Envelope.Progression.Coins);
                Assert.Equal(SaveModel.CurrentSchemaVersion, loaded.Envelope.SchemaVersion);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }

        [Fact]
        public void SaveModel_MigratesV1ToV2AndPersistsAllSessionFlags()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "tempest_origins_v2_" + Guid.NewGuid().ToString("N"));
            string savePath = Path.Combine(tempDir, "save.json");
            try
            {
                Directory.CreateDirectory(tempDir);
                // Write a legacy v1 envelope without v2 fields
                var v1 = new SaveEnvelope { SchemaVersion = 1, KnownSkills = new List<string>(KnownSkills) };
                v1.LastZoneId = null;
                v1.CompletedQuests = null;
                v1.ClaimedNpcGifts = null;
                File.WriteAllText(savePath, SaveModel.Serialize(v1));

                var migrated = SaveModel.LoadWithFallback(savePath, KnownPlaces);
                Assert.NotNull(migrated.Envelope);
                Assert.Equal(2, migrated.Envelope.SchemaVersion);
                Assert.Equal("sanctuary", migrated.Envelope.LastZoneId);
                Assert.NotNull(migrated.Envelope.CompletedQuests);
                Assert.NotNull(migrated.Envelope.ClaimedNpcGifts);

                // Save full v2 state and confirm every field round-trips
                var v2 = migrated.Envelope;
                v2.LastZoneId = "veldora_chamber";
                v2.BuiltBuildings.Add("smithy");
                v2.CompletedQuests.Add("pawprints");
                v2.ClaimedNpcGifts.Add("gobta");
                v2.VeldoraPactClaimed = true;
                v2.IfritDefeated = true;
                v2.KillsCount = 7;
                v2.SynergiesTriggered = 4;

                Assert.Equal(string.Empty, SaveModel.SaveAtomic(savePath, v2, KnownPlaces));
                var reloaded = SaveModel.LoadWithFallback(savePath, KnownPlaces);
                Assert.NotNull(reloaded.Envelope);
                Assert.Equal("veldora_chamber", reloaded.Envelope.LastZoneId);
                Assert.Contains("smithy", reloaded.Envelope.BuiltBuildings);
                Assert.Contains("pawprints", reloaded.Envelope.CompletedQuests);
                Assert.Contains("gobta", reloaded.Envelope.ClaimedNpcGifts);
                Assert.True(reloaded.Envelope.VeldoraPactClaimed);
                Assert.True(reloaded.Envelope.IfritDefeated);
                Assert.Equal(7, reloaded.Envelope.KillsCount);
                Assert.Equal(4, reloaded.Envelope.SynergiesTriggered);

                // Reject unsupported future schema
                var bad = new SaveEnvelope { SchemaVersion = 99 };
                Assert.False(SaveModel.MigrateToCurrent(bad));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }

        [Fact]
        public void AnimePortraitCatalog_MatchesSeasonAndLegacyPortraitsOnDisk()
        {
            string portraitDir = Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                    "TempestOrigins", "Assets", "Resources", "AnimePortraits"));

            Assert.Equal(34, AnimePortraitCatalog.Roster.Count);
            Assert.Equal(21, AnimePortraitCatalog.LegacyRoster.Count);
            Assert.Empty(AnimePortraitCatalog.PendingRoster);
            Assert.True(Directory.Exists(portraitDir), "Missing AnimePortraits folder: " + portraitDir);

            foreach (var key in AnimePortraitCatalog.Roster)
            {
                var info = AnimePortraitCatalog.ResolveInfo(key);
                Assert.NotNull(info);
                Assert.False(string.IsNullOrWhiteSpace(info.Name));
                Assert.False(string.IsNullOrWhiteSpace(info.Role));
                Assert.False(string.IsNullOrWhiteSpace(info.Quote));
                if (AnimePortraitCatalog.LegacyRoster.Contains(key))
                    Assert.True(File.Exists(Path.Combine(portraitDir, key + ".png")));
                string file = Path.Combine(portraitDir, key, "neutral.png");
                Assert.True(File.Exists(file), "Missing portrait PNG: " + file);
            }

            Assert.Equal("shion", AnimePortraitCatalog.KeyFor("Shion"));
            Assert.Equal("rigurd", AnimePortraitCatalog.KeyFor("Elder", studyId: 6));
            Assert.Equal("souei", AnimePortraitCatalog.KeyFor("Scout", studyId: 14));
            Assert.Equal("hakurou", AnimePortraitCatalog.KeyFor("Instructor", studyId: 16));
            Assert.Equal("kaijin", AnimePortraitCatalog.KeyFor("Kaijin"));
            Assert.Equal("treyni", AnimePortraitCatalog.KeyFor("Treyni"));
            Assert.Equal("geld_orc", AnimePortraitCatalog.KeyFor("Orc Lord"));
            Assert.Equal("ifrit", AnimePortraitCatalog.KeyFor("Spirit", studyId: 28));
            Assert.Equal("rimuru_slime", AnimePortraitCatalog.KeyFor("Rimuru Slime"));
            Assert.Equal("rimuru_human", AnimePortraitCatalog.KeyFor("Rimuru"));
        }

        [Fact]
        public void SkillCatalog_LoadsAll30SkillsAndScalesRankAndSageRingCost()
        {
            string skillsPath = Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                    "TempestOrigins", "Assets", "Resources", "Data", "skills.json"));

            Assert.True(File.Exists(skillsPath), "Missing skills.json: " + skillsPath);
            var catalog = SkillCatalog.LoadFromFile(skillsPath);
            Assert.Equal(30, catalog.All.Count);

            var waterBlade = catalog.Get("water_blade");
            Assert.NotNull(waterBlade);
            Assert.Equal("Water Blade", waterBlade.Name);
            Assert.Equal(10, waterBlade.EffectivePower(1));
            Assert.Equal(16, waterBlade.EffectivePower(5)); // 10 * 1.60

            var p = PlayerProgression.Initial();
            p.Equipped["accessory"] = "sage_ring";
            var stats = PlayerProgression.ComputeStats(p, "slime");
            Assert.Equal(3.6f, waterBlade.EffectiveMpCost(stats), 2);
        }

        [Fact]
        public void WorldDataCatalog_LoadsChaptersQuestsAndMaps_AndAllQuestRewardsExist()
        {
            string dataDir = Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                    "TempestOrigins", "Assets", "Resources", "Data"));

            var data = WorldDataCatalog.LoadFromDirectory(dataDir);
            Assert.Equal(9, data.Chapters.Count);
            Assert.NotNull(data.GetChapter("c1"));
            Assert.NotNull(data.GetChapter("c4"));
            Assert.True(data.Quests.Count >= 12);
            Assert.True(data.World.Maps.Count >= 10);
            Assert.NotNull(data.GetMap("cave_pool"));
            Assert.NotNull(data.GetMap("veldora_chamber"));

            foreach (var q in data.Quests)
            {
                Assert.False(string.IsNullOrWhiteSpace(q.Title));
                Assert.Equal(2, q.Choices.Count);
                Assert.Equal(2, q.Outcomes.Count);
                Assert.True(GoodsCatalog.Items.ContainsKey(q.Reward), $"Unknown reward '{q.Reward}' on quest '{q.Id}'");
                Assert.NotNull(AnimePortraitCatalog.ResolveInfo(q.Speaker));
            }
        }

        [Fact]
        public void EncounterCatalog_Has6ConnectedZonesUniqueSpritesAndCyclesAliveTargets()
        {
            Assert.Equal(6, EncounterCatalog.Zones.Count);
            string envDir = Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                    "TempestOrigins", "Assets", "Resources", "Environments"));
            string sprDir = Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                    "TempestOrigins", "Assets", "Resources", "Sprites"));

            foreach (var z in EncounterCatalog.Zones)
            {
                Assert.True(File.Exists(Path.Combine(envDir, z.EnvironmentKey + ".png")), $"Missing env PNG: {z.EnvironmentKey}");
                Assert.True(z.ClampMinX < z.ClampMaxX && z.ClampMinY < z.ClampMaxY);
                if (!string.IsNullOrEmpty(z.NpcKey))
                {
                    Assert.NotNull(AnimePortraitCatalog.ResolveInfo(z.NpcKey));
                    Assert.True(File.Exists(Path.Combine(sprDir, z.NpcKey + ".png")), $"Missing NPC sprite PNG: {z.NpcKey}");
                }
                foreach (var sp in z.Spawns)
                    Assert.True(File.Exists(Path.Combine(sprDir, sp.Key + ".png")), $"Missing foe sprite PNG: {sp.Key}");
            }

            // Verify all 4 Stronghold building PNGs exist
            string bldDir = Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                    "TempestOrigins", "Assets", "Resources", "Buildings"));
            foreach (var b in StrongholdState.Catalog)
                Assert.True(File.Exists(Path.Combine(bldDir, b.Id + ".png")), $"Missing building PNG: {b.Id}");

            // Lock-on cycling skips dead foes and wraps cleanly
            Assert.Equal(0, EncounterCatalog.CycleLockTarget(-1, new[] { true, false, true }));
            Assert.Equal(2, EncounterCatalog.CycleLockTarget(0, new[] { true, false, true }));
            Assert.Equal(0, EncounterCatalog.CycleLockTarget(2, new[] { true, false, true }));
            Assert.Equal(-1, EncounterCatalog.CycleLockTarget(0, new[] { false, false }));
        }

        [Fact]
        public void RoomCollision_SlidesCleanlyAroundObstaclesAndClampsBounds()
        {
            var obs = new[] { new AabbObstacle(0f, 0f, 1.0f, 1.0f) };
            // Approach from left inside obstacle margin -> pushed cleanly left
            var resolved = RoomCollision.Resolve(new Vec2(-0.8f, 0.0f), 0.45f, obs, -6f, 6f, -3f, 3f);
            Assert.True(resolved.X <= -1.44f);
            // Clamp to outer wall bounds
            var clamped = RoomCollision.Resolve(new Vec2(99f, -99f), 0.45f, obs, -6f, 6f, -3f, 3f);
            Assert.Equal(6f, clamped.X, 3);
            Assert.Equal(-3f, clamped.Y, 3);
        }

        [Fact]
        public void StrongholdPoiseAndLagBar_WorkCleanly()
        {
            var p = PlayerProgression.Initial();
            p.Coins = 100;
            var stronghold = new StrongholdState();

            Assert.Equal(string.Empty, stronghold.Build("smithy", p));
            Assert.Equal(55, p.Coins);
            Assert.Equal("Already built", stronghold.Build("smithy", p));

            Assert.Equal(string.Empty, stronghold.Build("herb_farm", p));
            Assert.Equal(20, p.Coins);
            Assert.Equal(4, p.MaxPotionCharges);

            Assert.Contains("Need", stronghold.Build("research", p));
            var buffs = stronghold.ToBuffs();
            Assert.Equal(4f, buffs.Power, 2);

            // Poise breaks after cumulative damage >= MaxPoise and resets cleanly
            var poise = new PoiseMeter(100f);
            Assert.False(poise.ApplyDamage(40f));
            Assert.Equal(0.6f, poise.Fraction, 3);
            Assert.True(poise.ApplyDamage(65f));
            Assert.Equal(1.0f, poise.Fraction, 3);

            // Delayed lag bar holds briefly then drains smoothly to target
            var lag = new LagBar();
            lag.SetTarget(0.5f, 0.1f);
            Assert.Equal(1.0f, lag.Value, 3);
            lag.SetTarget(0.5f, 0.25f); // clears hold
            lag.SetTarget(0.5f, 0.5f);  // drains
            Assert.True(lag.Value < 1.0f && lag.Value >= 0.5f);
        }

        [Fact]
        public void GameSettingsService_PersistsSettingsAndScalesDifficulty()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "tempest_settings_" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(tempDir, "settings.json");
            try
            {
                var s = new GameSettingsData
                {
                    MasterVolume = 1.4f,
                    Muted = true,
                    ScreenShake = false,
                    DamageNumbers = true,
                    Difficulty = GameDifficulty.Hard
                };
                Assert.True(GameSettingsService.Save(path, s));
                var loaded = GameSettingsService.Load(path);
                Assert.Equal(1.0f, loaded.MasterVolume, 3);
                Assert.True(loaded.Muted);
                Assert.False(loaded.ScreenShake);
                Assert.Equal(GameDifficulty.Hard, loaded.Difficulty);
                Assert.True(loaded.EnemyDamageMultiplier() > 1.2f);
                Assert.True(loaded.EnemyHpMultiplier() > 1.2f);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }

        [Fact]
        public void GameSettingsService_CompareGearProducesExactStatDiffs()
        {
            var p = PlayerProgression.Initial();
            var shieldDiff = GameSettingsService.CompareGear(p, "shield", "iron_shield", "slime");
            Assert.Contains(shieldDiff, d => d.Label == "Block %" && d.Delta > 0f && d.IsImprovement);
            Assert.Contains(shieldDiff, d => d.Label == "Stability" && d.Delta > 0f && d.IsImprovement);

            var ringDiff = GameSettingsService.CompareGear(p, "accessory", "sage_ring", "human");
            Assert.Contains(ringDiff, d => d.Label == "Max MP" && Math.Abs(d.Delta - 40f) < 0.01f);
            Assert.Contains(ringDiff, d => d.Label == "MP Cost" && d.Delta < 0f && d.IsImprovement);
        }

        [Fact]
        public void SkillBehaviorEngine_ClassifiesAll30SkillsAndElementalWeaknesses()
        {
            string skillsPath = Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                    "TempestOrigins", "Assets", "Resources", "Data", "skills.json"));
            var catalog = SkillCatalog.LoadFromFile(skillsPath);
            Assert.Equal(30, catalog.All.Count);

            foreach (var s in catalog.All)
            {
                var kind = SkillBehaviorEngine.Classify(s);
                Assert.True(Enum.IsDefined(typeof(SkillExecutionKind), kind));
            }

            Assert.Equal(SkillExecutionKind.SelfHeal, SkillBehaviorEngine.Classify(catalog.Get("regeneration")));
            Assert.Equal(SkillExecutionKind.PredatorDevour, SkillBehaviorEngine.Classify(catalog.Get("predator")));
            Assert.True(SkillBehaviorEngine.ElementalMultiplier("water_blade", "ifrit") > 1.3f);
            Assert.True(SkillBehaviorEngine.ElementalMultiplier("fire_bolt", "ifrit") < 0.8f);
            Assert.True(SkillBehaviorEngine.ElementalMultiplier("fire_bolt", "black_serpent") > 1.3f);
            Assert.True(SkillBehaviorEngine.ElementalMultiplier("lightning_arc", "orc_disaster") > 1.2f);
            Assert.Equal("soaked", SkillBehaviorEngine.StatusAppliedBy("water_blade"));
        }

        [Fact]
        public void CampaignState_AdvancesThroughChaptersToEpilogue()
        {
            Assert.Equal("c1", CampaignState.ResolveCurrentChapterId(false, false, false, 0));
            Assert.Equal("c2", CampaignState.ResolveCurrentChapterId(true, false, false, 0));
            Assert.Equal("c4", CampaignState.ResolveCurrentChapterId(true, false, false, 3));
            Assert.Equal("c7", CampaignState.ResolveCurrentChapterId(true, true, false, 5));
            Assert.Equal("epilogue", CampaignState.ResolveCurrentChapterId(true, true, true, 8));
            Assert.False(CampaignState.IsCampaignComplete(true, true, false));
            Assert.True(CampaignState.IsCampaignComplete(true, true, true));
        }

        [Fact]
        public void EndToEnd_CampaignLoopSaveAndCorruptBackupRecovery()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "tempest_e2e_" + Guid.NewGuid().ToString("N"));
            string savePath = Path.Combine(tempDir, "tempest_unity_save.json");
            try
            {
                var p = PlayerProgression.Initial();
                var bag = new Dictionary<string, int> { ["iron_shield"] = 1 };
                var stronghold = new StrongholdState();
                var places = EncounterCatalog.AllZoneIds.ToArray();

                // 1) Defeat foes, earn silver & level up
                var stats = PlayerProgression.ComputeStats(p, "slime");
                for (int i = 0; i < 4; i++)
                    PlayerProgression.CommitKill(p, bag, stats, i == 3 ? "boss" : "normal");
                Assert.True(p.Level >= 2);

                // 2) Build Tempest Forge & equip Iron Shield
                Assert.Equal(string.Empty, stronghold.Build("smithy", p));
                Assert.Equal(string.Empty, PlayerProgression.Equip(p, bag, "shield", "iron_shield"));
                var buffed = PlayerProgression.ComputeStats(p, "slime", stronghold.ToBuffs());
                Assert.True(buffed.BlockFraction >= 0.60f);
                Assert.True(buffed.Melee >= 7f);

                // 3) Save clean mid-campaign v2 snapshot
                p.Cargo = new Dictionary<string, int>(bag);
                var mid = new SaveEnvelope
                {
                    LastZoneId = "veldora_chamber",
                    BuiltBuildings = new List<string>(stronghold.Built),
                    CompletedQuests = new List<string> { "pawprints" },
                    VeldoraPactClaimed = true,
                    IfritDefeated = true,
                    KillsCount = 4,
                    KnownSkills = new List<string>(KnownSkills),
                    Progression = p.Clone()
                };
                Assert.Equal(string.Empty, SaveModel.SaveAtomic(savePath, mid, places));

                // 4) Advance to Epilogue & save again (creates .bak of mid-campaign save)
                mid.OrcDefeated = true;
                mid.LastZoneId = "serpent_pit";
                Assert.Equal(string.Empty, SaveModel.SaveAtomic(savePath, mid, places));
                Assert.True(CampaignState.IsCampaignComplete(mid.VeldoraPactClaimed, mid.IfritDefeated, mid.OrcDefeated));

                // 5) Simulate corrupt primary save -> recover cleanly from .bak
                File.WriteAllText(savePath, "{corrupted!!!");
                var recovered = SaveModel.LoadWithFallback(savePath, places);
                Assert.NotNull(recovered.Envelope);
                Assert.True(recovered.UsedBackup);
                Assert.Equal("veldora_chamber", recovered.Envelope.LastZoneId);
                Assert.Contains("smithy", recovered.Envelope.BuiltBuildings);
                Assert.Equal("iron_shield", recovered.Envelope.Progression.Equipped["shield"]);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }

        [Fact]
        public void StoryScript_FollowsCanonicalOrderAndAllPortraitsExist()
        {
            Assert.Equal(14, StoryScript.Beats.Count);
            Assert.Equal("prologue", StoryScript.Beats[0].ChapterId);
            Assert.Equal("c1", StoryScript.Beats[1].ChapterId);
            Assert.Equal("black_serpent", StoryScript.Beats[2].RequiredBossKey);
            Assert.True(StoryScript.Beats[3].GrantsVeldoraPact);
            Assert.Equal("ifrit", StoryScript.Beats[8].RequiredBossKey);
            Assert.True(StoryScript.Beats[9].UnlocksHumanForm);
            Assert.Equal("orc_disaster", StoryScript.Beats[12].RequiredBossKey);
            Assert.True(StoryScript.Beats[13].TriggersEpilogue);

            string portraitDir = Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                    "TempestOrigins", "Assets", "Resources", "AnimePortraits"));

            foreach (var beat in StoryScript.Beats)
            {
                Assert.NotEmpty(beat.Lines);
                Assert.Contains(EncounterCatalog.Zones, z => z.Id == beat.ZoneId);
                foreach (var line in beat.Lines)
                {
                    Assert.NotNull(AnimePortraitCatalog.ResolveInfo(line.PortraitKey));
                    Assert.True(File.Exists(Path.Combine(portraitDir, line.PortraitKey + ".png")),
                        $"Missing story portrait: {line.PortraitKey}");
                }
                if (beat.HasDecision)
                {
                    Assert.Equal(2, beat.Choices.Count);
                    Assert.Equal(2, beat.ChoiceReplies.Count);
                }
            }
        }

        [Fact]
        public void Chapter1Rooms_PlansMatchDimensionsMarkersAndSlimeGaps()
        {
            var expected = new (string Id, int W, int H, int Rows, int Cols)[]
            {
                ("cave_entry", 768, 512, 16, 24),
                ("cave_pool", 768, 512, 16, 24),
                ("cave_depths", 1024, 640, 20, 32),
                ("veldora_chamber", 640, 512, 16, 20),
                ("serpent_pit", 480, 288, 9, 15)
            };

            foreach (var spec in expected)
            {
                Assert.True(Chapter1Data.Rooms.ContainsKey(spec.Id));
                var room = Chapter1Data.Rooms[spec.Id];
                Assert.Equal(spec.W, room.PixelWidth);
                Assert.Equal(spec.H, room.PixelHeight);
                Assert.Equal(spec.Rows, room.Plan.Length);
                foreach (var row in room.Plan)
                    Assert.Equal(spec.Cols, row.Length);
                Assert.True(room.TryGetMarker('E', out _));

                // Wall tile (0,0) always blocked
                Assert.False(room.WalkableCell(0, 0, true));
                Assert.False(room.WalkableCell(0, 0, false));

                // Coordinate round-trip
                var u = room.ToUnity(176f, 272f);
                var back = room.FromUnity(u.Ux, u.Uy);
                Assert.Equal(176f, back.Px, 2);
                Assert.Equal(272f, back.Py, 2);
            }

            // Slime-only gap in cave_entry row 4 col 5 ('g') -> sub-cells x=10,11 y=8,9
            var entry = Chapter1Data.Rooms["cave_entry"];
            Assert.False(entry.WalkableCell(10, 8, true));
            Assert.True(entry.WalkableCell(11, 8, true));
            Assert.False(entry.WalkableCell(11, 8, false));

            // Veldora chamber echo stone moved to south bank (208, 304)
            Assert.True(Chapter1Data.Rooms["veldora_chamber"].TryGetMarker('*', out var echo));
            Assert.Equal(208f, echo.X, 1);
            Assert.Equal(304f, echo.Y, 1);
        }

        [Fact]
        public void Chapter1Progression_FollowsExactCanonGateOrder()
        {
            var flags = new HashSet<string>();
            var skills = new HashSet<string> { "water_blade" };

            Assert.Equal("herb", Chapter1Data.Requirement("cave_entry", flags, skills));
            flags.Add("herb");
            Assert.Equal("beetle", Chapter1Data.Requirement("cave_entry", flags, skills));
            skills.Add("body_slam");
            Assert.Equal("rubble", Chapter1Data.Requirement("cave_entry", flags, skills));
            flags.Add("rubble");
            Assert.Equal(string.Empty, Chapter1Data.Requirement("cave_entry", flags, skills));

            Assert.Equal("current", Chapter1Data.Requirement("cave_pool", flags, skills));
            flags.Add("current");
            Assert.Equal("spider", Chapter1Data.Requirement("cave_pool", flags, skills));
            skills.Add("sticky_thread");
            Assert.Equal(string.Empty, Chapter1Data.Requirement("cave_pool", flags, skills));

            Assert.Equal("keeper", Chapter1Data.Requirement("cave_depths", flags, skills));
            flags.Add("keeper");
            Assert.Equal("silk", Chapter1Data.Requirement("cave_depths", flags, skills));
            flags.Add("silk");
            Assert.Equal(string.Empty, Chapter1Data.Requirement("cave_depths", flags, skills));

            Assert.Equal("dragon", Chapter1Data.Requirement("veldora_chamber", flags, skills));
            flags.Add("pact");
            Assert.Equal(string.Empty, Chapter1Data.Requirement("veldora_chamber", flags, skills));

            var noPearl = Chapter1Data.BuildQuietAfterSeal(false);
            var withPearl = Chapter1Data.BuildQuietAfterSeal(true);
            Assert.Equal(noPearl.Length + 1, withPearl.Length);
            Assert.Contains(withPearl, l => l.Text.Contains("pearl starts to sing"));
        }

        [Fact]
        public void Chapter1SaveStore_AtomicRoundTripAndBackupRecovery()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "tempest_ch1_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string path = Path.Combine(tempDir, "chapter1_save.json");
            try
            {
                var save = new Chapter1SaveData
                {
                    RoomId = "cave_depths",
                    PrologueComplete = true,
                    PlaytimeSeconds = 420,
                    Flags = new List<string> { "awake", "herb", "rubble", "current", "keeper" },
                    Memories = new List<string> { "umbrella", "dinner" },
                    Echoes = new List<string> { "cave_entry", "cave_pool", "cave_depths" },
                    LearnedSkills = new List<string> { "water_blade", "body_slam", "sticky_thread" }
                };

                Assert.True(Chapter1SaveStore.SaveAtomic(path, save));
                // Second write populates .bak
                save.RoomId = "veldora_chamber";
                Assert.True(Chapter1SaveStore.SaveAtomic(path, save));
                Assert.True(File.Exists(path + ".bak"));

                // Corrupt main file -> falls back cleanly to .bak
                File.WriteAllText(path, "{ invalid json");
                var recovered = Chapter1SaveStore.LoadWithFallback(path);
                Assert.NotNull(recovered);
                Assert.Equal("cave_depths", recovered.RoomId);
                Assert.Contains("body_slam", recovered.LearnedSkills);
                Assert.Contains("umbrella", recovered.Memories);

                // Recap reflects memory & bond
                var recap = Chapter1Data.BuildRecapLines(recovered);
                Assert.Contains("noodle shop", recap[0].Text);
                Assert.Contains("travelling companions", recap[1].Text);
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }

        [Fact]
        public void Chapter1Assets_AllTerrainSpritesAndPortraitsExist()
        {
            string resDir = Path.GetFullPath(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..",
                    "TempestOrigins", "Assets", "Resources"));

            foreach (var roomId in Chapter1Data.Rooms.Keys)
            {
                Assert.True(File.Exists(Path.Combine(resDir, "Environments", roomId + ".png")),
                    $"Missing Chapter 1 environment: {roomId}.png");
            }

            foreach (var sprite in new[] { "rimuru_slime", "amber_beetle", "cave_spider", "black_serpent", "veldora_dragon" })
            {
                Assert.True(File.Exists(Path.Combine(resDir, "Sprites", sprite + ".png")),
                    $"Missing Chapter 1 sprite: {sprite}.png");
                Assert.True(File.Exists(Path.Combine(resDir, "Sprites", sprite + "_n.png")),
                    $"Missing Chapter 1 normal map: {sprite}_n.png");
            }

            foreach (var portrait in new[] { "rimuru_slime", "great_sage", "veldora" })
            {
                Assert.True(File.Exists(Path.Combine(resDir, "AnimePortraits", portrait + ".png")),
                    $"Missing Chapter 1 portrait: {portrait}.png");
            }
        }
    }
}
