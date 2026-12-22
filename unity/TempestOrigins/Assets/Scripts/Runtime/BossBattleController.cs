using System;
using System.Collections.Generic;
using TempestOrigins.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static TempestOrigins.Runtime.MenuCanvas;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Static handoff context for transitioning from MainMenu or WorldStage
    /// into the dedicated side-view HD-2D JRPG BossBattle scene.
    /// </summary>
    public static class BossLaunchContext
    {
        public static string BossId = "ifrit";
        public static string ReturnScene = "MainMenu";
        public static bool IsShowcase = true;
        public static bool VictoryAchieved;
        public static bool Devoured;
        public static string CompletedBossId = "";

        public static void Launch(string bossId, string returnScene, bool showcase)
        {
            BossId = string.IsNullOrEmpty(bossId) ? "ifrit" : bossId;
            ReturnScene = string.IsNullOrEmpty(returnScene) ? "MainMenu" : returnScene;
            IsShowcase = showcase;
            VictoryAchieved = false;
            Devoured = false;
            CompletedBossId = "";
            if (GameKernel.Instance != null)
                GameKernel.Instance.Transition.Go("BossBattle");
            else
                SceneManager.LoadScene("BossBattle");
        }
    }

    /// <summary>
    /// P7 · Dedicated Side-View HD-2D JRPG Choice-Based Boss Arena with
    /// 0.5s golden hex-seal wipe entrance, Break Shields, Timed Hits,
    /// collapsing Gold/Cyan/Crimson Active Parry timing rings, hitstop,
    /// counter-strike dashes, dynamic camera punch, and multi-phase boss scripts.
    /// </summary>
    public sealed class BossBattleController : MonoBehaviour
    {
        private enum SubMenu { None, Skills, Items, Assists }
        private enum AnimPhase { IntroWipe, Idle, PlayerTimedHit, PlayerStrikeAnim, BossTelegraph, BossRecover, Finished }

        private static readonly string[] ShowcaseOrder = { "black_serpent", "ifrit", "orc_disaster", "gazel" };

        private BossBattleEngine engine;
        private BossDef bossDef;
        private AnimPhase animPhase = AnimPhase.IntroWipe;
        private SubMenu subMenu = SubMenu.None;
        private bool hudDirty = true;

        // World actors
        private Camera cam;
        private Vector3 camBasePos = new Vector3(0f, 0.25f, -10f);
        private float camBaseSize = 5.0f;
        private GameObject heroGo;
        private Hd2dSpriteAnimator heroAnim;
        private GameObject bossGo;
        private Hd2dSpriteAnimator bossAnim;
        private SpriteRenderer bossSr;
        private SpriteRenderer heroSr;
        private GameObject targetRingGo;
        private GameObject shrinkingRingGo;
        private SpriteRenderer targetRingSr;
        private SpriteRenderer shrinkingRingSr;
        private SpriteRenderer flashOverlaySr;
        private SpriteRenderer wipeSealSr;
        private Light2D bossLight;
        private Light2D heroLight;
        private ProceduralSfx sfx;
        private ParticleBurstSystem particles;
        private VolumeProfile bloomProfile;

        // Timing & VFX state
        private float clock;
        private float introTimer = 0.65f;
        private float hitstop;
        private float shakeTime;
        private float shakeMag;
        private float zoomTarget = 5.0f;
        private float flashAlpha;
        private float heroOffsetX;
        private float bossOffsetX;
        private float heroTintFlash;
        private float bossTintFlash;
        private string bannerText = "";
        private Color bannerColor = Gold;
        private float bannerTimer;
        private string lastHint = "Choose a command!  [1] Attack  •  [2] Skills  •  [3] Analyze";

        // Active attack / defense timing state
        private BossAttackDef activeBossAttack;
        private int activeHitIndex;
        private float attackElapsed;
        private bool hitResolvedThisWindow;
        private bool windupChimePlayed;
        private bool pressedParryThisWindow;
        private bool pressedDodgeThisWindow;
        private float parryPressError;
        private float dodgePressError;
        private bool timedHitInputLocked;
        private float timedHitElapsed;
        private bool timedHitPerfect;
        private float playerActionTimer;
        private float bossRecoverTimer;
        private float bossHpLag;
        private float heroHpLag;

        // Retained UI
        private MenuCanvas ui;
        private readonly List<FloatingPopup> popups = new List<FloatingPopup>();
        private sealed class FloatingPopup
        {
            public Vector3 WorldPos;
            public string Text;
            public Color Color;
            public float Life;
            public float MaxLife;
        }
        private GUIStyle popupStyle;

        private Vector3 HeroHome => new Vector3(-4.1f, -0.55f, 0f);
        private Vector3 BossHome => new Vector3(3.45f, -0.35f, 0f);

        private void Awake()
        {
            sfx = gameObject.AddComponent<ProceduralSfx>();
            if (GameKernel.Instance != null)
                sfx.ApplySettings(GameKernel.Instance.Settings);
            sfx.SetZoneMusic("serpent_pit");

            particles = gameObject.AddComponent<ParticleBurstSystem>();
            SetupCameraAndLights();
            LoadBossAndEngine();
            BuildArenaWorld();
            BuildTimingRingsAndWipe();
            ui = new MenuCanvas(transform, () => sfx.Play("ui_click"), overlay: true);
            hudDirty = true;
        }

        private void SetupCameraAndLights()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Boss Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                cam = cg.GetComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = camBaseSize;
            cam.transform.position = camBasePos;
            cam.backgroundColor = new Color(0.03f, 0.035f, 0.06f, 1f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var gLight = FindAnyObjectByType<Light2D>();
            if (gLight == null)
            {
                var lg = new GameObject("Global Light 2D");
                gLight = lg.AddComponent<Light2D>();
                gLight.lightType = Light2D.LightType.Global;
            }
            gLight.color = new Color(0.72f, 0.68f, 0.88f, 1f);
            gLight.intensity = 0.68f;

            var vol = gameObject.AddComponent<Volume>();
            bloomProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = bloomProfile.Add<Bloom>(true);
            bloom.threshold.value = 0.88f;
            bloom.intensity.value = 0.48f;
            bloom.scatter.value = 0.62f;
            vol.sharedProfile = bloomProfile;
            vol.isGlobal = true;
        }

        private void LoadBossAndEngine()
        {
            string id = string.IsNullOrEmpty(BossLaunchContext.BossId) ? "ifrit" : BossLaunchContext.BossId;
            var textAsset = Resources.Load<TextAsset>("Data/bosses/" + id) ?? Resources.Load<TextAsset>("Data/bosses/ifrit");
            bossDef = BossDef.Load(textAsset.text);

            var active = GameKernel.Instance?.Active;
            bool humanUnlocked = BossLaunchContext.IsShowcase ? true : (active?.HumanFormUnlocked ?? false);
            int maxHp = 160;
            int maxMp = 80;
            int melee = 28;
            int magic = 34;
            int accel = 0;
            int riposte = 0;
            float devourPct = bossDef.predatorThreshold;
            float dmgScale = 1.0f;

            if (active != null && !BossLaunchContext.IsShowcase)
            {
                var d = PlayerProgression.ComputeStats(active.Progression, active.Form);
                maxHp = Mathf.Max(120, d.MaxHp);
                maxMp = Mathf.Max(50, d.MaxMp);
                melee = Mathf.Max(18, Mathf.RoundToInt(14f + d.Melee));
                magic = Mathf.Max(22, Mathf.RoundToInt(22f + d.Magic));
                accel = SkillTraining.Passive(active, "thought_accel");
                riposte = SkillTraining.Passive(active, "parry_riposte");
                devourPct = Mathf.Max(bossDef.predatorThreshold, SkillTraining.DevourThreshold(active));
            }
            if (GameKernel.Instance != null)
                dmgScale = GameKernel.Instance.Settings.EnemyDamageMultiplier();

            engine = new BossBattleEngine(
                bossDef,
                playerMaxHp: maxHp,
                playerMaxMp: maxMp,
                baseMelee: melee,
                baseMagic: magic,
                startingForm: BossLaunchContext.IsShowcase && id == "gazel" ? "human" : "slime",
                humanFormUnlocked: humanUnlocked,
                thoughtAccelRank: accel,
                parryRiposteRank: riposte,
                devourThreshold: devourPct,
                enemyDamageScale: dmgScale,
                assistMode: AutoParryMode.Off);

            bossHpLag = engine.BossHp;
            heroHpLag = engine.PlayerHp;
            bannerText = bossDef.name.ToUpperInvariant();
            bannerColor = Gold;
            bannerTimer = 1.8f;
        }

        private void BuildArenaWorld()
        {
            // Matching painted arena backdrop scaled across 16:9 side-view stage
            var bgTex = Resources.Load<Texture2D>("Environments/" + bossDef.arenaBackdrop)
                ?? Resources.Load<Texture2D>("Environments/veldora_chamber");
            if (bgTex != null)
            {
                bgTex.filterMode = FilterMode.Point;
                var bgGo = new GameObject("ArenaBackdrop");
                bgGo.transform.position = new Vector3(0f, 0.35f, 1f);
                var sr = bgGo.AddComponent<SpriteRenderer>();
                sr.sprite = Sprite.Create(bgTex, new Rect(0, 0, bgTex.width, bgTex.height), new Vector2(0.5f, 0.5f), 42f);
                sr.color = new Color(0.76f, 0.74f, 0.88f, 1f);
                sr.sortingOrder = -200;
                float scaleX = 20f / sr.bounds.size.x;
                float scaleY = 11.5f / sr.bounds.size.y;
                bgGo.transform.localScale = Vector3.one * Mathf.Max(scaleX, scaleY);
            }

            // Ground stage deck bar for crisp HD-2D footing
            var deck = new GameObject("StageFloor");
            deck.transform.position = new Vector3(0f, -1.65f, 0f);
            var dsr = deck.AddComponent<SpriteRenderer>();
            dsr.sprite = MakeSolidSprite(new Color(0.06f, 0.07f, 0.11f, 0.72f));
            deck.transform.localScale = new Vector3(22f, 2.2f, 1f);
            dsr.sortingOrder = -120;

            // Rimuru actor (left)
            heroGo = new GameObject("Rimuru");
            heroGo.transform.position = HeroHome;
            heroAnim = heroGo.AddComponent<Hd2dSpriteAnimator>();
            RefreshHeroSprite();
            heroSr = heroGo.GetComponent<SpriteRenderer>();

            var hl = new GameObject("HeroLight");
            hl.transform.SetParent(heroGo.transform, false);
            heroLight = hl.AddComponent<Light2D>();
            heroLight.lightType = Light2D.LightType.Point;
            heroLight.color = new Color(0.42f, 0.84f, 1f, 1f);
            heroLight.intensity = 0.85f;
            heroLight.pointLightOuterRadius = 4.2f;

            // Rimuru grounded shadow
            WorldPropFactory.AttachShadow(heroGo.transform, 1.35f, -0.45f);

            // Boss actor (right — studio-grade 768x768 transparent anime standee OR colossal sprite!)
            bossGo = new GameObject("Boss_" + bossDef.id);
            bossGo.transform.position = BossHome;
            bossGo.transform.localScale = Vector3.one * bossDef.spriteScale;
            if (bossDef.sprite != null && bossDef.sprite.StartsWith("standee:"))
            {
                string key = bossDef.sprite.Substring("standee:".Length);
                string mood = key == "milim" ? "smug_laugh" : (key == "ifrit" || key == "benimaru" || key == "geld_orc" ? "angry" : "neutral");
                var pTex = AnimePortraitLoader.LoadExpression(key, mood, out _)
                    ?? AnimePortraitLoader.LoadExpression(key, "neutral", out _);
                bossSr = bossGo.AddComponent<SpriteRenderer>();
                if (pTex != null)
                {
                    bossSr.sprite = Sprite.Create(pTex, new Rect(0, 0, pTex.width, pTex.height), new Vector2(0.5f, 0.35f), 96f);
                    bossSr.flipX = false;
                }
                bossSr.sortingOrder = 110;
            }
            else
            {
                bossAnim = bossGo.AddComponent<Hd2dSpriteAnimator>();
                bossAnim.Initialize(bossDef.sprite, bossDef.frameW, bossDef.frameH, new Dictionary<string, (int, int, float)>
                {
                    ["idle"] = (0, 4, 6.5f),
                    ["attack"] = (1, 4, 10f)
                }, 46f);
                bossAnim.SetFlipX(true);
                bossAnim.SetSortingOrder(110);
                bossSr = bossGo.GetComponent<SpriteRenderer>();
            }
            WorldPropFactory.AttachShadow(bossGo.transform, bossDef.sprite != null && bossDef.sprite.StartsWith("standee:") ? 3.2f : 1.8f, -1.0f);

            var bl = new GameObject("BossLight");
            bl.transform.SetParent(bossGo.transform, false);
            bossLight = bl.AddComponent<Light2D>();
            bossLight.lightType = Light2D.LightType.Point;
            bossLight.color = bossDef.id == "ifrit" ? new Color(1f, 0.45f, 0.16f)
                : bossDef.id == "orc_disaster" ? new Color(0.88f, 0.28f, 0.56f)
                : bossDef.id == "gazel" ? new Color(1f, 0.86f, 0.45f)
                : new Color(0.55f, 0.92f, 0.45f);
            bossLight.intensity = 1.15f;
            bossLight.pointLightOuterRadius = 4.6f;
        }

        private void RefreshHeroSprite()
        {
            if (heroAnim == null) return;
            if (engine.Form == "human")
            {
                heroAnim.Initialize("rimuru_human", 64, 64, new Dictionary<string, (int, int, float)>
                {
                    ["idle"] = (0, 4, 7f),
                    ["attack"] = (2, 4, 12f)
                }, 38f);
                heroGo.transform.localScale = Vector3.one * 1.48f;
            }
            else
            {
                heroAnim.Initialize("rimuru_slime", 48, 40, new Dictionary<string, (int, int, float)>
                {
                    ["idle"] = (0, 4, 8f),
                    ["attack"] = (2, 4, 12f)
                }, 34f);
                heroGo.transform.localScale = Vector3.one * 1.45f;
            }
            heroAnim.SetFlipX(false);
            heroAnim.SetSortingOrder(120);
        }

        private void BuildTimingRingsAndWipe()
        {
            var ringSpr = MakeCrispRing(128, 7f);
            var targetGo = new GameObject("TargetHalo");
            targetRingGo = targetGo;
            targetRingSr = targetGo.AddComponent<SpriteRenderer>();
            targetRingSr.sprite = ringSpr;
            targetRingSr.sortingOrder = 220;
            targetRingGo.SetActive(false);

            var shrinkGo = new GameObject("CollapsingRing");
            shrinkingRingGo = shrinkGo;
            shrinkingRingSr = shrinkGo.AddComponent<SpriteRenderer>();
            shrinkingRingSr.sprite = ringSpr;
            shrinkingRingSr.sortingOrder = 230;
            shrinkingRingGo.SetActive(false);

            // Screen flash sprite
            var flashGo = new GameObject("ScreenFlash");
            flashGo.transform.position = new Vector3(0f, 0f, -2f);
            flashGo.transform.localScale = new Vector3(30f, 18f, 1f);
            flashOverlaySr = flashGo.AddComponent<SpriteRenderer>();
            flashOverlaySr.sprite = MakeSolidSprite(Color.white);
            flashOverlaySr.color = Color.clear;
            flashOverlaySr.sortingOrder = 400;

            // Golden hex-seal wipe sprite (0.5s dramatic entrance!)
            var wipeGo = new GameObject("HexSealWipe");
            wipeGo.transform.position = new Vector3(0f, 0.25f, -3f);
            wipeSealSr = wipeGo.AddComponent<SpriteRenderer>();
            wipeSealSr.sprite = MakeHexSealSprite(256);
            wipeSealSr.color = new Color(1f, 0.84f, 0.45f, 0.96f);
            wipeSealSr.sortingOrder = 420;
        }

        private static Sprite MakeSolidSprite(Color col)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, col);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        private static Sprite MakeCrispRing(int size, float stroke)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float c = size * 0.5f;
            float outer = c - 3f;
            float inner = outer - stroke;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                    float a = (d <= outer && d >= inner) ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 36f);
        }

        private static Sprite MakeHexSealSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var cols = new Color[size * size];
            float c = size * 0.5f;
            float r = size * 0.44f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    if (Mathf.Abs(d - r) <= 4f || Mathf.Abs(d - r * 0.80f) <= 2.5f)
                        cols[y * size + x] = Color.white;
                    else if (d < r * 0.80f)
                        cols[y * size + x] = new Color(0.08f, 0.06f, 0.14f, 0.68f);
                    else
                        cols[y * size + x] = Color.clear;
                }
            }
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            clock += dt;
            if (bannerTimer > 0f) bannerTimer -= dt;
            if (flashAlpha > 0f)
            {
                flashAlpha = Mathf.Max(0f, flashAlpha - dt * 3.8f);
                flashOverlaySr.color = new Color(1f, 1f, 1f, flashAlpha);
            }

            // Ambient magicule sparks
            if (UnityEngine.Random.value < dt * 9f)
            {
                particles.EmitUpwardEmbers(new Vector3(UnityEngine.Random.Range(-7f, 7f), -1.8f, 0f),
                    bossLight.color * 0.9f, 1, 0.4f);
            }

            if (hitstop > 0f)
            {
                hitstop -= dt;
                UpdateCameraAndActors(dt);
                return;
            }

            bossHpLag = Mathf.MoveTowards(bossHpLag, engine.BossHp, dt * bossDef.maxHp * 0.35f);
            heroHpLag = Mathf.MoveTowards(heroHpLag, engine.PlayerHp, dt * engine.PlayerMaxHp * 0.45f);
            UpdatePopups(dt);

            switch (animPhase)
            {
                case AnimPhase.IntroWipe:
                    introTimer -= dt;
                    float t = Mathf.Clamp01(1f - introTimer / 0.65f);
                    wipeSealSr.transform.localScale = Vector3.one * Mathf.Lerp(1.1f, 5.2f, t);
                    wipeSealSr.transform.Rotate(0f, 0f, dt * 150f);
                    wipeSealSr.color = new Color(1f, 0.84f, 0.45f, 1f - t);
                    if (introTimer <= 0f)
                    {
                        wipeSealSr.gameObject.SetActive(false);
                        animPhase = AnimPhase.Idle;
                        hudDirty = true;
                    }
                    break;

                case AnimPhase.Idle:
                    HandlePlayerHotkeys();
                    break;

                case AnimPhase.PlayerTimedHit:
                    UpdateTimedHit(dt);
                    break;

                case AnimPhase.PlayerStrikeAnim:
                    playerActionTimer -= dt;
                    if (playerActionTimer <= 0f)
                    {
                        if (engine.State == BossBattlePhase.Victory) FinishBattle();
                        else if (engine.State == BossBattlePhase.PlayerTurn) { animPhase = AnimPhase.Idle; hudDirty = true; }
                        else StartEnemyTurn();
                    }
                    break;

                case AnimPhase.BossTelegraph:
                    UpdateBossTelegraph(dt);
                    break;

                case AnimPhase.BossRecover:
                    bossRecoverTimer -= dt;
                    if (bossRecoverTimer <= 0f)
                    {
                        if (engine.State == BossBattlePhase.Victory || engine.State == BossBattlePhase.Defeat)
                            FinishBattle();
                        else
                        {
                            string note = engine.CompleteEnemyTurn();
                            if (!string.IsNullOrEmpty(note)) lastHint = note;
                            animPhase = AnimPhase.Idle;
                            hudDirty = true;
                        }
                    }
                    break;
            }

            UpdateCameraAndActors(dt);
            if (hudDirty)
            {
                hudDirty = false;
                RebuildHud();
            }
        }

        private void HandlePlayerHotkeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (subMenu != SubMenu.None) { subMenu = SubMenu.None; hudDirty = true; }
                return;
            }
            if (kb.digit1Key.wasPressedThisFrame) BeginTimedAttack();
            else if (kb.digit2Key.wasPressedThisFrame) { subMenu = subMenu == SubMenu.Skills ? SubMenu.None : SubMenu.Skills; hudDirty = true; }
            else if (kb.digit3Key.wasPressedThisFrame) DoAnalyze();
            else if (kb.digit4Key.wasPressedThisFrame) DoPredator();
            else if (kb.digit5Key.wasPressedThisFrame) { subMenu = subMenu == SubMenu.Items ? SubMenu.None : SubMenu.Items; hudDirty = true; }
            else if (kb.digit6Key.wasPressedThisFrame) DoGuardFocus();
            else if (kb.digit7Key.wasPressedThisFrame) { subMenu = subMenu == SubMenu.Assists ? SubMenu.None : SubMenu.Assists; hudDirty = true; }
            else if (kb.digit8Key.wasPressedThisFrame) DoShiftForm();
        }

        private void BeginTimedAttack()
        {
            subMenu = SubMenu.None;
            animPhase = AnimPhase.PlayerTimedHit;
            timedHitElapsed = 0f;
            timedHitPerfect = false;
            timedHitInputLocked = false;
            lastHint = "Press [SPACE / J / CLICK] when the gold ring meets the halo!";
            targetRingGo.SetActive(true);
            shrinkingRingGo.SetActive(true);
            targetRingGo.transform.position = BossHome + Vector3.up * 0.65f;
            shrinkingRingGo.transform.position = BossHome + Vector3.up * 0.65f;
            targetRingSr.color = new Color(1f, 0.85f, 0.42f, 0.85f);
            shrinkingRingSr.color = Color.white;
            targetRingGo.transform.localScale = Vector3.one * 0.82f;
            hudDirty = true;
        }

        private void UpdateTimedHit(float dt)
        {
            const float targetTime = 0.62f;
            timedHitElapsed += dt;
            float progress = Mathf.Clamp01(timedHitElapsed / targetTime);
            shrinkingRingGo.transform.localScale = Vector3.one * Mathf.Lerp(2.4f, 0.82f, progress);

            bool pressed = (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.jKey.wasPressedThisFrame))
                || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
            if (pressed && !timedHitInputLocked)
            {
                timedHitInputLocked = true;
                float err = Mathf.Abs(timedHitElapsed - targetTime);
                timedHitPerfect = err <= 0.115f;
                if (timedHitPerfect) sfx.Play("parry");
                ExecutePlayerAttack(timedHitPerfect);
                return;
            }
            if (timedHitElapsed >= targetTime + 0.14f)
            {
                ExecutePlayerAttack(false);
            }
        }

        private void ExecutePlayerAttack(bool perfect)
        {
            targetRingGo.SetActive(false);
            shrinkingRingGo.SetActive(false);
            heroOffsetX = 4.2f;
            heroAnim.Play("attack", false);
            var res = engine.PlayerAttack(perfect ? 2 : 1, perfect);
            ApplyActionFeedback(res, BossHome + Vector3.up * 0.9f, perfect ? Gold : Color.white);
            animPhase = AnimPhase.PlayerStrikeAnim;
            playerActionTimer = 0.58f;
            hudDirty = true;
        }

        private void DoSkill(string id, string elem, int pwr, int mp, int brk, bool aoe = false, string status = "")
        {
            subMenu = SubMenu.None;
            var res = engine.PlayerSkill(id, elem, pwr, mp, brk, aoe, status);
            if (!res.Accepted) { lastHint = res.Message; hudDirty = true; return; }
            sfx.Play(elem == "lightning" ? "parry" : "cast");
            heroOffsetX = 2.1f;
            heroAnim.Play("attack", false);
            Color fxCol = elem == "water" || elem == "ice" ? new Color(0.32f, 0.88f, 1f)
                : elem == "lightning" ? new Color(0.75f, 0.58f, 1f)
                : elem == "fire" ? new Color(1f, 0.48f, 0.18f)
                : new Color(0.55f, 1f, 0.72f);
            ApplyActionFeedback(res, BossHome + Vector3.up * 0.8f, fxCol);
            animPhase = AnimPhase.PlayerStrikeAnim;
            playerActionTimer = 0.62f;
            hudDirty = true;
        }

        private void DoAnalyze()
        {
            var res = engine.PlayerAnalyze();
            if (res.Accepted)
            {
                sfx.Play("ui_click");
                lastHint = res.Message;
                SpawnPopup(HeroHome + Vector3.up * 1.4f, "ANALYZED!", new Color(0.42f, 0.88f, 1f));
                hudDirty = true;
            }
        }

        private void DoPredator()
        {
            var res = engine.PlayerPredator();
            if (!res.Accepted) { lastHint = res.Message; hudDirty = true; return; }
            sfx.Play("absorb");
            particles.EmitBurst(BossHome + Vector3.up * 0.6f, Purple, 30, 1.5f, 5.0f, 0.65f, -0.5f, 0.9f);
            flashAlpha = 0.35f;
            zoomTarget = 4.35f;
            ApplyActionFeedback(res, BossHome + Vector3.up * 0.9f, Purple);
            animPhase = AnimPhase.PlayerStrikeAnim;
            playerActionTimer = 0.75f;
            hudDirty = true;
        }

        private void DoGuardFocus()
        {
            subMenu = SubMenu.None;
            var res = engine.PlayerGuardFocus();
            sfx.Play("shrine");
            lastHint = res.Message;
            SpawnPopup(HeroHome + Vector3.up * 1.3f, $"FOCUS +{res.MpDelta} MP", Gold);
            StartEnemyTurn();
        }

        private void DoItem(string id)
        {
            subMenu = SubMenu.None;
            var res = engine.PlayerItem(id);
            sfx.Play("shrine");
            lastHint = res.Message;
            SpawnPopup(HeroHome + Vector3.up * 1.3f, res.HealAmount > 0 ? $"+{res.HealAmount} HP" : $"+{res.MpDelta} MP", new Color(0.45f, 1f, 0.65f));
            if (engine.State == BossBattlePhase.Victory) { FinishBattle(); return; }
            StartEnemyTurn();
        }

        private void DoAssist(string ally, string elem, int bonus)
        {
            subMenu = SubMenu.None;
            var res = engine.PlayerAssist(ally, elem, bonus);
            if (!res.Accepted) { lastHint = res.Message; hudDirty = true; return; }
            sfx.Play("synergy");
            ApplyActionFeedback(res, BossHome + Vector3.up * 0.8f, Gold);
            animPhase = AnimPhase.PlayerStrikeAnim;
            playerActionTimer = 0.68f;
            hudDirty = true;
        }

        private void DoShiftForm()
        {
            var res = engine.PlayerShiftForm();
            if (!res.Accepted) { lastHint = res.Message; hudDirty = true; return; }
            sfx.Play("absorb");
            RefreshHeroSprite();
            particles.EmitBurst(HeroHome + Vector3.up * 0.6f, new Color(0.45f, 0.86f, 1f), 18, 1.2f, 3.6f, 0.45f, 0f, 0.7f);
            lastHint = res.Message;
            hudDirty = true;
        }

        private void ApplyActionFeedback(ActionOutcome res, Vector3 pos, Color col)
        {
            lastHint = res.Message;
            if (res.DamageDealt > 0)
            {
                sfx.Play(res.WasWeak ? "synergy" : "hit");
                bossTintFlash = 0.16f;
                bossOffsetX = 0.65f;
                shakeTime = res.TriggeredBreak ? 0.25f : 0.12f;
                shakeMag = res.TriggeredBreak ? 0.22f : 0.10f;
                particles.EmitBurst(pos, col, res.TriggeredBreak ? 28 : 14, 1.4f, 4.2f, 0.42f, 1.2f, 0.68f);
                string tag = res.WasWeak ? $"WEAK! -{res.DamageDealt}" : res.WasResist ? $"RES -{res.DamageDealt}" : $"-{res.DamageDealt}";
                SpawnPopup(pos, tag, res.WasWeak ? Gold : col);
                if (!string.IsNullOrEmpty(res.Synergy))
                {
                    bannerText = res.Synergy + "!";
                    bannerColor = new Color(0.55f, 0.92f, 1f);
                    bannerTimer = 1.4f;
                }
            }
            if (res.HealAmount > 0)
                SpawnPopup(HeroHome + Vector3.up * 1.4f, $"+{res.HealAmount} HP", new Color(0.45f, 1f, 0.62f));
            if (res.TriggeredBreak)
            {
                sfx.Play("shatter");
                hitstop = 0.095f;
                flashAlpha = 0.30f;
                zoomTarget = 4.30f;
                bannerText = "BREAK!  BOSS STAGGERED";
                bannerColor = Gold;
                bannerTimer = 1.8f;
            }
            else if (!string.IsNullOrEmpty(res.PhaseBanner))
            {
                bannerText = res.PhaseBanner;
                bannerColor = new Color(1f, 0.56f, 0.34f);
                bannerTimer = 2.0f;
            }
        }

        private void StartEnemyTurn()
        {
            activeBossAttack = engine.BeginEnemyTurn(out bool skipped, out _);
            if (skipped || activeBossAttack == null)
            {
                lastHint = $"{bossDef.name} is STAGGERED — free turn!";
                SpawnPopup(BossHome + Vector3.up * 1.4f, "STUNNED!", Gold);
                engine.CompleteEnemyTurn();
                animPhase = AnimPhase.Idle;
                hudDirty = true;
                return;
            }

            activeHitIndex = 0;
            attackElapsed = 0f;
            ResetHitWindow();
            animPhase = AnimPhase.BossTelegraph;
            bannerText = activeBossAttack.name.ToUpperInvariant();
            bannerColor = activeBossAttack.ring == "parry_gold" ? Gold
                : activeBossAttack.ring == "dodge_cyan" ? new Color(0.35f, 0.90f, 1f)
                : new Color(1f, 0.34f, 0.38f);
            bannerTimer = 1.3f;
            lastHint = activeBossAttack.ring == "parry_gold" ? "PARRY with [SHIFT / RIGHT-CLICK] as the gold ring closes!"
                : activeBossAttack.ring == "dodge_cyan" ? "DODGE with [SPACE] as the cyan ring closes!"
                : "UNBLOCKABLE! Brace with Barrier / Break next turn!";
            targetRingGo.SetActive(true);
            shrinkingRingGo.SetActive(true);
            targetRingGo.transform.position = HeroHome + Vector3.up * 0.65f;
            shrinkingRingGo.transform.position = HeroHome + Vector3.up * 0.65f;
            targetRingSr.color = bannerColor;
            shrinkingRingSr.color = Color.white;
            targetRingGo.transform.localScale = Vector3.one * 0.92f;
            bossAnim?.Play("attack", false);
            hudDirty = true;
        }

        private void ResetHitWindow()
        {
            hitResolvedThisWindow = false;
            windupChimePlayed = false;
            pressedParryThisWindow = false;
            pressedDodgeThisWindow = false;
            parryPressError = 99f;
            dodgePressError = 99f;
        }

        private void UpdateBossTelegraph(float dt)
        {
            attackElapsed += dt;
            float hitTime = activeBossAttack.hits[activeHitIndex];
            float prevTime = activeHitIndex == 0 ? 0f : activeBossAttack.hits[activeHitIndex - 1];
            float span = Mathf.Max(0.25f, hitTime - prevTime);
            float progress = Mathf.Clamp01((attackElapsed - prevTime) / span);

            shrinkingRingGo.transform.localScale = Vector3.one * Mathf.Lerp(2.7f, 0.92f, progress);
            if (!windupChimePlayed && attackElapsed >= hitTime - 0.28f)
            {
                windupChimePlayed = true;
                sfx.Play(activeBossAttack.ring == "dodge_cyan" ? "dodge" : "ui_click", 0.02f);
            }

            bool parryInput = (Keyboard.current != null && (Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame))
                || (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);
            bool dodgeInput = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

            if (parryInput && !pressedParryThisWindow)
            {
                pressedParryThisWindow = true;
                parryPressError = Mathf.Abs(attackElapsed - hitTime);
            }
            if (dodgeInput && !pressedDodgeThisWindow)
            {
                pressedDodgeThisWindow = true;
                dodgePressError = Mathf.Abs(attackElapsed - hitTime);
            }

            if (!hitResolvedThisWindow && attackElapsed >= hitTime + 0.08f)
            {
                hitResolvedThisWindow = true;
                bool useParry = pressedParryThisWindow;
                bool useDodge = pressedDodgeThisWindow;
                float err = useParry ? parryPressError : useDodge ? dodgePressError : 99f;
                var d = engine.ResolveDefenseHit(activeBossAttack, err, useParry, useDodge);
                bossOffsetX = -3.8f;

                if (d.Verdict == DefenseVerdict.PerfectParry)
                {
                    sfx.Play("parry");
                    hitstop = 0.095f;
                    flashAlpha = 0.36f;
                    zoomTarget = 4.30f;
                    heroOffsetX = 1.6f;
                    particles.EmitBurst(HeroHome + Vector3.up * 0.65f, Gold, 26, 1.8f, 4.8f, 0.45f, 0f, 0.72f);
                    SpawnPopup(HeroHome + Vector3.up * 1.45f, "PERFECT PARRY!", Gold);
                    SpawnPopup(BossHome + Vector3.up * 1.1f, $"COUNTER -{d.CounterDamage}", Gold);
                    if (d.TriggeredBreak) { sfx.Play("shatter"); bannerText = "BREAK!"; bannerTimer = 1.5f; }
                }
                else if (d.Verdict == DefenseVerdict.PerfectDodge)
                {
                    sfx.Play("dodge");
                    heroOffsetX = -1.2f;
                    particles.EmitBurst(HeroHome + Vector3.up * 0.5f, new Color(0.35f, 0.9f, 1f), 14, 1.2f, 3.4f, 0.35f, 0f, 0.58f);
                    SpawnPopup(HeroHome + Vector3.up * 1.45f, "PERFECT DODGE!", new Color(0.35f, 0.9f, 1f));
                }
                else
                {
                    sfx.Play("hurt");
                    heroTintFlash = 0.18f;
                    shakeTime = 0.16f;
                    shakeMag = 0.14f;
                    SpawnPopup(HeroHome + Vector3.up * 1.4f, $"{d.Banner} -{d.DamageTaken}", new Color(1f, 0.42f, 0.42f));
                }

                activeHitIndex++;
                if (engine.State == BossBattlePhase.Victory || engine.State == BossBattlePhase.Defeat || activeHitIndex >= activeBossAttack.hits.Length)
                {
                    targetRingGo.SetActive(false);
                    shrinkingRingGo.SetActive(false);
                    animPhase = AnimPhase.BossRecover;
                    bossRecoverTimer = 0.58f;
                }
                else
                {
                    ResetHitWindow();
                }
                hudDirty = true;
            }
        }

        private void FinishBattle()
        {
            targetRingGo.SetActive(false);
            shrinkingRingGo.SetActive(false);
            animPhase = AnimPhase.Finished;
            if (engine.State == BossBattlePhase.Victory)
            {
                sfx.Play("levelup");
                BossLaunchContext.VictoryAchieved = true;
                BossLaunchContext.Devoured = engine.BossDevoured;
                BossLaunchContext.CompletedBossId = bossDef.id;
                bannerText = "VICTORY!";
                bannerColor = Gold;
            }
            else
            {
                bannerText = "DEFEATED";
                bannerColor = new Color(1f, 0.38f, 0.42f);
            }
            bannerTimer = 3.0f;
            hudDirty = true;
        }

        private void UpdateCameraAndActors(float dt)
        {
            heroOffsetX = Mathf.Lerp(heroOffsetX, 0f, 1f - Mathf.Exp(-9f * dt));
            bossOffsetX = Mathf.Lerp(bossOffsetX, 0f, 1f - Mathf.Exp(-9f * dt));
            heroGo.transform.position = HeroHome + new Vector3(heroOffsetX, Mathf.Sin(clock * 2.8f) * 0.06f, 0f);
            bossGo.transform.position = BossHome + new Vector3(bossOffsetX, Mathf.Sin(clock * 2.0f) * 0.12f, 0f);

            if (heroTintFlash > 0f) { heroTintFlash -= dt; heroSr.color = heroTintFlash > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white; }
            if (bossTintFlash > 0f) { bossTintFlash -= dt; bossSr.color = bossTintFlash > 0f ? new Color(1f, 0.92f, 0.72f) : Color.white; }
            else if (engine.BossBroken && bossSr != null) bossSr.color = new Color(0.75f, 0.72f, 0.85f, 0.92f);

            zoomTarget = Mathf.Lerp(zoomTarget, camBaseSize, 1f - Mathf.Exp(-5.5f * dt));
            cam.orthographicSize = zoomTarget;
            Vector3 c = camBasePos;
            if (shakeTime > 0f)
            {
                shakeTime -= dt;
                c.x += UnityEngine.Random.Range(-shakeMag, shakeMag);
                c.y += UnityEngine.Random.Range(-shakeMag, shakeMag);
            }
            cam.transform.position = c;
        }

        private void SpawnPopup(Vector3 worldPos, string text, Color color)
        {
            popups.Add(new FloatingPopup { WorldPos = worldPos, Text = text, Color = color, Life = 0.95f, MaxLife = 0.95f });
        }

        private void UpdatePopups(float dt)
        {
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                popups[i].Life -= dt;
                popups[i].WorldPos += Vector3.up * (dt * 1.15f);
                if (popups[i].Life <= 0f) popups.RemoveAt(i);
            }
        }

        private void RebuildHud()
        {
            ui.Clear();
            var page = ui.Page;

            // Top Turn Timeline
            var turns = engine.GetUpcomingTurns(6);
            float tx = 44f;
            for (int i = 0; i < turns.Count; i++)
            {
                bool isHero = turns[i] == "Rimuru";
                Box(page, tx, 22, 118, 30, i == 0 ? Purple : Panel);
                Box(page, tx, 50, 118, 2, isHero ? new Color(0.35f, 0.88f, 1f) : new Color(1f, 0.42f, 0.42f));
                Text(page, turns[i], tx + 8, 23, 102, 28, 13, Color.white, i == 0);
                tx += 124f;
            }

            // Boss Vitals (Top Right)
            Box(page, 840, 18, 720, 106, Panel);
            Box(page, 840, 18, 720, 3, Gold);
            string phaseTag = engine.BossBroken ? "   •   BROKEN (1.6x DMG)" : $"   •   Phase {engine.CurrentPhaseIndex + 1}";
            Text(page, bossDef.name + phaseTag, 860, 26, 680, 28, 21, Gold, true);
            DrawUiBar(page, 860, 60, 680, 20, bossHpLag / bossDef.maxHp, (float)engine.BossHp / bossDef.maxHp, new Color32(238, 68, 76, 255),
                $"{engine.BossHp} / {bossDef.maxHp} HP");

            // Break Shield Pips
            float sx = 860f;
            for (int i = 0; i < engine.BossMaxShields; i++)
            {
                Box(page, sx, 90, 22, 20, i < engine.BossShields ? Gold : Border);
                sx += 28f;
            }
            string weakTxt = engine.WeaknessesRevealed ? "WEAK: " + string.Join(" / ", bossDef.weaknesses).ToUpperInvariant() : "WEAK: ???  ([3] Analyze)";
            Text(page, weakTxt, sx + 18, 86, 400, 28, 14, engine.WeaknessesRevealed ? new Color(0.45f, 0.92f, 1f) : Muted, true);

            // Hero Vitals (Bottom Left above deck) w/ Anime Portrait badge
            Box(page, 38, 566, 360, 126, Panel);
            Box(page, 38, 566, 4, 126, new Color(0.35f, 0.88f, 1f));
            var heroPort = AnimePortraitLoader.LoadExpression(engine.Form == "human" ? "rimuru_human" : "rimuru_slime", "determined", out _);
            if (heroPort != null) Art(page, heroPort, 48, 578, 72, 72, Color.white);
            Text(page, $"RIMURU  •  {engine.Form.ToUpperInvariant()}", 126, 574, 180, 24, 16, Gold, true);
            Text(page, $"ASSIST: {engine.AssistPips}/{engine.MaxAssistPips}", 288, 576, 100, 22, 13, Purple, true);
            DrawUiBar(page, 126, 604, 252, 18, heroHpLag / engine.PlayerMaxHp, (float)engine.PlayerHp / engine.PlayerMaxHp, new Color32(60, 210, 130, 255),
                $"HP {engine.PlayerHp}/{engine.PlayerMaxHp}");
            DrawUiBar(page, 126, 630, 252, 16, (float)engine.PlayerMp / engine.PlayerMaxMp, (float)engine.PlayerMp / engine.PlayerMaxMp, new Color32(72, 172, 255, 255),
                $"MP {engine.PlayerMp}/{engine.PlayerMaxMp}");
            string buffTxt = $"{(engine.BarrierActive ? "[BARRIER] " : "")}{(engine.GuardFocusActive ? "[FOCUS] " : "")}{(engine.DodgeBoostActive ? "[BOOST] " : "")}";
            Text(page, buffTxt == "" ? $"Parries: {engine.PerfectParriesLanded}   •   Breaks: {engine.BreaksTriggered}" : buffTxt, 56, 658, 322, 24, 13, Muted);

            // Hint Strip
            Box(page, 418, 654, 1142, 38, new Color32(16, 20, 28, 235));
            Text(page, lastHint, 434, 656, 1110, 34, 16, Color.white);

            // Command Deck (Bottom)
            bool canAct = animPhase == AnimPhase.Idle && engine.State == BossBattlePhase.PlayerTurn;
            ui.Button("[1] Attack", 38, 708, 178, 64, canAct ? BeginTimedAttack : (Action)null, primary: true);
            ui.Button("[2] Skills", 226, 708, 178, 64, canAct ? () => { subMenu = subMenu == SubMenu.Skills ? SubMenu.None : SubMenu.Skills; hudDirty = true; } : (Action)null);
            ui.Button("[3] Analyze", 414, 708, 178, 64, canAct ? DoAnalyze : (Action)null);
            ui.Button(engine.CanPredatorNow ? "★ [4] PREDATOR" : "[4] Predator", 602, 708, 198, 64, canAct ? DoPredator : (Action)null, primary: engine.CanPredatorNow);
            ui.Button("[5] Items", 810, 708, 168, 64, canAct ? () => { subMenu = subMenu == SubMenu.Items ? SubMenu.None : SubMenu.Items; hudDirty = true; } : (Action)null);
            ui.Button("[6] Guard", 988, 708, 168, 64, canAct ? DoGuardFocus : (Action)null);
            ui.Button("[7] Assist", 1166, 708, 168, 64, canAct && engine.AssistPips >= 1 ? () => { subMenu = subMenu == SubMenu.Assists ? SubMenu.None : SubMenu.Assists; hudDirty = true; } : (Action)null);
            ui.Button("[8] Form", 1344, 708, 216, 64, canAct && engine.HumanFormUnlocked ? DoShiftForm : (Action)null);

            // Bottom utility bar
            ui.Button($"Parry Mode: {engine.AssistMode}", 38, 788, 300, 44, () =>
            {
                engine.AssistMode = (AutoParryMode)(((int)engine.AssistMode + 1) % 3);
                hudDirty = true;
            });
            ui.Button("Return to Menu", 1320, 788, 240, 44, () => ReturnToOrigin());

            // Sub-menu drawer
            if (canAct && subMenu == SubMenu.Skills) DrawSkillsDrawer(page);
            else if (canAct && subMenu == SubMenu.Items) DrawItemsDrawer(page);
            else if (canAct && subMenu == SubMenu.Assists) DrawAssistsDrawer(page);

            // Victory / Defeat card
            if (animPhase == AnimPhase.Finished) DrawFinishCard(page);
        }

        private void DrawSkillsDrawer(RectTransform page)
        {
            Box(page, 418, 456, 760, 188, Panel);
            Box(page, 418, 456, 760, 3, Purple);
            var list = new (string Id, string Label, string Elem, int Pwr, int Mp, int Brk, bool Aoe)[]
            {
                ("water_blade", "Water Blade", "water", 26, 4, 1, false),
                ("lightning_arc", "Lightning Arc", "lightning", 38, 10, 2, false),
                ("fire_bolt", "Fire Bolt", "fire", 34, 6, 1, false),
                ("icicle_lance", "Icicle Lance", "ice", 42, 12, 2, false),
                ("water_burst", "Water Burst (AoE)", "water", 40, 10, 2, true),
                ("barrier", "Multilayer Barrier", "none", 0, 12, 0, false)
            };
            for (int i = 0; i < list.Length; i++)
            {
                var sk = list[i];
                bool weak = engine.WeaknessesRevealed && Array.IndexOf(bossDef.weaknesses, sk.Elem) >= 0;
                float x = 434f + (i % 2) * 372f;
                float y = 472f + (i / 2) * 54f;
                string tag = weak ? " ★ WEAK" : "";
                ui.Button($"{sk.Label}  ({sk.Mp} MP){tag}", x, y, 356, 44,
                    engine.PlayerMp >= sk.Mp ? () => DoSkill(sk.Id, sk.Elem, sk.Pwr, sk.Mp, sk.Brk, sk.Aoe) : (Action)null, primary: weak);
            }
        }

        private void DrawItemsDrawer(RectTransform page)
        {
            Box(page, 620, 520, 560, 124, Panel);
            Box(page, 620, 520, 560, 3, new Color(0.45f, 1f, 0.65f));
            ui.Button("Hipokute Herb (+32% HP)", 638, 536, 250, 44, () => DoItem("herb"));
            ui.Button("Healing Salve (+55% HP)", 908, 536, 250, 44, () => DoItem("salve"));
            ui.Button("Mana Brew (+55% MP)", 638, 588, 250, 44, () => DoItem("mana_brew"));
            ui.Button("Sweet Honey", 908, 588, 250, 44, () => DoItem("honey"));
        }

        private void DrawAssistsDrawer(RectTransform page)
        {
            Box(page, 620, 520, 560, 124, Panel);
            Box(page, 620, 520, 560, 3, Gold);
            ui.Button("Ranga (Lightning • 2 Brk)", 638, 536, 250, 44, () => DoAssist("Ranga", "lightning", 24));
            ui.Button("Benimaru (Fire • 2 Brk)", 908, 536, 250, 44, () => DoAssist("Benimaru", "fire", 26));
            ui.Button("Shuna (Heal + Barrier)", 638, 588, 250, 44, () => DoAssist("Shuna", "none", 0));
            ui.Button("Shion (Slash • 2 Brk)", 908, 588, 250, 44, () => DoAssist("Shion", "slash", 28));
        }

        private void DrawFinishCard(RectTransform page)
        {
            bool won = engine.State == BossBattlePhase.Victory;
            Box(page, 460, 210, 680, 330, new Color32(14, 17, 24, 248));
            Box(page, 460, 210, 680, 4, won ? Gold : new Color32(255, 92, 96, 255));
            Text(page, won ? "BOSS DEFEATED!" : "DEFEATED", 500, 232, 600, 48, 34, won ? Gold : new Color32(255, 110, 110, 255), true);
            Text(page, $"{bossDef.name}", 500, 286, 600, 28, 20, Color.white);
            Text(page, $"Turns: {engine.TurnNumber}   •   Perfect Parries: {engine.PerfectParriesLanded}   •   Breaks: {engine.BreaksTriggered}", 500, 326, 600, 28, 17, Muted);
            if (won)
                Text(page, $"+{bossDef.rewardXp} XP   •   +{bossDef.rewardCoins} S   •   {(engine.BossDevoured ? "DEVOUR BONUS!" : "Victory!")}", 500, 362, 600, 28, 18, Gold);

            ui.Button("Rematch", 498, 434, 184, 52, () => BossLaunchContext.Launch(bossDef.id, BossLaunchContext.ReturnScene, BossLaunchContext.IsShowcase));
            int nextIdx = (Array.IndexOf(ShowcaseOrder, bossDef.id) + 1) % ShowcaseOrder.Length;
            string nextId = ShowcaseOrder[nextIdx];
            if (BossLaunchContext.IsShowcase)
                ui.Button($"Next: {nextId}", 698, 434, 212, 52, () => BossLaunchContext.Launch(nextId, "MainMenu", true), primary: true);
            ui.Button("Return", 926, 434, 176, 52, ReturnToOrigin, primary: !BossLaunchContext.IsShowcase);
        }

        private void ReturnToOrigin()
        {
            if (GameKernel.Instance != null)
                GameKernel.Instance.Transition.Go(BossLaunchContext.ReturnScene);
            else
                SceneManager.LoadScene(BossLaunchContext.ReturnScene);
        }

        private static void DrawUiBar(Transform parent, float x, float y, float w, float h, float lagRatio, float ratio, Color fill, string label)
        {
            Box(parent, x, y, w, h, new Color32(28, 32, 42, 255));
            Box(parent, x, y, w * Mathf.Clamp01(lagRatio), h, new Color(1f, 1f, 1f, 0.45f));
            Box(parent, x, y, w * Mathf.Clamp01(ratio), h, fill);
            Text(parent, label, x + 8, y, w - 16, h, Mathf.RoundToInt(Mathf.Max(11, h - 5)), Color.white, true);
        }

        private void OnGUI()
        {
            if (popupStyle == null)
            {
                popupStyle = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            if (bannerTimer > 0f && !string.IsNullOrEmpty(bannerText))
            {
                var bs = new GUIStyle(popupStyle) { fontSize = 30 };
                bs.normal.textColor = new Color(bannerColor.r, bannerColor.g, bannerColor.b, Mathf.Clamp01(bannerTimer));
                GUI.Label(new Rect(Screen.width * 0.2f, Screen.height * 0.14f, Screen.width * 0.6f, 48f), bannerText, bs);
            }
            foreach (var p in popups)
            {
                Vector3 sp = cam.WorldToScreenPoint(p.WorldPos);
                if (sp.z < 0f) continue;
                popupStyle.normal.textColor = new Color(p.Color.r, p.Color.g, p.Color.b, Mathf.Clamp01(p.Life / p.MaxLife));
                GUI.Label(new Rect(sp.x - 120f, Screen.height - sp.y - 20f, 240f, 36f), p.Text, popupStyle);
            }
        }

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
