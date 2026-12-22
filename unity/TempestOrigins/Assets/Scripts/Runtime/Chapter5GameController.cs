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
    /// Playable Chapter 5 (Act 05: Six Ogre Survivors) multi-room HD-2D runtime:
    /// ogre_ruins (Benimaru/Shuna/Kurobe) -> misty_clearing (Souei/Shion) -> training_ground
    /// (Hakurou + Ogre Vanguard JRPG BossBattle -> Stronghold Tier 3 + 5 Party Assists!).
    /// </summary>
    public sealed class Chapter5GameController : MonoBehaviour
    {
        private static string ResumeRoomId = "ogre_ruins";
        private static bool ReturningFromBoss;

        private Chapter2Room room;
        private SaveV3Envelope save;
        private readonly HashSet<string> flags = new HashSet<string>();
        private readonly HashSet<string> visited = new HashSet<string> { "ogre_ruins" };

        private Vector2 playerPx = new Vector2(112f, 256f);
        private float hp = 170f, hpLag = 170f, mp = 80f, sta = 100f;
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
                var cg = new GameObject("Ch5 Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                cam = cg.GetComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5.0f;
            cam.backgroundColor = new Color(0.05f, 0.04f, 0.06f, 1f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var gLight = FindAnyObjectByType<Light2D>();
            if (gLight == null)
            {
                var lg = new GameObject("Global Light 2D");
                gLight = lg.AddComponent<Light2D>();
                gLight.lightType = Light2D.LightType.Global;
            }
            gLight.color = new Color(0.95f, 0.84f, 0.82f, 1f);
            gLight.intensity = 0.74f;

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

            var dAsset = Resources.Load<TextAsset>("Data/dialogues/c5");
            if (dAsset != null) graph = DialogueGraph.Load(dAsset.text, "c5");
            session = new DialogueSession(new HashSet<string>(save.ReadDialogue));
            stageUi = new DialogueStageUI(transform, session, kernel?.Settings ?? new GameSettingsData(), sfx);

            hud = new FieldHudUI(
                transform, sfx,
                () => ShowBanner("Challenge the Ogre Vanguard at the Courtyard!", 2.0f),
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

            if (ReturningFromBoss && BossLaunchContext.VictoryAchieved && BossLaunchContext.CompletedBossId == "ogre_vanguard")
            {
                ReturningFromBoss = false;
                flags.Add("c5_ogre_pact");
                SeasonCampaignCatalog.ApplyActCompletion(save, SeasonCampaignCatalog.Get(5));
                if (kernel?.Active != null) kernel.ApplyTraining(save);
                EnterRoom("training_ground");
                StartDialogue("c5_close", true);
                return;
            }
            ReturningFromBoss = false;
            EnterRoom(string.IsNullOrEmpty(ResumeRoomId) ? "ogre_ruins" : ResumeRoomId);
            if (room.Id == "ogre_ruins" && flags.Add("c5_intro_seen"))
            {
                save.StoryFlags.Add("c5_intro_seen");
                StartDialogue("c5_open", false);
            }
        }

        private void EnterRoom(string id)
        {
            if (!Chapter5Data.Rooms.TryGetValue(id, out var next)) next = Chapter5Data.Rooms["ogre_ruins"];
            room = next;
            ResumeRoomId = id;
            visited.Add(id);

            if (worldRoot != null) Destroy(worldRoot);
            worldRoot = new GameObject("Ch5_" + id);
            sfx.SetZoneMusic(id == "training_ground" ? (flags.Contains("c5_ogre_pact") ? "tempest_square" : "boss") : "cave");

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
            l2.color = new Color(0.65f, 0.85f, 1f);
            l2.intensity = 0.7f;
            l2.pointLightOuterRadius = 3.5f;

            if (id == "ogre_ruins")
            {
                SpawnNpc("Benimaru", "benimaru", 64, 64, Chapter5Data.BenimaruRuinsPx.X, Chapter5Data.BenimaruRuinsPx.Y);
                SpawnNpc("Shuna", "shuna", 64, 64, Chapter5Data.ShunaRuinsPx.X, Chapter5Data.ShunaRuinsPx.Y);
                SpawnNpc("Kurobe", "kurobe", 64, 64, Chapter5Data.KurobeRuinsPx.X, Chapter5Data.KurobeRuinsPx.Y);
            }
            else if (id == "misty_clearing")
            {
                SpawnNpc("Souei", "souei", 64, 64, Chapter5Data.SoueiPx.X, Chapter5Data.SoueiPx.Y);
                SpawnNpc("Shion", "shion", 64, 64, Chapter5Data.ShionPx.X, Chapter5Data.ShionPx.Y);
            }
            else if (id == "training_ground")
            {
                SpawnNpc("Hakurou", "hakurou", 64, 64, Chapter5Data.HakurouSpotPx.X, Chapter5Data.HakurouSpotPx.Y);
                SpawnNpc("Benimaru", "benimaru", 64, 64, Chapter5Data.VanguardSpotPx.X, Chapter5Data.VanguardSpotPx.Y);
                if (!flags.Contains("c5_ogre_pact"))
                {
                    var vu = room.ToUnity(Chapter5Data.VanguardSpotPx.X, Chapter5Data.VanguardSpotPx.Y);
                    WorldPropFactory.SpawnBossSeal(worldRoot.transform, "VanguardSeal", vu.Ux, vu.Uy, new Color(0.95f, 0.36f, 0.24f));
                }
                else
                {
                    SpawnNpc("Shuna", "shuna", 64, 64, 340f, 180f);
                    SpawnNpc("Shion", "shion", 64, 64, 390f, 340f);
                    SpawnNpc("Souei", "souei", 64, 64, 520f, 165f);
                    SpawnNpc("Kurobe", "kurobe", 64, 64, 520f, 345f);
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

        private void SpawnMarker(string name, float px, float py, Color col)
        {
            var u = room.ToUnity(px, py);
            var go = new GameObject(name);
            go.transform.SetParent(worldRoot.transform, false);
            go.transform.position = new Vector3(u.Ux, u.Uy, 0f);
            var tex = new Texture2D(32, 32);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(16, 16));
                    tex.SetPixel(x, y, d >= 11 && d <= 15 ? col : d < 11 ? new Color(col.r, col.g, col.b, 0.16f) : Color.clear);
                }
            tex.Apply();
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 20f);
            sr.sortingOrder = 40;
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
            stageUi.Open("ACT 05   ·   SIX OGRE SURVIVORS", false, room.Id, false);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (bannerTimer > 0f) bannerTimer -= dt;

            if (room != null && room.Id == "ogre_ruins" && UnityEngine.Random.value < dt * 7f)
            {
                particles.EmitUpwardEmbers(new Vector3(UnityEngine.Random.Range(3f, 21f), 1.5f, 0f), new Color(1f, 0.48f, 0.22f), 1, 0.6f);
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
                    if (closingAfterBoss) { closingAfterBoss = false; if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter6"); else SceneManager.LoadScene("Chapter6"); }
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
                hp = hpLag = 170f; mp = 80f; sfx.Play("shrine"); OpenShrine(); return;
            }
            if (room.Id == "ogre_ruins" && Vector2.Distance(playerPx, new Vector2(Chapter5Data.BenimaruRuinsPx.X, Chapter5Data.BenimaruRuinsPx.Y)) <= 64f)
            {
                flags.Add("c5_ogre_talk");
                StartDialogue("c5_open", false);
                return;
            }
            if (room.Id == "misty_clearing" &&
                (Vector2.Distance(playerPx, new Vector2(Chapter5Data.SoueiPx.X, Chapter5Data.SoueiPx.Y)) <= 58f ||
                 Vector2.Distance(playerPx, new Vector2(Chapter5Data.ShionPx.X, Chapter5Data.ShionPx.Y)) <= 58f))
            {
                flags.Add("c5_ambush_seen");
                sfx.Play("ui_click");
                ShowBanner("Souei: 'Show your blade at the Courtyard ahead.'", 2.4f);
                return;
            }
            if (room.Id == "training_ground" &&
                (Vector2.Distance(playerPx, new Vector2(Chapter5Data.VanguardSpotPx.X, Chapter5Data.VanguardSpotPx.Y)) <= 70f ||
                 Vector2.Distance(playerPx, new Vector2(Chapter5Data.HakurouSpotPx.X, Chapter5Data.HakurouSpotPx.Y)) <= 64f))
            {
                if (!flags.Contains("c5_ogre_pact"))
                {
                    ReturningFromBoss = true;
                    BossLaunchContext.Launch("ogre_vanguard", "Chapter5", showcase: false);
                }
                else { if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter6"); else SceneManager.LoadScene("Chapter6"); }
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
                (rid) => { if (Chapter5Data.Rooms.ContainsKey(rid)) EnterRoom(rid); },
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
            else if (room.Id == "ogre_ruins" && Vector2.Distance(playerPx, new Vector2(Chapter5Data.BenimaruRuinsPx.X, Chapter5Data.BenimaruRuinsPx.Y)) <= 64f) hint = "[E] Speak with Benimaru";
            else if (room.Id == "misty_clearing" && (Vector2.Distance(playerPx, new Vector2(Chapter5Data.SoueiPx.X, Chapter5Data.SoueiPx.Y)) <= 58f || Vector2.Distance(playerPx, new Vector2(Chapter5Data.ShionPx.X, Chapter5Data.ShionPx.Y)) <= 58f)) hint = "[E] Speak with Souei & Shion";
            else if (room.Id == "training_ground" && (Vector2.Distance(playerPx, new Vector2(Chapter5Data.VanguardSpotPx.X, Chapter5Data.VanguardSpotPx.Y)) <= 70f || Vector2.Distance(playerPx, new Vector2(Chapter5Data.HakurouSpotPx.X, Chapter5Data.HakurouSpotPx.Y)) <= 64f))
                hint = flags.Contains("c5_ogre_pact") ? "[E] Continue to Act 06: Marshland" : "[E] Duel Ogre Vanguard (JRPG Boss)";
            else if (room.EastExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.EastExitPx.X, room.EastExitPx.Y)) <= 46f) hint = "[E] Continue East";
            else if (room.WestExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.WestExitPx.X, room.WestExitPx.Y)) <= 46f) hint = "[E] Return West";

            hud.UpdateView(
                save.HumanFormUnlocked || save.StoryFlags.Contains("c4_shizu_farewell") ? "RIMURU  •  ACT 05" : "RIMURU  •  SLIME",
                save.Progression.Level, save.Progression.Coins,
                hp, hpLag, 170, mp, 80, sta, 100f,
                room.DisplayName, save.CollectedEchoes.Count,
                Chapter5Data.ObjectiveText(room.Id, flags),
                "→ East", flags.Contains("c5_ogre_pact") ? "Tier 3 ✓" : "6 Ogres",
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
