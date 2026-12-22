using System;
using System.Collections.Generic;
using TempestOrigins.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Full Cave-parity Chapter 2 (Act 02: Village of the Weak) HD-2D runtime:
    /// - Real RoomCollision sliding obstacles (creek/bridge/huts/campfire/forest walls)
    /// - Flickering URP Light2D lanterns, campfire, moonlit rune circle, & Echo crystals
    /// - Full Action-RPG Combat matching Cave: WASD move, Space dodge (i-frames),
    ///   Shift parry/riposte, J slash combo, K charge heavy slam, [1] Water Blade bolt,
    ///   [2] Body Slam AoE, [3] Sticky Thread web trap, [P] Predator devour!
    /// - Juice: hitstop, camera shake, floating damage/PARRY/DODGE/DEVOUR numbers,
    ///   enemy HP bars & orange->red parry telegraph rings, knockback & stun.
    /// - Real PlayerProgression.ComputeStats, Shrine + Constellation [T], & replay-safe saves.
    /// </summary>
    public sealed class Chapter2GameController : MonoBehaviour
    {
        private static string ResumeRoomId = "jura_path";
        private static bool ReturningFromBoss;

        private Chapter2Room room;
        private IReadOnlyList<AabbObstacle> obstacles = Array.Empty<AabbObstacle>();
        private SaveV3Envelope save;
        private DerivedStats stats;
        private GameSettingsData settings;
        private readonly HashSet<string> flags = new HashSet<string>();
        private readonly HashSet<string> visited = new HashSet<string> { "jura_path" };

        private readonly List<FieldEnemyActor> foes = new List<FieldEnemyActor>();
        private readonly List<FieldProjectile> bolts = new List<FieldProjectile>();
        private readonly List<FieldTrap> traps = new List<FieldTrap>();
        private readonly List<FieldEchoPickup> echoes = new List<FieldEchoPickup>();

        // Player state
        private Vector2 playerPx = new Vector2(96f, 256f);
        private Vector2 facing = Vector2.right;
        private float hp, hpLag, mp, sta;
        private float atkCd, slamCd, waterCd, threadCd, invulnCd, stepCd;
        private float dodgeTimer, dodgeCd;
        private Vector2 dodgeDir;
        private float parryTimer, parryCd;
        private bool charging;
        private float chargeTime;
        private float hitstop, shakeTime, shakeMag, bannerTimer;
        private string bannerText = "";
        private int comboStep;
        private bool ambushSpawned;

        // Scene objects
        private Camera cam;
        private GameObject worldRoot, heroGo;
        private SpriteRenderer heroSr;
        private Hd2dSpriteAnimator heroAnim;
        private Light2D heroLight;
        private ProceduralSfx sfx;
        private ParticleBurstSystem particles;
        private VolumeProfile bloomProfile;
        private FieldHudUI hud;
        private ShrineOverlayUI shrine;
        private ConstellationOverlayUI constellation;
        private DialogueGraph graph;
        private DialogueSession session;
        private DialogueStageUI stageUi;
        private bool inDialogue, closingAfterBoss;

        private void Awake()
        {
            var kernel = GameKernel.Instance;
            save = kernel?.Active ?? SeasonSaves.New(1, "Normal");
            settings = kernel?.Settings ?? new GameSettingsData();
            foreach (var f in save.StoryFlags) flags.Add(f);
            RefreshStats(fullHeal: true);

            cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Ch2 Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                cam = cg.GetComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5.0f;
            cam.backgroundColor = new Color(0.04f, 0.08f, 0.06f, 1f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var gLight = FindAnyObjectByType<Light2D>();
            if (gLight == null)
            {
                var lg = new GameObject("Global Light 2D");
                gLight = lg.AddComponent<Light2D>();
                gLight.lightType = Light2D.LightType.Global;
            }
            gLight.color = new Color(0.84f, 0.88f, 0.82f, 1f);
            gLight.intensity = 0.62f;

            var vol = gameObject.AddComponent<Volume>();
            bloomProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = bloomProfile.Add<Bloom>(true);
            bloom.threshold.value = 0.90f;
            bloom.intensity.value = 0.44f;
            bloom.scatter.value = 0.58f;
            vol.sharedProfile = bloomProfile;
            vol.isGlobal = true;

            sfx = gameObject.AddComponent<ProceduralSfx>();
            if (kernel != null) sfx.ApplySettings(settings);
            sfx.SetZoneMusic("goblin_village");
            particles = gameObject.AddComponent<ParticleBurstSystem>();

            var dAsset = Resources.Load<TextAsset>("Data/dialogues/c2");
            if (dAsset != null) graph = DialogueGraph.Load(dAsset.text, "c2");
            session = new DialogueSession(new HashSet<string>(save.ReadDialogue));
            stageUi = new DialogueStageUI(transform, session, settings, sfx);

            hud = new FieldHudUI(
                transform, sfx,
                TryPredator,
                OpenShrine,
                () => ShowBanner("Open Settings from Main Menu.", 1.8f),
                () => sfx.ToggleMute(),
                ReturnMenu,
                CastHotbarSkill);
            shrine = new ShrineOverlayUI(transform, sfx);
            if (kernel?.Tree != null)
            {
                constellation = new ConstellationOverlayUI(transform, kernel.Tree, sfx, (ok, msg) =>
                {
                    if (ok && kernel.Active != null)
                    {
                        save = kernel.Active;
                        RefreshStats(fullHeal: false);
                    }
                    if (!string.IsNullOrEmpty(msg)) ShowBanner(msg, 2.2f);
                });
            }

            if (ReturningFromBoss && BossLaunchContext.VictoryAchieved && BossLaunchContext.CompletedBossId == "direwolf_alpha")
            {
                ReturningFromBoss = false;
                flags.Add("c2_ranga_named");
                SeasonCampaignCatalog.ApplyActCompletion(save, SeasonCampaignCatalog.Get(2));
                Persist();
                RefreshStats(fullHeal: true);
                EnterRoom("wolf_glade");
                StartDialogue("c2_close", true);
                return;
            }
            ReturningFromBoss = false;
            EnterRoom(string.IsNullOrEmpty(ResumeRoomId) ? "jura_path" : ResumeRoomId);
            if (room.Id == "jura_path" && flags.Add("c2_intro_seen"))
            {
                save.StoryFlags.Add("c2_intro_seen");
                StartDialogue("c2_open", false);
            }
        }

        private void RefreshStats(bool fullHeal)
        {
            stats = PlayerProgression.ComputeStats(save.Progression);
            if (fullHeal || hp <= 0f)
            {
                hp = hpLag = stats.MaxHp;
                mp = stats.MaxMp;
                sta = stats.MaxStamina;
            }
            else
            {
                hp = Mathf.Min(hp, stats.MaxHp);
                hpLag = Mathf.Min(hpLag, stats.MaxHp);
                mp = Mathf.Min(mp, stats.MaxMp);
                sta = Mathf.Min(sta, stats.MaxStamina);
            }
        }

        private void Persist()
        {
            foreach (var f in flags) save.StoryFlags.Add(f);
            if (GameKernel.Instance != null && GameKernel.Instance.Active != null)
                GameKernel.Instance.ApplyTraining(save);
        }

        private void EnterRoom(string id)
        {
            if (!Chapter2Data.Rooms.TryGetValue(id, out var next)) next = Chapter2Data.Rooms["jura_path"];
            room = next;
            obstacles = Chapter2Data.Obstacles(id);
            ResumeRoomId = id;
            visited.Add(id);
            ambushSpawned = false;

            foes.Clear();
            bolts.Clear();
            traps.Clear();
            echoes.Clear();
            if (worldRoot != null) Destroy(worldRoot);
            worldRoot = new GameObject("Ch2_" + id);

            // Ambient tint per room (bright forest trail -> warm village -> cool moonlit glade)
            var gLight = FindAnyObjectByType<Light2D>();
            if (gLight != null && gLight.lightType == Light2D.LightType.Global)
            {
                if (id == "wolf_glade") { gLight.color = new Color(0.58f, 0.72f, 0.94f, 1f); gLight.intensity = 0.56f; }
                else if (id == "goblin_village") { gLight.color = new Color(0.92f, 0.88f, 0.78f, 1f); gLight.intensity = 0.66f; }
                else { gLight.color = new Color(0.84f, 0.92f, 0.82f, 1f); gLight.intensity = 0.64f; }
            }
            sfx.SetZoneMusic(id == "wolf_glade" ? (flags.Contains("c2_ranga_named") ? "goblin_village" : "boss") : "goblin_village");

            var bgTex = Resources.Load<Texture2D>("Environments/" + room.Backdrop);
            if (bgTex != null)
            {
                bgTex.filterMode = FilterMode.Point;
                var bg = new GameObject("Terrain");
                bg.transform.SetParent(worldRoot.transform, false);
                bg.transform.position = new Vector3(room.PixelWidth / 64f, room.PixelHeight / 64f, 0f);
                var sr = bg.AddComponent<SpriteRenderer>();
                sr.sprite = Sprite.Create(bgTex, new Rect(0, 0, bgTex.width, bgTex.height), new Vector2(0.5f, 0.5f), 32f);
                sr.sortingOrder = -100;
            }

            // Flickering URP Light2D lanterns, campfire, & moonlit rune glow!
            FieldStageHelpers.SpawnRoomLights(worldRoot.transform, room, Chapter2Data.Lights(id));

            // Echo memory crystals (grants XP + coins + Echo count)
            foreach (var echo in Chapter2Data.Echoes(id))
            {
                if (!save.CollectedEchoes.Contains(echo.Id))
                    echoes.Add(FieldStageHelpers.SpawnEcho(worldRoot.transform, room, echo));
            }

            // Hero
            playerPx = FieldStageHelpers.ResolveMove(room, new Vector2(room.EntryPx.X, room.EntryPx.Y), 13f, obstacles);
            heroGo = new GameObject("Rimuru");
            heroGo.transform.SetParent(worldRoot.transform, false);
            heroAnim = heroGo.AddComponent<Hd2dSpriteAnimator>();
            heroAnim.Initialize("rimuru_slime", 48, 40, new Dictionary<string, (int, int, float)>
            {
                ["idle"] = (0, 4, 8f), ["hop"] = (1, 6, 10f), ["attack"] = (2, 4, 14f)
            }, 34f);
            heroSr = heroGo.GetComponent<SpriteRenderer>();
            heroAnim.SetSortingOrder(WorldPropFactory.YSort(playerPx.y));
            WorldPropFactory.AttachShadow(heroGo.transform, 1.08f, -0.34f);

            var hl = new GameObject("HeroLight");
            hl.transform.SetParent(heroGo.transform, false);
            heroLight = hl.AddComponent<Light2D>();
            heroLight.lightType = Light2D.LightType.Point;
            heroLight.color = new Color(0.52f, 0.88f, 1f);
            heroLight.intensity = 0.68f;
            heroLight.pointLightOuterRadius = 3.4f;

            // Room-specific NPCs & props
            if (id == "goblin_village")
            {
                SpawnNpc("Rigurd", "rigurd", 64, 64, Chapter2Data.RigurdPx.X, Chapter2Data.RigurdPx.Y);
                SpawnNpc("Gobta", "gobta", 64, 64, Chapter2Data.GobtaPx.X, Chapter2Data.GobtaPx.Y);
                var bu = room.ToUnity(Chapter2Data.BarricadePx.X, Chapter2Data.BarricadePx.Y);
                WorldPropFactory.SpawnBarricade(worldRoot.transform, bu.Ux, bu.Uy, Chapter2Data.BarricadePx.Y, flags.Contains("c2_barricade"));
            }
            else if (id == "wolf_glade")
            {
                string sp = flags.Contains("c2_ranga_named") ? "ranga" : "direwolf";
                SpawnNpc("DirewolfAlpha", sp, 80, 64, Chapter2Data.AlphaSpotPx.X, Chapter2Data.AlphaSpotPx.Y);
                var au = room.ToUnity(Chapter2Data.AlphaSpotPx.X, Chapter2Data.AlphaSpotPx.Y);
                WorldPropFactory.SpawnBossSeal(worldRoot.transform, "AlphaSeal", au.Ux, au.Uy,
                    flags.Contains("c2_ranga_named") ? new Color(0.45f, 0.95f, 1f) : new Color(0.68f, 0.45f, 1f));
            }

            // Spawn room enemies (with full Cave-parity AI, telegraphs, HP bars!)
            SpawnPendingEnemies();

            if (room.EastExitPx.X > 0f) { var eu = room.ToUnity(room.EastExitPx.X, room.EastExitPx.Y); WorldPropFactory.SpawnExit(worldRoot.transform, "EastExit", true, eu.Ux, eu.Uy, room.EastExitPx.Y); }
            if (room.WestExitPx.X > 0f) { var wu = room.ToUnity(room.WestExitPx.X, room.WestExitPx.Y); WorldPropFactory.SpawnExit(worldRoot.transform, "WestExit", false, wu.Ux, wu.Uy, room.WestExitPx.Y); }
            { var su = room.ToUnity(room.ShrinePx.X, room.ShrinePx.Y); WorldPropFactory.SpawnShrine(worldRoot.transform, su.Ux, su.Uy, room.ShrinePx.Y); }

            SyncHero(snapCam: true);
            ShowBanner(room.DisplayName, 2.4f);
        }

        private void SpawnPendingEnemies()
        {
            var list = Chapter2Data.Enemies(room.Id, flags);
            foreach (var sp in list)
                foes.Add(FieldStageHelpers.SpawnEnemy(worldRoot.transform, room, sp));
            if (room.Id == "goblin_village" && list.Count > 0) ambushSpawned = true;
        }

        private void SpawnNpc(string name, string sheet, int fw, int fh, float px, float py)
        {
            var u = room.ToUnity(px, py);
            var go = new GameObject(name);
            go.transform.SetParent(worldRoot.transform, false);
            go.transform.position = new Vector3(u.Ux, u.Uy, 0f);
            var anim = go.AddComponent<Hd2dSpriteAnimator>();
            anim.Initialize(sheet, fw, fh, new Dictionary<string, (int, int, float)> { ["idle"] = (0, 4, 6f) }, 42f);
            anim.SetSortingOrder(WorldPropFactory.YSort(py));
            WorldPropFactory.AttachShadow(go.transform, 1.12f, -0.42f);
        }

        private void StartDialogue(string convId, bool closing)
        {
            if (graph == null) return;
            var conv = graph.Get(convId);
            if (conv == null) return;
            inDialogue = true;
            closingAfterBoss = closing;
            hud.SetVisible(false);
            session.Begin(conv);
            stageUi.Open("ACT 02   ·   VILLAGE OF THE WEAK", false, room.Id, false);
        }

        private void Update()
        {
            float rawDt = Mathf.Min(Time.deltaTime, 0.05f);
            if (bannerTimer > 0f) bannerTimer -= rawDt;

            // Ambient forest fireflies / village campfire embers
            if (room != null && UnityEngine.Random.value < rawDt * 6f)
            {
                if (room.Id == "goblin_village")
                {
                    var cu = room.ToUnity(384f, 268f);
                    particles.EmitUpwardEmbers(new Vector3(cu.Ux, cu.Uy, 0f), new Color(1f, 0.58f, 0.22f), 1, 0.45f);
                }
                else
                {
                    Color ff = room.Id == "wolf_glade" ? new Color(0.55f, 0.85f, 1f) : new Color(0.85f, 1f, 0.62f);
                    particles.EmitUpwardEmbers(new Vector3(UnityEngine.Random.Range(2f, 22f), UnityEngine.Random.Range(2f, 12f), 0f), ff, 1, 0.25f);
                }
            }

            if (constellation != null && constellation.IsOpen) { hud.SetVisible(false); constellation.Tick(); return; }
            if (shrine != null && shrine.IsOpen)
            {
                hud.SetVisible(false);
                if (Pressed(Key.T)) shrine.OpenTree();
                else if (Pressed(Key.Escape) || Pressed(Key.Tab)) shrine.Close();
                return;
            }
            if (inDialogue)
            {
                stageUi.Step(rawDt);
                if (session.Finished)
                {
                    stageUi.Close();
                    inDialogue = false;
                    if (closingAfterBoss)
                    {
                        closingAfterBoss = false;
                        ShowBanner("Chapter 2 Complete! Opening Chapter 3: Dwargon...", 2.6f);
                        if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter3");
                        else SceneManager.LoadScene("Chapter3");
                        return;
                    }
                    // After talking to Rigurd, launch the Direwolf raid on the east barricade!
                    if (room.Id == "goblin_village" && flags.Contains("c2_rigurd") && !flags.Contains("c2_ambush") && !ambushSpawned)
                    {
                        SpawnPendingEnemies();
                        sfx.Play("hurt");
                        AddShake(0.18f, 0.14f);
                        ShowBanner("AMBUSH! Direwolf raiders breach the east barricade!", 2.8f);
                    }
                }
                return;
            }

            if (Pressed(Key.Tab)) { OpenShrine(); return; }
            if (Pressed(Key.Escape)) { ReturnMenu(); return; }
            if (Pressed(Key.M)) sfx.ToggleMute();

            // Hitstop freeze for tactile combat impact
            if (hitstop > 0f)
            {
                hitstop -= rawDt;
                SyncHero(snapCam: false);
                return;
            }

            float dt = rawDt;
            TickCooldowns(dt);
            HandlePlayerActions(dt);
            UpdateBolts(dt);
            UpdateTraps(dt);
            UpdateEnemies(dt);
            UpdateEchoes(dt);
            SyncHero(snapCam: false);
            UpdateHud();
        }

        private void TickCooldowns(float dt)
        {
            if (atkCd > 0f) atkCd -= dt;
            if (slamCd > 0f) slamCd -= dt;
            if (waterCd > 0f) waterCd -= dt;
            if (threadCd > 0f) threadCd -= dt;
            if (invulnCd > 0f) invulnCd -= dt;
            if (dodgeCd > 0f) dodgeCd -= dt;
            if (parryCd > 0f) parryCd -= dt;
            if (dodgeTimer > 0f) dodgeTimer -= dt;
            if (parryTimer > 0f) parryTimer -= dt;
            if (shakeTime > 0f) shakeTime -= dt;

            hpLag = Mathf.MoveTowards(hpLag, hp, dt * 42f);
            mp = Mathf.Min(stats.MaxMp, mp + (1.8f + stats.MpRegen) * dt);
            sta = Mathf.Min(stats.MaxStamina, sta + (22f + stats.StaminaRegen) * dt);
        }

        private void HandlePlayerActions(float dt)
        {
            Vector2 move = Vector2.zero;
            if (Held(Key.W) || Held(Key.UpArrow)) move.y -= 1f;
            if (Held(Key.S) || Held(Key.DownArrow)) move.y += 1f;
            if (Held(Key.A) || Held(Key.LeftArrow)) move.x -= 1f;
            if (Held(Key.D) || Held(Key.RightArrow)) move.x += 1f;
            if (move.sqrMagnitude > 0.01f) { move.Normalize(); facing = move; }

            // Dodge roll (Space) — i-frames + speed burst + cyan trail!
            if (Pressed(Key.Space) && dodgeCd <= 0f && sta >= 18f)
            {
                sta -= 18f;
                dodgeTimer = 0.22f;
                dodgeCd = 0.42f;
                invulnCd = Mathf.Max(invulnCd, 0.26f);
                dodgeDir = facing;
                sfx.Play("dodge");
                var u = room.ToUnity(playerPx.x, playerPx.y);
                particles.EmitBurst(new Vector3(u.Ux, u.Uy, 0f), new Color(0.45f, 0.90f, 1f), 7, 1.0f, 2.8f, 0.24f, 0f, 0.4f);
            }

            // Parry / Guard stance (Left Shift)
            if (Pressed(Key.LeftShift) && parryCd <= 0f)
            {
                parryTimer = 0.30f + stats.ParryWindow;
                parryCd = 0.48f;
                sfx.Play("ui_click");
                var u = room.ToUnity(playerPx.x, playerPx.y);
                TransientSpriteFX.Spawn("boss_seal", new Vector3(u.Ux, u.Uy, 0f), 0f, new Color(1f, 0.85f, 0.40f, 0.8f), 0.28f, 0.55f, 1.8f, 300);
            }

            // Movement with real RoomCollision sliding
            if (dodgeTimer > 0f)
            {
                playerPx = FieldStageHelpers.ResolveMove(room, playerPx + dodgeDir * (290f * stats.DashScale) * dt, 13f, obstacles);
                heroSr.color = new Color(0.65f, 0.95f, 1f, 0.65f);
            }
            else
            {
                heroSr.color = parryTimer > 0f ? new Color(1f, 0.92f, 0.55f, 1f) : (invulnCd > 0f && Mathf.FloorToInt(Time.time * 18f) % 2 == 0 ? new Color(1f, 0.55f, 0.55f, 0.78f) : Color.white);
                if (move.sqrMagnitude > 0.01f && !charging)
                {
                    float spd = 122f * stats.Speed;
                    playerPx = FieldStageHelpers.ResolveMove(room, playerPx + move * spd * dt, 13f, obstacles);
                    heroAnim.Play("hop", true);
                    heroAnim.SetFlipX(move.x < -0.05f);
                    stepCd -= dt;
                    if (stepCd <= 0f) { stepCd = 0.27f; sfx.Play("step_grass", 0.08f); }
                }
                else heroAnim.Play("idle", true);
            }

            // Hold/Release Charge Heavy Slam (K)
            if (Held(Key.K))
            {
                charging = true;
                chargeTime = Mathf.Min(1.2f, chargeTime + dt);
                heroSr.color = Color.Lerp(Color.white, new Color(0.55f, 0.92f, 1f), chargeTime);
            }
            else if (charging)
            {
                charging = false;
                if (chargeTime >= 0.45f) DoHeavySlam(chargeTime);
                chargeTime = 0f;
            }

            if (Pressed(Key.J) && atkCd <= 0f) DoSlashCombo();
            if (Pressed(Key.Digit1)) CastHotbarSkill("water_blade");
            if (Pressed(Key.Digit2)) CastHotbarSkill("body_slam");
            if (Pressed(Key.Digit3)) CastHotbarSkill("sticky_thread");
            if (Pressed(Key.P)) TryPredator();
            if (Pressed(Key.E) || Pressed(Key.Enter)) Interact();
        }

        private void DoSlashCombo()
        {
            atkCd = 0.24f;
            comboStep = (comboStep + 1) % 3;
            float dmg = (18f + stats.Melee) * (comboStep == 2 ? 1.35f : 1.0f);
            heroAnim.Play("attack", false);
            sfx.Play("slash");

            Vector2 hitCenter = playerPx + facing * 28f;
            var u = room.ToUnity(hitCenter.x, hitCenter.y);
            float ang = Mathf.Atan2(-facing.y, facing.x) * Mathf.Rad2Deg;
            TransientSpriteFX.Spawn("slash_arc", new Vector3(u.Ux, u.Uy, 0f), ang,
                comboStep == 2 ? new Color(1f, 0.85f, 0.42f, 0.95f) : new Color(0.45f, 0.92f, 1f, 0.9f), 0.16f, comboStep == 2 ? 1.35f : 1.05f, 1.5f);

            foreach (var f in foes)
            {
                if (!f.Dead && Vector2.Distance(hitCenter, f.PosPx) <= 46f)
                    DamageFoe(f, dmg, comboStep == 2 ? "CRIT!" : "", hitstopSec: comboStep == 2 ? 0.05f : 0.025f, knock: 165f);
            }
        }

        private void DoHeavySlam(float held)
        {
            float dmg = (28f + stats.Melee * 1.4f) * (1f + held * 0.45f);
            sfx.Play("hit");
            AddShake(0.16f, 0.14f);
            var u = room.ToUnity(playerPx.x, playerPx.y);
            TransientSpriteFX.Spawn("boss_seal", new Vector3(u.Ux, u.Uy, 0f), 0f, new Color(0.48f, 0.90f, 1f, 0.9f), 0.30f, 0.8f, 3.2f);
            particles.EmitBurst(new Vector3(u.Ux, u.Uy, 0f), new Color(0.55f, 0.92f, 1f), 14, 1.8f, 4.2f, 0.34f, 0f, 0.5f);
            foreach (var f in foes)
            {
                if (!f.Dead && Vector2.Distance(playerPx, f.PosPx) <= 82f)
                {
                    f.StunTimer = Mathf.Max(f.StunTimer, 0.85f);
                    DamageFoe(f, dmg, "HEAVY!", 0.06f, 220f);
                }
            }
        }

        private void CastHotbarSkill(string id)
        {
            if (id == "water_blade")
            {
                if (waterCd > 0f || mp < 4f) return;
                mp -= 4f;
                waterCd = 0.55f;
                sfx.Play("cast");
                float dmg = (24f + stats.Magic) * stats.ManaBoost;
                bolts.Add(FieldStageHelpers.SpawnBolt(worldRoot.transform, room, playerPx + facing * 18f, facing, 265f, dmg));
            }
            else if (id == "body_slam")
            {
                if (slamCd > 0f) return;
                slamCd = 1.6f;
                playerPx = FieldStageHelpers.ResolveMove(room, playerPx + facing * 42f, 13f, obstacles);
                DoHeavySlam(0.4f);
            }
            else if (id == "sticky_thread")
            {
                if (threadCd > 0f || mp < 6f) return;
                mp -= 6f;
                threadCd = 2.4f;
                sfx.Play("cast");
                traps.Add(FieldStageHelpers.SpawnWebTrap(worldRoot.transform, room, playerPx + facing * 46f));
                FloatingTextFX.Spawn(heroGo.transform.position, "WEB!", new Color(0.88f, 0.92f, 1f), 3.8f);
            }
        }

        private void TryPredator()
        {
            float thresh = GameKernel.Instance?.Active != null ? SkillTraining.DevourThreshold(GameKernel.Instance.Active) : 0.35f;
            foreach (var f in foes)
            {
                if (f.CanPredator(thresh) && Vector2.Distance(playerPx, f.PosPx) <= 84f)
                {
                    var u = room.ToUnity(f.PosPx.x, f.PosPx.y);
                    particles.EmitBurst(new Vector3(u.Ux, u.Uy, 0f), new Color(0.68f, 0.38f, 1f), 20, 1.4f, 4.4f, 0.42f, 0f, 0.6f);
                    FloatingTextFX.Spawn(new Vector3(u.Ux, u.Uy, 0f), "DEVOUR!", new Color(0.82f, 0.56f, 1f), 5.6f);
                    sfx.Play("levelup");
                    hitstop = 0.08f;
                    AddShake(0.20f, 0.16f);
                    hp = Mathf.Min(stats.MaxHp, hp + 22f);
                    mp = Mathf.Min(stats.MaxMp, mp + 14f);
                    KillFoe(f, bonusCoins: 12);
                    return;
                }
            }
            ShowBanner("Weaken a wolf below 35% HP to Devour [P]!", 1.8f);
        }

        private void DamageFoe(FieldEnemyActor f, float dmg, string tag, float hitstopSec, float knock)
        {
            f.Hp -= dmg;
            f.HitFlash = 0.14f;
            Vector2 away = (f.PosPx - playerPx);
            if (away.sqrMagnitude < 0.01f) away = facing;
            f.KnockVel = away.normalized * knock;
            sfx.Play("hit");
            if (hitstopSec > 0f) hitstop = Mathf.Max(hitstop, hitstopSec);
            AddShake(0.08f, 0.06f);

            var u = room.ToUnity(f.PosPx.x, f.PosPx.y);
            string txt = string.IsNullOrEmpty(tag) ? $"-{Mathf.RoundToInt(dmg)}" : $"{tag} -{Mathf.RoundToInt(dmg)}";
            Color col = tag == "CRIT!" || tag == "HEAVY!" ? new Color(1f, 0.85f, 0.38f) : Color.white;
            FloatingTextFX.Spawn(new Vector3(u.Ux, u.Uy, 0f), txt, col, tag != "" ? 4.8f : 4.1f);
            particles.EmitBurst(new Vector3(u.Ux, u.Uy, 0f), new Color(1f, 0.88f, 0.55f), 6, 1.0f, 2.8f, 0.22f, 0f, 0.4f);

            if (f.Hp <= 0f) KillFoe(f, 0);
        }

        private void KillFoe(FieldEnemyActor f, int bonusCoins)
        {
            f.Dead = true;
            f.Hp = 0f;
            f.Go.SetActive(false);
            var u = room.ToUnity(f.PosPx.x, f.PosPx.y);
            particles.EmitBurst(new Vector3(u.Ux, u.Uy, 0f), new Color(0.55f, 0.90f, 1f), 12, 1.2f, 3.6f, 0.35f, 0f, 0.5f);

            save.KillsCount++;
            save.Progression.Coins += f.Spec.CoinReward + bonusCoins;
            int prevLv = save.Progression.Level;
            PlayerProgression.GainXp(save.Progression, f.Spec.XpReward);
            if (save.Progression.Level > prevLv)
            {
                RefreshStats(fullHeal: true);
                sfx.Play("levelup");
                FloatingTextFX.Spawn(heroGo.transform.position, $"LEVEL {save.Progression.Level}!", new Color(1f, 0.86f, 0.35f), 5.6f);
                ShowBanner($"Level {save.Progression.Level}! +3 Stat Pts & +1 SP (Tab Shrine)", 3.0f);
            }
            Persist();

            int alive = 0;
            foreach (var x in foes) if (!x.Dead) alive++;
            if (alive == 0)
            {
                if (room.Id == "jura_path" && flags.Add("c2_scouts"))
                {
                    sfx.Play("levelup");
                    ShowBanner("Trail cleared! Cross the bridge east to Goblin Village.", 2.8f);
                    Persist();
                }
                else if (room.Id == "goblin_village" && ambushSpawned && flags.Add("c2_ambush"))
                {
                    sfx.Play("levelup");
                    ShowBanner("Raiders repelled! Reinforce the east barricade [E].", 2.8f);
                    Persist();
                }
            }
        }

        private void UpdateBolts(float dt)
        {
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var b = bolts[i];
                b.Life -= dt;
                b.PosPx += b.Dir * b.Speed * dt;
                bool hit = false;
                foreach (var f in foes)
                {
                    if (!f.Dead && Vector2.Distance(b.PosPx, f.PosPx) <= 30f)
                    {
                        DamageFoe(f, b.Damage, "WATER", 0.03f, 120f);
                        hit = true;
                        break;
                    }
                }
                var bu = room.ToUnity(b.PosPx.x, b.PosPx.y);
                b.Go.transform.position = new Vector3(bu.Ux, bu.Uy, 0f);
                if (hit || b.Life <= 0f || !room.WalkablePixel(b.PosPx.x, b.PosPx.y, 18f))
                {
                    Destroy(b.Go);
                    bolts.RemoveAt(i);
                }
            }
        }

        private void UpdateTraps(float dt)
        {
            for (int i = traps.Count - 1; i >= 0; i--)
            {
                var t = traps[i];
                t.Life -= dt;
                foreach (var f in foes)
                {
                    if (!f.Dead && Vector2.Distance(t.PosPx, f.PosPx) <= t.Radius)
                        f.WebTimer = Mathf.Max(f.WebTimer, 0.35f);
                }
                if (t.Life <= 0f) { Destroy(t.Go); traps.RemoveAt(i); }
            }
        }

        private void UpdateEnemies(float dt)
        {
            float devourThresh = GameKernel.Instance?.Active != null ? SkillTraining.DevourThreshold(GameKernel.Instance.Active) : 0.35f;
            foreach (var f in foes)
            {
                if (f.Dead) continue;
                if (f.HitFlash > 0f) f.HitFlash -= dt;
                if (f.WebTimer > 0f) f.WebTimer -= dt;
                if (f.StunTimer > 0f) f.StunTimer -= dt;

                // Update visual tint (hit flash > devour-ready purple > webbed grey > normal)
                if (f.HitFlash > 0f) f.Sr.color = new Color(1f, 0.45f, 0.45f);
                else if (f.CanPredator(devourThresh)) f.Sr.color = new Color(0.86f, 0.56f, 1f);
                else if (f.WebTimer > 0f) f.Sr.color = new Color(0.75f, 0.85f, 0.92f);
                else f.Sr.color = f.Spec.PackAlpha ? new Color(0.88f, 0.85f, 1f) : Color.white;

                // Overhead HP bar fill
                if (f.HpBarFill != null)
                {
                    float r = Mathf.Clamp01(f.Hp / f.Spec.MaxHp);
                    f.HpBarFill.transform.localScale = new Vector3(1.04f * r, 0.09f, 1f);
                    f.HpBarFill.color = f.CanPredator(devourThresh) ? new Color(0.78f, 0.42f, 1f) : new Color(0.95f, 0.28f, 0.34f);
                }

                // Knockback slide
                if (f.KnockVel.sqrMagnitude > 4f)
                {
                    f.PosPx = FieldStageHelpers.ResolveMove(room, f.PosPx + f.KnockVel * dt, 15f, obstacles);
                    f.KnockVel *= 0.82f;
                }

                Vector2 toP = playerPx - f.PosPx;
                float dist = toP.magnitude;

                if (f.StunTimer <= 0f)
                {
                    if (f.Telegraphing)
                    {
                        f.TelegraphTimer -= dt;
                        if (f.TelegraphRing != null)
                        {
                            f.TelegraphRing.gameObject.SetActive(true);
                            bool urgent = f.TelegraphTimer < 0.22f;
                            f.TelegraphRing.color = urgent ? new Color(1f, 0.22f, 0.22f, 0.95f) : new Color(1f, 0.68f, 0.20f, 0.82f);
                            float s = Mathf.Lerp(0.8f, 1.55f, Mathf.Clamp01(f.TelegraphTimer / 0.55f));
                            f.TelegraphRing.transform.localScale = new Vector3(s, s, 1f);
                        }
                        if (f.TelegraphTimer <= 0f)
                        {
                            f.Telegraphing = false;
                            if (f.TelegraphRing != null) f.TelegraphRing.gameObject.SetActive(false);
                            f.AtkCd = 1.6f;
                            f.KnockVel = toP.normalized * 140f;
                            if (dist <= 58f) ResolvePlayerHit(f, f.Spec.Damage);
                        }
                    }
                    else
                    {
                        if (f.TelegraphRing != null && f.TelegraphRing.gameObject.activeSelf) f.TelegraphRing.gameObject.SetActive(false);
                        f.AtkCd -= dt;
                        if (dist < 245f && dist > 42f)
                        {
                            float spd = f.Spec.Speed * (f.WebTimer > 0f ? 0.35f : 1f);
                            f.PosPx = FieldStageHelpers.ResolveMove(room, f.PosPx + toP.normalized * spd * dt, 15f, obstacles);
                            f.Anim.Play("run", true);
                            f.Anim.SetFlipX(toP.x < 0f);
                        }
                        else
                        {
                            f.Anim.Play("idle", true);
                            if (dist <= 54f && f.AtkCd <= 0f)
                            {
                                f.Telegraphing = true;
                                f.TelegraphTimer = 0.55f;
                            }
                        }
                    }
                }

                var fu = room.ToUnity(f.PosPx.x, f.PosPx.y);
                f.Go.transform.position = new Vector3(fu.Ux, fu.Uy, 0f);
                f.Anim.SetSortingOrder(WorldPropFactory.YSort(f.PosPx.y));
            }
        }

        private void ResolvePlayerHit(FieldEnemyActor attacker, float rawDmg)
        {
            // Active Parry check (Shift!)
            if (parryTimer > 0f)
            {
                parryTimer = 0f;
                sfx.Play("parry");
                hitstop = 0.07f;
                AddShake(0.14f, 0.12f);
                mp = Mathf.Min(stats.MaxMp, mp + 14f);
                attacker.StunTimer = 1.6f;
                attacker.KnockVel = (attacker.PosPx - playerPx).normalized * 210f;
                FloatingTextFX.Spawn(heroGo.transform.position, "PARRY! +14 MP", new Color(1f, 0.88f, 0.35f), 5.4f);
                var pu = room.ToUnity(playerPx.x, playerPx.y);
                particles.EmitBurst(new Vector3(pu.Ux, pu.Uy, 0f), new Color(1f, 0.88f, 0.42f), 14, 1.5f, 4.0f, 0.3f, 0f, 0.4f);
                return;
            }
            // Dodge i-frames check (Space!)
            if (dodgeTimer > 0f || invulnCd > 0f)
            {
                if (dodgeTimer > 0f)
                    FloatingTextFX.Spawn(heroGo.transform.position, "DODGE!", new Color(0.45f, 0.92f, 1f), 4.6f);
                return;
            }
            float dmg = Mathf.Max(2f, rawDmg - stats.Armor * 0.5f);
            hp = Mathf.Max(1f, hp - dmg);
            invulnCd = 0.55f;
            sfx.Play("hurt");
            AddShake(0.12f, 0.10f);
            FloatingTextFX.Spawn(heroGo.transform.position, $"-{Mathf.RoundToInt(dmg)}", new Color(1f, 0.36f, 0.40f), 4.6f);
        }

        private void UpdateEchoes(float dt)
        {
            foreach (var e in echoes)
            {
                if (e.Collected) continue;
                var pos = e.Go.transform.position;
                pos.y = e.BaseY + Mathf.Sin(Time.time * 3.0f) * 0.12f;
                e.Go.transform.position = pos;
                if (Vector2.Distance(playerPx, new Vector2(e.Spec.X, e.Spec.Y)) <= 36f)
                {
                    e.Collected = true;
                    e.Go.SetActive(false);
                    save.CollectedEchoes.Add(e.Spec.Id);
                    save.Progression.Coins += 25;
                    PlayerProgression.GainXp(save.Progression, 35);
                    sfx.Play("levelup");
                    FloatingTextFX.Spawn(pos, "ECHO!", new Color(0.76f, 0.55f, 1f), 5.0f);
                    ShowBanner($"Echo Found: {e.Spec.Title} (+35 XP, +25 S)", 2.8f);
                    Persist();
                }
            }
        }

        private void Interact()
        {
            if (Vector2.Distance(playerPx, new Vector2(room.ShrinePx.X, room.ShrinePx.Y)) <= 46f)
            {
                hp = hpLag = stats.MaxHp; mp = stats.MaxMp; sta = stats.MaxStamina;
                sfx.Play("shrine");
                OpenShrine();
                return;
            }
            if (room.Id == "goblin_village")
            {
                if (Vector2.Distance(playerPx, new Vector2(Chapter2Data.RigurdPx.X, Chapter2Data.RigurdPx.Y)) <= 52f)
                {
                    flags.Add("c2_rigurd");
                    Persist();
                    StartDialogue("c2_open", false);
                    return;
                }
                if (Vector2.Distance(playerPx, new Vector2(Chapter2Data.BarricadePx.X, Chapter2Data.BarricadePx.Y)) <= 52f)
                {
                    if (flags.Contains("c2_rigurd") && !flags.Contains("c2_ambush"))
                    {
                        ShowBanner("Defeat the Direwolf raiders first!", 2.0f);
                        return;
                    }
                    flags.Add("c2_barricade");
                    Persist();
                    sfx.Play("shrine");
                    ShowBanner("Barricade reinforced! Head east to Direwolf Glade.", 2.6f);
                    return;
                }
            }
            if (room.Id == "wolf_glade" && Vector2.Distance(playerPx, new Vector2(Chapter2Data.AlphaSpotPx.X, Chapter2Data.AlphaSpotPx.Y)) <= 66f)
            {
                if (!flags.Contains("c2_ranga_named"))
                {
                    ReturningFromBoss = true;
                    BossLaunchContext.Launch("direwolf_alpha", "Chapter2", showcase: false);
                }
                else
                {
                    if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter3");
                    else SceneManager.LoadScene("Chapter3");
                }
                return;
            }
            if (room.EastExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.EastExitPx.X, room.EastExitPx.Y)) <= 48f)
            {
                if (room.Id == "jura_path" && !flags.Contains("c2_scouts"))
                {
                    ShowBanner("Defeat the Direwolf scouts first!", 2.0f);
                    return;
                }
                EnterRoom(room.EastId);
                return;
            }
            if (room.WestExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.WestExitPx.X, room.WestExitPx.Y)) <= 48f)
            {
                EnterRoom(room.WestId);
            }
        }

        private void OpenShrine()
        {
            shrine.Open(room.DisplayName, save.Progression, new[] { "water_blade", "body_slam", "sticky_thread" }, visited,
                () => { RefreshStats(fullHeal: false); },
                () => constellation?.Open(save) == true,
                (rid) => { if (Chapter2Data.Rooms.ContainsKey(rid)) EnterRoom(rid); },
                (msg) => { RefreshStats(fullHeal: false); Persist(); ShowBanner(msg, 2.0f); });
        }

        private void AddShake(float duration, float mag)
        {
            if (!settings.ScreenShake || settings.ReducedMotion) return;
            shakeTime = Mathf.Max(shakeTime, duration);
            shakeMag = Mathf.Max(shakeMag, mag);
        }

        private void SyncHero(bool snapCam)
        {
            var u = room.ToUnity(playerPx.x, playerPx.y);
            heroGo.transform.position = new Vector3(u.Ux, u.Uy, 0f);
            heroAnim.SetSortingOrder(WorldPropFactory.YSort(playerPx.y));
            WorldPropFactory.FollowCamera(cam, u.Ux, u.Uy, room, snapCam ? 1f : Time.deltaTime);
            if (shakeTime > 0f)
            {
                cam.transform.position += new Vector3(
                    UnityEngine.Random.Range(-shakeMag, shakeMag),
                    UnityEngine.Random.Range(-shakeMag, shakeMag), 0f);
            }
        }

        private void UpdateHud()
        {
            hud.SetVisible(true);
            string hint = "";
            if (Vector2.Distance(playerPx, new Vector2(room.ShrinePx.X, room.ShrinePx.Y)) <= 46f) hint = "[E] Rest & Shrine";
            else if (room.Id == "goblin_village" && Vector2.Distance(playerPx, new Vector2(Chapter2Data.RigurdPx.X, Chapter2Data.RigurdPx.Y)) <= 52f) hint = "[E] Speak with Elder Rigurd";
            else if (room.Id == "goblin_village" && Vector2.Distance(playerPx, new Vector2(Chapter2Data.BarricadePx.X, Chapter2Data.BarricadePx.Y)) <= 52f) hint = "[E] Reinforce Barricade";
            else if (room.Id == "wolf_glade" && Vector2.Distance(playerPx, new Vector2(Chapter2Data.AlphaSpotPx.X, Chapter2Data.AlphaSpotPx.Y)) <= 66f) hint = flags.Contains("c2_ranga_named") ? "[E] Advance to Act 03: Dwargon" : "[E] Challenge Direwolf Alpha (JRPG Boss)";
            else if (room.EastExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.EastExitPx.X, room.EastExitPx.Y)) <= 48f) hint = "[E] Continue East";
            else if (room.WestExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.WestExitPx.X, room.WestExitPx.Y)) <= 48f) hint = "[E] Return West";

            hud.UpdateView(
                "RIMURU  •  ACT 02", save.Progression.Level, save.Progression.Coins,
                hp, hpLag, stats.MaxHp, mp, stats.MaxMp, sta, stats.MaxStamina,
                room.DisplayName, save.CollectedEchoes.Count,
                Chapter2Data.ObjectiveText(room.Id, flags),
                "→ East", flags.Contains("c2_ranga_named") ? "Ranga Named ✓" : "Goblin Village",
                hint, bannerTimer > 0f ? bannerText : "", sfx.Muted,
                true, waterCd > 0f, true, slamCd > 0f, true, threadCd > 0f);
        }

        private void ShowBanner(string text, float dur) { bannerText = text; bannerTimer = dur; }
        private void ReturnMenu() { if (GameKernel.Instance != null) GameKernel.Instance.Home(); else SceneManager.LoadScene("MainMenu"); }
        private static bool Pressed(Key k) => Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame;
        private static bool Held(Key k) => Keyboard.current != null && Keyboard.current[k].isPressed;

        private void OnDestroy()
        {
            if (bloomProfile != null)
            {
                foreach (var c in bloomProfile.components) Destroy(c);
                Destroy(bloomProfile);
            }
        }
    }
}
