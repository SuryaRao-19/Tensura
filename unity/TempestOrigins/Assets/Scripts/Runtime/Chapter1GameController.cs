using System;
using System.Collections.Generic;
using System.IO;
using TempestOrigins.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Full, canon-faithful playable Chapter 1 runtime for Tempest Origins:
    /// Prologue (Second Life -> Crossing -> Awakening) -> Storm Dragon Cave
    /// (cave_entry -> cave_pool -> cave_depths -> veldora_chamber + optional serpent_pit)
    /// with painted terrain, exact ASCII tile collision, Predator skill absorption,
    /// Echo Stone duets (4/4 -> Echo Pearl), Black Serpent boss, Veldora pact, and Daylight Recap.
    /// Zero out-of-order characters (no Shuna, Gobta, Direwolves, or Human Form in Chapter 1).
    /// </summary>
    public sealed class Chapter1GameController : MonoBehaviour
    {
        private enum GamePhase
        {
            ProloguePlatform,
            PrologueDialogue,
            Playing,
            Dialogue,
            EchoDuet,
            Shrine,
            Settings,
            Recap,
            Dead
        }

        private sealed class FoeActor
        {
            public Chapter1Patrol Def;
            public GameObject Go;
            public Hd2dSpriteAnimator Anim;
            public SpriteRenderer Sr;
            public Light2D Glow;
            public Vector2 HomePx;
            public Vector2 PosPx;
            public float Hp;
            public float MaxHp;
            public float AttackTimer;
            public float TelegraphTimer;
            public Vector2 TelegraphDir;
            public float HitFlash;
            public float StunTimer;
            public float RespawnCheck;
            public bool Defeated;
            public bool Absorbed;
            public bool Aggro;
            public GameObject PreyMark;
        }

        private sealed class Projectile
        {
            public GameObject Go;
            public Vector2 PosWorld;
            public Vector2 Vel;
            public float Damage;
            public float Life;
            public string SkillId;
            public bool Friendly;
            public float Radius;
        }

        private sealed class FloatingText
        {
            public Vector2 WorldPos;
            public string Text;
            public Color Color;
            public float Life;
            public float MaxLife;
        }

        // Core state
        private GamePhase _phase = GamePhase.PrologueDialogue;
        private Chapter1SaveData _save;
        private GameSettingsData _settings;
        private string _savePath;
        private string _settingsPath;
        private Chapter1Room _room;
        private string _anchorRoomId = "cave_entry";
        private readonly HashSet<string> _flags = new HashSet<string>();
        private readonly HashSet<string> _memories = new HashSet<string>();
        private readonly HashSet<string> _echoes = new HashSet<string>();
        private readonly HashSet<string> _skills = new HashSet<string> { "water_blade" };
        private readonly HashSet<string> _claimed = new HashSet<string>();
        private readonly HashSet<string> _visited = new HashSet<string>();

        // Player state (in Godot pixel space inside current room for 1:1 math w/ Chapter1Room)
        private Vector2 _playerPx;
        private Vector2 _facing = Vector2.right;
        private float _hp = 100f;
        private float _hpLag = 100f;
        private float _mp = 40f;
        private float _sta = 100f;
        private float _staDelay;
        private float _dodgeTimer;
        private Vector2 _dodgeDir;
        private float _attackCooldown;
        private float _heavyCharge;
        private bool _chargingHeavy;
        private bool _guarding;
        private float _guardWindow;
        private float _guardRearm;
        private float _invulnTimer;
        private float _hitFlash;
        private float _hitstop;
        private float _shakeTime;
        private float _shakeMag;
        private float _stepTimer;
        private float _elapsed;
        private float _animClock;
        private float _bannerTimer;
        private string _bannerText = string.Empty;
        private readonly Dictionary<string, float> _skillCooldowns = new Dictionary<string, float>();

        // World objects
        private Camera _cam;
        private Light2D _globalLight;
        private Light2D _heroLight;
        private GameObject _worldRoot;
        private GameObject _heroGo;
        private Hd2dSpriteAnimator _heroAnim;
        private GameObject _veldoraGo;
        private GameObject _veldoraSealGo;
        private readonly List<GameObject> _landmarkGos = new List<GameObject>();
        private readonly List<GameObject> _echoGos = new List<GameObject>();
        private readonly List<FoeActor> _foes = new List<FoeActor>();
        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly List<FloatingText> _popups = new List<FloatingText>();

        // Subsystems
        private ProceduralSfx _sfx;
        private CombatVfxPool _vfxPool;
        private ParticleBurstSystem _particles;
        private Sprite _whiteTex;
        private Sprite _ringSprite;
        private Sprite _orbSprite;
        private Sprite _hexSealSprite;

        // Dialogue & modal state
        private Chapter1Line[] _recapLines = Array.Empty<Chapter1Line>();
        private DialogueGraph _prologue, _cave;
        private DialogueSession _dialogue;
        private DialogueStageUI _stage;
        private HashSet<string> _readLines;
        private string[] _talkTopics = Array.Empty<string>();
        private int _shrineTab;
        private float _duetBeat;
        private int _duetHits;
        private int _duetRequired = 2;
        private float _duetFlash;
        private string _duetStatus = string.Empty;

        // GUI styles
        private GUIStyle _titleStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _smallStyle;
        private ConstellationOverlayUI _constellation;
        private FieldHudUI _hud;
        private ShrineOverlayUI _shrineUi;
        private GUIStyle _buttonStyle;
        private GUIStyle _labelStyle;
        private Texture2D _solidTex;
        private bool _stylesReady;

        private const float VirtualW = 1280f;
        private const float VirtualH = 720f;

        private void Awake()
        {
            _savePath = Path.Combine(Application.persistentDataPath, "chapter1_save.json");
            _settingsPath = Path.Combine(Application.persistentDataPath, "settings.json");
            var kernel = GameKernel.Instance;
            _settings = kernel != null ? kernel.Settings : GameSettingsService.Load(_settingsPath);
            if (kernel?.Active != null)
                _settings.Difficulty = (GameDifficulty)Array.IndexOf(SeasonSaves.Difficulties, kernel.Active.Difficulty);

            _cam = Camera.main;
            if (_cam == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                _cam = camGo.AddComponent<Camera>();
                _cam.orthographic = true;
                _cam.orthographicSize = 5.4f;
                camGo.transform.position = new Vector3(0f, 0f, -10f);
                camGo.AddComponent<AudioListener>();
            }
            _cam.orthographic = true;
            _cam.orthographicSize = 5.2f;
            _cam.backgroundColor = new Color(0.03f, 0.04f, 0.08f, 1f);

            _globalLight = FindAnyObjectByType<Light2D>();
            if (_globalLight == null)
            {
                var lg = new GameObject("Global Light 2D");
                _globalLight = lg.AddComponent<Light2D>();
                _globalLight.lightType = Light2D.LightType.Global;
            }
            _globalLight.color = new Color(0.68f, 0.72f, 0.90f, 1f);
            _globalLight.intensity = 0.62f;

            _sfx = gameObject.AddComponent<ProceduralSfx>();
            _sfx.ApplySettings(_settings);
            _vfxPool = gameObject.AddComponent<CombatVfxPool>();
            _particles = gameObject.AddComponent<ParticleBurstSystem>();

            _prologue = DialogueGraph.Load(Resources.Load<TextAsset>("Data/dialogues/prologue").text, "prologue");
            _cave = DialogueGraph.Load(Resources.Load<TextAsset>("Data/dialogues/c1").text, "c1");
            _readLines = new HashSet<string>(kernel?.Active?.ReadDialogue ?? new HashSet<string>());
            _dialogue = new DialogueSession(_readLines);
            _stage = new DialogueStageUI(transform, _dialogue, _settings, _sfx);
            _hud = new FieldHudUI(
                transform,
                _sfx,
                () => TryPredator(),
                () => OpenShrineOverlay(),
                () => { _phase = GamePhase.Settings; _sfx.Play("ui_click"); },
                () => { _settings.Muted = _sfx.ToggleMute(); GameSettingsService.Save(_settingsPath, _settings); ShowBanner(_settings.Muted ? "Audio Muted" : "Audio Unmuted", 1.5f); },
                () => Home(),
                (sid) => { if (_phase == GamePhase.Playing && _room != null) CastSkill(sid, PlayerProgression.ComputeStats(_save.Progression, "slime")); });
            _shrineUi = new ShrineOverlayUI(transform, _sfx);
            var tree = kernel?.Tree;
            if (tree != null)
            {
                _constellation = new ConstellationOverlayUI(transform, tree, _sfx, (applied, msg) =>
                {
                    if (applied && GameKernel.Instance?.Active != null)
                    {
                        var prog = GameKernel.Instance.Active.Progression;
                        _save.Progression = prog.Clone();
                        ShowBanner(msg, 2.5f);
                    }
                    _phase = GamePhase.Shrine;
                });
            }
            BuildProceduralSprites();
            _save = kernel?.Active != null ? SeasonSaves.ToChapter(kernel.Active) : Chapter1SaveStore.LoadWithFallback(_savePath);
            ContinueGame();
            if (BossLaunchContext.VictoryAchieved && BossLaunchContext.CompletedBossId == "black_serpent")
            {
                BossLaunchContext.VictoryAchieved = false;
                BossLaunchContext.CompletedBossId = "";
                _flags.Add("serpent");
                _save.Progression.Coins += 95;
                PlayerProgression.GainXp(_save.Progression, 180);
                EnterRoom("cave_pool", "+");
                PersistSave(false);
                ShowBanner("Black Serpent defeated!  Serpent Scale + 180 XP + 95 S", 3.8f);
            }
        }

        private void BuildProceduralSprites()
        {
            _solidTex = new Texture2D(1, 1) { filterMode = FilterMode.Point };
            _solidTex.SetPixel(0, 0, Color.white);
            _solidTex.Apply();
            _whiteTex = Sprite.Create(_solidTex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

            _ringSprite = MakeRingSprite(96, 4.5f, true);
            _orbSprite = MakeOrbSprite(32);
            _hexSealSprite = MakeHexSealSprite(192);
        }

        private static Sprite MakeRingSprite(int size, float stroke, bool dashes)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            float c = size * 0.5f;
            float outer = c - 2f;
            float inner = outer - stroke;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c;
                    float dy = y + 0.5f - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Atan2(dy, dx) + Mathf.PI;
                    bool gap = dashes && ((int)(a / (Mathf.PI * 2f / 3f) * 10f) % 10 == 0);
                    if (d <= outer && d >= inner && !gap)
                        tex.SetPixel(x, y, Color.white);
                    else if (d < inner)
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.16f));
                    else
                        tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite MakeOrbSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }

        private static Sprite MakeHexSealSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var cols = new Color[size * size];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.clear;
            float c = size * 0.5f;
            float r = size * 0.44f;

            void DrawRing(float rad, float thick, Color col)
            {
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float d = Mathf.Abs(Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) - rad);
                        if (d <= thick) cols[y * size + x] = col;
                    }
                }
            }

            void DrawLine(Vector2 a, Vector2 b, float thick, Color col)
            {
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 1.5f);
                for (int i = 0; i <= steps; i++)
                {
                    Vector2 p = Vector2.Lerp(a, b, i / (float)steps);
                    int px = Mathf.RoundToInt(p.x);
                    int py = Mathf.RoundToInt(p.y);
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int tx = px + ox, ty = py + oy;
                            if (tx >= 0 && ty >= 0 && tx < size && ty < size && ox * ox + oy * oy <= thick * thick)
                                cols[ty * size + tx] = col;
                        }
                    }
                }
            }

            Color gold = new Color(1f, 0.84f, 0.45f, 0.90f);
            Color soft = new Color(1f, 0.76f, 0.36f, 0.55f);
            DrawRing(r, 2.2f, gold);
            DrawRing(r * 0.88f, 1.3f, soft);
            for (int i = 0; i < 6; i++)
            {
                float a0 = i * Mathf.PI / 3f;
                float a1 = (i + 2) * Mathf.PI / 3f;
                Vector2 p0 = new Vector2(c + Mathf.Cos(a0) * r, c + Mathf.Sin(a0) * r);
                Vector2 p1 = new Vector2(c + Mathf.Cos(a1) * r, c + Mathf.Sin(a1) * r);
                DrawLine(p0, p1, 1.2f, soft);
            }
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }

        private void StartNewGame()
        {
            _save = new Chapter1SaveData();
            SyncFromSave(_save);
            _sfx.SetZoneMusic("cave");
            ShowAuthored("prologue_intro");
        }

        private void ContinueGame()
        {
            if (_save == null)
            {
                StartNewGame();
                return;
            }
            SyncFromSave(_save);
            if (!_save.PrologueComplete)
            {
                ShowAuthored("prologue_intro");
                return;
            }
            EnterRoom(_save.RoomId, "E");
            if (_flags.Contains("exit"))
                OpenRecap();
            else if (_phase == GamePhase.Playing && _room.Id == "cave_entry" && !_flags.Contains("herb"))
                ShowDialogue("arrival", Chapter1Data.ChapterTitle, Chapter1Data.Arrival["cave_entry"], Array.Empty<string>(), GamePhase.Dialogue);
        }

        private void SyncFromSave(Chapter1SaveData data)
        {
            _flags.Clear();
            foreach (var f in data.Flags) _flags.Add(f);
            _memories.Clear();
            foreach (var m in data.Memories) _memories.Add(m);
            _echoes.Clear();
            foreach (var e in data.Echoes) _echoes.Add(e);
            _skills.Clear();
            foreach (var s in data.LearnedSkills) _skills.Add(s);
            if (!_skills.Contains("water_blade")) _skills.Add("water_blade");
            _claimed.Clear();
            foreach (var c in data.ClaimedEnemies) _claimed.Add(c);
            _visited.Clear();
            foreach (var v in data.VisitedRooms) _visited.Add(v);
            _elapsed = data.PlaytimeSeconds;
            if (data.Progression == null) data.Progression = PlayerProgression.Initial();
            var derived = PlayerProgression.ComputeStats(data.Progression, "slime");
            _hp = _hpLag = derived.MaxHp;
            _mp = derived.MaxMp;
            _sta = derived.MaxStamina;
        }

        private bool PersistSave(bool includeRest = false)
        {
            if (_save == null) _save = new Chapter1SaveData();
            if (includeRest) _flags.Add("rest");
            _save.RoomId = _room != null && _room.Id != "serpent_pit" ? _room.Id : _anchorRoomId;
            _save.PrologueComplete = _flags.Contains("awake");
            _save.PlaytimeSeconds = Mathf.RoundToInt(_elapsed);
            _save.Flags = new List<string>(_flags);
            _save.Memories = new List<string>(_memories);
            _save.Echoes = new List<string>(_echoes);
            _save.LearnedSkills = new List<string>(_skills);
            _save.ClaimedEnemies = new List<string>(_claimed);
            _save.VisitedRooms = new List<string>(_visited);
            var kernel = GameKernel.Instance;
            if (kernel?.Active != null) kernel.Active.ReadDialogue = new HashSet<string>(_readLines);
            bool saved = kernel?.Active != null ? kernel.Checkpoint(_save) : Chapter1SaveStore.SaveAtomic(_savePath, _save);
            if (!saved) ShowBanner("Checkpoint failed. Previous save retained.", 4f);
            return saved;
        }

        private void EnterRoom(string roomId, string originRoomId)
        {
            if (!Chapter1Data.Rooms.TryGetValue(roomId, out var nextRoom))
                nextRoom = Chapter1Data.Rooms["cave_entry"];

            ClearRoomObjects();
            _room = nextRoom;
            if (roomId != "serpent_pit") _anchorRoomId = roomId;

            _worldRoot = new GameObject("Room_" + roomId);
            _sfx.SetZoneMusic(roomId == "serpent_pit" ? "serpent_pit" : "cave");
            ApplyRoomLighting(roomId);

            // Load painted terrain aligned 1:1 with Chapter1Room pixel grid
            var terrainTex = Resources.Load<Texture2D>("Environments/" + roomId);
            if (terrainTex != null)
            {
                terrainTex.filterMode = FilterMode.Point;
                var bgSprite = Sprite.Create(
                    terrainTex,
                    new Rect(0, 0, terrainTex.width, terrainTex.height),
                    new Vector2(0.5f, 0.5f),
                    Chapter1Room.PixelsPerUnit);
                var bgGo = new GameObject("Terrain");
                bgGo.transform.SetParent(_worldRoot.transform, false);
                bgGo.transform.position = new Vector3(
                    _room.PixelWidth / (2f * Chapter1Room.PixelsPerUnit),
                    _room.PixelHeight / (2f * Chapter1Room.PixelsPerUnit),
                    0f);
                var sr = bgGo.AddComponent<SpriteRenderer>();
                sr.sprite = bgSprite;
                sr.sortingOrder = -100;
            }

            // Spawn Rimuru Slime (ONLY playable form in Chapter 1!)
            var spawn = originRoomId == "+" && _room.TryGetMarker('+', out var shrinePt)
                ? shrinePt
                : _room.SpawnFrom(originRoomId);
            _playerPx = new Vector2(spawn.X, spawn.Y);
            _heroGo = new GameObject("Rimuru_Slime");
            _heroGo.transform.SetParent(_worldRoot.transform, false);
            _heroAnim = _heroGo.AddComponent<Hd2dSpriteAnimator>();
            _heroAnim.Initialize("rimuru_slime", 48, 40, new Dictionary<string, (int, int, float)>
            {
                ["idle"] = (0, 4, 8f),
                ["hop"] = (1, 6, 9f),
                ["attack"] = (2, 4, 12f)
            }, 34f);
            _heroAnim.SetSortingOrder(200);
            var hLightGo = new GameObject("HeroLight");
            hLightGo.transform.SetParent(_heroGo.transform, false);
            _heroLight = hLightGo.AddComponent<Light2D>();
            _heroLight.lightType = Light2D.LightType.Point;
            _heroLight.color = new Color(0.55f, 0.85f, 1.0f, 1f);
            _heroLight.intensity = 0.65f;
            _heroLight.pointLightOuterRadius = 3.2f;
            SyncHeroWorldPos();

            BuildRoomLandmarks();
            BuildRoomPatrols();
            SnapCamera();

            _skillCooldowns.Clear();
            _phase = GamePhase.Playing;

            bool firstVisit = _visited.Add(roomId);
            if (roomId != "serpent_pit") PersistSave(false);
            ShowBanner($"{_room.DisplayName}   —   {_room.DiscoveryText}", 3.0f);

            if (firstVisit && Chapter1Data.Arrival.TryGetValue(roomId, out var arrival))
            {
                ShowDialogue("arrival", Chapter1Data.ChapterTitle, arrival, Array.Empty<string>(), GamePhase.Dialogue);
            }
        }

        private void ApplyRoomLighting(string roomId)
        {
            switch (roomId)
            {
                case "cave_pool":
                    _globalLight.color = new Color(0.56f, 0.72f, 0.96f, 1f);
                    _globalLight.intensity = 0.64f;
                    break;
                case "cave_depths":
                    _globalLight.color = new Color(0.64f, 0.56f, 0.86f, 1f);
                    _globalLight.intensity = 0.58f;
                    break;
                case "veldora_chamber":
                    _globalLight.color = new Color(0.74f, 0.68f, 0.86f, 1f);
                    _globalLight.intensity = 0.66f;
                    break;
                case "serpent_pit":
                    _globalLight.color = new Color(0.52f, 0.62f, 0.78f, 1f);
                    _globalLight.intensity = 0.60f;
                    break;
                default:
                    _globalLight.color = new Color(0.66f, 0.72f, 0.92f, 1f);
                    _globalLight.intensity = 0.62f;
                    break;
            }
        }

        private void ClearRoomObjects()
        {
            foreach (var p in _projectiles)
                if (p.Go != null) Destroy(p.Go);
            _projectiles.Clear();
            _foes.Clear();
            _landmarkGos.Clear();
            _echoGos.Clear();
            _veldoraGo = null;
            _veldoraSealGo = null;
            if (_worldRoot != null) Destroy(_worldRoot);
            _worldRoot = null;
        }

        private GameObject CreateRingMarker(string name, float px, float py, float scale, Color color, int sorting, float lightRadius = 1.6f)
        {
            var u = _room.ToUnity(px, py);
            var go = new GameObject(name);
            go.transform.SetParent(_worldRoot.transform, false);
            go.transform.position = new Vector3(u.Ux, u.Uy, 0f);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _ringSprite;
            sr.color = color;
            sr.sortingOrder = sorting;
            if (lightRadius > 0f)
            {
                var l = go.AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Point;
                l.color = color;
                l.intensity = 0.55f;
                l.pointLightOuterRadius = lightRadius;
            }
            _landmarkGos.Add(go);
            return go;
        }

        private void BuildRoomLandmarks()
        {
            // Aqua Save/Rest Crystal (+)
            if (_room.TryGetMarker('+', out var shrine))
            {
                CreateRingMarker("AquaCrystal", shrine.X, shrine.Y, 0.62f, new Color(0.35f, 0.92f, 1f, 0.92f), 25, 2.2f);
            }

            // Gold Echo Stone (*)
            if (_room.TryGetMarker('*', out var echo))
            {
                bool found = _echoes.Contains(_room.Id);
                var col = found ? new Color(0.55f, 0.85f, 1f, 0.72f) : new Color(1f, 0.85f, 0.42f, 0.95f);
                var go = CreateRingMarker("EchoStone", echo.X, echo.Y, 0.52f, col, 25, 1.8f);
                _echoGos.Add(go);
            }

            // East exit beacon
            if (_room.TryGetMarker('>', out var east))
            {
                CreateRingMarker("EastExit", east.X, east.Y, 0.55f, new Color(0.55f, 1f, 0.72f, 0.70f), 20, 1.5f);
            }

            switch (_room.Id)
            {
                case "cave_entry":
                    if (!_flags.Contains("herb"))
                    {
                        var h = CreateRingMarker("HipokuteHerb", Chapter1Data.HerbPx.X, Chapter1Data.HerbPx.Y, 0.58f, new Color(0.45f, 1f, 0.48f, 0.95f), 40, 2.0f);
                        var core = new GameObject("HerbCore");
                        core.transform.SetParent(h.transform, false);
                        var csr = core.AddComponent<SpriteRenderer>();
                        csr.sprite = _orbSprite;
                        csr.color = new Color(0.68f, 1f, 0.50f, 1f);
                        csr.sortingOrder = 42;
                        core.transform.localScale = Vector3.one * 0.72f;
                    }
                    if (!_flags.Contains("rubble"))
                    {
                        CreateRingMarker("GoldRubbleRing", Chapter1Data.RubblePx.X, Chapter1Data.RubblePx.Y, 0.92f, new Color(0.98f, 0.75f, 0.36f, 0.95f), 35, 2.4f);
                    }
                    break;

                case "cave_pool":
                    if (!_flags.Contains("current"))
                        CreateRingMarker("BlueCurrentRing", Chapter1Data.CurrentPx.X, Chapter1Data.CurrentPx.Y, 0.78f, new Color(0.38f, 0.86f, 1f, 0.95f), 35, 2.2f);
                    CreateRingMarker("VioletSerpentPool", Chapter1Data.PitPx.X, Chapter1Data.PitPx.Y, 0.56f,
                        _flags.Contains("serpent") ? new Color(0.55f, 0.82f, 0.92f, 0.55f) : new Color(0.78f, 0.50f, 1f, 0.95f), 35, 1.9f);
                    break;

                case "cave_depths":
                    if (!_flags.Contains("silk"))
                        CreateRingMarker("LilacSilkRing", Chapter1Data.SilkPx.X, Chapter1Data.SilkPx.Y, 0.86f, new Color(0.90f, 0.68f, 1f, 0.95f), 35, 2.4f);
                    break;

                case "veldora_chamber":
                    if (!_flags.Contains("pact"))
                    {
                        var du = _room.ToUnity(Chapter1Data.DragonPx.X, Chapter1Data.DragonPx.Y);
                        _veldoraSealGo = new GameObject("UnlimitedImprisonment");
                        _veldoraSealGo.transform.SetParent(_worldRoot.transform, false);
                        _veldoraSealGo.transform.position = new Vector3(du.Ux, du.Uy, 0f);
                        _veldoraSealGo.transform.localScale = Vector3.one * 1.15f;
                        var sealSr = _veldoraSealGo.AddComponent<SpriteRenderer>();
                        sealSr.sprite = _hexSealSprite;
                        sealSr.color = new Color(1f, 0.84f, 0.45f, 0.90f);
                        sealSr.sortingOrder = 140;
                        var sealLight = _veldoraSealGo.AddComponent<Light2D>();
                        sealLight.lightType = Light2D.LightType.Point;
                        sealLight.color = new Color(1f, 0.82f, 0.42f, 1f);
                        sealLight.intensity = 0.85f;
                        sealLight.pointLightOuterRadius = 5.4f;

                        var dragonTex = Resources.Load<Texture2D>("Sprites/veldora_dragon");
                        if (dragonTex != null)
                        {
                            dragonTex.filterMode = FilterMode.Point;
                            _veldoraGo = new GameObject("VeldoraDragon");
                            _veldoraGo.transform.SetParent(_worldRoot.transform, false);
                            _veldoraGo.transform.position = new Vector3(du.Ux, du.Uy, 0f);
                            _veldoraGo.transform.localScale = Vector3.one * 1.0f;
                            var dsr = _veldoraGo.AddComponent<SpriteRenderer>();
                            dsr.sprite = Sprite.Create(dragonTex, new Rect(0, 0, dragonTex.width, dragonTex.height), new Vector2(0.5f, 0.5f), 32f);
                            dsr.sortingOrder = 120;
                        }

                        CreateRingMarker("GoldSealTalkRing", Chapter1Data.SealPx.X, Chapter1Data.SealPx.Y, 0.56f, new Color(1f, 0.84f, 0.45f, 0.92f), 30, 1.8f);
                    }
                    break;
            }
        }

        private void BuildRoomPatrols()
        {
            float hpMult = _settings.EnemyHpMultiplier();
            foreach (var p in _room.Patrols)
            {
                bool alreadyClaimed = _claimed.Contains(p.Uid);
                bool keeperDone = p.IsMiniboss && _room.Id == "cave_depths" && _flags.Contains("keeper");
                bool serpentDone = p.Kind == "serpent" && _flags.Contains("serpent");
                if (alreadyClaimed || keeperDone || serpentDone) continue;

                var go = new GameObject("Foe_" + p.Uid);
                go.transform.SetParent(_worldRoot.transform, false);
                var anim = go.AddComponent<Hd2dSpriteAnimator>();

                float baseHp = 48f;
                float scale = 1.0f;
                if (p.Kind == "beetle")
                {
                    anim.Initialize("amber_beetle", 64, 64, new Dictionary<string, (int, int, float)>
                    {
                        ["idle"] = (0, 4, 6f),
                        ["walk"] = (1, 4, 9f)
                    }, 44f);
                    baseHp = 52f;
                }
                else if (p.Kind == "spider")
                {
                    anim.Initialize("cave_spider", 64, 64, new Dictionary<string, (int, int, float)>
                    {
                        ["idle"] = (0, 4, 7f),
                        ["walk"] = (1, 4, 10f)
                    }, 44f);
                    baseHp = p.IsMiniboss ? 148f : 56f;
                    scale = p.IsMiniboss ? 1.55f : 1.0f;
                }
                else if (p.Kind == "serpent")
                {
                    anim.Initialize("black_serpent", 96, 96, new Dictionary<string, (int, int, float)>
                    {
                        ["idle"] = (0, 4, 6f),
                        ["attack"] = (1, 4, 10f)
                    }, 46f);
                    baseHp = 210f;
                    scale = 1.35f;
                }

                go.transform.localScale = Vector3.one * scale;
                anim.SetSortingOrder(180);

                var prey = new GameObject("PreyMark");
                prey.transform.SetParent(go.transform, false);
                prey.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                prey.transform.localScale = Vector3.one * 0.48f;
                var psr = prey.AddComponent<SpriteRenderer>();
                psr.sprite = _ringSprite;
                psr.color = new Color(0.76f, 0.42f, 1f, 0.95f);
                psr.sortingOrder = 250;
                prey.SetActive(false);

                var actor = new FoeActor
                {
                    Def = p,
                    Go = go,
                    Anim = anim,
                    Sr = go.GetComponent<SpriteRenderer>(),
                    HomePx = new Vector2(p.PixelX, p.PixelY),
                    PosPx = new Vector2(p.PixelX, p.PixelY),
                    MaxHp = baseHp * hpMult,
                    Hp = baseHp * hpMult,
                    AttackTimer = 1.4f,
                    PreyMark = prey
                };
                var u = _room.ToUnity(actor.PosPx.x, actor.PosPx.y);
                go.transform.position = new Vector3(u.Ux, u.Uy, 0f);
                _foes.Add(actor);
            }
        }

        private void SyncHeroWorldPos()
        {
            if (_heroGo == null || _room == null) return;
            var u = _room.ToUnity(_playerPx.x, _playerPx.y);
            _heroGo.transform.position = new Vector3(u.Ux, u.Uy, 0f);
        }

        private void SnapCamera()
        {
            if (_cam == null || _room == null) return;
            Vector3 target = GetClampedCameraTarget();
            _cam.transform.position = target;
        }

        private Vector3 GetClampedCameraTarget()
        {
            var u = _room.ToUnity(_playerPx.x, _playerPx.y);
            float roomW = _room.PixelWidth / Chapter1Room.PixelsPerUnit;
            float roomH = _room.PixelHeight / Chapter1Room.PixelsPerUnit;
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;
            float cx = roomW <= halfW * 2f ? roomW * 0.5f : Mathf.Clamp(u.Ux, halfW, roomW - halfW);
            float cy = roomH <= halfH * 2f ? roomH * 0.5f : Mathf.Clamp(u.Uy, halfH, roomH - halfH);
            if (_room.Id == "veldora_chamber" && !_flags.Contains("pact"))
                cy = Mathf.Min(roomH - halfH * 0.72f, cy + 0.9f);
            return new Vector3(cx, cy, -10f);
        }

        private void Update()
        {
            if (GameKernel.Instance != null && GameKernel.Instance.Transition.Busy) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _animClock += dt;
            if (_bannerTimer > 0f) _bannerTimer -= dt;
            if (_duetFlash > 0f) _duetFlash -= dt;

            if (_veldoraSealGo != null)
            {
                _veldoraSealGo.transform.Rotate(0f, 0f, dt * 8f);
            }
            if (_veldoraGo != null)
            {
                var du = _room.ToUnity(Chapter1Data.DragonPx.X, Chapter1Data.DragonPx.Y);
                _veldoraGo.transform.position = new Vector3(du.Ux, du.Uy + Mathf.Sin(_animClock * 1.4f) * 0.08f, 0f);
            }

            HandleGlobalHotkeys();

            if (_constellation != null && _constellation.IsOpen)
            {
                _hud?.SetVisible(false);
                _constellation.Tick();
                return;
            }
            if (_hud != null)
            {
                bool showHud = _phase == GamePhase.Playing && _room != null;
                _hud.SetVisible(showHud);
                if (showHud)
                {
                    var d = PlayerProgression.ComputeStats(_save.Progression, "slime");
                    var marker = Chapter1Data.ObjectiveMarkerPx(_room, _flags, _skills);
                    Vector2 delta = new Vector2(marker.X - _playerPx.x, marker.Y - _playerPx.y);
                    string dirArrow = delta.magnitude < 26f ? "● Here" : Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? (delta.x > 0 ? "→ East" : "← West") : (delta.y > 0 ? "↓ South" : "↑ North");
                    _hud.UpdateView(
                        _flags.Contains("pact") ? "RIMURU TEMPEST" : "RIMURU  •  SLIME",
                        _save.Progression.Level, _save.Progression.Coins,
                        _hp, _hpLag, d.MaxHp, _mp, d.MaxMp, _sta, d.MaxStamina,
                        _room.DisplayName, _echoes.Count,
                        Chapter1Data.ObjectiveText(_room.Id, _flags, _skills),
                        dirArrow,
                        _flags.Contains("serpent") ? "Serpent Scale ✓" : "Violet pool optional",
                        GetInteractHint(),
                        _bannerTimer > 0f ? _bannerText : "",
                        _settings.Muted,
                        _skills.Contains("water_blade"), _skillCooldowns.ContainsKey("water_blade"),
                        _skills.Contains("body_slam"), _skillCooldowns.ContainsKey("body_slam"),
                        _skills.Contains("sticky_thread"), _skillCooldowns.ContainsKey("sticky_thread"));
                }
            }
            switch (_phase)
            {
                case GamePhase.PrologueDialogue:
                case GamePhase.Dialogue:
                    StepDialogue(dt);
                    break;
                case GamePhase.ProloguePlatform:
                    UpdateProloguePlatformInput();
                    break;
                case GamePhase.EchoDuet:
                    UpdateEchoDuet(dt);
                    break;
                case GamePhase.Shrine:
                case GamePhase.Settings:
                    if (Pressed(Key.Escape) || Pressed(Key.Tab) || Pressed(Key.O))
                    {
                        _shrineUi?.Close();
                        _phase = GamePhase.Playing;
                        _sfx.Play("ui_click");
                    }
                    break;
                case GamePhase.Recap:
                    if (Pressed(Key.E) || Pressed(Key.Enter) || Pressed(Key.Escape)) Home();
                    break;
                case GamePhase.Dead:
                    if (Pressed(Key.Enter) || Pressed(Key.Space) || Pressed(Key.E))
                        RespawnAtAnchor();
                    break;
                case GamePhase.Playing:
                    _elapsed += dt;
                    if (_hitstop > 0f)
                    {
                        _hitstop -= dt;
                        UpdatePopups(dt);
                        return;
                    }
                    UpdatePlaying(dt);
                    break;
            }

            UpdatePopups(dt);
        }

        private void HandleGlobalHotkeys()
        {
            if (Pressed(Key.M))
            {
                _settings.Muted = _sfx.ToggleMute();
                GameSettingsService.Save(_settingsPath, _settings);
                ShowBanner(_settings.Muted ? "Audio Muted" : "Audio Unmuted", 1.5f);
            }
        }

        private void Home()
        {
            if (GameKernel.Instance != null) GameKernel.Instance.Home();
            else SceneManager.LoadScene("Boot");
        }

        private void UpdateProloguePlatformInput()
        {
            if (Pressed(Key.Digit1)) InspectMemory("umbrella");
            else if (Pressed(Key.Digit2)) InspectMemory("dinner");
            else if (Pressed(Key.Digit3)) InspectMemory("ticket");
            else if (Pressed(Key.Digit4) || Pressed(Key.E) || Pressed(Key.Enter) || Pressed(Key.Space)) InspectMemory("crossing");
            else if (Pressed(Key.Escape)) Home();
        }

        private void InspectMemory(string topic)
        {
            _sfx.Play("ui_click");
            if (topic == "crossing")
            {
                ShowAuthored("prologue_crossing");
                return;
            }
            if (Chapter1Data.PrologueMemories.TryGetValue(topic, out var lines))
            {
                _memories.Add(topic);
                ShowDialogue("prologue_memory", Chapter1Data.PrologueHeader, lines, Array.Empty<string>(), GamePhase.PrologueDialogue);
            }
        }

        private void ShowDialogue(string tag, string header, Chapter1Line[] lines, string[] choices, GamePhase phase)
        {
            string act = phase == GamePhase.PrologueDialogue ? "prologue" : "c1";
            var scene = DialogueGraph.Conversation.Adapt(act, tag, lines, choices);
            Present(scene, header, phase);
        }

        private void ShowAuthored(string id)
        {
            bool intro = id.StartsWith("prologue_", StringComparison.Ordinal);
            var scene = (intro ? _prologue : _cave).Get(id);
            Present(scene, intro ? (id == "prologue_awaken" ? Chapter1Data.AwakenHeader : Chapter1Data.PrologueHeader)
                : Chapter1Data.ChapterTitle, intro ? GamePhase.PrologueDialogue : GamePhase.Dialogue);
        }

        private void Present(DialogueGraph.Conversation scene, string header, GamePhase phase)
        {
            bool keepCast = _phase == GamePhase.Dialogue && phase == GamePhase.Dialogue && scene.id != "quiet";
            _guarding = false;
            _chargingHeavy = false;
            _phase = phase;
            _dialogue.Begin(scene);
            _stage.Open(header, phase == GamePhase.PrologueDialogue, _room?.Id, keepCast);
            var active = GameKernel.Instance?.Active;
            if (active != null && scene.cg != "" && DialogueStageUI.EventArt(scene.cg) != null)
                active.UnlockedCGs.Add(scene.cg);
        }

        private void StepDialogue(float dt)
        {
            _stage.Step(dt);
            if (!_dialogue.Finished) return;
            _stage.Close();
            var scene = _dialogue.Current;
            int choice = _dialogue.Selection;
            if (scene.choices.Length > 0)
            {
                var branch = scene.choices[choice];
                if (branch.setFlag != "") _flags.Add(branch.setFlag);
                if (branch.nextId != "") { ShowAuthored(branch.nextId); return; }
            }
            switch (scene.id)
            {
                case "prologue_intro":
                case "prologue_memory":
                    _phase = GamePhase.ProloguePlatform;
                    return;
                case "prologue_crossing":
                    ShowAuthored("prologue_awaken");
                    return;
                case "prologue_awaken":
                    _flags.Add("awake");
                    _save.PrologueComplete = true;
                    _save.RoomId = "cave_entry";
                    EnterRoom("cave_entry", "E");
                    return;
                case "arrival":
                case "herb":
                case "echo":
                case "quiet":
                    _phase = GamePhase.Playing;
                    return;
                case "pit":
                    if (choice == 1)
                    {
                        PersistSave(false);
                        if (Application.CanStreamedLevelBeLoaded("BossBattle"))
                            BossLaunchContext.Launch("black_serpent", "WorldStage", false);
                        else
                            EnterRoom("serpent_pit", "E");
                    }
                    else
                    {
                        _phase = GamePhase.Playing;
                    }
                    return;
                case "serpent_victory":
                    _flags.Add("serpent");
                    _save.Progression.Coins += 85;
                    PlayerProgression.GainXp(_save.Progression, 140);
                    EnterRoom("cave_pool", "+");
                    PersistSave(false);
                    ShowBanner("Serpent Scale obtained!  +140 XP   +85 S", 3.5f);
                    return;
                case "dragon":
                case "prison":
                case "lonely":
                    OpenVeldoraTopics();
                    return;
                case "talk":
                    if (_talkTopics.Length > choice)
                    {
                        string t = _talkTopics[choice];
                        if (t == "prison")
                        {
                            _flags.Add("prison");
                            ShowAuthored("prison");
                        }
                        else if (t == "lonely")
                        {
                            _flags.Add("lonely");
                            ShowAuthored("lonely");
                        }
                        else if (t == "friend")
                        {
                            ShowAuthored("friend");
                        }
                        else
                        {
                            _phase = GamePhase.Playing;
                        }
                    }
                    return;
                case "friend":
                    ShowAuthored("name_choice");
                    return;
                case "family_response":
                case "party_response":
                    ShowAuthored("plan");
                    return;
                case "plan":
                    _flags.Add("pact");
                    _sfx.Play("absorb");
                    _sfx.Play("levelup");
                    if (_veldoraGo != null) Destroy(_veldoraGo);
                    if (_veldoraSealGo != null) Destroy(_veldoraSealGo);
                    var su = _room.ToUnity(Chapter1Data.DragonPx.X, Chapter1Data.DragonPx.Y);
                    _particles.EmitBurst(new Vector3(su.Ux, su.Uy, 0f), new Color(1f, 0.85f, 0.42f), 28, 1.5f, 4.5f, 0.7f, 0.4f, 0.85f);
                    PersistSave(false);
                    ShowDialogue("quiet", Chapter1Data.ChapterTitle, Chapter1Data.BuildQuietAfterSeal(_echoes.Count >= 4), Array.Empty<string>(), GamePhase.Dialogue);
                    return;
                case "leave_cave":
                    if (choice == 0)
                    {
                        _flags.Add("exit");
                        PersistSave(false);
                        OpenRecap();
                    }
                    else
                    {
                        _phase = GamePhase.Playing;
                    }
                    return;
                default:
                    _phase = GamePhase.Playing;
                    return;
            }
        }

        private void OpenVeldoraTopics()
        {
            var topics = new List<string>();
            var labels = new List<string>();
            if (!_flags.Contains("prison")) { topics.Add("prison"); labels.Add("Ask about the prison"); }
            if (!_flags.Contains("lonely")) { topics.Add("lonely"); labels.Add("Ask how he spends his days"); }
            topics.Add("friend"); labels.Add("Offer friendship");
            topics.Add("later"); labels.Add("Come back later");
            _talkTopics = topics.ToArray();
            ShowDialogue(
                "talk",
                Chapter1Data.ChapterTitle,
                new[] { new Chapter1Line("Slime", "Three centuries. What do you even say to someone who's waited that long?", "rimuru_slime", 2) },
                labels.ToArray(),
                GamePhase.Dialogue);
        }

        private void OpenRecap()
        {
            _stage.Close();
            PersistSave(false);
            _recapLines = Chapter1Data.BuildRecapLines(_save);
            _phase = GamePhase.Recap;
            _sfx.Play("levelup");
        }

        private void StartEchoDuet()
        {
            _phase = GamePhase.EchoDuet;
            _duetBeat = 0f;
            _duetHits = 0;
            _duetRequired = _echoes.Count >= 2 ? 3 : 2;
            _duetStatus = "Press SPACE / ENTER when the gold ring crosses the pulse!";
            _sfx.Play("shrine");
        }

        private void UpdateEchoDuet(float dt)
        {
            _duetBeat = (_duetBeat + dt * 1.15f) % 1f;
            if (Pressed(Key.Escape))
            {
                _phase = GamePhase.Playing;
                return;
            }
            if (Pressed(Key.Space) || Pressed(Key.Enter) || Pressed(Key.E))
            {
                AttemptEchoChime();
            }
        }

        private void AttemptEchoChime()
        {
            float dist = Mathf.Abs(_duetBeat - 0.5f);
            if (dist <= 0.19f)
            {
                _duetHits++;
                _duetFlash = 0.25f;
                _sfx.Play("parry");
                if (_duetHits >= _duetRequired)
                {
                    bool first = _echoes.Add(_room.Id);
                    var lines = new List<Chapter1Line>();
                    if (Chapter1Data.EchoNotes.TryGetValue(_room.Id, out var note))
                    {
                        lines.Add(new Chapter1Line($"Echo stone   /   {_echoes.Count} of 4", note.Note));
                        lines.Add(new Chapter1Line(_flags.Contains("pact") ? "Rimuru" : "Slime", note.Reply, "rimuru_slime", 0));
                    }
                    if (first && _echoes.Count >= 4)
                    {
                        lines.Add(new Chapter1Line("Four notes for a friend", "The four notes settle into a single Echo Pearl. You keep it somewhere safe, next to the sound of a friend's voice.", "rimuru_slime", 1));
                        _sfx.Play("levelup");
                    }
                    PersistSave(false);
                    ShowDialogue("echo", Chapter1Data.ChapterTitle, lines.ToArray(), Array.Empty<string>(), GamePhase.Dialogue);
                }
                else
                {
                    _duetStatus = $"Resonance {_duetHits}/{_duetRequired}! Keep the rhythm!";
                }
            }
            else
            {
                _sfx.Play("ui_click");
                _duetStatus = "Off-beat — aim for the center amber bar!";
            }
        }

        private void UpdatePlaying(float dt)
        {
            var stats = PlayerProgression.ComputeStats(_save.Progression, "slime");
            _hpLag = Mathf.MoveTowards(_hpLag, _hp, dt * 42f);
            _mp = Mathf.Min(stats.MaxMp, _mp + (1.6f + stats.MpRegen) * dt);
            _staDelay = Mathf.Max(0f, _staDelay - dt);
            if (!_guarding && !_chargingHeavy && _staDelay <= 0f)
                _sta = Mathf.Min(stats.MaxStamina, _sta + stats.StaminaRegen * dt);

            if (_attackCooldown > 0f) _attackCooldown -= dt;
            if (_guardWindow > 0f) _guardWindow -= dt;
            if (_guardRearm > 0f) _guardRearm -= dt;
            if (_invulnTimer > 0f) _invulnTimer -= dt;
            if (_hitFlash > 0f) _hitFlash -= dt;

            var cdKeys = new List<string>(_skillCooldowns.Keys);
            foreach (var k in cdKeys)
            {
                _skillCooldowns[k] -= dt;
                if (_skillCooldowns[k] <= 0f) _skillCooldowns.Remove(k);
            }

            if (Pressed(Key.Tab)) { OpenShrineOverlay(); _sfx.Play("ui_click"); return; }
            if (Pressed(Key.O) || Pressed(Key.Escape)) { _phase = GamePhase.Settings; _sfx.Play("ui_click"); return; }

            // Guard & Fresh-press Parry (Shift)
            bool shiftHeld = Held(Key.LeftShift) || Held(Key.RightShift);
            if (shiftHeld && !_guarding)
            {
                _guarding = true;
                if (_guardRearm <= 0f)
                {
                    _guardWindow = stats.ParryWindow + (_settings.Assist == ParryAssist.Generous ? 0.08f : 0f);
                    _guardRearm = 0.20f;
                }
            }
            else if (!shiftHeld && _guarding)
            {
                _guarding = false;
                _guardWindow = 0f;
                _guardRearm = 0.18f;
            }

            // Movement / Dodge
            Vector2 move = Vector2.zero;
            if (Held(Key.W) || Held(Key.UpArrow)) move.y -= 1f;
            if (Held(Key.S) || Held(Key.DownArrow)) move.y += 1f;
            if (Held(Key.A) || Held(Key.LeftArrow)) move.x -= 1f;
            if (Held(Key.D) || Held(Key.RightArrow)) move.x += 1f;
            if (move.sqrMagnitude > 0.01f)
            {
                move.Normalize();
                _facing = move;
            }

            if (Pressed(Key.Space) && _dodgeTimer <= 0f && _sta >= 22f)
            {
                _sta -= 22f;
                _staDelay = 0.45f;
                _dodgeTimer = 0.22f;
                _invulnTimer = 0.24f;
                _dodgeDir = move.sqrMagnitude > 0.01f ? move : _facing;
                _sfx.Play("dodge");
                var u = _room.ToUnity(_playerPx.x, _playerPx.y);
                _particles.EmitBurst(new Vector3(u.Ux, u.Uy, 0f), new Color(0.55f, 0.85f, 1f), 6, 0.8f, 2.2f, 0.28f, 0f, 0.45f);
            }

            if (_dodgeTimer > 0f)
            {
                _dodgeTimer -= dt;
                MovePlayer(_dodgeDir * (112f * stats.Speed * 2.35f) * dt);
            }
            else if (move.sqrMagnitude > 0.01f)
            {
                float spd = 112f * stats.Speed * (_guarding ? 0.55f : 1.0f);
                MovePlayer(move * spd * dt);
                _heroAnim.Play("hop", true);
                _heroAnim.SetFlipX(move.x < -0.05f);
                _stepTimer -= dt;
                if (_stepTimer <= 0f)
                {
                    _stepTimer = 0.28f;
                    _sfx.Play("step_stone", 0.08f);
                }
            }
            else
            {
                _heroAnim.Play("idle", true);
            }

            // Light attack (J)
            if (Pressed(Key.J) && _attackCooldown <= 0f && _sta >= 8f)
            {
                _sta -= 8f;
                _staDelay = 0.45f;
                _attackCooldown = 0.26f;
                PerformMeleeAttack(14f + stats.Melee, 50f, false);
                if (_phase != GamePhase.Playing) return;
            }

            // Heavy hold-to-charge attack (K) — keeps 18 STA committed until release
            if (Pressed(Key.K) && _attackCooldown <= 0f && !_chargingHeavy && _sta >= 18f)
            {
                _sta -= 18f;
                _staDelay = 0.45f;
                _chargingHeavy = true;
                _heavyCharge = 0f;
            }
            if (_chargingHeavy)
            {
                if (Held(Key.K))
                {
                    _heavyCharge = Mathf.Min(1f, _heavyCharge + dt * 1.4f);
                }
                else
                {
                    _chargingHeavy = false;
                    _attackCooldown = 0.36f;
                    float dmg = (14f + stats.Melee) * Mathf.Lerp(1.5f, 2.8f, _heavyCharge);
                    PerformMeleeAttack(dmg, 62f, _heavyCharge > 0.65f);
                    if (_phase != GamePhase.Playing) return;
                }
            }

            // Skills 1..3
            if (Pressed(Key.Digit1)) CastSkill("water_blade", stats);
            if (_phase != GamePhase.Playing) return;
            if (Pressed(Key.Digit2)) CastSkill("body_slam", stats);
            if (_phase != GamePhase.Playing) return;
            if (Pressed(Key.Digit3)) CastSkill("sticky_thread", stats);
            if (_phase != GamePhase.Playing) return;

            // Predator Devour (P)
            if (Pressed(Key.P)) TryPredator();
            if (_phase != GamePhase.Playing) return;

            // Interact (E / Enter)
            if (Pressed(Key.E) || Pressed(Key.Enter)) Interact();
            if (_phase != GamePhase.Playing) return;

            // Auto room exit when walking right up to unlocked east/west door
            UpdateFoes(dt, stats);
            UpdateProjectiles(dt);
            SyncHeroWorldPos();
            UpdateHeroVisual();
            UpdateCamera(dt);
        }

        private void MovePlayer(Vector2 deltaPx)
        {
            Vector2 nextX = new Vector2(_playerPx.x + deltaPx.x, _playerPx.y);
            if (_room.WalkablePixel(nextX.x, nextX.y, isSlime: true, radius: 8f))
                _playerPx.x = nextX.x;

            Vector2 nextY = new Vector2(_playerPx.x, _playerPx.y + deltaPx.y);
            if (_room.WalkablePixel(nextY.x, nextY.y, isSlime: true, radius: 8f))
                _playerPx.y = nextY.y;
        }

        private void PerformMeleeAttack(float damage, float rangePx, bool heavy)
        {
            _heroAnim.Play("attack", false);
            _sfx.Play(heavy ? "heavy" : "slash");
            var u = _room.ToUnity(_playerPx.x + _facing.x * 22f, _playerPx.y + _facing.y * 22f);
            _particles.EmitBurst(new Vector3(u.Ux, u.Uy, 0f), heavy ? new Color(1f, 0.85f, 0.45f) : new Color(0.75f, 0.92f, 1f), heavy ? 12 : 6, 1.2f, 3.0f, 0.25f, 0f, heavy ? 0.65f : 0.45f);

            foreach (var f in _foes)
            {
                if (f.Defeated || f.Absorbed) continue;
                float dist = Vector2.Distance(_playerPx, f.PosPx);
                if (dist <= rangePx)
                {
                    DamageFoe(f, damage, heavy ? "Heavy" : "Slash", heavy ? 0.055f : 0.03f);
                }
            }
        }

        private void CastSkill(string skillId, DerivedStats stats)
        {
            if (!_skills.Contains(skillId))
            {
                ShowBanner($"Learn {SkillLabel(skillId)} with Predator [P] first.", 2.0f);
                return;
            }
            if (_skillCooldowns.ContainsKey(skillId)) return;

            float mpCost = skillId == "water_blade" ? 4f : skillId == "body_slam" ? 0f : 6f;
            if (_mp < mpCost)
            {
                ShowBanner("Not enough MP!", 1.5f);
                return;
            }
            _mp -= mpCost;
            _skillCooldowns[skillId] = skillId == "body_slam" ? 1.15f : 0.85f;
            _sfx.Play("cast");

            float skillPowerMult = GameKernel.Instance?.Active != null ? SkillTraining.Power(GameKernel.Instance.Active, skillId) : 1f;
            var su = _room.ToUnity(_playerPx.x, _playerPx.y);
            if (skillId == "water_blade")
            {
                var projGo = _vfxPool.Rent("WaterBlade", _orbSprite, new Color(0.32f, 0.88f, 1f, 0.95f), new Vector3(su.Ux, su.Uy, 0f), new Vector3(0.8f, 0.45f, 1f), 260);
                Vector2 dirUnity = new Vector2(_facing.x, -_facing.y).normalized;
                _projectiles.Add(new Projectile
                {
                    Go = projGo,
                    PosWorld = new Vector2(su.Ux, su.Uy),
                    Vel = dirUnity * 7.8f,
                    Damage = (22f + stats.Magic) * stats.ManaBoost * skillPowerMult,
                    Life = 0.85f,
                    SkillId = skillId,
                    Friendly = true,
                    Radius = 0.55f
                });
            }
            else if (skillId == "body_slam")
            {
                _particles.EmitBurst(new Vector3(su.Ux, su.Uy, 0f), new Color(1f, 0.78f, 0.35f), 16, 1.8f, 4.2f, 0.36f, 0.5f, 0.7f);
                Shake(0.18f, 0.16f);
                foreach (var f in _foes)
                {
                    if (!f.Defeated && !f.Absorbed && Vector2.Distance(_playerPx, f.PosPx) <= 68f)
                    {
                        f.StunTimer = 0.65f;
                        DamageFoe(f, (26f + stats.Melee), "Body Slam", 0.05f);
                    }
                }
            }
            else if (skillId == "sticky_thread")
            {
                var projGo = _vfxPool.Rent("StickyThread", _orbSprite, new Color(0.90f, 0.66f, 1f, 0.95f), new Vector3(su.Ux, su.Uy, 0f), new Vector3(0.75f, 0.75f, 1f), 260);
                Vector2 dirUnity = new Vector2(_facing.x, -_facing.y).normalized;
                _projectiles.Add(new Projectile
                {
                    Go = projGo,
                    PosWorld = new Vector2(su.Ux, su.Uy),
                    Vel = dirUnity * 6.5f,
                    Damage = (16f + stats.Magic) * stats.ManaBoost,
                    Life = 0.95f,
                    SkillId = skillId,
                    Friendly = true,
                    Radius = 0.62f
                });
            }

            // Check field puzzle resolution (exact canonical gates!)
            string near = Chapter1Data.NearLandmark(_room.Id, _playerPx.x, _playerPx.y, _flags);
            if (!string.IsNullOrEmpty(near) && Chapter1Data.FieldPuzzles.TryGetValue(near, out var puzzle) && puzzle.Skill == skillId)
            {
                string req = Chapter1Data.Requirement(_room.Id, _flags, _skills);
                if (req == near)
                {
                    _flags.Add(near);
                    _sfx.Play("shatter");
                    _particles.EmitBurst(new Vector3(su.Ux, su.Uy, 0f), new Color(1f, 0.88f, 0.55f), 22, 1.5f, 4.0f, 0.5f, 2f, 0.65f);
                    RefreshLandmarks();
                    PersistSave(false);
                    ShowBanner(puzzle.ResultText, 3.2f);
                }
                else
                {
                    ShowBanner(Chapter1Data.ObjectiveText(_room.Id, _flags, _skills), 2.4f);
                }
            }
        }

        private void TryPredator()
        {
            FoeActor prey = null;
            float best = 68f;
            float devourPct = GameKernel.Instance?.Active != null ? SkillTraining.DevourThreshold(GameKernel.Instance.Active) : 0.35f;
            foreach (var f in _foes)
            {
                if (f.Absorbed) continue;
                bool vulnerable = f.Defeated || f.Hp <= f.MaxHp * devourPct;
                if (!vulnerable) continue;
                float d = Vector2.Distance(_playerPx, f.PosPx);
                if (d <= best) { best = d; prey = f; }
            }
            if (prey == null)
            {
                ShowBanner("Weaken a cave creature (≤35% HP) or defeat it near the violet mark first.", 2.2f);
                return;
            }

            prey.Absorbed = true;
            prey.Defeated = true;
            prey.Hp = 0f;
            _claimed.Add(prey.Def.Uid);
            if (prey.Go != null) prey.Go.SetActive(false);

            _sfx.Play("absorb");
            var u = _room.ToUnity(prey.PosPx.x, prey.PosPx.y);
            _particles.EmitBurst(new Vector3(u.Ux, u.Uy, 0f), new Color(0.76f, 0.42f, 1f), 24, 1.5f, 4.2f, 0.48f, -0.5f, 0.7f);

            var stats = PlayerProgression.ComputeStats(_save.Progression, "slime");
            var restore = PlayerProgression.RestoreOnKill(stats, _save.Progression.GluttonyRank, prey.Def.IsMiniboss ? "boss" : "normal");
            _hp = Mathf.Min(stats.MaxHp, _hp + restore.Hp + 10);
            _mp = Mathf.Min(stats.MaxMp, _mp + restore.Mp + 6);
            SpawnPopup(new Vector2(u.Ux, u.Uy + 0.6f), $"+{restore.Hp + 10} HP  +{restore.Mp + 6} MP", new Color(0.82f, 0.56f, 1f));

            if (!string.IsNullOrEmpty(prey.Def.AbsorbSkill) && _skills.Add(prey.Def.AbsorbSkill))
            {
                _sfx.Play("levelup");
                ShowBanner($"PREDATOR ANALYZED:  {SkillLabel(prey.Def.AbsorbSkill)} learned!", 3.6f);
            }
            else
            {
                ShowBanner($"PREDATOR devoured {prey.Def.Kind}!", 2.4f);
            }

            int gained = PlayerProgression.GainXp(_save.Progression, prey.Def.IsMiniboss ? 95 : 42);
            _save.Progression.Coins += prey.Def.IsMiniboss ? 45 : 18;
            if (gained > 0)
            {
                _sfx.Play("levelup");
                ShowBanner($"LEVEL UP!  Lv {_save.Progression.Level}", 3.0f);
            }
            if (prey.Def.IsMiniboss && _room.Id == "cave_depths")
            {
                _flags.Add("keeper");
                ShowBanner("The Brood Keeper falls! Secure the lilac silk ring.", 3.2f);
            }
            if (prey.Def.Kind == "serpent")
            {
                ShowDialogue("serpent_victory", Chapter1Data.ChapterTitle,
                    new[] { new Chapter1Line("Great Sage", "The pool grows still. One iridescent scale floats up from the depths. The way back is clear.", "great_sage") },
                    Array.Empty<string>(), GamePhase.Dialogue);
                return;
            }
            PersistSave(false);
        }

        private void DamageFoe(FoeActor f, float dmg, string tag, float hitstop)
        {
            f.Hp = Mathf.Max(0f, f.Hp - dmg);
            f.HitFlash = 0.14f;
            f.Aggro = true;
            _hitstop = Mathf.Max(_hitstop, hitstop);
            Shake(0.10f, 0.08f);
            _sfx.Play("hit");

            var u = _room.ToUnity(f.PosPx.x, f.PosPx.y);
            _particles.EmitBurst(new Vector3(u.Ux, u.Uy, 0f), new Color(1f, 0.88f, 0.65f), 8, 1.0f, 2.8f, 0.25f, 1.5f, 0.45f);
            SpawnPopup(new Vector2(u.Ux, u.Uy + 0.55f), $"-{Mathf.RoundToInt(dmg)}", new Color(1f, 0.94f, 0.72f));

            if (f.Hp <= 0f && !f.Defeated)
            {
                f.Defeated = true;
                if (f.Sr != null) f.Sr.color = new Color(0.75f, 0.55f, 0.95f, 0.45f);
                if (f.PreyMark != null) f.PreyMark.SetActive(true);

                var stats = PlayerProgression.ComputeStats(_save.Progression, "slime");
                var restore = PlayerProgression.RestoreOnKill(stats, _save.Progression.GluttonyRank, f.Def.IsMiniboss ? "boss" : "normal");
                _hp = Mathf.Min(stats.MaxHp, _hp + restore.Hp);
                _mp = Mathf.Min(stats.MaxMp, _mp + restore.Mp);
                int lvl = PlayerProgression.GainXp(_save.Progression, f.Def.IsMiniboss ? 95 : 42);
                _save.Progression.Coins += f.Def.IsMiniboss ? 45 : 18;
                if (lvl > 0) _sfx.Play("levelup");

                if (f.Def.IsMiniboss && _room.Id == "cave_depths")
                {
                    _flags.Add("keeper");
                    ShowBanner("The Brood Keeper falls! Secure the lilac silk ring.", 3.2f);
                    PersistSave(false);
                }
                else if (f.Def.Kind == "serpent")
                {
                    ShowDialogue("serpent_victory", Chapter1Data.ChapterTitle,
                        new[] { new Chapter1Line("Great Sage", "The pool grows still. One iridescent scale floats up from the depths. The way back is clear.", "great_sage") },
                        Array.Empty<string>(), GamePhase.Dialogue);
                }
                else if (!string.IsNullOrEmpty(f.Def.AbsorbSkill) && !_skills.Contains(f.Def.AbsorbSkill))
                {
                    ShowBanner($"Press [P] for Predator to absorb {SkillLabel(f.Def.AbsorbSkill)}!", 2.8f);
                }
            }
            else if (!f.Defeated && f.Hp <= f.MaxHp * 0.35f && f.PreyMark != null)
            {
                f.PreyMark.SetActive(true);
            }
        }

        private void UpdateFoes(float dt, DerivedStats stats)
        {
            float dmgMult = _settings.EnemyDamageMultiplier();
            foreach (var f in _foes)
            {
                if (f.Absorbed) continue;
                if (f.PreyMark != null && f.PreyMark.activeSelf)
                {
                    f.PreyMark.transform.Rotate(0f, 0f, dt * 110f);
                }
                if (f.Defeated) continue;

                if (f.HitFlash > 0f)
                {
                    f.HitFlash -= dt;
                    if (f.Sr != null) f.Sr.color = f.HitFlash > 0f ? new Color(1f, 0.55f, 0.55f, 1f) : Color.white;
                }
                if (f.StunTimer > 0f) { f.StunTimer -= dt; continue; }

                Vector2 toPlayer = _playerPx - f.PosPx;
                float dist = toPlayer.magnitude;
                if (dist < 175f || f.Def.Kind == "serpent") f.Aggro = true;
                if (!f.Aggro) continue;

                if (f.TelegraphTimer > 0f)
                {
                    f.TelegraphTimer -= dt;
                    if (f.TelegraphTimer <= 0f)
                    {
                        if (f.Def.Kind == "serpent")
                        {
                            // Lunge strike
                            Vector2 lunge = f.PosPx + f.TelegraphDir * 72f;
                            if (_room.WalkablePixel(lunge.x, lunge.y, false, 10f)) f.PosPx = lunge;
                            if (Vector2.Distance(_playerPx, f.PosPx) <= 44f)
                                HitPlayer(24f * dmgMult, true);
                        }
                        else if (Vector2.Distance(_playerPx, f.PosPx) <= 52f)
                        {
                            HitPlayer((f.Def.IsMiniboss ? 20f : 12f) * dmgMult, true);
                        }
                        f.AttackTimer = f.Def.Kind == "serpent" ? 1.55f : 1.75f;
                    }
                    continue;
                }

                f.AttackTimer -= dt;
                if (dist > 34f)
                {
                    Vector2 dir = toPlayer.normalized;
                    float spd = f.Def.Kind == "serpent" ? 56f : (f.Def.Kind == "spider" ? 52f : 42f);
                    Vector2 next = f.PosPx + dir * spd * dt;
                    if (_room.WalkablePixel(next.x, next.y, false, 9f)) f.PosPx = next;
                    f.Anim.Play(f.Def.Kind == "serpent" ? "idle" : "walk", true);
                    f.Anim.SetFlipX(dir.x < -0.05f);
                }
                else
                {
                    f.Anim.Play("idle", true);
                }

                if (f.AttackTimer <= 0f && dist <= (f.Def.Kind == "serpent" ? 110f : 48f))
                {
                    f.TelegraphDir = dist > 0.1f ? toPlayer.normalized : Vector2.right;
                    f.TelegraphTimer = f.Def.Kind == "serpent" ? 0.55f : 0.42f;
                    if (f.Sr != null) f.Sr.color = new Color(1f, 0.86f, 0.36f, 1f);
                }

                var u = _room.ToUnity(f.PosPx.x, f.PosPx.y);
                f.Go.transform.position = new Vector3(u.Ux, u.Uy, 0f);
            }
        }

        private void HitPlayer(float rawDamage, bool parryable)
        {
            if (_invulnTimer > 0f) return;
            var stats = PlayerProgression.ComputeStats(_save.Progression, "slime");

            if (parryable && _guardWindow > 0f)
            {
                _sfx.Play("parry");
                _hitstop = 0.06f;
                Shake(0.14f, 0.12f);
                var u = _room.ToUnity(_playerPx.x, _playerPx.y);
                _particles.EmitBurst(new Vector3(u.Ux, u.Uy, 0f), new Color(1f, 0.90f, 0.48f), 16, 1.5f, 3.8f, 0.35f, 0f, 0.6f);
                SpawnPopup(new Vector2(u.Ux, u.Uy + 0.65f), "PARRY!", new Color(1f, 0.88f, 0.42f));
                return;
            }

            float dmg = (_guarding || (_settings.Assist == ParryAssist.AutoBlock && parryable)) ? rawDamage * (1f - stats.BlockFraction) : rawDamage;
            _hp = Mathf.Max(0f, _hp - dmg);
            _invulnTimer = 0.45f;
            _hitFlash = 0.18f;
            _sfx.Play("hurt");
            Shake(0.14f, 0.12f);
            var hu = _room.ToUnity(_playerPx.x, _playerPx.y);
            SpawnPopup(new Vector2(hu.Ux, hu.Uy + 0.6f), $"-{Mathf.RoundToInt(dmg)}", new Color(1f, 0.45f, 0.45f));

            if (_hp <= 0f)
            {
                _phase = GamePhase.Dead;
            }
        }

        private void RespawnAtAnchor()
        {
            var stats = PlayerProgression.ComputeStats(_save.Progression, "slime");
            _hp = _hpLag = stats.MaxHp;
            _mp = stats.MaxMp;
            _sta = stats.MaxStamina;
            EnterRoom(_anchorRoomId, _flags.Contains("rest") ? "+" : "E");
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var p = _projectiles[i];
                p.Life -= dt;
                p.PosWorld += p.Vel * dt;
                if (p.Go != null) p.Go.transform.position = new Vector3(p.PosWorld.x, p.PosWorld.y, 0f);

                bool hit = false;
                if (p.Friendly)
                {
                    foreach (var f in _foes)
                    {
                        if (f.Defeated || f.Absorbed) continue;
                        var fu = _room.ToUnity(f.PosPx.x, f.PosPx.y);
                        if (Vector2.Distance(p.PosWorld, new Vector2(fu.Ux, fu.Uy)) <= p.Radius)
                        {
                            if (p.SkillId == "sticky_thread") f.StunTimer = 1.25f;
                            DamageFoe(f, p.Damage, p.SkillId, 0.03f);
                            hit = true;
                            break;
                        }
                    }
                }

                if (hit || p.Life <= 0f)
                {
                    if (i < _projectiles.Count && _projectiles[i] == p)
                    {
                        _vfxPool.Return(p.Go);
                        _projectiles.RemoveAt(i);
                    }
                    else
                    {
                        int idx = _projectiles.IndexOf(p);
                        if (idx >= 0) { _vfxPool.Return(p.Go); _projectiles.RemoveAt(idx); }
                    }
                }
            }
        }

        private void Interact()
        {
            if (_room.Id == "serpent_pit") return;

            string lm = Chapter1Data.NearLandmark(_room.Id, _playerPx.x, _playerPx.y, _flags);
            switch (lm)
            {
                case "herb":
                    _flags.Add("herb");
                    _sfx.Play("shrine");
                    RefreshLandmarks();
                    PersistSave(false);
                    ShowDialogue("herb", Chapter1Data.ChapterTitle, Chapter1Data.HerbLines, Array.Empty<string>(), GamePhase.Dialogue);
                    return;
                case "rubble":
                case "current":
                case "silk":
                    var pz = Chapter1Data.FieldPuzzles[lm];
                    ShowBanner($"Stand in the {pz.RingColor} ring and cast {SkillLabel(pz.Skill)}!", 2.4f);
                    return;
                case "pit":
                    if (_flags.Contains("serpent"))
                        ShowBanner("The serpent's scale catches the light.", 2.2f);
                    else
                        ShowDialogue("pit", Chapter1Data.ChapterTitle,
                            new[] { new Chapter1Line("Great Sage", "A serpent waits below. This fight is optional. Win a scale or return to the pool checkpoint.", "great_sage") },
                            new[] { "Stay in the cave", "Dive in" },
                            GamePhase.Dialogue);
                    return;
                case "dragon":
                    ShowAuthored("dragon");
                    return;
            }

            char mark = _room.NearestMarker(_playerPx.x, _playerPx.y, 34f);
            switch (mark)
            {
                case '+':
                    var stats = PlayerProgression.ComputeStats(_save.Progression, "slime");
                    _hp = _hpLag = stats.MaxHp;
                    _mp = stats.MaxMp;
                    _sta = stats.MaxStamina;
                    _sfx.Play("shrine");
                    if (!PersistSave(true)) return;
                    OpenShrineOverlay();
                    ShowBanner(GameKernel.Instance?.Replaying == true ? "Rested in replay" : $"Rested & Saved  —  {_room.DisplayName}", 2.2f);
                    return;
                case '*':
                    StartEchoDuet();
                    return;
                case '>':
                    string req = Chapter1Data.Requirement(_room.Id, _flags, _skills);
                    if (!string.IsNullOrEmpty(req))
                    {
                        ShowBanner(Chapter1Data.ObjectiveText(_room.Id, _flags, _skills), 2.5f);
                        return;
                    }
                    if (_room.Id == "veldora_chamber")
                    {
                        if (_flags.Contains("pact"))
                        {
                            ShowDialogue("leave_cave", Chapter1Data.ChapterTitle,
                                new[] { new Chapter1Line("Rimuru", "There's sunlight through that crack. Ready to go?", "rimuru_slime", 1) },
                                new[] { "Step into the light", "Stay a little longer" },
                                GamePhase.Dialogue);
                        }
                        return;
                    }
                    if (!string.IsNullOrEmpty(_room.EastId) && Chapter1Data.Rooms.ContainsKey(_room.EastId))
                    {
                        string prev = _room.Id;
                        EnterRoom(_room.EastId, prev);
                    }
                    return;
                case '<':
                    if (!string.IsNullOrEmpty(_room.WestId) && Chapter1Data.Rooms.ContainsKey(_room.WestId))
                    {
                        string prev = _room.Id;
                        EnterRoom(_room.WestId, prev);
                    }
                    return;
                default:
                    ShowBanner(Chapter1Data.ObjectiveText(_room.Id, _flags, _skills), 2.0f);
                    break;
            }
        }

        private void RefreshLandmarks()
        {
            foreach (var go in _landmarkGos)
                if (go != null) Destroy(go);
            _landmarkGos.Clear();
            _echoGos.Clear();
            BuildRoomLandmarks();
        }

        private void UpdateHeroVisual()
        {
            if (_heroGo == null) return;
            var sr = _heroGo.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = _hitFlash > 0f ? new Color(1f, 0.55f, 0.55f, 1f)
                    : _guarding ? new Color(1f, 0.90f, 0.55f, 1f)
                    : Color.white;
            }
        }

        private void UpdateCamera(float dt)
        {
            if (_cam == null || _room == null) return;
            Vector3 target = GetClampedCameraTarget();
            Vector3 pos = Vector3.Lerp(_cam.transform.position, target, 1f - Mathf.Exp(-7.5f * dt));
            if (_shakeTime > 0f && _settings.ScreenShake && !_settings.ReducedMotion)
            {
                _shakeTime -= dt;
                pos.x += UnityEngine.Random.Range(-_shakeMag, _shakeMag);
                pos.y += UnityEngine.Random.Range(-_shakeMag, _shakeMag);
            }
            _cam.transform.position = pos;
        }

        private void Shake(float duration, float mag)
        {
            _shakeTime = Mathf.Max(_shakeTime, duration);
            _shakeMag = Mathf.Max(_shakeMag, mag);
        }

        private void SpawnPopup(Vector2 worldPos, string text, Color color)
        {
            if (!_settings.DamageNumbers) return;
            _popups.Add(new FloatingText { WorldPos = worldPos, Text = text, Color = color, Life = 0.8f, MaxLife = 0.8f });
        }

        private void UpdatePopups(float dt)
        {
            for (int i = _popups.Count - 1; i >= 0; i--)
            {
                _popups[i].Life -= dt;
                _popups[i].WorldPos += new Vector2(0f, dt * 0.9f);
                if (_popups[i].Life <= 0f) _popups.RemoveAt(i);
            }
        }

        private void ShowBanner(string text, float duration)
        {
            _bannerText = text;
            _bannerTimer = duration;
        }

        private static string SkillLabel(string id)
        {
            switch (id)
            {
                case "water_blade": return "Water Blade";
                case "body_slam": return "Body Slam";
                case "sticky_thread": return "Sticky Thread";
                default: return id;
            }
        }

        private static string Label(Key k) => GameKernel.Instance?.Input.Label(k) ?? k.ToString().Replace("Digit", "");
        private static bool Pressed(Key k) => GameKernel.Instance?.Input.Read(k, false)
            ?? (Keyboard.current != null && Keyboard.current[k].wasPressedThisFrame);
        private static bool Held(Key k) => GameKernel.Instance?.Input.Read(k, true)
            ?? (Keyboard.current != null && Keyboard.current[k].isPressed);

        // ==================== GUI ====================

        private void EnsureStyles()
        {
            if (_stylesReady) return;
            _stylesReady = true;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _titleStyle.normal.textColor = new Color(1f, 0.87f, 0.56f);

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };
            _headerStyle.normal.textColor = new Color(0.68f, 0.52f, 1f);

            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                wordWrap = true
            };
            _bodyStyle.normal.textColor = new Color(0.93f, 0.94f, 0.98f);

            _smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true
            };
            _smallStyle.normal.textColor = new Color(0.76f, 0.80f, 0.88f);

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _labelStyle.normal.textColor = Color.white;

            _buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold
            };
            _buttonStyle.normal.textColor = Color.white;
        }

        private void FillRect(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _solidTex);
            GUI.color = prev;
        }

        private void DrawCard(Rect r, Color bg, Color border)
        {
            FillRect(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), border);
            FillRect(r, bg);
        }

        private void OnGUI()
        {
            if (GameKernel.Instance != null && GameKernel.Instance.Transition.Busy) return;
            if (_phase == GamePhase.Dialogue || _phase == GamePhase.PrologueDialogue) return;
            if (_constellation != null && _constellation.IsOpen) return;
            EnsureStyles();
            float scale = Mathf.Min(Screen.width / VirtualW, Screen.height / VirtualH);
            float ox = (Screen.width - VirtualW * scale) * 0.5f;
            float oy = (Screen.height - VirtualH * scale) * 0.5f;
            GUI.matrix = Matrix4x4.TRS(new Vector3(ox, oy, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));

            switch (_phase)
            {
                case GamePhase.ProloguePlatform: DrawPrologueBackdrop(); DrawProloguePlatform(); break;
                case GamePhase.Playing:
                    if (_hud == null) DrawHud();
                    DrawWorldPopups();
                    break;
                case GamePhase.EchoDuet:
                    if (_hud == null) DrawHud();
                    DrawEchoDuet();
                    break;
                case GamePhase.Shrine:
                    if (_shrineUi == null || !_shrineUi.IsOpen) DrawShrinePanel();
                    break;
                case GamePhase.Settings:
                    DrawHud();
                    DrawSettingsPanel();
                    break;
                case GamePhase.Recap:
                    DrawDaylightBackdrop();
                    DrawRecap();
                    break;
                case GamePhase.Dead:
                    DrawHud();
                    DrawDeathOverlay();
                    break;
            }
        }

        private void DrawPrologueBackdrop()
        {
            // Dusk Tokyo skyline from second_life.gd (smooth warm twilight bands)
            int bands = 16;
            for (int i = 0; i < bands; i++)
            {
                float t = i / (float)(bands - 1);
                Color c = Color.Lerp(new Color(0.133f, 0.153f, 0.337f), new Color(0.984f, 0.573f, 0.490f), t);
                FillRect(new Rect(0, i * (370f / bands), VirtualW, 370f / bands + 1f), c);
            }
            // Setting sun
            FillRect(new Rect(810, 145, 90, 90), new Color(1f, 0.80f, 0.57f, 0.88f));
            // Two-layer skyline silhouettes + lit windows
            for (int layer = 0; layer < 2; layer++)
            {
                Color ink = layer == 0 ? new Color(0.34f, 0.27f, 0.45f) : new Color(0.145f, 0.157f, 0.314f);
                for (int i = 0; i < 24; i++)
                {
                    float bx = i * 56f - 12f + layer * 28f;
                    float top = 160f + ((i * 73 + layer * 44) % 115) + layer * 38f;
                    FillRect(new Rect(bx, top, 50f, 400f - top), ink);
                    for (float wy = top + 14f; wy < 350f; wy += 20f)
                    {
                        for (int wx = 0; wx < 3; wx++)
                        {
                            if ((i * 7 + wx * 3 + (int)wy) % 5 < 3)
                            {
                                Color wc = ((int)wy + wx) % 3 == 0 ? new Color(0.47f, 0.72f, 0.81f, 0.8f) : new Color(1f, 0.75f, 0.52f, 0.85f);
                                FillRect(new Rect(bx + 8f + wx * 13f, wy, 7f, 5f), wc);
                            }
                        }
                    }
                }
            }
            // Tracks & moving commuter train
            FillRect(new Rect(0, 355, VirtualW, 365), new Color(0.08f, 0.105f, 0.21f));
            for (int i = 0; i < 6; i++)
            {
                float tx = ((_animClock * 115f + i * 240f) % 1560f) - 260f;
                FillRect(new Rect(tx, 305, 220, 48), new Color(0.48f, 0.46f, 0.57f));
                FillRect(new Rect(tx, 338, 220, 8), new Color(0.81f, 0.31f, 0.39f));
                for (int w = 0; w < 6; w++)
                    FillRect(new Rect(tx + 10f + w * 34f, 314, 24, 18), new Color(1f, 0.82f, 0.56f));
            }
            // Signal poles
            foreach (float px in new[] { 150f, 480f, 1060f })
            {
                FillRect(new Rect(px, 110, 10, 260), new Color(0.06f, 0.09f, 0.19f));
                FillRect(new Rect(px + 10, 200, 36, 44), new Color(0.10f, 0.13f, 0.25f));
                FillRect(new Rect(px + 16, 208, 24, 28), new Color(1f, 0.51f, 0.42f, 0.9f));
            }
            // Rain streaks
            for (int i = 0; i < 90; i++)
            {
                float rx = (i * 139f) % VirtualW;
                float ry = (_animClock * 360f + i * 97f) % 440f;
                FillRect(new Rect(rx, ry, 2f, 14f), new Color(0.73f, 0.85f, 1f, 0.32f));
            }
        }

        private void DrawProloguePlatform()
        {
            DrawCard(new Rect(230, 430, 820, 230), new Color(0.043f, 0.051f, 0.075f, 0.92f), new Color(0.545f, 0.36f, 0.96f, 0.85f));
            GUI.Label(new Rect(260, 446, 760, 28), Chapter1Data.PrologueHeader + "   —   Station Platform (18:45)", _headerStyle);
            GUI.Label(new Rect(260, 476, 760, 30), "Take a moment before heading to the crossing (optional memories shape Rimuru's Chapter 1 reflection):", _smallStyle);

            string uTag = _memories.Contains("umbrella") ? "[1] ✓ Night clerk (Umbrella)" : "[1] Talk to the night clerk (Umbrella)";
            string dTag = _memories.Contains("dinner") ? "[2] ✓ Text your junior (Dinner)" : "[2] Check your junior's text (Dinner)";
            string tTag = _memories.Contains("ticket") ? "[3] ✓ Worn return ticket" : "[3] Inspect your worn return ticket";

            if (GUI.Button(new Rect(260, 514, 370, 44), uTag, _buttonStyle)) InspectMemory("umbrella");
            if (GUI.Button(new Rect(650, 514, 370, 44), dTag, _buttonStyle)) InspectMemory("dinner");
            if (GUI.Button(new Rect(260, 570, 370, 44), tTag, _buttonStyle)) InspectMemory("ticket");
            if (GUI.Button(new Rect(650, 570, 370, 44), "[4 / Enter]  Walk to the Crossing  →", _buttonStyle)) InspectMemory("crossing");
        }

        private void DrawHud()
        {
            if (_settings.TelegraphShapes)
                foreach (var foe in _foes)
                {
                    if (foe.TelegraphTimer <= 0 || foe.Defeated || foe.Absorbed) continue;
                    var pos = _cam.WorldToViewportPoint(foe.Go.transform.position);
                    GUI.Label(new Rect(pos.x * VirtualW - 12, (1 - pos.y) * VirtualH - 64, 52, 32),
                        foe.Def.Kind == "serpent" ? ">>" : "!", _headerStyle);
                }
            var stats = PlayerProgression.ComputeStats(_save.Progression, "slime");

            // Top-left Player Vitals (HP w/ lag bar, MP, STA, LV/Coins)
            DrawCard(new Rect(20, 18, 300, 114), new Color(0.043f, 0.051f, 0.075f, 0.90f), new Color(0.188f, 0.212f, 0.239f, 1f));
            GUI.Label(new Rect(34, 24, 180, 22), _flags.Contains("pact") ? "RIMURU TEMPEST" : "RIMURU  •  SLIME", _headerStyle);
            GUI.Label(new Rect(205, 26, 102, 20), $"Lv {_save.Progression.Level}   {_save.Progression.Coins} S", _smallStyle);

            DrawBar(new Rect(34, 52, 272, 16), _hpLag / stats.MaxHp, _hp / stats.MaxHp, new Color(0.95f, 0.34f, 0.38f), $"HP  {Mathf.CeilToInt(_hp)}/{stats.MaxHp}");
            DrawBar(new Rect(34, 74, 272, 16), _mp / stats.MaxMp, _mp / stats.MaxMp, new Color(0.32f, 0.72f, 1f), $"MP  {Mathf.FloorToInt(_mp)}/{stats.MaxMp}");
            DrawBar(new Rect(34, 96, 272, 16), _sta / stats.MaxStamina, _sta / stats.MaxStamina, new Color(0.95f, 0.80f, 0.35f), $"STA  {Mathf.FloorToInt(_sta)}/{Mathf.RoundToInt(stats.MaxStamina)}");

            // Top-right Chapter 1 Objective Card + Green Directional Compass
            DrawCard(new Rect(900, 18, 360, 96), new Color(0.043f, 0.051f, 0.075f, 0.90f), new Color(0.545f, 0.36f, 0.96f, 0.75f));
            GUI.Label(new Rect(916, 24, 328, 22), $"{_room.DisplayName}   •   Echoes {_echoes.Count}/4{(_echoes.Count >= 4 ? " (Pearl)" : "")}", _headerStyle);
            string obj = Chapter1Data.ObjectiveText(_room.Id, _flags, _skills);
            GUI.Label(new Rect(916, 50, 328, 28), obj, _bodyStyle);

            var marker = Chapter1Data.ObjectiveMarkerPx(_room, _flags, _skills);
            Vector2 delta = new Vector2(marker.X - _playerPx.x, marker.Y - _playerPx.y);
            string dirArrow = delta.magnitude < 26f ? "● Here" : Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? (delta.x > 0 ? "→ East" : "← West") : (delta.y > 0 ? "↓ South" : "↑ North");
            string serpentTag = _flags.Contains("serpent") ? "Serpent Scale ✓" : "Violet pool optional";
            GUI.Label(new Rect(916, 82, 328, 20), $"Compass: {dirArrow}     •     {serpentTag}", _smallStyle);

            // Context Interact Hint
            string hint = GetInteractHint();
            if (!string.IsNullOrEmpty(hint))
            {
                DrawCard(new Rect(420, 592, 440, 32), new Color(0.043f, 0.051f, 0.075f, 0.90f), new Color(0.45f, 0.95f, 0.65f, 0.85f));
                GUI.Label(new Rect(424, 594, 432, 28), hint, _labelStyle);
            }

            // Transient Banner
            if (_bannerTimer > 0f && !string.IsNullOrEmpty(_bannerText))
            {
                DrawCard(new Rect(330, 128, 620, 38), new Color(0.043f, 0.051f, 0.075f, 0.92f), new Color(1f, 0.85f, 0.45f, 0.85f));
                GUI.Label(new Rect(340, 132, 600, 30), _bannerText, _labelStyle);
            }

            // Bottom Hotbar (1-3 Skills + Predator + Shrine/Settings/Mute)
            DrawSkillSlot(new Rect(320, 642, 124, 54), Label(Key.Digit1), "Water Blade", "4 MP", _skills.Contains("water_blade"), _skillCooldowns.ContainsKey("water_blade"));
            DrawSkillSlot(new Rect(452, 642, 124, 54), Label(Key.Digit2), "Body Slam", "0 MP", _skills.Contains("body_slam"), _skillCooldowns.ContainsKey("body_slam"));
            DrawSkillSlot(new Rect(584, 642, 124, 54), Label(Key.Digit3), "Sticky Thread", "6 MP", _skills.Contains("sticky_thread"), _skillCooldowns.ContainsKey("sticky_thread"));

            if (GUI.Button(new Rect(720, 646, 110, 44), $"Predator [{Label(Key.P)}]", _buttonStyle)) TryPredator();
            if (GUI.Button(new Rect(838, 646, 102, 44), $"Shrine [{Label(Key.Tab)}]", _buttonStyle)) { _phase = GamePhase.Shrine; _sfx.Play("ui_click"); }
            if (GUI.Button(new Rect(948, 646, 102, 44), $"Settings [{Label(Key.O)}]", _buttonStyle)) { _phase = GamePhase.Settings; _sfx.Play("ui_click"); }
            if (GUI.Button(new Rect(1058, 646, 86, 44), _settings.Muted ? $"Muted [{Label(Key.M)}]" : $"Audio [{Label(Key.M)}]", _buttonStyle))
            {
                _settings.Muted = _sfx.ToggleMute();
                GameSettingsService.Save(_settingsPath, _settings);
            }
            GUI.Label(new Rect(20, 672, 290, 28), $"{Label(Key.Space)} Dodge   {Label(Key.J)} Slash   {Label(Key.K)} Charge   {Label(Key.LeftShift)} Guard", _smallStyle);
        }

        private void DrawBar(Rect r, float lagRatio, float ratio, Color fill, string text)
        {
            FillRect(r, new Color(0.11f, 0.13f, 0.17f));
            FillRect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(lagRatio), r.height), new Color(1f, 1f, 1f, 0.45f));
            FillRect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(ratio), r.height), fill);
            GUI.Label(r, text, _labelStyle);
        }

        private void DrawSkillSlot(Rect r, string key, string label, string cost, bool unlocked, bool onCooldown)
        {
            Color border = unlocked ? (onCooldown ? new Color(0.35f, 0.35f, 0.45f) : new Color(0.545f, 0.36f, 0.96f)) : new Color(0.18f, 0.20f, 0.24f);
            DrawCard(r, unlocked ? new Color(0.09f, 0.106f, 0.133f, 0.94f) : new Color(0.05f, 0.055f, 0.07f, 0.85f), border);
            GUI.Label(new Rect(r.x + 6, r.y + 4, r.width - 12, 18), unlocked ? $"[{key}] {label}" : $"[{key}] Locked", _smallStyle);
            GUI.Label(new Rect(r.x + 6, r.y + 28, r.width - 12, 18), unlocked ? (onCooldown ? "Recharging" : cost) : "Predator", _smallStyle);
        }

        private string GetInteractHint() => InteractionText()
            .Replace("[E / Enter]", "[" + Label(Key.E) + "]").Replace("[Tab]", "[" + Label(Key.Tab) + "]")
            .Replace("[1]", "[" + Label(Key.Digit1) + "]").Replace("[2]", "[" + Label(Key.Digit2) + "]")
            .Replace("[3]", "[" + Label(Key.Digit3) + "]");

        private string InteractionText()
        {
            string lm = Chapter1Data.NearLandmark(_room.Id, _playerPx.x, _playerPx.y, _flags);
            switch (lm)
            {
                case "herb": return "[E / Enter]  Gather Hipokute herb";
                case "dragon": return "[E / Enter]  Speak to the Storm Dragon";
                case "pit": return "[E / Enter]  Examine the violet pool";
                case "rubble": return "Cast [2] Body Slam inside the gold ring";
                case "current": return "Cast [1] Water Blade inside the blue ring";
                case "silk": return "Cast [3] Sticky Thread inside the lilac ring";
            }
            char m = _room.NearestMarker(_playerPx.x, _playerPx.y, 34f);
            if (m == '+') return "[E / Enter]  Rest & Save   •   [Tab] Shrine";
            if (m == '*') return _echoes.Contains(_room.Id) ? "[E / Enter]  Replay Echo Stone" : "[E / Enter]  Resonate with Echo Stone";
            if (m == '>') return _room.Id == "veldora_chamber" ? (_flags.Contains("pact") ? "[E / Enter]  Step into the sunlight" : "Sealed until the pact") : "[E / Enter]  Enter east passage";
            if (m == '<') return "[E / Enter]  Return west";
            return string.Empty;
        }

        private void DrawWorldPopups()
        {
            foreach (var p in _popups)
            {
                Vector3 sp = _cam.WorldToScreenPoint(new Vector3(p.WorldPos.x, p.WorldPos.y, 0f));
                if (sp.z < 0f) continue;
                float scale = Mathf.Min(Screen.width / VirtualW, Screen.height / VirtualH);
                float ox = (Screen.width - VirtualW * scale) * 0.5f;
                float oy = (Screen.height - VirtualH * scale) * 0.5f;
                float vx = (sp.x - ox) / scale;
                float vy = ((Screen.height - sp.y) - oy) / scale;
                var st = new GUIStyle(_labelStyle) { fontSize = 15 };
                st.normal.textColor = new Color(p.Color.r, p.Color.g, p.Color.b, Mathf.Clamp01(p.Life / p.MaxLife));
                GUI.Label(new Rect(vx - 60, vy - 12, 120, 24), p.Text, st);
            }
        }

        private void DrawEchoDuet()
        {
            DrawCard(new Rect(390, 200, 500, 240), new Color(0.043f, 0.051f, 0.075f, 0.96f), new Color(1f, 0.85f, 0.42f, 0.9f));
            GUI.Label(new Rect(420, 218, 440, 26), $"ECHO STONE DUET   •   {_duetHits} / {_duetRequired}", _headerStyle);
            GUI.Label(new Rect(420, 250, 440, 42), _duetStatus, _smallStyle);

            Rect bar = new Rect(430, 310, 420, 34);
            FillRect(bar, new Color(0.11f, 0.13f, 0.18f));
            FillRect(new Rect(bar.x + bar.width * 0.35f, bar.y, bar.width * 0.30f, bar.height), _duetFlash > 0f ? new Color(0.5f, 1f, 0.65f, 0.85f) : new Color(1f, 0.84f, 0.42f, 0.35f));
            float markerX = bar.x + _duetBeat * (bar.width - 14f);
            FillRect(new Rect(markerX, bar.y - 6f, 14f, bar.height + 12f), new Color(0.68f, 0.52f, 1f, 1f));

            if (GUI.Button(new Rect(470, 376, 170, 38), "Chime [Space]", _buttonStyle))
            {
                AttemptEchoChime();
            }
            if (GUI.Button(new Rect(660, 376, 150, 38), "Leave [Esc]", _buttonStyle)) _phase = GamePhase.Playing;
        }

        private void OpenShrineOverlay()
        {
            _phase = GamePhase.Shrine;
            if (_shrineUi != null && _room != null)
            {
                _shrineUi.Open(
                    _room.DisplayName,
                    _save.Progression,
                    _skills,
                    _visited,
                    () => { if (_phase == GamePhase.Shrine) _phase = GamePhase.Playing; },
                    () =>
                    {
                        if (_constellation != null && GameKernel.Instance?.Active != null)
                        {
                            PersistSave(false);
                            _constellation.Open(GameKernel.Instance.Active);
                        }
                        else
                        {
                            ShowBanner("Launch via Boot / MainMenu to open the Constellation Skill Tree.", 2.6f);
                            _phase = GamePhase.Playing;
                        }
                    },
                    (rid) => EnterRoom(rid, "+"),
                    (msg) => { PersistSave(false); ShowBanner(msg, 2.0f); });
            }
        }

        private void DrawShrinePanel()
        {
            DrawCard(new Rect(310, 120, 660, 460), new Color(0.043f, 0.051f, 0.075f, 0.97f), new Color(0.545f, 0.36f, 0.96f, 0.9f));
            GUI.Label(new Rect(336, 138, 420, 26), $"AQUA SHRINE   •   {_room.DisplayName}", _headerStyle);
            if (GUI.Button(new Rect(860, 134, 88, 30), "Close", _buttonStyle)) { _phase = GamePhase.Playing; _sfx.Play("ui_click"); return; }

            if (GUI.Button(new Rect(336, 176, 128, 32), "Stats / Level", _buttonStyle)) _shrineTab = 0;
            if (GUI.Button(new Rect(472, 176, 118, 32), "Item Shop", _buttonStyle)) _shrineTab = 1;
            if (GUI.Button(new Rect(598, 176, 118, 32), "Fast Travel", _buttonStyle)) _shrineTab = 2;
            if (GUI.Button(new Rect(724, 176, 210, 32), "Skill Tree (Constellation)", _buttonStyle))
            {
                _sfx.Play("ui_click");
                if (_constellation != null && GameKernel.Instance?.Active != null)
                {
                    PersistSave(false);
                    _constellation.Open(GameKernel.Instance.Active);
                }
                else
                {
                    ShowBanner("Launch via Boot / MainMenu to open the Constellation Skill Tree.", 2.6f);
                }
                return;
            }

            var p = _save.Progression;
            if (_shrineTab == 0)
            {
                GUI.Label(new Rect(336, 224, 600, 24), $"Level {p.Level}   •   XP {p.Xp}/{PlayerProgression.XpToNext(p.Level)}   •   Stat Pts: {p.StatPoints}   •   Coins: {p.Coins} S", _smallStyle);
                string[] attrs = { "vitality", "strength", "agility", "magicule", "stamina" };
                for (int i = 0; i < attrs.Length; i++)
                {
                    string a = attrs[i];
                    GUI.Label(new Rect(340, 262 + i * 44, 220, 30), $"{a.ToUpperInvariant()}: {p.Stats[a]}", _bodyStyle);
                    GUI.enabled = p.StatPoints > 0;
                    if (GUI.Button(new Rect(560, 262 + i * 44, 100, 30), "+1", _buttonStyle))
                    {
                        if (PlayerProgression.Spend(p, a, new List<string>(_skills)))
                        {
                            _sfx.Play("ui_click");
                            PersistSave(false);
                        }
                    }
                    GUI.enabled = true;
                }
            }
            else if (_shrineTab == 1)
            {
                string[] stock = { "herb", "salve", "iron_shield", "mana_crest", "gluttony_fang" };
                for (int i = 0; i < stock.Length; i++)
                {
                    string id = stock[i];
                    if (!GoodsCatalog.Items.ContainsKey(id)) continue;
                    int price = GoodsCatalog.Price(id, resale: false);
                    int owned = p.Cargo.TryGetValue(id, out int q0) ? q0 : 0;
                    GUI.Label(new Rect(340, 232 + i * 48, 340, 34), $"{GoodsCatalog.Items[id].Label}   ({price} S)  [x{owned}]", _bodyStyle);
                    GUI.enabled = p.Coins >= price;
                    if (GUI.Button(new Rect(700, 232 + i * 48, 120, 32), "Buy", _buttonStyle))
                    {
                        p.Coins -= price;
                        p.Cargo[id] = (p.Cargo.TryGetValue(id, out int q) ? q : 0) + 1;
                        if (id == "iron_shield") p.Equipped["shield"] = id;
                        else if (id == "mana_crest" || id == "gluttony_fang") p.Equipped["accessory"] = id;
                        _sfx.Play("coin");
                        ShowBanner($"Purchased {GoodsCatalog.Items[id].Label}!", 2.0f);
                        PersistSave(false);
                    }
                    GUI.enabled = true;
                }
            }
            else
            {
                for (int i = 0; i < Chapter1Data.RoomOrder.Length; i++)
                {
                    string rid = Chapter1Data.RoomOrder[i];
                    var rm = Chapter1Data.Rooms[rid];
                    bool unlocked = _visited.Contains(rid);
                    GUI.enabled = unlocked;
                    if (GUI.Button(new Rect(340, 232 + i * 48, 420, 36), unlocked ? $"Travel to {rm.DisplayName}" : $"{rm.DisplayName} (Undiscovered)", _buttonStyle))
                    {
                        EnterRoom(rid, "+");
                        return;
                    }
                    GUI.enabled = true;
                }
            }
        }

        private void DrawSettingsPanel()
        {
            DrawCard(new Rect(420, 180, 440, 360), new Color(0.043f, 0.051f, 0.075f, 0.97f), new Color(0.545f, 0.36f, 0.96f, 0.9f));
            GUI.Label(new Rect(446, 198, 280, 28), "SETTINGS", _headerStyle);
            if (GUI.Button(new Rect(754, 196, 82, 28), "Close", _buttonStyle)) _phase = GamePhase.Playing;

            GUI.Label(new Rect(446, 244, 200, 24), $"Volume: {Mathf.RoundToInt(_settings.MasterVolume * 100f)}%", _smallStyle);
            _settings.MasterVolume = GUI.HorizontalSlider(new Rect(600, 250, 220, 20), _settings.MasterVolume, 0f, 1f);
            _sfx.ApplySettings(_settings);

            _settings.ScreenShake = GUI.Toggle(new Rect(446, 290, 240, 28), _settings.ScreenShake, "  Screen Shake");
            _settings.DamageNumbers = GUI.Toggle(new Rect(446, 326, 240, 28), _settings.DamageNumbers, "  Floating Damage Numbers");

            if (GUI.Button(new Rect(446, 376, 380, 34), $"Difficulty: {_settings.Difficulty}  (Click to cycle)", _buttonStyle))
            {
                _settings.Difficulty = (GameDifficulty)(((int)_settings.Difficulty + 1) % 4);
                _sfx.Play("ui_click");
            }
            if (GUI.Button(new Rect(446, 472, 380, 34), "Save and return to main menu", _buttonStyle))
            {
                if (_room.Id != "serpent_pit" && !PersistSave()) return;
                GameSettingsService.Save(_settingsPath, _settings);
                Home();
            }
            if (GUI.Button(new Rect(446, 424, 380, 34), "Save Settings & Return", _buttonStyle))
            {
                GameSettingsService.Save(_settingsPath, _settings);
                _phase = GamePhase.Playing;
            }
        }

        private void DrawDaylightBackdrop()
        {
            for (int i = 0; i < 12; i++)
            {
                Color c = Color.Lerp(new Color(0.24f, 0.56f, 0.86f), new Color(0.95f, 0.84f, 0.56f), i / 11f);
                FillRect(new Rect(0, i * (VirtualH / 12f), VirtualW, VirtualH / 12f + 1f), c);
            }
        }

        private void DrawRecap()
        {
            DrawCard(new Rect(230, 140, 820, 430), new Color(0.043f, 0.051f, 0.075f, 0.92f), new Color(1f, 0.86f, 0.48f, 0.95f));
            GUI.Label(new Rect(260, 160, 760, 44), "CHAPTER 1 COMPLETE", _titleStyle);

            var rimuru = AnimePortraitLoader.Load("rimuru_slime");
            var veldora = AnimePortraitLoader.Load("veldora");
            if (rimuru != null) GUI.DrawTexture(new Rect(270, 224, 108, 108), rimuru, ScaleMode.ScaleToFit);
            if (veldora != null) GUI.DrawTexture(new Rect(902, 224, 108, 108), veldora, ScaleMode.ScaleToFit);

            for (int i = 0; i < _recapLines.Length; i++)
            {
                GUI.Label(new Rect(400, 226 + i * 76, 480, 22), _recapLines[i].Speaker, _headerStyle);
                GUI.Label(new Rect(400, 248 + i * 76, 480, 48), _recapLines[i].Text, _smallStyle);
            }

            if (GameKernel.Instance == null)
            {
                if (GUI.Button(new Rect(290, 502, 220, 42), "Play Again", _buttonStyle)) StartNewGame();
            }
            else if (GUI.Button(new Rect(290, 502, 220, 42), "Replay Chapter 1", _buttonStyle))
            {
                var kernel = GameKernel.Instance;
                var replay = SeasonMenu.ReplayCopy(1, kernel.Active.Difficulty, _readLines);
                kernel.Play(replay, replay: true);
            }
            if (GUI.Button(new Rect(530, 502, 220, 42), "Return to Title", _buttonStyle)) Home();

        }

        private void DrawDeathOverlay()
        {
            FillRect(new Rect(0, 0, VirtualW, VirtualH), new Color(0.05f, 0.02f, 0.04f, 0.72f));
            DrawCard(new Rect(420, 240, 440, 200), new Color(0.09f, 0.106f, 0.133f, 0.96f), new Color(0.95f, 0.34f, 0.38f, 0.9f));
            GUI.Label(new Rect(440, 270, 400, 44), "REFORMING...", _titleStyle);
            GUI.Label(new Rect(440, 322, 400, 28), "Your core pulls back toward the last aqua crystal.", _smallStyle);
            if (GUI.Button(new Rect(515, 368, 250, 40), "Reform at Checkpoint [Enter]", _buttonStyle)) RespawnAtAnchor();
        }
    }
}
