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
    /// Playable Chapter 3 (Act 03: Armed Nation of Dwargon) multi-room HD-2D runtime:
    /// trade_road -> dwargon_gate (King Gazel) -> dwargon_smithy (Kaijin)
    /// -> dwargon_mine (Magisteel Ore + Armorsaurus JRPG BossBattle -> Act 04: Shizu &amp; Ifrit!).
    /// </summary>
    public sealed class Chapter3GameController : MonoBehaviour
    {
        private static string ResumeRoomId = "trade_road";
        private static bool ReturningFromBoss;

        private Chapter2Room room;
        private SaveV3Envelope save;
        private readonly HashSet<string> flags = new HashSet<string>();
        private readonly HashSet<string> visited = new HashSet<string> { "trade_road" };
        private int oreCollected;

        private Vector2 playerPx = new Vector2(112f, 256f);
        private float hp = 140f, hpLag = 140f, mp = 60f, sta = 100f;
        private float stepCd, bannerTimer;
        private string bannerText = "";

        private Camera cam;
        private GameObject worldRoot, heroGo;
        private Hd2dSpriteAnimator heroAnim;
        private ProceduralSfx sfx;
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
                var cg = new GameObject("Ch3 Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                cam = cg.GetComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5.0f;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f, 1f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var gLight = FindAnyObjectByType<Light2D>();
            if (gLight == null)
            {
                var lg = new GameObject("Global Light 2D");
                gLight = lg.AddComponent<Light2D>();
                gLight.lightType = Light2D.LightType.Global;
            }
            gLight.color = new Color(0.95f, 0.88f, 0.80f, 1f);
            gLight.intensity = 0.78f;

            var vol = gameObject.AddComponent<Volume>();
            bloomProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = bloomProfile.Add<Bloom>(true);
            bloom.threshold.value = 0.90f;
            bloom.intensity.value = 0.42f;
            vol.sharedProfile = bloomProfile;
            vol.isGlobal = true;

            sfx = gameObject.AddComponent<ProceduralSfx>();
            if (kernel != null) sfx.ApplySettings(kernel.Settings);
            sfx.SetZoneMusic("tempest_square");

            var dAsset = Resources.Load<TextAsset>("Data/dialogues/c3");
            if (dAsset != null) graph = DialogueGraph.Load(dAsset.text, "c3");
            session = new DialogueSession(new HashSet<string>(save.ReadDialogue));
            stageUi = new DialogueStageUI(transform, session, kernel?.Settings ?? new GameSettingsData(), sfx);

            hud = new FieldHudUI(
                transform, sfx,
                () => ShowBanner("Defeat Armorsaurus inside the mine!", 2.0f),
                OpenShrine,
                () => ShowBanner("Open Settings from Main Menu.", 1.8f),
                () => sfx.ToggleMute(),
                ReturnMenu,
                (sid) => ShowBanner("Use skills inside Boss Battles & Cave encounters!", 1.8f));
            shrine = new ShrineOverlayUI(transform, sfx);
            if (kernel?.Tree != null)
            {
                constellation = new ConstellationOverlayUI(transform, kernel.Tree, sfx, (ok, msg) =>
                {
                    if (ok && kernel.Active != null) save = kernel.Active;
                    if (!string.IsNullOrEmpty(msg)) ShowBanner(msg, 2.2f);
                });
            }

            if (ReturningFromBoss && BossLaunchContext.VictoryAchieved && BossLaunchContext.CompletedBossId == "armorsaurus")
            {
                ReturningFromBoss = false;
                flags.Add("c3_dwargon_arrived");
                SeasonCampaignCatalog.ApplyActCompletion(save, SeasonCampaignCatalog.Get(3));
                if (kernel?.Active != null) kernel.ApplyTraining(save);
                EnterRoom("dwargon_mine");
                StartDialogue("c3_close", true);
                return;
            }
            ReturningFromBoss = false;
            EnterRoom(string.IsNullOrEmpty(ResumeRoomId) ? "trade_road" : ResumeRoomId);
            if (room.Id == "trade_road" && flags.Add("c3_intro_seen"))
            {
                save.StoryFlags.Add("c3_intro_seen");
                StartDialogue("c3_open", false);
            }
        }

        private void EnterRoom(string id)
        {
            if (!Chapter3Data.Rooms.TryGetValue(id, out var next)) next = Chapter3Data.Rooms["trade_road"];
            room = next;
            ResumeRoomId = id;
            visited.Add(id);

            if (worldRoot != null) Destroy(worldRoot);
            worldRoot = new GameObject("Ch3_" + id);
            sfx.SetZoneMusic(id == "dwargon_mine" ? "cave" : "tempest_square");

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
            heroAnim.Initialize("rimuru_slime", 48, 40, new Dictionary<string, (int, int, float)>
            {
                ["idle"] = (0, 4, 8f), ["hop"] = (1, 6, 9f)
            }, 34f);
            heroAnim.SetSortingOrder(WorldPropFactory.YSort(playerPx.y));
            WorldPropFactory.AttachShadow(heroGo.transform, 1.05f, -0.34f);
            var hl = new GameObject("HeroLight");
            hl.transform.SetParent(heroGo.transform, false);
            var l2 = hl.AddComponent<Light2D>();
            l2.lightType = Light2D.LightType.Point;
            l2.color = id == "dwargon_smithy" ? new Color(1f, 0.72f, 0.42f) : new Color(0.55f, 0.88f, 1f);
            l2.intensity = 0.7f;
            l2.pointLightOuterRadius = 3.5f;

            if (id == "trade_road")
            {
                SpawnNpc("Gobta", "gobta", 64, 64, 300f, 224f);
            }
            else if (id == "dwargon_gate")
            {
                SpawnNpc("KingGazel", "gazel", 64, 64, Chapter3Data.GazelPx.X, Chapter3Data.GazelPx.Y);
            }
            else if (id == "dwargon_smithy")
            {
                SpawnNpc("Kaijin", "kaijin", 64, 64, Chapter3Data.KaijinPx.X, Chapter3Data.KaijinPx.Y);
            }
            else if (id == "dwargon_mine")
            {
                if (!flags.Contains("c3_ore"))
                {
                    var o1 = room.ToUnity(Chapter3Data.Ore1Px.X, Chapter3Data.Ore1Px.Y);
                    var o2 = room.ToUnity(Chapter3Data.Ore2Px.X, Chapter3Data.Ore2Px.Y);
                    WorldPropFactory.SpawnBossSeal(worldRoot.transform, "Ore1", o1.Ux, o1.Uy, new Color(0.35f, 0.90f, 1f));
                    WorldPropFactory.SpawnBossSeal(worldRoot.transform, "Ore2", o2.Ux, o2.Uy, new Color(0.35f, 0.90f, 1f));
                }
                SpawnNpc("Armorsaurus", "crystal_stalker", 64, 64, Chapter3Data.BossSpotPx.X, Chapter3Data.BossSpotPx.Y);
                var bu = room.ToUnity(Chapter3Data.BossSpotPx.X, Chapter3Data.BossSpotPx.Y);
                WorldPropFactory.SpawnBossSeal(worldRoot.transform, "BossSeal", bu.Ux, bu.Uy, new Color(1f, 0.56f, 0.34f));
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
            anim.Initialize(sheet, fw, fh, new Dictionary<string, (int, int, float)> { ["idle"] = (0, 4, 6f) }, 40f);
            anim.SetSortingOrder(WorldPropFactory.YSort(py));
            WorldPropFactory.AttachShadow(go.transform, 1.05f, -0.42f);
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
            stageUi.Open("ACT 03   ·   ARMED NATION OF DWARGON", false, room.Id, false);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (bannerTimer > 0f) bannerTimer -= dt;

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
                    if (closingAfterBoss) { closingAfterBoss = false; if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter4"); else SceneManager.LoadScene("Chapter4"); }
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
                if (stepCd <= 0f) { stepCd = 0.28f; sfx.Play("step_stone", 0.08f); }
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
                hp = hpLag = 140f; mp = 60f; sfx.Play("shrine"); OpenShrine(); return;
            }
            if (room.Id == "dwargon_gate" && Vector2.Distance(playerPx, new Vector2(Chapter3Data.GazelPx.X, Chapter3Data.GazelPx.Y)) <= 56f)
            {
                flags.Add("c3_gate");
                StartDialogue("c3_open", false);
                return;
            }
            if (room.Id == "dwargon_smithy" && Vector2.Distance(playerPx, new Vector2(Chapter3Data.KaijinPx.X, Chapter3Data.KaijinPx.Y)) <= 56f)
            {
                flags.Add("c3_kaijin");
                sfx.Play("coin");
                ShowBanner("Kaijin: Gather Magisteel Ore inside the mine!", 2.8f);
                return;
            }
            if (room.Id == "dwargon_mine")
            {
                if (!flags.Contains("c3_ore") &&
                    (Vector2.Distance(playerPx, new Vector2(Chapter3Data.Ore1Px.X, Chapter3Data.Ore1Px.Y)) <= 46f ||
                     Vector2.Distance(playerPx, new Vector2(Chapter3Data.Ore2Px.X, Chapter3Data.Ore2Px.Y)) <= 46f))
                {
                    oreCollected++;
                    sfx.Play("shatter");
                    if (oreCollected >= 2)
                    {
                        flags.Add("c3_ore");
                        ShowBanner("Magisteel Ore collected! Confront the Armorsaurus!", 2.8f);
                    }
                    else ShowBanner("Ore vein mined (1/2)!", 2.0f);
                    return;
                }
                if (Vector2.Distance(playerPx, new Vector2(Chapter3Data.BossSpotPx.X, Chapter3Data.BossSpotPx.Y)) <= 64f)
                {
                    if (!flags.Contains("c3_dwargon_arrived"))
                    {
                        ReturningFromBoss = true;
                        BossLaunchContext.Launch("armorsaurus", "Chapter3", showcase: false);
                    }
                    else { if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter4"); else SceneManager.LoadScene("Chapter4"); }
                    return;
                }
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
                (rid) => { if (Chapter3Data.Rooms.ContainsKey(rid)) EnterRoom(rid); },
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
            else if (room.Id == "dwargon_gate" && Vector2.Distance(playerPx, new Vector2(Chapter3Data.GazelPx.X, Chapter3Data.GazelPx.Y)) <= 56f) hint = "[E] Speak at Dwargon Gate";
            else if (room.Id == "dwargon_smithy" && Vector2.Distance(playerPx, new Vector2(Chapter3Data.KaijinPx.X, Chapter3Data.KaijinPx.Y)) <= 56f) hint = "[E] Speak with Kaijin";
            else if (room.Id == "dwargon_mine" && !flags.Contains("c3_ore") && (Vector2.Distance(playerPx, new Vector2(Chapter3Data.Ore1Px.X, Chapter3Data.Ore1Px.Y)) <= 46f || Vector2.Distance(playerPx, new Vector2(Chapter3Data.Ore2Px.X, Chapter3Data.Ore2Px.Y)) <= 46f)) hint = "[E] Mine Magisteel Ore";
            else if (room.Id == "dwargon_mine" && Vector2.Distance(playerPx, new Vector2(Chapter3Data.BossSpotPx.X, Chapter3Data.BossSpotPx.Y)) <= 64f) hint = "[E] Challenge Armorsaurus (JRPG Boss)";
            else if (room.EastExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.EastExitPx.X, room.EastExitPx.Y)) <= 46f) hint = "[E] Continue East";
            else if (room.WestExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.WestExitPx.X, room.WestExitPx.Y)) <= 46f) hint = "[E] Return West";

            hud.UpdateView(
                "RIMURU  •  ACT 03", save.Progression.Level, save.Progression.Coins,
                hp, hpLag, 140, mp, 60, sta, 100f,
                room.DisplayName, save.CollectedEchoes.Count,
                Chapter3Data.ObjectiveText(room.Id, flags),
                "→ East", flags.Contains("c3_dwargon_arrived") ? "Dwargon Cleared ✓" : $"Ore {oreCollected}/2",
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
