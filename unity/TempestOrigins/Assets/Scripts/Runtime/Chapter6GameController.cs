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
    /// Playable Chapter 6 (Act 06: Marshland Alliance) multi-room HD-2D runtime:
    /// marsh_gate (Treyni) -> shadow_reedbank (Souei & Gelmud) -> lizard_camp
    /// (Gabiru JRPG BossBattle -> Jura Forest Alliance -> Act 07: Orc Disaster).
    /// </summary>
    public sealed class Chapter6GameController : MonoBehaviour
    {
        private static string ResumeRoomId = "marsh_gate";
        private static bool ReturningFromBoss;

        private Chapter2Room room;
        private SaveV3Envelope save;
        private readonly HashSet<string> flags = new HashSet<string>();
        private readonly HashSet<string> visited = new HashSet<string> { "marsh_gate" };

        private Vector2 playerPx = new Vector2(112f, 256f);
        private float hp = 185f, hpLag = 185f, mp = 90f, sta = 100f;
        private float stepCd, bannerTimer;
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
                var cg = new GameObject("Ch6 Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                cam = cg.GetComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5.0f;
            cam.backgroundColor = new Color(0.03f, 0.06f, 0.07f, 1f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var gLight = FindAnyObjectByType<Light2D>();
            if (gLight == null)
            {
                var lg = new GameObject("Global Light 2D");
                gLight = lg.AddComponent<Light2D>();
                gLight.lightType = Light2D.LightType.Global;
            }
            gLight.color = new Color(0.76f, 0.96f, 0.94f, 1f);
            gLight.intensity = 0.72f;

            var vol = gameObject.AddComponent<Volume>();
            bloomProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = bloomProfile.Add<Bloom>(true);
            bloom.threshold.value = 0.88f;
            bloom.intensity.value = 0.44f;
            vol.sharedProfile = bloomProfile;
            vol.isGlobal = true;

            sfx = gameObject.AddComponent<ProceduralSfx>();
            if (kernel != null) sfx.ApplySettings(kernel.Settings);
            sfx.SetZoneMusic("cave");
            particles = gameObject.AddComponent<ParticleBurstSystem>();

            var dAsset = Resources.Load<TextAsset>("Data/dialogues/c6");
            if (dAsset != null) graph = DialogueGraph.Load(dAsset.text, "c6");
            session = new DialogueSession(new HashSet<string>(save.ReadDialogue));
            stageUi = new DialogueStageUI(transform, session, kernel?.Settings ?? new GameSettingsData(), sfx);

            hud = new FieldHudUI(
                transform, sfx,
                () => ShowBanner("Challenge Gabiru at the Causeway Camp!", 2.0f),
                OpenShrine,
                () => ShowBanner("Open Settings from Main Menu.", 1.8f),
                () => sfx.ToggleMute(),
                ReturnMenu,
                (sid) => ShowBanner("Use skills inside Boss Battles!", 1.8f));
            shrine = new ShrineOverlayUI(transform, sfx);
            if (kernel?.Tree != null)
            {
                constellation = new ConstellationOverlayUI(transform, kernel.Tree, sfx, (ok, msg) =>
                {
                    if (ok && kernel.Active != null) save = kernel.Active;
                    if (!string.IsNullOrEmpty(msg)) ShowBanner(msg, 2.2f);
                });
            }

            if (ReturningFromBoss && BossLaunchContext.VictoryAchieved && BossLaunchContext.CompletedBossId == "gabiru")
            {
                ReturningFromBoss = false;
                flags.Add("c6_marsh_alliance");
                SeasonCampaignCatalog.ApplyActCompletion(save, SeasonCampaignCatalog.Get(6));
                if (kernel?.Active != null) kernel.ApplyTraining(save);
                EnterRoom("lizard_camp");
                StartDialogue("c6_close", true);
                return;
            }
            ReturningFromBoss = false;
            EnterRoom(string.IsNullOrEmpty(ResumeRoomId) ? "marsh_gate" : ResumeRoomId);
            if (room.Id == "marsh_gate" && flags.Add("c6_intro_seen"))
            {
                save.StoryFlags.Add("c6_intro_seen");
                StartDialogue("c6_open", false);
            }
        }

        private void EnterRoom(string id)
        {
            if (!Chapter6Data.Rooms.TryGetValue(id, out var next)) next = Chapter6Data.Rooms["marsh_gate"];
            room = next;
            ResumeRoomId = id;
            visited.Add(id);

            if (worldRoot != null) Destroy(worldRoot);
            worldRoot = new GameObject("Ch6_" + id);
            sfx.SetZoneMusic(id == "lizard_camp" ? (flags.Contains("c6_marsh_alliance") ? "tempest_square" : "boss") : "cave");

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
            l2.color = new Color(0.50f, 0.94f, 0.90f);
            l2.intensity = 0.65f;
            l2.pointLightOuterRadius = 3.5f;

            if (id == "marsh_gate")
            {
                SpawnNpc("Treyni", "treyni", 64, 64, Chapter6Data.TreyniPx.X, Chapter6Data.TreyniPx.Y);
            }
            else if (id == "shadow_reedbank")
            {
                SpawnNpc("Souei", "souei", 64, 64, Chapter6Data.SoueiPx.X, Chapter6Data.SoueiPx.Y);
                if (!flags.Contains("c6_gelmud_seen"))
                    SpawnNpc("Gelmud", "gelmud", 64, 64, Chapter6Data.GelmudPx.X, Chapter6Data.GelmudPx.Y);
            }
            else if (id == "lizard_camp")
            {
                SpawnNpc("Gabiru", "gabiru", 64, 64, Chapter6Data.GabiruSpotPx.X, Chapter6Data.GabiruSpotPx.Y);
                if (!flags.Contains("c6_marsh_alliance"))
                {
                    var gu = room.ToUnity(Chapter6Data.GabiruSpotPx.X, Chapter6Data.GabiruSpotPx.Y);
                    WorldPropFactory.SpawnBossSeal(worldRoot.transform, "GabiruSeal", gu.Ux, gu.Uy, new Color(0.28f, 0.78f, 1f));
                }
                else
                {
                    SpawnNpc("Treyni", "treyni", 64, 64, 340f, 200f);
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
            anim.Initialize(sheet, fw, fh, new Dictionary<string, (int, int, float)> { ["idle"] = (0, 4, 7f) }, 40f);
            anim.SetSortingOrder(WorldPropFactory.YSort(py));
            WorldPropFactory.AttachShadow(go.transform, 1.05f, -0.44f);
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
            stageUi.Open("ACT 06   ·   MARSHLAND ALLIANCE", false, room.Id, false);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (bannerTimer > 0f) bannerTimer -= dt;

            if (room != null && UnityEngine.Random.value < dt * 5f)
            {
                particles.EmitUpwardEmbers(new Vector3(UnityEngine.Random.Range(2f, 22f), UnityEngine.Random.Range(2f, 12f), 0f),
                    new Color(0.42f, 0.96f, 0.85f), 1, 0.25f);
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
                    if (closingAfterBoss) { closingAfterBoss = false; if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter7"); else SceneManager.LoadScene("Chapter7"); }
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
                Vector2 next = playerPx + move * 124f * dt;
                if (room.WalkablePixel(next.x, next.y)) playerPx = next;
                heroAnim.Play("hop", true);
                heroAnim.SetFlipX(move.x < -0.05f);
                stepCd -= dt;
                if (stepCd <= 0f) { stepCd = 0.28f; sfx.Play("step_grass", 0.08f); }
            }
            else heroAnim.Play("idle", true);

            if (Pressed(Key.E) || Pressed(Key.Enter)) Interact();
            SyncHero();
            UpdateHud();
        }

        private void Interact()
        {
            if (Vector2.Distance(playerPx, new Vector2(room.ShrinePx.X, room.ShrinePx.Y)) <= 42f)
            {
                hp = hpLag = 185f; mp = 90f; sfx.Play("shrine"); OpenShrine(); return;
            }
            if (room.Id == "marsh_gate" && Vector2.Distance(playerPx, new Vector2(Chapter6Data.TreyniPx.X, Chapter6Data.TreyniPx.Y)) <= 64f)
            {
                flags.Add("c6_treyni_talk");
                StartDialogue("c6_open", false);
                return;
            }
            if (room.Id == "shadow_reedbank" &&
                (Vector2.Distance(playerPx, new Vector2(Chapter6Data.SoueiPx.X, Chapter6Data.SoueiPx.Y)) <= 60f ||
                 Vector2.Distance(playerPx, new Vector2(Chapter6Data.GelmudPx.X, Chapter6Data.GelmudPx.Y)) <= 64f))
            {
                flags.Add("c6_gelmud_seen");
                var g = worldRoot.transform.Find("Gelmud");
                if (g != null) g.gameObject.SetActive(false);
                sfx.Play("ui_click");
                ShowBanner("Gelmud fled! Souei: 'Gabiru awaits at the Causeway Camp.'", 2.6f);
                return;
            }
            if (room.Id == "lizard_camp" && Vector2.Distance(playerPx, new Vector2(Chapter6Data.GabiruSpotPx.X, Chapter6Data.GabiruSpotPx.Y)) <= 68f)
            {
                if (!flags.Contains("c6_marsh_alliance"))
                {
                    ReturningFromBoss = true;
                    BossLaunchContext.Launch("gabiru", "Chapter6", showcase: false);
                }
                else { if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter7"); else SceneManager.LoadScene("Chapter7"); }
                return;
            }
            if (room.EastExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.EastExitPx.X, room.EastExitPx.Y)) <= 46f)
            {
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
                (rid) => { if (Chapter6Data.Rooms.ContainsKey(rid)) EnterRoom(rid); },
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
            else if (room.Id == "marsh_gate" && Vector2.Distance(playerPx, new Vector2(Chapter6Data.TreyniPx.X, Chapter6Data.TreyniPx.Y)) <= 64f) hint = "[E] Speak with Treyni";
            else if (room.Id == "shadow_reedbank" && (Vector2.Distance(playerPx, new Vector2(Chapter6Data.SoueiPx.X, Chapter6Data.SoueiPx.Y)) <= 60f || Vector2.Distance(playerPx, new Vector2(Chapter6Data.GelmudPx.X, Chapter6Data.GelmudPx.Y)) <= 64f)) hint = "[E] Confront Shadows w/ Souei";
            else if (room.Id == "lizard_camp" && Vector2.Distance(playerPx, new Vector2(Chapter6Data.GabiruSpotPx.X, Chapter6Data.GabiruSpotPx.Y)) <= 68f)
                hint = flags.Contains("c6_marsh_alliance") ? "[E] Continue to Act 07: Orc Disaster" : "[E] Duel Gabiru (JRPG Boss)";
            else if (room.EastExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.EastExitPx.X, room.EastExitPx.Y)) <= 46f) hint = "[E] Continue East";
            else if (room.WestExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.WestExitPx.X, room.WestExitPx.Y)) <= 46f) hint = "[E] Return West";

            hud.UpdateView(
                "RIMURU  •  ACT 06",
                save.Progression.Level, save.Progression.Coins,
                hp, hpLag, 185, mp, 90, sta, 100f,
                room.DisplayName, save.CollectedEchoes.Count,
                Chapter6Data.ObjectiveText(room.Id, flags),
                "→ East", flags.Contains("c6_marsh_alliance") ? "Alliance ✓" : "Marshland",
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
