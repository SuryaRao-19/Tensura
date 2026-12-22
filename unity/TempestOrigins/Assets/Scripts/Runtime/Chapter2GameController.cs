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
    /// Full playable Chapter 2 (Act 02: Village of the Weak) multi-room HD-2D runtime:
    /// jura_path (Direwolf scouts) -> goblin_village (Rigurd, Gobta, Barricade defense)
    /// -> wolf_glade (Direwolf Alpha JRPG BossBattle + Ranga Naming Pact!).
    /// Uses 100% retained uGUI overlays (FieldHudUI, ShrineOverlayUI, ConstellationOverlayUI, DialogueStageUI).
    /// </summary>
    public sealed class Chapter2GameController : MonoBehaviour
    {
        private sealed class WolfScout
        {
            public GameObject Go;
            public Hd2dSpriteAnimator Anim;
            public SpriteRenderer Sr;
            public Vector2 PosPx;
            public float Hp = 52f;
            public float HitFlash;
            public float AtkCd = 1.6f;
            public bool Dead;
        }

        private static string ResumeRoomId = "jura_path";
        private static bool ReturningFromBoss;

        private Chapter2Room room;
        private SaveV3Envelope save;
        private readonly HashSet<string> flags = new HashSet<string>();
        private readonly HashSet<string> visited = new HashSet<string> { "jura_path" };
        private readonly List<WolfScout> scouts = new List<WolfScout>();

        private Vector2 playerPx = new Vector2(112f, 256f);
        private Vector2 facing = Vector2.right;
        private float hp = 120f, hpLag = 120f, mp = 50f, sta = 100f;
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
        private bool inDialogue;
        private bool closingAfterBoss;

        private void Awake()
        {
            var kernel = GameKernel.Instance;
            save = kernel?.Active ?? SeasonSaves.New(1, "Normal");
            foreach (var f in save.StoryFlags) flags.Add(f);

            cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Ch2 Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                cam = cg.GetComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5.0f;
            cam.backgroundColor = new Color(0.05f, 0.09f, 0.07f, 1f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var gLight = FindAnyObjectByType<Light2D>();
            if (gLight == null)
            {
                var lg = new GameObject("Global Light 2D");
                gLight = lg.AddComponent<Light2D>();
                gLight.lightType = Light2D.LightType.Global;
            }
            gLight.color = new Color(0.92f, 0.94f, 0.86f, 1f);
            gLight.intensity = 0.78f;

            var vol = gameObject.AddComponent<Volume>();
            bloomProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = bloomProfile.Add<Bloom>(true);
            bloom.threshold.value = 0.95f;
            bloom.intensity.value = 0.35f;
            vol.sharedProfile = bloomProfile;
            vol.isGlobal = true;

            sfx = gameObject.AddComponent<ProceduralSfx>();
            if (kernel != null) sfx.ApplySettings(kernel.Settings);
            sfx.SetZoneMusic("goblin_village");
            particles = gameObject.AddComponent<ParticleBurstSystem>();

            var dAsset = Resources.Load<TextAsset>("Data/dialogues/c2");
            if (dAsset != null) graph = DialogueGraph.Load(dAsset.text, "c2");
            session = new DialogueSession(new HashSet<string>(save.ReadDialogue));
            stageUi = new DialogueStageUI(transform, session, kernel?.Settings ?? new GameSettingsData(), sfx);

            hud = new FieldHudUI(
                transform, sfx,
                () => ShowBanner("Weaken scouts or fight the Direwolf Alpha!", 2.0f),
                OpenShrine,
                () => ShowBanner("Open Settings from Main Menu.", 1.8f),
                () => sfx.ToggleMute(),
                ReturnMenu,
                (sid) => CastBolt(sid));
            shrine = new ShrineOverlayUI(transform, sfx);
            if (kernel?.Tree != null)
            {
                constellation = new ConstellationOverlayUI(transform, kernel.Tree, sfx, (ok, msg) =>
                {
                    if (ok && kernel.Active != null) save = kernel.Active;
                    if (!string.IsNullOrEmpty(msg)) ShowBanner(msg, 2.2f);
                });
            }

            if (ReturningFromBoss && BossLaunchContext.VictoryAchieved && BossLaunchContext.CompletedBossId == "direwolf_alpha")
            {
                ReturningFromBoss = false;
                flags.Add("c2_ranga_named");
                SeasonCampaignCatalog.ApplyActCompletion(save, SeasonCampaignCatalog.Get(2));
                if (kernel?.Active != null) kernel.ApplyTraining(save);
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

        private void EnterRoom(string id)
        {
            if (!Chapter2Data.Rooms.TryGetValue(id, out var next)) next = Chapter2Data.Rooms["jura_path"];
            room = next;
            ResumeRoomId = id;
            visited.Add(id);

            scouts.Clear();
            if (worldRoot != null) Destroy(worldRoot);
            worldRoot = new GameObject("Ch2_" + id);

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
                ["idle"] = (0, 4, 8f), ["hop"] = (1, 6, 9f), ["attack"] = (2, 4, 12f)
            }, 34f);
            heroAnim.SetSortingOrder(WorldPropFactory.YSort(playerPx.y));
            WorldPropFactory.AttachShadow(heroGo.transform, 1.05f, -0.34f);
            var hl = new GameObject("HeroLight");
            hl.transform.SetParent(heroGo.transform, false);
            var l2 = hl.AddComponent<Light2D>();
            l2.lightType = Light2D.LightType.Point;
            l2.color = new Color(0.55f, 0.88f, 1f);
            l2.intensity = 0.6f;
            l2.pointLightOuterRadius = 3.2f;

            // Populate room-specific NPCs & encounters
            if (id == "jura_path" && !flags.Contains("c2_scouts"))
            {
                SpawnScout(new Vector2(440f, 200f));
                SpawnScout(new Vector2(540f, 300f));
            }
            else if (id == "goblin_village")
            {
                SpawnNpc("Rigurd", "rigurd", 64, 64, Chapter2Data.RigurdPx.X, Chapter2Data.RigurdPx.Y);
                SpawnNpc("Gobta", "gobta", 64, 64, Chapter2Data.GobtaPx.X, Chapter2Data.GobtaPx.Y);
                WorldPropFactory.SpawnBarricade(worldRoot.transform,
                    room.ToUnity(Chapter2Data.BarricadePx.X, Chapter2Data.BarricadePx.Y).Ux,
                    room.ToUnity(Chapter2Data.BarricadePx.X, Chapter2Data.BarricadePx.Y).Uy,
                    Chapter2Data.BarricadePx.Y, flags.Contains("c2_barricade"));
            }
            else if (id == "wolf_glade")
            {
                string sp = flags.Contains("c2_ranga_named") ? "ranga" : "direwolf";
                SpawnNpc("DirewolfAlpha", sp, 80, 64, Chapter2Data.AlphaSpotPx.X, Chapter2Data.AlphaSpotPx.Y);
                var au = room.ToUnity(Chapter2Data.AlphaSpotPx.X, Chapter2Data.AlphaSpotPx.Y);
                WorldPropFactory.SpawnBossSeal(worldRoot.transform, "AlphaSeal", au.Ux, au.Uy, new Color(0.68f, 0.50f, 1f));
            }

            if (room.EastExitPx.X > 0f) { var eu = room.ToUnity(room.EastExitPx.X, room.EastExitPx.Y); WorldPropFactory.SpawnExit(worldRoot.transform, "EastExit", true, eu.Ux, eu.Uy, room.EastExitPx.Y); }
            if (room.WestExitPx.X > 0f) { var wu = room.ToUnity(room.WestExitPx.X, room.WestExitPx.Y); WorldPropFactory.SpawnExit(worldRoot.transform, "WestExit", false, wu.Ux, wu.Uy, room.WestExitPx.Y); }
            { var su = room.ToUnity(room.ShrinePx.X, room.ShrinePx.Y); WorldPropFactory.SpawnShrine(worldRoot.transform, su.Ux, su.Uy, room.ShrinePx.Y); }

            SyncHero();
            ShowBanner(room.DisplayName, 2.5f);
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

        private void SpawnScout(Vector2 posPx)
        {
            var go = new GameObject("DirewolfScout");
            go.transform.SetParent(worldRoot.transform, false);
            var anim = go.AddComponent<Hd2dSpriteAnimator>();
            anim.Initialize("direwolf", 80, 64, new Dictionary<string, (int, int, float)>
            {
                ["idle"] = (0, 4, 6f), ["run"] = (1, 4, 10f)
            }, 46f);
            anim.SetSortingOrder(WorldPropFactory.YSort(posPx.y));
            WorldPropFactory.AttachShadow(go.transform, 1.35f, -0.38f);
            scouts.Add(new WolfScout { Go = go, Anim = anim, Sr = go.GetComponent<SpriteRenderer>(), PosPx = posPx });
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
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (bannerTimer > 0f) bannerTimer -= dt;
            if (room != null && UnityEngine.Random.value < dt * 5f)
            {
                Color ff = room.Id == "wolf_glade" ? new Color(0.55f, 0.85f, 1f) : new Color(0.85f, 1f, 0.62f);
                particles.EmitUpwardEmbers(new Vector3(UnityEngine.Random.Range(2f, 22f), UnityEngine.Random.Range(2f, 12f), 0f), ff, 1, 0.25f);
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
                    if (closingAfterBoss)
                    {
                        closingAfterBoss = false;
                        ShowBanner("Chapter 2 Complete! Opening Chapter 3: Dwargon...", 2.8f);
                        if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter3");
                        else SceneManager.LoadScene("Chapter3");
                        return;
                    }
                }
                return;
            }

            if (atkCd > 0f) atkCd -= dt;
            if (invulnCd > 0f) invulnCd -= dt;
            hpLag = Mathf.MoveTowards(hpLag, hp, dt * 40f);
            mp = Mathf.Min(50f, mp + dt * 2.2f);
            sta = Mathf.Min(100f, sta + dt * 18f);

            if (Pressed(Key.Tab)) { OpenShrine(); return; }
            if (Pressed(Key.Escape)) { ReturnMenu(); return; }
            if (Pressed(Key.M)) { sfx.ToggleMute(); }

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

            if (Pressed(Key.J) && atkCd <= 0f) { atkCd = 0.26f; AttackScouts(28f, 58f); }
            if (Pressed(Key.Digit1)) CastBolt("water_blade");
            if (Pressed(Key.E) || Pressed(Key.Enter)) Interact();

            UpdateScouts(dt);
            SyncHero();
            UpdateHud();
        }

        private void AttackScouts(float dmg, float range)
        {
            heroAnim.Play("attack", false);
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
                        save.Progression.Coins += 20;
                        PlayerProgression.GainXp(save.Progression, 45);
                    }
                }
                if (!s.Dead) alive++;
            }
            if (room.Id == "jura_path" && alive == 0 && !flags.Contains("c2_scouts"))
            {
                flags.Add("c2_scouts");
                sfx.Play("levelup");
                ShowBanner("Scouts cleared! Head east to Goblin Village.", 2.6f);
            }
        }

        private void CastBolt(string sid)
        {
            if (mp < 4f) return;
            mp -= 4f;
            sfx.Play("cast");
            AttackScouts(36f, 110f);
        }

        private void UpdateScouts(float dt)
        {
            foreach (var s in scouts)
            {
                if (s.Dead) continue;
                if (s.HitFlash > 0f) { s.HitFlash -= dt; s.Sr.color = s.HitFlash > 0f ? new Color(1f, 0.5f, 0.5f) : Color.white; }
                Vector2 toP = playerPx - s.PosPx;
                float d = toP.magnitude;
                if (d < 220f && d > 36f)
                {
                    s.PosPx += toP.normalized * 54f * dt;
                    s.Anim.Play("run", true);
                    s.Anim.SetFlipX(toP.x < 0f);
                }
                s.AtkCd -= dt;
                if (d <= 44f && s.AtkCd <= 0f && invulnCd <= 0f)
                {
                    s.AtkCd = 1.6f;
                    invulnCd = 0.5f;
                    hp = Mathf.Max(1f, hp - 10f);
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
                hp = hpLag = 120f; mp = 50f; sfx.Play("shrine"); OpenShrine(); return;
            }
            if (room.Id == "goblin_village")
            {
                if (Vector2.Distance(playerPx, new Vector2(Chapter2Data.RigurdPx.X, Chapter2Data.RigurdPx.Y)) <= 48f)
                {
                    flags.Add("c2_rigurd");
                    StartDialogue("c2_open", false);
                    return;
                }
                if (Vector2.Distance(playerPx, new Vector2(Chapter2Data.BarricadePx.X, Chapter2Data.BarricadePx.Y)) <= 48f)
                {
                    flags.Add("c2_barricade");
                    sfx.Play("shrine");
                    ShowBanner("Barricade reinforced! Head east to Direwolf Glade.", 2.6f);
                    return;
                }
            }
            if (room.Id == "wolf_glade" && Vector2.Distance(playerPx, new Vector2(Chapter2Data.AlphaSpotPx.X, Chapter2Data.AlphaSpotPx.Y)) <= 62f)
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
            if (room.EastExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.EastExitPx.X, room.EastExitPx.Y)) <= 44f)
            {
                if (room.Id == "jura_path" && !flags.Contains("c2_scouts"))
                {
                    ShowBanner("Defeat the Direwolf scouts first!", 2.0f);
                    return;
                }
                EnterRoom(room.EastId);
                return;
            }
            if (room.WestExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.WestExitPx.X, room.WestExitPx.Y)) <= 44f)
            {
                EnterRoom(room.WestId);
            }
        }

        private void OpenShrine()
        {
            shrine.Open(room.DisplayName, save.Progression, new[] { "water_blade", "body_slam", "sticky_thread" }, visited,
                () => { },
                () => constellation?.Open(save) == true,
                (rid) => { if (Chapter2Data.Rooms.ContainsKey(rid)) EnterRoom(rid); },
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
            else if (room.Id == "goblin_village" && Vector2.Distance(playerPx, new Vector2(Chapter2Data.RigurdPx.X, Chapter2Data.RigurdPx.Y)) <= 48f) hint = "[E] Speak with Elder Rigurd";
            else if (room.Id == "goblin_village" && Vector2.Distance(playerPx, new Vector2(Chapter2Data.BarricadePx.X, Chapter2Data.BarricadePx.Y)) <= 48f) hint = "[E] Reinforce Barricade";
            else if (room.Id == "wolf_glade" && Vector2.Distance(playerPx, new Vector2(Chapter2Data.AlphaSpotPx.X, Chapter2Data.AlphaSpotPx.Y)) <= 62f) hint = flags.Contains("c2_ranga_named") ? "[E] Advance to Act 03: Dwargon" : "[E] Challenge Direwolf Alpha (JRPG Boss)";
            else if (room.EastExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.EastExitPx.X, room.EastExitPx.Y)) <= 44f) hint = "[E] Continue East";
            else if (room.WestExitPx.X > 0f && Vector2.Distance(playerPx, new Vector2(room.WestExitPx.X, room.WestExitPx.Y)) <= 44f) hint = "[E] Return West";

            hud.UpdateView(
                "RIMURU  •  ACT 02", save.Progression.Level, save.Progression.Coins,
                hp, hpLag, 120, mp, 50, sta, 100f,
                room.DisplayName, save.CollectedEchoes.Count,
                Chapter2Data.ObjectiveText(room.Id, flags),
                "→ East", flags.Contains("c2_ranga_named") ? "Ranga Named ✓" : "Goblin Village",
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
