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
    /// Playable Chapter 7 (Act 07: The Orc Disaster) multi-room HD-2D runtime:
    /// marsh_frontline (Allies rally) -> orc_march (live Orc Scout skirmish) -> orc_battlefield
    /// (Gelmud + 3-Phase Orc Disaster JRPG BossBattle -> GLUTTONY evolution -> Act 08!).
    /// </summary>
    public sealed class Chapter7GameController : MonoBehaviour
    {
        private sealed class OrcUnit
        {
            public GameObject Go;
            public Hd2dSpriteAnimator Anim;
            public SpriteRenderer Sr;
            public Vector2 PosPx;
            public float Hp = 68f;
            public float HitFlash;
            public float AtkCd = 1.5f;
            public bool Dead;
        }

        private static string ResumeRoomId = "marsh_frontline";
        private static bool ReturningFromBoss;

        private Chapter2Room room;
        private SaveV3Envelope save;
        private readonly HashSet<string> flags = new HashSet<string>();
        private readonly HashSet<string> visited = new HashSet<string> { "marsh_frontline" };
        private readonly List<OrcUnit> scouts = new List<OrcUnit>();

        private Vector2 playerPx = new Vector2(112f, 256f);
        private Vector2 facing = Vector2.right;
        private float hp = 210f, hpLag = 210f, mp = 100f, sta = 100f;
        private float atkCd, invulnCd, stepCd, bannerTimer;
        private string bannerText = "";

        private Camera cam;
        private GameObject worldRoot, heroGo;
        private Hd2dSpriteAnimator heroAnim;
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
            foreach (var f in save.StoryFlags) flags.Add(f);

            cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Ch7 Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                cam = cg.GetComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5.0f;
            cam.backgroundColor = new Color(0.06f, 0.03f, 0.06f, 1f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var gLight = FindAnyObjectByType<Light2D>();
            if (gLight == null)
            {
                var lg = new GameObject("Global Light 2D");
                gLight = lg.AddComponent<Light2D>();
                gLight.lightType = Light2D.LightType.Global;
            }
            gLight.color = new Color(0.92f, 0.78f, 0.88f, 1f);
            gLight.intensity = 0.70f;

            var vol = gameObject.AddComponent<Volume>();
            bloomProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = bloomProfile.Add<Bloom>(true);
            bloom.threshold.value = 0.86f;
            bloom.intensity.value = 0.48f;
            vol.sharedProfile = bloomProfile;
            vol.isGlobal = true;

            sfx = gameObject.AddComponent<ProceduralSfx>();
            if (kernel != null) sfx.ApplySettings(kernel.Settings);
            sfx.SetZoneMusic("boss");
            particles = gameObject.AddComponent<ParticleBurstSystem>();

            var dAsset = Resources.Load<TextAsset>("Data/dialogues/c7");
            if (dAsset != null) graph = DialogueGraph.Load(dAsset.text, "c7");
            session = new DialogueSession(new HashSet<string>(save.ReadDialogue));
            stageUi = new DialogueStageUI(transform, session, kernel?.Settings ?? new GameSettingsData(), sfx);

            hud = new FieldHudUI(
                transform, sfx,
                () => ShowBanner("Devour Orc Disaster's Starved Aura inside Boss Battle!", 2.2f),
                OpenShrine,
                () => ShowBanner("Open Settings from Main Menu.", 1.8f),
                () => sfx.ToggleMute(),
                ReturnMenu,
                (sid) => CastBolt());
            shrine = new ShrineOverlayUI(transform, sfx);
            if (kernel?.Tree != null)
            {
                constellation = new ConstellationOverlayUI(transform, kernel.Tree, sfx, (ok, msg) =>
                {
                    if (ok && kernel.Active != null) save = kernel.Active;
                    if (!string.IsNullOrEmpty(msg)) ShowBanner(msg, 2.2f);
                });
            }

            if (ReturningFromBoss && BossLaunchContext.VictoryAchieved && BossLaunchContext.CompletedBossId == "orc_disaster")
            {
                ReturningFromBoss = false;
                flags.Add("c7_orc_disaster_defeated");
                SeasonCampaignCatalog.ApplyActCompletion(save, SeasonCampaignCatalog.Get(7));
                if (kernel?.Active != null) kernel.ApplyTraining(save);
                EnterRoom("orc_battlefield");
                StartDialogue("c7_close", true);
                return;
            }
            ReturningFromBoss = false;
            EnterRoom(string.IsNullOrEmpty(ResumeRoomId) ? "marsh_frontline" : ResumeRoomId);
            if (room.Id == "marsh_frontline" && flags.Add("c7_intro_seen"))
            {
                save.StoryFlags.Add("c7_intro_seen");
                StartDialogue("c7_open", false);
            }
        }

        private void EnterRoom(string id)
        {
            if (!Chapter7Data.Rooms.TryGetValue(id, out var next)) next = Chapter7Data.Rooms["marsh_frontline"];
            room = next;
            ResumeRoomId = id;
            visited.Add(id);

            scouts.Clear();
            if (worldRoot != null) Destroy(worldRoot);
            worldRoot = new GameObject("Ch7_" + id);
            sfx.SetZoneMusic(id == "orc_battlefield" && flags.Contains("c7_orc_disaster_defeated") ? "tempest_square" : "boss");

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

            playerPx = new Vector2(room.EntryPx.X, room.EntryPx.Y);
            heroGo = new GameObject("Rimuru");
            heroGo.transform.SetParent(worldRoot.transform, false);
            heroAnim = heroGo.AddComponent<Hd2dSpriteAnimator>();
            if (save.HumanFormUnlocked || save.StoryFlags.Contains("c4_shizu_farewell"))
            {
                heroAnim.Initialize("rimuru_human", 64, 64, new Dictionary<string, (int, int, float)>
                {
                    ["idle"] = (0, 4, 7f), ["hop"] = (1, 6, 10f)
                }, 40f);
            }
            else
            {
                heroAnim.Initialize("rimuru_slime", 48, 40, new Dictionary<string, (int, int, float)>
                {
                    ["idle"] = (0, 4, 8f), ["hop"] = (1, 6, 9f)
                }, 34f);
            }
            heroAnim.SetSortingOrder(WorldPropFactory.YSort(playerPx.y));
            WorldPropFactory.AttachShadow(heroGo.transform, 1.05f, -0.34f);

            var hl = new GameObject("HeroLight");
            hl.transform.SetParent(heroGo.transform, false);
            var l2 = hl.AddComponent<Light2D>();
            l2.lightType = Light2D.LightType.Point;
            l2.color = new Color(0.68f, 0.85f, 1f);
            l2.intensity = 0.68f;
            l2.pointLightOuterRadius = 3.5f;

            if (id == "marsh_frontline")
            {
                SpawnNpc("Benimaru", "benimaru", 64, 64, Chapter7Data.BenimaruPx.X, Chapter7Data.BenimaruPx.Y);
                SpawnNpc("Shion", "shion", 64, 64, Chapter7Data.ShionPx.X, Chapter7Data.ShionPx.Y);
                SpawnNpc("Ranga", "ranga", 80, 64, Chapter7Data.RangaPx.X, Chapter7Data.RangaPx.Y);
            }
            else if (id == "orc_march" && !flags.Contains("c7_scouts"))
            {
                SpawnScout(new Vector2(430f, 210f));
                SpawnScout(new Vector2(540f, 300f));
            }
            else if (id == "orc_battlefield")
            {
                if (!flags.Contains("c7_orc_disaster_defeated"))
                {
                    SpawnNpc("Gelmud", "gelmud", 64, 64, Chapter7Data.GelmudPx.X, Chapter7Data.GelmudPx.Y);
                    SpawnNpc("OrcDisaster", "orc_disaster", 96, 96, Chapter7Data.OrcDisasterSpotPx.X, Chapter7Data.OrcDisasterSpotPx.Y);
                    var ou = room.ToUnity(Chapter7Data.OrcDisasterSpotPx.X, Chapter7Data.OrcDisasterSpotPx.Y);
                    WorldPropFactory.SpawnBossSeal(worldRoot.transform, "OrcSeal", ou.Ux, ou.Uy, new Color(0.75f, 0.35f, 1f));
                }
                else
                {
                    SpawnNpc("Geld", "geld_orc", 96, 96, 480f, 256f);
                }
            }

            if (room.EastExitPx.X > 0f) { var eu = room.ToUnity(room.EastExitPx.X, room.EastExitPx.Y); WorldPropFactory.SpawnExit(worldRoot.transform, "EastExit", true, eu.Ux, eu.Uy, room.EastExitPx.Y); }
            if (room.WestExitPx.X > 0f) { var wu = room.ToUnity(room.WestExitPx.X, room.WestExitPx.Y); WorldPropFactory.SpawnExit(worldRoot.transform, "WestExit", false, wu.Ux, wu.Uy, room.WestExitPx.Y); }
            { var su = room.ToUnity(room.ShrinePx.X, room.ShrinePx.Y); WorldPropFactory.SpawnShrine(worldRoot.transform, su.Ux, su.Uy, room.ShrinePx.Y); }

            SyncHero();
            ShowBanner(room.DisplayName, 2.4f);
        }

        private void SpawnNpc(string name, string sheet, int fw, int fh, float px, float py)
        {
            var u = room.ToUnity(px, py);
            var go = new GameObject(name);
            go.transform.SetParent(worldRoot.transform, false);
            go.transform.position = new Vector3(u.Ux, u.Uy, 0f);
            var anim = go.AddComponent<Hd2dSpriteAnimator>();
            anim.Initialize(sheet, fw, fh, new Dictionary<string, (int, int, float)> { ["idle"] = (0, 4, 6f) }, fw >= 96 ? 44f : 40f);
            anim.SetSortingOrder(WorldPropFactory.YSort(py));
            WorldPropFactory.AttachShadow(go.transform, fw >= 96 ? 1.45f : 1.05f, -0.44f);
        }

        private void SpawnScout(Vector2 posPx)
        {
            var go = new GameObject("OrcScout");
            go.transform.SetParent(worldRoot.transform, false);
            var anim = go.AddComponent<Hd2dSpriteAnimator>();
            anim.Initialize("orc_scout", 64, 64, new Dictionary<string, (int, int, float)> { ["idle"] = (0, 4, 6f) }, 40f);
            anim.SetSortingOrder(WorldPropFactory.YSort(posPx.y));
            WorldPropFactory.AttachShadow(go.transform, 1.15f, -0.40f);
            scouts.Add(new OrcUnit { Go = go, Anim = anim, Sr = go.GetComponent<SpriteRenderer>(), PosPx = posPx });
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
            stageUi.Open("ACT 07   ·   THE ORC DISASTER", false, room.Id, false);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (bannerTimer > 0f) bannerTimer -= dt;
            if (atkCd > 0f) atkCd -= dt;
            if (invulnCd > 0f) invulnCd -= dt;
            hpLag = Mathf.MoveTowards(hpLag, hp, dt * 45f);
            mp = Mathf.Min(100f, mp + dt * 3f);

            if (room != null && room.Id != "marsh_frontline" && UnityEngine.Random.value < dt * 7f)
            {
                Color pcol = room.Id == "orc_battlefield" ? new Color(0.75f, 0.35f, 1f) : new Color(1f, 0.42f, 0.25f);
                particles.EmitUpwardEmbers(new Vector3(UnityEngine.Random.Range(2f, 22f), 1.5f, 0f), pcol, 1, 0.55f);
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
                stageUi.Step(dt);
                if (session.Finished)
                {
                    stageUi.Close();
                    inDialogue = false;
                    if (closingAfterBoss) { closingAfterBoss = false; ActLaunchContext.Launch(8); }
                }
                return;
            }

            if (Pressed(Key.Tab)) { OpenShrine(); return; }
            if (Pressed(Key.Escape)) { ReturnMenu(); return; }
            if (Pressed(Key.M)) sfx.ToggleMute();

            Vector2 move = Vector2.zero;
            if (Held(Key.W) || Held(Key.UpArrow)) move.y -= 1f;
            if (Held(Key.S) || Held(Key.DownArrow)) move.y += 1f;
            if (Held(Key.A) || Held(Key.LeftArrow)) move.x -= 1f;
            if (Held(Key.D) || Held(Key.RightArrow)) move.x += 1f;
            if (move.sqrMagnitude > 0.01f)
            {
                move.Normalize();
                facing = move;
                Vector2 next = playerPx + move * 124f * dt;
                if (room.WalkablePixel(next.x, next.y)) playerPx = next;
                heroAnim.Play("hop", true);
                heroAnim.SetFlipX(move.x < -0.05f);
                stepCd -= dt;
                if (stepCd <= 0f) { stepCd = 0.28f; sfx.Play("step_grass", 0.08f); }
            }
            else heroAnim.Play("idle", true);

            if (Pressed(Key.J) && atkCd <= 0f) { atkCd = 0.26f; AttackScouts(34f, 64f); }
            if (Pressed(Key.Digit1)) CastBolt();
            if (Pressed(Key.E) || Pressed(Key.Enter)) Interact();

            UpdateScouts(dt);
            SyncHero();
            UpdateHud();
        }

        private void AttackScouts(float dmg, float range)
        {
            sfx.Play("slash");
            var u = room.ToUnity(playerPx.x + facing.x * 22f, playerPx.y + facing.y * 22f);
            particles.EmitBurst(new Vector3(u.Ux, u.Uy, 0f), new Color(0.55f, 0.90f, 1f), 8, 1.0f, 3.0f, 0.25f, 0f, 0.5f);
            int alive = 0;
            foreach (var s in scouts)
            {
                if (s.Dead) continue;
                if (Vector2.Distance(playerPx, s.PosPx) <= range)
                {
                    s.Hp -= dmg;
                    s.HitFlash = 0.14f;
                    sfx.Play("hit");
                    if (s.Hp <= 0f)
                    {
                        s.Dead = true;
                        s.Go.SetActive(false);
                        save.Progression.Coins += 30;
                        PlayerProgression.GainXp(save.Progression, 65);
                    }
                }
                if (!s.Dead) alive++;
            }
            if (room.Id == "orc_march" && alive == 0 && !flags.Contains("c7_scouts"))
            {
                flags.Add("c7_scouts");
                sfx.Play("levelup");
                ShowBanner("Vanguard broken! Enter the Crater of the Starved.", 2.6f);
            }
        }

        private void CastBolt()
        {
            if (mp < 4f) return;
            mp -= 4f;
            sfx.Play("cast");
            AttackScouts(46f, 120f);
        }

        private void UpdateScouts(float dt)
        {
            foreach (var s in scouts)
            {
                if (s.Dead) continue;
                if (s.HitFlash > 0f) { s.HitFlash -= dt; s.Sr.color = s.HitFlash > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white; }
                Vector2 toP = playerPx - s.PosPx;
                float d = toP.magnitude;
                if (d < 240f && d > 38f)
                {
                    s.PosPx += toP.normalized * 52f * dt;
                    s.Anim.SetFlipX(toP.x < 0f);
                }
                s.AtkCd -= dt;
                if (d <= 46f && s.AtkCd <= 0f && invulnCd <= 0f)
                {
                    s.AtkCd = 1.5f;
                    invulnCd = 0.5f;
                    hp = Mathf.Max(1f, hp - 12f);
                    sfx.Play("hurt");
                }
                var su = room.ToUnity(s.PosPx.x, s.PosPx.y);
                s.Go.transform.position = new Vector3(su.Ux, su.Uy, 0f);
                s.Anim.SetSortingOrder(WorldPropFactory.YSort(s.PosPx.y));
            }
        }

        private void Interact()
        {
            if (Vector2.Distance(playerPx, new Vector2(room.ShrinePx.X, room.ShrinePx.Y)) <= 42f)
            {
                hp = hpLag = 210f; mp = 100f; sfx.Play("shrine"); OpenShrine(); return;
            }
            if (room.Id == "marsh_frontline" && Vector2.Distance(playerPx, new Vector2(Chapter7Data.BenimaruPx.X, Chapter7Data.BenimaruPx.Y)) <= 70f)
            {
                flags.Add("c7_rally");
                StartDialogue("c7_open", false);
                return;
            }
            if (room.Id == "orc_battlefield" && Vector2.Distance(playerPx, new Vector2(Chapter7Data.OrcDisasterSpotPx.X, Chapter7Data.OrcDisasterSpotPx.Y)) <= 74f)
            {
                if (!flags.Contains("c7_orc_disaster_defeated"))
                {
                    ReturningFromBoss = true;
                    BossLaunchContext.Launch("orc_disaster", "Chapter7", showcase: false);
                }
                else ActLaunchContext.Launch(8);
                return;
            }
            if (room.EastExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.EastExitPx.X, room.EastExitPx.Y)) <= 46f)
            {
                if (room.Id == "orc_march" && !flags.Contains("c7_scouts"))
                {
                    ShowBanner("Clear the Orc scouts first!", 2.0f);
                    return;
                }
                EnterRoom(room.EastId);
                return;
            }
            if (room.WestExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.WestExitPx.X, room.WestExitPx.Y)) <= 46f)
            {
                EnterRoom(room.WestId);
            }
        }

        private void OpenShrine()
        {
            shrine.Open(room.DisplayName, save.Progression, new[] { "water_blade", "body_slam", "sticky_thread" }, visited,
                () => { },
                () => constellation?.Open(save) == true,
                (rid) => { if (Chapter7Data.Rooms.ContainsKey(rid)) EnterRoom(rid); },
                (msg) => ShowBanner(msg, 2.0f));
        }

        private void SyncHero()
        {
            var u = room.ToUnity(playerPx.x, playerPx.y);
            heroGo.transform.position = new Vector3(u.Ux, u.Uy, 0f);
            heroAnim.SetSortingOrder(WorldPropFactory.YSort(playerPx.y));
            WorldPropFactory.FollowCamera(cam, u.Ux, u.Uy, room, Time.deltaTime);
        }

        private void UpdateHud()
        {
            hud.SetVisible(true);
            string hint = "";
            if (Vector2.Distance(playerPx, new Vector2(room.ShrinePx.X, room.ShrinePx.Y)) <= 42f) hint = "[E] Rest & Shrine";
            else if (room.Id == "marsh_frontline" && Vector2.Distance(playerPx, new Vector2(Chapter7Data.BenimaruPx.X, Chapter7Data.BenimaruPx.Y)) <= 70f) hint = "[E] Rally Allies";
            else if (room.Id == "orc_battlefield" && Vector2.Distance(playerPx, new Vector2(Chapter7Data.OrcDisasterSpotPx.X, Chapter7Data.OrcDisasterSpotPx.Y)) <= 74f)
                hint = flags.Contains("c7_orc_disaster_defeated") ? "[E] Continue to Act 08: Tempest" : "[E] Face Orc Disaster (3-Phase Boss)";
            else if (room.EastExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.EastExitPx.X, room.EastExitPx.Y)) <= 46f) hint = "[E] Continue East";
            else if (room.WestExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.WestExitPx.X, room.WestExitPx.Y)) <= 46f) hint = "[E] Return West";

            hud.UpdateView(
                flags.Contains("c7_orc_disaster_defeated") ? "RIMURU  •  GLUTTONY" : "RIMURU  •  ACT 07",
                save.Progression.Level, save.Progression.Coins,
                hp, hpLag, 210, mp, 100, sta, 100f,
                room.DisplayName, save.CollectedEchoes.Count,
                Chapter7Data.ObjectiveText(room.Id, flags),
                "→ East", flags.Contains("c7_orc_disaster_defeated") ? "Gluttony ✓" : "Orc Disaster",
                hint, bannerTimer > 0f ? bannerText : "", sfx.Muted,
                true, false, true, false, true, false);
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
