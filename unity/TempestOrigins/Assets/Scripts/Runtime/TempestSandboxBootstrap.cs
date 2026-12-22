using System.Collections.Generic;
using TempestOrigins.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Playable URP 2D/HD-2D Sanctuary arena for Unity 6.7 LTS.
    /// Uses real animated HD-2D sprite sheets, painted cavern backdrops, URP Light2D,
    /// hitstop/screen-shake/slash arcs/afterimages/decals, procedural SFX,
    /// QHD-safe 1280x720 scaled HUD, 13 anime portraits, and 12-page Shrine UI.
    /// </summary>
    public sealed class TempestSandboxBootstrap : MonoBehaviour
    {
        private sealed class Projectile
        {
            public GameObject Go;
            public Vector2 Velocity;
            public string SkillId;
            public int Power;
            public float Life;
        }

        private sealed class AbsorbOrb
        {
            public GameObject Go;
            public Vector3 Start;
            public float T;
            public float Duration;
        }

        private sealed class VfxSprite
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Color StartColor;
            public Vector3 StartScale;
            public Vector3 EndScale;
            public float Life;
            public float Duration;
        }

        private sealed class FloatingNote
        {
            public Vector3 WorldPos;
            public string Text;
            public Color Color;
            public float Life;
            public float Duration;
        }

        private static readonly string[] Environments =
        {
            "cave_pool", "veldora_chamber", "cave_entry", "cave_depths", "serpent_pit"
        };

        private static readonly (string Key, string Label, string Tier, int MaxHp, int FrameW, int FrameH, float Scale, string WalkClip, int WalkFrames)[] FoeWaves =
        {
            ("direwolf", "Star-Fang Wolf", "normal", 110, 80, 64, 1.05f, "run", 4),
            ("goblin_scout", "Jura Raider", "elite", 145, 64, 64, 1.15f, "walk", 4),
            ("ifrit", "Ifrit, Lord of Flame", "boss", 240, 96, 96, 1.35f, "cast", 4)
        };

        private const float VirtualW = 1280f;
        private const float VirtualH = 720f;
        private const int MaxDecals = 18;

        private ProgressionData _progression;
        private CombatState _combat;
        private readonly Dictionary<string, int> _bag = new Dictionary<string, int>();
        private SkillCatalog _skills;
        private ProceduralSfx _sfx;
        private string _form = "slime";
        private readonly List<string> _knownSkills = new List<string>
        {
            "water_blade", "acid_shot", "body_slam", "lightning_arc", "fire_bolt"
        };

        private SpriteRenderer _bgRenderer;
        private int _envIdx;

        private Transform _heroTf;
        private Hd2dSpriteAnimator _heroAnim;
        private SpriteRenderer _heroSprite;
        private SpriteRenderer _heroAura;
        private Vector2 _heroAim = Vector2.right;
        private bool _lockedOn;
        private float _afterimageTimer;
        private float _attackAnimLeft;

        private Transform _shunaTf;
        private Hd2dSpriteAnimator _shunaAnim;

        private Transform _foeTf;
        private Hd2dSpriteAnimator _foeAnim;
        private SpriteRenderer _foeSprite;
        private int _waveIdx;
        private int _foeHp = 110;
        private int _foeMaxHp = 110;
        private float _foeTelegraph;
        private float _foeAttackCooldown = 2.0f;
        private float _foeFlash;
        private float _foeStagger;
        private EnemyStatusSnapshot _foeStatus = new EnemyStatusSnapshot();
        private bool _foeAlive = true;

        private Transform _shrineTf;
        private Transform _poisonTf;
        private Light2D _shrineLight;
        private Light2D _heroLight;
        private Light2D _foeLight;
        private readonly List<Transform> _wisps = new List<Transform>();

        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly List<AbsorbOrb> _orbs = new List<AbsorbOrb>();
        private readonly List<VfxSprite> _vfx = new List<VfxSprite>();
        private readonly List<GameObject> _decals = new List<GameObject>();
        private readonly List<FloatingNote> _notes = new List<FloatingNote>();
        private readonly float[] _skillCooldowns = new float[5];

        private bool _dialogueOpen;
        private int _dialogueIdx;
        private bool _shrineOpen;
        private ShrinePage _shrinePage = ShrinePage.CodexAndBonds;
        private int _shrineCursor;
        private string _shrineSlot = string.Empty;
        private string _toast = "Great Sage   /   WASD Move · Space Dodge · J Slash · K Heavy · Shift Parry · 1-5 Skills · B Scene";
        private float _toastTimer = 6.5f;

        private Sprite _circleSprite;
        private Sprite _ringSprite;
        private Sprite _slashSprite;
        private Sprite _squareSprite;
        private Texture2D _solidTex;
        private float _animTime;
        private float _hitstop;
        private float _shake;
        private Vector3 _camBasePos = new Vector3(0f, 0f, -10f);
        private int _lastProcessedStrikeSerial = -1;
        private float _poisonHazardTick;

        private static readonly Color BgObsidian = new Color(0.043f, 0.051f, 0.063f, 1f);
        private static readonly Color CardObsidian = new Color(0.090f, 0.106f, 0.133f, 0.94f);
        private static readonly Color BorderSlate = new Color(0.188f, 0.212f, 0.239f, 1f);
        private static readonly Color Violet = new Color(0.545f, 0.361f, 0.965f, 1f);
        private static readonly Color VioletLight = new Color(0.655f, 0.545f, 0.980f, 1f);
        private static readonly Color Gold = new Color(1.000f, 0.851f, 0.573f, 1f);
        private static readonly Color Cyan = new Color(0.447f, 1.000f, 0.976f, 1f);
        private static readonly Color Danger = new Color(1.000f, 0.596f, 0.541f, 1f);
        private static readonly Color Ink = new Color(0.941f, 0.965f, 0.988f, 1f);
        private static readonly Color PoisonGreen = new Color(0.44f, 0.86f, 0.22f, 0.52f);

        private void Awake()
        {
            _solidTex = new Texture2D(1, 1);
            _solidTex.SetPixel(0, 0, Color.white);
            _solidTex.Apply();

            _circleSprite = CreateCircleSprite(64);
            _ringSprite = CreateRingSprite(128, 5);
            _slashSprite = CreateSlashArcSprite(96);
            _squareSprite = CreateSquareSprite(32);

            _sfx = gameObject.AddComponent<ProceduralSfx>();

            var skillAsset = Resources.Load<TextAsset>("Data/skills");
            _skills = SkillCatalog.FromJson(skillAsset != null ? skillAsset.text : "[]");

            _progression = PlayerProgression.Initial();
            _progression.Hotbar = new List<string> { "water_blade", "acid_shot", "body_slam", "lightning_arc", "fire_bolt" };
            _bag["salve"] = 2;
            _bag["mana_tonic"] = 2;
            _bag["iron_shield"] = 1;
            _bag["katana"] = 1;

            _combat = new CombatState(PlayerProgression.ComputeStats(_progression, _form), () => Random.value);

            BuildArena();
            BuildHero();
            BuildShrineAndShuna();
            BuildPoisonHazard();
            BuildFoe();

            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5.2f;
                cam.backgroundColor = BgObsidian;
                _camBasePos = cam.transform.position;
            }

            // Soften global Light2D so sprites stay vibrant instead of washing out under point lights.
            foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
            {
                if (l.lightType == Light2D.LightType.Global)
                {
                    l.color = new Color(0.68f, 0.66f, 0.84f, 1f);
                    l.intensity = 0.44f;
                }
            }
        }

        private void BuildArena()
        {
            var root = new GameObject("SanctuaryArena").transform;
            root.SetParent(transform, false);

            // Real painted cavern backdrop
            var bgGo = new GameObject("CavernBackdrop");
            bgGo.transform.SetParent(root, false);
            bgGo.transform.position = new Vector3(0f, 0f, 2f);
            _bgRenderer = bgGo.AddComponent<SpriteRenderer>();
            _bgRenderer.sortingOrder = -20;
            ApplyEnvironment(_envIdx);

            // Subtle rune ring around center arena
            var ring = new GameObject("SanctuaryRuneRing");
            ring.transform.SetParent(root, false);
            ring.transform.position = new Vector3(0f, -0.35f, 0.5f);
            var rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = _ringSprite;
            rsr.color = new Color(0.545f, 0.361f, 0.965f, 0.24f);
            rsr.sortingOrder = -8;
            ring.transform.localScale = new Vector3(5.6f, 3.8f, 1f);

            // Floating ember wisps + URP Light2D lanterns
            Vector3[] lanternPositions =
            {
                new Vector3(-6.2f, 3.1f, 0f),
                new Vector3(6.2f, 3.1f, 0f),
                new Vector3(-6.2f, -3.0f, 0f),
                new Vector3(6.2f, -3.0f, 0f)
            };
            for (int i = 0; i < lanternPositions.Length; i++)
            {
                var wgo = new GameObject($"EmberWisp_{i}");
                wgo.transform.SetParent(root, false);
                wgo.transform.position = lanternPositions[i];
                var anim = wgo.AddComponent<Hd2dSpriteAnimator>();
                anim.Initialize("ember_wisp", 48, 48,
                    new Dictionary<string, (int, int, float)> { ["float"] = (0, 4, 8f) }, 42f);
                anim.SetColor(i % 2 == 0 ? Cyan : VioletLight);
                anim.SetSortingOrder(6);

                var light = wgo.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.color = i % 2 == 0 ? new Color(0.45f, 0.92f, 1.0f) : new Color(0.68f, 0.44f, 1.0f);
                light.intensity = 0.68f;
                light.pointLightOuterRadius = 4.5f;
                light.pointLightInnerRadius = 0.4f;
                _wisps.Add(wgo.transform);
            }
        }

        private void ApplyEnvironment(int index)
        {
            string name = Environments[index];
            var tex = Resources.Load<Texture2D>("Environments/" + name);
            if (tex == null) return;
            tex.filterMode = FilterMode.Bilinear;
            float ppu = tex.width / 18.8f;
            _bgRenderer.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
            _bgRenderer.color = new Color(0.72f, 0.70f, 0.85f, 1f);
        }

        private void BuildHero()
        {
            var go = new GameObject("Rimuru");
            go.transform.position = new Vector3(-1.6f, -0.2f, 0f);
            _heroTf = go.transform;

            _heroSprite = go.AddComponent<SpriteRenderer>();
            _heroSprite.sortingOrder = 10;
            _heroAnim = go.AddComponent<Hd2dSpriteAnimator>();
            ApplyHeroFormSprite();

            // Ground shadow
            var sh = new GameObject("HeroShadow");
            sh.transform.SetParent(go.transform, false);
            sh.transform.localPosition = new Vector3(0f, -0.05f, 0.1f);
            var ssr = sh.AddComponent<SpriteRenderer>();
            ssr.sprite = _circleSprite;
            ssr.color = new Color(0f, 0f, 0f, 0.42f);
            ssr.sortingOrder = 2;
            sh.transform.localScale = new Vector3(1.1f, 0.36f, 1f);

            // Aura ring
            var auraGo = new GameObject("Aura");
            auraGo.transform.SetParent(go.transform, false);
            auraGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            _heroAura = auraGo.AddComponent<SpriteRenderer>();
            _heroAura.sprite = _ringSprite;
            _heroAura.color = new Color(0.45f, 1f, 0.98f, 0.35f);
            _heroAura.sortingOrder = 4;
            auraGo.transform.localScale = Vector3.one * 1.15f;

            _heroLight = go.AddComponent<Light2D>();
            _heroLight.lightType = Light2D.LightType.Point;
            _heroLight.color = new Color(0.45f, 0.88f, 1f);
            _heroLight.intensity = 0.48f;
            _heroLight.pointLightOuterRadius = 3.2f;
        }

        private void ApplyHeroFormSprite()
        {
            if (_form == "slime")
            {
                _heroAnim.Initialize("rimuru_slime", 48, 40, new Dictionary<string, (int, int, float)>
                {
                    ["idle"] = (0, 4, 8f),
                    ["move"] = (1, 6, 9f),
                    ["attack"] = (2, 4, 14f)
                }, 38f);
                _heroTf.localScale = Vector3.one * 1.2f;
            }
            else
            {
                _heroAnim.Initialize("rimuru_human", 64, 64, new Dictionary<string, (int, int, float)>
                {
                    ["idle"] = (0, 4, 7f),
                    ["move"] = (1, 6, 10f),
                    ["attack"] = (2, 4, 12f),
                    ["cast"] = (3, 4, 10f)
                }, 38f);
                _heroTf.localScale = Vector3.one * 1.15f;
            }
            _heroAnim.SetSortingOrder(10);
        }

        private void BuildShrineAndShuna()
        {
            var go = new GameObject("RestShrine");
            go.transform.position = new Vector3(-5.1f, 1.25f, 0f);
            _shrineTf = go.transform;

            var baseSr = go.AddComponent<SpriteRenderer>();
            baseSr.sprite = CreateShrinePedestalSprite();
            baseSr.sortingOrder = 2;
            go.transform.localScale = Vector3.one * 1.45f;

            var gem = new GameObject("ShrineCrystal");
            gem.transform.SetParent(go.transform, false);
            gem.transform.localPosition = new Vector3(0f, 0.62f, -0.1f);
            var gsr = gem.AddComponent<SpriteRenderer>();
            gsr.sprite = CreateDiamondSprite(24);
            gsr.color = Gold;
            gsr.sortingOrder = 4;
            gem.transform.localScale = Vector3.one * 0.42f;

            _shrineLight = go.AddComponent<Light2D>();
            _shrineLight.lightType = Light2D.LightType.Point;
            _shrineLight.color = Gold;
            _shrineLight.intensity = 0.72f;
            _shrineLight.pointLightOuterRadius = 3.9f;

            // Shuna standing beside the Shrine
            var shunaGo = new GameObject("Shuna");
            shunaGo.transform.position = new Vector3(-4.0f, 0.8f, 0f);
            _shunaTf = shunaGo.transform;
            _shunaAnim = shunaGo.AddComponent<Hd2dSpriteAnimator>();
            _shunaAnim.Initialize("shuna", 64, 64, new Dictionary<string, (int, int, float)>
            {
                ["idle"] = (0, 4, 7f),
                ["wave"] = (1, 4, 7f)
            }, 38f);
            _shunaAnim.SetSortingOrder(8);
            shunaGo.transform.localScale = Vector3.one * 1.12f;
        }

        private void BuildPoisonHazard()
        {
            var go = new GameObject("PoisonPool");
            go.transform.position = new Vector3(1.1f, -2.5f, 0.2f);
            _poisonTf = go.transform;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = PoisonGreen;
            sr.sortingOrder = -3;
            go.transform.localScale = new Vector3(2.3f, 1.35f, 1f);
        }

        private void BuildFoe()
        {
            var go = new GameObject("TempestFoe");
            go.transform.position = new Vector3(3.4f, -0.2f, 0f);
            _foeTf = go.transform;

            _foeSprite = go.AddComponent<SpriteRenderer>();
            _foeSprite.sortingOrder = 9;
            _foeAnim = go.AddComponent<Hd2dSpriteAnimator>();

            var sh = new GameObject("FoeShadow");
            sh.transform.SetParent(go.transform, false);
            sh.transform.localPosition = new Vector3(0f, -0.05f, 0.1f);
            var ssr = sh.AddComponent<SpriteRenderer>();
            ssr.sprite = _circleSprite;
            ssr.color = new Color(0f, 0f, 0f, 0.45f);
            ssr.sortingOrder = 2;
            sh.transform.localScale = new Vector3(1.25f, 0.40f, 1f);

            _foeLight = go.AddComponent<Light2D>();
            _foeLight.lightType = Light2D.LightType.Point;
            _foeLight.color = new Color(1f, 0.42f, 0.26f);
            _foeLight.intensity = 0.46f;
            _foeLight.pointLightOuterRadius = 2.8f;

            ApplyFoeWave(_waveIdx);
        }

        private void ApplyFoeWave(int idx)
        {
            var w = FoeWaves[idx];
            _foeMaxHp = w.MaxHp;
            _foeHp = w.MaxHp;
            _foeAlive = true;
            _foeTelegraph = 0f;
            _foeStagger = 0f;
            _foeAttackCooldown = 1.6f;
            _foeStatus = new EnemyStatusSnapshot();
            _foeTf.position = new Vector3(3.4f, -0.2f, 0f);
            _foeTf.localScale = Vector3.one * w.Scale;
            _foeTf.gameObject.SetActive(true);

            _foeAnim.Initialize(w.Key, w.FrameW, w.FrameH, new Dictionary<string, (int, int, float)>
            {
                ["idle"] = (0, 4, 7f),
                ["move"] = (1, w.WalkFrames, 9f)
            }, 38f);
            _foeAnim.SetSortingOrder(9);
            _foeLight.color = w.Tier == "boss" ? new Color(1f, 0.50f, 0.15f) : w.Tier == "elite" ? VioletLight : new Color(0.95f, 0.36f, 0.32f);
        }

        private void Update()
        {
            float rawDt = Time.deltaTime;
            _animTime += rawDt;
            _toastTimer = Mathf.Max(0f, _toastTimer - rawDt);

            for (int i = 0; i < _skillCooldowns.Length; i++)
                _skillCooldowns[i] = Mathf.Max(0f, _skillCooldowns[i] - rawDt);

            UpdateCameraShake(rawDt);

            if (_hitstop > 0f)
            {
                _hitstop = Mathf.Max(0f, _hitstop - rawDt);
                return;
            }

            HandleGlobalHotkeys();

            if (_shrineOpen)
            {
                HandleShrineInput();
                UpdateAmbientVisuals();
                return;
            }

            if (_dialogueOpen)
            {
                var kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.tKey.wasPressedThisFrame))
                    _dialogueIdx = (_dialogueIdx + 1) % AnimePortraitCatalog.Roster.Count;
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                    _dialogueOpen = false;
                UpdateAmbientVisuals();
                return;
            }

            StepGameplay(rawDt);
            UpdateProjectiles(rawDt);
            UpdateOrbs(rawDt);
            UpdateVfx(rawDt);
            UpdateNotes(rawDt);
            UpdateAmbientVisuals();
        }

        private void UpdateCameraShake(float dt)
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (_shake > 0f)
            {
                _shake = Mathf.Max(0f, _shake - dt * 2.8f);
                Vector2 offset = Random.insideUnitCircle * (_shake * 0.18f);
                cam.transform.position = _camBasePos + new Vector3(offset.x, offset.y, 0f);
            }
            else
            {
                cam.transform.position = _camBasePos;
            }
        }

        private void HandleGlobalHotkeys()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;

            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame)
                {
                    _shrineOpen = !_shrineOpen;
                    _dialogueOpen = false;
                    _shrineSlot = string.Empty;
                    _sfx.Play("shrine");
                }
                else if (kb.eKey.wasPressedThisFrame && Vector2.Distance(_heroTf.position, _shrineTf.position) < 2.4f)
                {
                    _shrineOpen = !_shrineOpen;
                    _dialogueOpen = false;
                    _shrinePage = ShrinePage.Rest;
                    _shrineCursor = 0;
                    _shrineSlot = string.Empty;
                    _sfx.Play("shrine");
                }
                else if (kb.escapeKey.wasPressedThisFrame && (_shrineOpen || _dialogueOpen))
                {
                    if (_shrineOpen && _shrineSlot.Length > 0) _shrineSlot = string.Empty;
                    else { _shrineOpen = false; _dialogueOpen = false; }
                }
                else if (kb.tKey.wasPressedThisFrame && !_shrineOpen)
                {
                    _dialogueOpen = !_dialogueOpen;
                }
                else if (kb.bKey.wasPressedThisFrame && !_shrineOpen)
                {
                    _envIdx = (_envIdx + 1) % Environments.Length;
                    ApplyEnvironment(_envIdx);
                    ShowToast($"Scene   /   {Environments[_envIdx].Replace('_', ' ')}");
                }
                else if (kb.qKey.wasPressedThisFrame && !_shrineOpen)
                {
                    _form = _form == "slime" ? "human" : "slime";
                    ApplyHeroFormSprite();
                    _combat.Stats = PlayerProgression.ComputeStats(_progression, _form);
                    _combat.Hp = Mathf.Min(_combat.Hp, _combat.MaxHp);
                    _combat.Mp = Mathf.Min(_combat.Mp, _combat.MaxMp);
                    _combat.Stamina = Mathf.Min(_combat.Stamina, _combat.Stats.MaxStamina);
                    SpawnVfxRing(_heroTf.position + Vector3.up * 0.4f, _form == "slime" ? Cyan : VioletLight, 0.3f, 2.0f, 0.35f);
                    _sfx.Play("synergy");
                    ShowToast(_form == "slime"
                        ? "Slime Form   /   +20% Magic Resist · +25% Gluttony"
                        : "Human Form   /   +10% Crit · +20% Parry · +15% Katana Speed");
                }
                else if (kb.rKey.wasPressedThisFrame && !_shrineOpen)
                {
                    _waveIdx = (_waveIdx + 1) % FoeWaves.Length;
                    ApplyFoeWave(_waveIdx);
                    ShowToast($"Wave {_waveIdx + 1}   /   {FoeWaves[_waveIdx].Label}");
                }
                else if (kb.fKey.wasPressedThisFrame && !_shrineOpen)
                {
                    _lockedOn = !_lockedOn && _foeAlive;
                    ShowToast(_lockedOn ? $"Target Locked: {FoeWaves[_waveIdx].Label}" : "Lock-on cleared");
                }
            }

            if (pad != null && pad.rightStickButton.wasPressedThisFrame)
            {
                if (pad.leftTrigger.ReadValue() > 0.5f)
                    _shrineOpen = !_shrineOpen;
                else
                    _lockedOn = !_lockedOn && _foeAlive;
            }
        }

        private void HandleShrineInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
            {
                _shrinePage = (ShrinePage)(((int)_shrinePage - 1 + 12) % 12);
                _shrineCursor = 0;
                _shrineSlot = string.Empty;
            }
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
            {
                _shrinePage = (ShrinePage)(((int)_shrinePage + 1) % 12);
                _shrineCursor = 0;
                _shrineSlot = string.Empty;
            }

            var rows = GetShrineRows();
            if (rows.Count == 0) return;

            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
                _shrineCursor = (_shrineCursor - 1 + rows.Count) % rows.Count;
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                _shrineCursor = (_shrineCursor + 1) % rows.Count;
            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                ConfirmShrineChoice(rows[_shrineCursor]);
        }

        private List<string> GetShrineRows()
        {
            switch (_shrinePage)
            {
                case ShrinePage.Rest: return new List<string> { "Rest and refill pools" };
                case ShrinePage.Attributes: return new List<string> { "vitality", "strength", "agility", "magicule", "stamina" };
                case ShrinePage.SkillRanks:
                    var sk = new List<string> { "predator" };
                    sk.AddRange(_knownSkills);
                    return sk;
                case ShrinePage.Travel: return new List<string>(_progression.ShrinesDiscovered);
                case ShrinePage.Equipment:
                    if (string.IsNullOrEmpty(_shrineSlot))
                        return new List<string> { "weapon", "shield", "armor", "accessory" };
                    var opts = new List<string>();
                    if (!string.IsNullOrEmpty(_progression.Equipped[_shrineSlot])) opts.Add(string.Empty);
                    foreach (var kv in _bag) if (PlayerProgression.Fits(_shrineSlot, kv.Key)) opts.Add(kv.Key);
                    return opts;
                case ShrinePage.Satchel:
                    var sat = new List<string> { "charge" };
                    foreach (var kv in _bag)
                        if (GoodsCatalog.Items[kv.Key].Category == ItemCategory.Provision || GoodsCatalog.Items[kv.Key].Category == ItemCategory.ManaBrew)
                            sat.Add(kv.Key);
                    return sat;
                case ShrinePage.Sell: return new List<string>(_bag.Keys);
                case ShrinePage.CodexAndBonds: return new List<string>(AnimePortraitCatalog.Roster);
                default: return new List<string>(RestShrineService.GetStock(_shrinePage, "sanctuary", _progression.Level, hasSmithy: true));
            }
        }

        private void ConfirmShrineChoice(string id)
        {
            switch (_shrinePage)
            {
                case ShrinePage.Rest:
                    ShowToast(RestShrineService.RestAndRefill(_progression, "sanctuary", _combat, () => true));
                    _sfx.Play("shrine");
                    ApplyFoeWave(_waveIdx);
                    break;
                case ShrinePage.Attributes:
                case ShrinePage.SkillRanks:
                    if (PlayerProgression.Spend(_progression, id, _knownSkills))
                    {
                        _combat.Stats = PlayerProgression.ComputeStats(_progression, _form);
                        _sfx.Play("levelup");
                        ShowToast($"Upgraded {id}");
                    }
                    else ShowToast("No points available or rank capped");
                    break;
                case ShrinePage.Equipment:
                    if (string.IsNullOrEmpty(_shrineSlot)) { _shrineSlot = id; _shrineCursor = 0; }
                    else
                    {
                        string err = RestShrineService.EquipGear(_progression, _bag, _shrineSlot, id, () => true);
                        _combat.Stats = PlayerProgression.ComputeStats(_progression, _form);
                        _shrineSlot = string.Empty;
                        ShowToast(err);
                    }
                    break;
                case ShrinePage.Satchel:
                    string err2 = RestShrineService.ConsumeProvision(_progression, _bag, _combat, id);
                    ShowToast(string.IsNullOrEmpty(err2) ? $"Used {id}" : err2);
                    if (string.IsNullOrEmpty(err2)) _sfx.Play("absorb");
                    break;
                case ShrinePage.CodexAndBonds:
                    var info = AnimePortraitCatalog.ResolveInfo(id);
                    if (info != null) ShowToast(info.Quote);
                    break;
                default:
                    var stock = RestShrineService.GetStock(_shrinePage, "sanctuary", _progression.Level, hasSmithy: true);
                    ShowToast(RestShrineService.BuyOrSell(_progression, _bag, stock, id, _shrinePage == ShrinePage.Sell, () => true));
                    break;
            }
        }

        private void StepGameplay(float dt)
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            Vector2 move = Vector2.zero;
            bool guardHeld = false;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                guardHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

                if (kb.jKey.wasPressedThisFrame) { _combat.Queue(new ActionCommand("light", GetAim(move))); _sfx.Play("slash"); }
                if (kb.kKey.wasPressedThisFrame) _combat.Queue(new ActionCommand("heavy", GetAim(move)));
                if (kb.kKey.wasReleasedThisFrame) _combat.Held = false;
                if (kb.spaceKey.wasPressedThisFrame) { _combat.Queue(new ActionCommand("dodge", GetAim(move))); _sfx.Play("dodge"); }

                if (kb.digit1Key.wasPressedThisFrame) TryCastSkill(0);
                if (kb.digit2Key.wasPressedThisFrame) TryCastSkill(1);
                if (kb.digit3Key.wasPressedThisFrame) TryCastSkill(2);
                if (kb.digit4Key.wasPressedThisFrame) TryCastSkill(3);
                if (kb.digit5Key.wasPressedThisFrame) TryCastSkill(4);
            }

            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f) move = stick;
                guardHeld |= pad.leftShoulder.isPressed;
                if (pad.buttonWest.wasPressedThisFrame) { _combat.Queue(new ActionCommand("light", GetAim(move))); _sfx.Play("slash"); }
                if (pad.buttonNorth.wasPressedThisFrame) _combat.Queue(new ActionCommand("heavy", GetAim(move)));
                if (pad.buttonNorth.wasReleasedThisFrame) _combat.Held = false;
                if (pad.buttonSouth.wasPressedThisFrame) { _combat.Queue(new ActionCommand("dodge", GetAim(move))); _sfx.Play("dodge"); }
            }

            if (move.sqrMagnitude > 0.04f)
            {
                move.Normalize();
                _heroAim = move;
            }

            _combat.Step(dt, guardHeld, _foeAlive);
            var motion = _combat.Motion(new Vec2(move.x * 4.5f, move.y * 4.5f), dt);
            Vector3 nextPos = _heroTf.position + new Vector3(motion.X * dt, motion.Y * dt, 0f);
            nextPos.x = Mathf.Clamp(nextPos.x, -7.2f, 7.2f);
            nextPos.y = Mathf.Clamp(nextPos.y, -3.9f, 3.8f);
            _heroTf.position = nextPos;

            // Dash afterimage trail
            if (_combat.DashLeft > 0f)
            {
                _afterimageTimer -= dt;
                if (_afterimageTimer <= 0f)
                {
                    _afterimageTimer = 0.04f;
                    SpawnAfterimage();
                }
            }

            // Drive hero animation state
            _heroAnim.SetFlipX(_heroAim.x < -0.05f);
            if (_attackAnimLeft > 0f)
            {
                _attackAnimLeft -= dt;
                _heroAnim.Play("attack", false);
            }
            else if (move.sqrMagnitude > 0.04f || _combat.DashLeft > 0f)
                _heroAnim.Play("move", true);
            else
                _heroAnim.Play("idle", true);

            // Check hero melee strike hit & spawn slash arc
            var strike = _combat.CurrentStrike;
            if (strike != null && strike.Phase == StrikePhase.Active && strike.Serial != _lastProcessedStrikeSerial)
            {
                _lastProcessedStrikeSerial = strike.Serial;
                _attackAnimLeft = 0.25f;
                SpawnSlashArc(new Vector2(strike.Direction.X, strike.Direction.Y), strike.Heavy ? 2.15f : 1.45f,
                    strike.Predator ? Gold : strike.Heavy ? VioletLight : Cyan);
                if (strike.Heavy) _sfx.Play("heavy");

                if (_foeAlive)
                {
                    Vector2 diff = _foeTf.position - _heroTf.position;
                    float worldReach = strike.Reach / 19f;
                    if (diff.magnitude <= worldReach + 0.85f)
                    {
                        int dmg = StrikeTimeline.ComputeDamage(
                            strike.Power,
                            Mathf.RoundToInt(_combat.Stats.Melee),
                            strike.Heavy ? 1.45f : 1.0f,
                            defense: 8,
                            crit: strike.Predator ? 1.85f : strike.Critical ? 1.5f : 1.0f);
                        var res = _combat.RegisterHitLanded(strike, _foeStatus);
                        _hitstop = strike.Predator || strike.Heavy ? 0.065f : 0.032f;
                        _shake = strike.Predator ? 0.9f : strike.Heavy ? 0.65f : 0.30f;
                        _sfx.Play("hit");
                        if (strike.Heavy || strike.Predator)
                            SpawnDecal(_foeTf.position, new Color(0.10f, 0.08f, 0.16f, 0.45f), 0.95f);

                        DamageFoe(dmg, strike.Predator ? "PREDATOR!" : strike.Critical ? "CRIT" : "", res.Reaction);
                        if (res.MpRecovered > 0)
                            SpawnNote(_heroTf.position + Vector3.up * 0.9f, $"+{res.MpRecovered} MP", Cyan);
                    }
                }
            }

            // Poison puddle check — poison never triggers Parry or Predator Counter
            _poisonHazardTick -= dt;
            if (_poisonHazardTick <= 0f && Vector2.Distance(_heroTf.position, _poisonTf.position) < 1.15f)
            {
                _poisonHazardTick = 0.75f;
                string outcome = _combat.ReceiveHit(4, Vec2.Right, heavy: false, status: "poison");
                if (!string.IsNullOrEmpty(outcome))
                {
                    _sfx.Play("hurt");
                    SpawnNote(_heroTf.position + Vector3.up * 1.0f, outcome == "-4" ? "POISON -4" : outcome, PoisonGreen);
                }
            }

            StepFoeAI(dt);
        }

        private void StepFoeAI(float dt)
        {
            if (!_foeAlive) return;
            _foeFlash = Mathf.Max(0f, _foeFlash - dt);

            Vector2 toHero = _heroTf.position - _foeTf.position;
            _foeAnim.SetFlipX(toHero.x < 0f);

            if (_foeStagger > 0f)
            {
                _foeStagger = Mathf.Max(0f, _foeStagger - dt);
                _foeAnim.Play("idle", true);
                return;
            }

            float dist = toHero.magnitude;
            if (_foeTelegraph > 0f)
            {
                _foeTelegraph -= dt;
                _foeAnim.Play("move", true);
                if (_foeTelegraph <= 0f)
                {
                    if (dist < 2.4f)
                    {
                        string res = _combat.ReceiveHit(14 + _waveIdx * 4, new Vec2(toHero.x, toHero.y), heavy: false);
                        if (!string.IsNullOrEmpty(res))
                        {
                            Color c = res == "Parry" ? Gold : res == "Perfect dodge" ? Cyan : res == "Block" ? VioletLight : Danger;
                            SpawnNote(_heroTf.position + Vector3.up * 1.1f, res, c);
                            if (res == "Parry")
                            {
                                _foeStagger = 1.35f;
                                _hitstop = 0.08f;
                                _shake = 0.85f;
                                _sfx.Play("parry");
                                SpawnVfxRing(_heroTf.position + Vector3.up * 0.45f, Gold, 0.35f, 2.8f, 0.32f);
                                ShowToast("Parry! Strike J or K for Predator Counter");
                            }
                            else if (res == "Perfect dodge")
                                _sfx.Play("dodge");
                            else
                            {
                                _shake = 0.45f;
                                _sfx.Play("hurt");
                            }
                        }
                    }
                    _foeAttackCooldown = 1.9f;
                }
                return;
            }

            _foeAttackCooldown -= dt;
            if (dist > 1.6f)
            {
                _foeTf.position += (Vector3)(toHero.normalized * (1.25f + _waveIdx * 0.15f) * dt);
                _foeAnim.Play("move", true);
            }
            else
            {
                _foeAnim.Play("idle", true);
                if (_foeAttackCooldown <= 0f)
                {
                    _foeTelegraph = 0.58f;
                    SpawnVfxRing(_foeTf.position + Vector3.up * 0.45f, Gold, 0.5f, 2.3f, 0.55f);
                }
            }
        }

        private void TryCastSkill(int slot)
        {
            if (slot < 0 || slot >= _progression.Hotbar.Count) return;
            string skillId = _progression.Hotbar[slot];
            if (string.IsNullOrEmpty(skillId) || _skillCooldowns[slot] > 0f) return;

            var def = _skills.Get(skillId);
            if (def == null) return;
            float cost = def.EffectiveMpCost(_combat.Stats);
            if (_combat.Mp < cost)
            {
                ShowToast($"Not enough MP for {def.Name}");
                return;
            }

            _combat.Mp -= cost;
            _skillCooldowns[slot] = def.CooldownSeconds;
            int rank = _progression.SkillRanks.TryGetValue(skillId, out var r) ? r : 1;
            int power = def.EffectivePower(rank);
            _sfx.Play("cast");

            var aim = GetAim(Vector2.zero);
            var projGo = new GameObject($"Proj_{skillId}");
            projGo.transform.position = _heroTf.position + new Vector3(aim.X * 0.7f, 0.45f + aim.Y * 0.6f, 0f);
            var sr = projGo.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = skillId switch
            {
                "acid_shot" => new Color(0.50f, 0.95f, 0.25f),
                "lightning_arc" => Gold,
                "fire_bolt" => new Color(1.0f, 0.45f, 0.18f),
                _ => Cyan
            };
            sr.sortingOrder = 14;
            projGo.transform.localScale = Vector3.one * 0.48f;

            _projectiles.Add(new Projectile
            {
                Go = projGo,
                Velocity = new Vector2(aim.X, aim.Y) * 8.8f,
                SkillId = skillId,
                Power = power,
                Life = 1.4f
            });
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var p = _projectiles[i];
                p.Life -= dt;
                p.Go.transform.position += (Vector3)(p.Velocity * dt);

                bool hit = false;
                if (_foeAlive && Vector2.Distance(p.Go.transform.position, _foeTf.position + Vector3.up * 0.35f) < 0.95f)
                {
                    hit = true;
                    var strike = new StrikeTimeline(900 + i, "hero", new Vec2(p.Velocity.x, p.Velocity.y), 0f, 0.1f, 0f, p.Power, 1f) { SkillId = p.SkillId };
                    var res = _combat.RegisterHitLanded(strike, _foeStatus);
                    if (p.SkillId == "water_blade") _foeStatus.SoakedTimer = 4.0f;
                    if (p.SkillId == "acid_shot") SpawnDecal(_foeTf.position, new Color(0.45f, 0.88f, 0.22f, 0.38f), 1.1f);
                    if (p.SkillId == "fire_bolt" || p.SkillId == "lightning_arc") SpawnDecal(_foeTf.position, new Color(0.10f, 0.05f, 0.06f, 0.48f), 1.1f);
                    int dmg = StrikeTimeline.ComputeDamage(p.Power, Mathf.RoundToInt(_combat.Stats.Magic), 1.1f, 6);
                    _sfx.Play("hit");
                    DamageFoe(dmg, p.SkillId == "water_blade" ? "SOAKED" : "", res.Reaction);
                }

                if (hit || p.Life <= 0f)
                {
                    Destroy(p.Go);
                    _projectiles.RemoveAt(i);
                }
            }
        }

        private void DamageFoe(int dmg, string tag, SynergyReaction reaction)
        {
            if (reaction != SynergyReaction.None)
            {
                dmg = Mathf.RoundToInt(dmg * 1.25f);
                SpawnVfxRing(_foeTf.position + Vector3.up * 0.45f, Gold, 0.3f, 2.5f, 0.35f);
                SpawnNote(_foeTf.position + Vector3.up * 1.35f, reaction.ToString(), Gold);
                _sfx.Play("synergy");
                _shake = 0.6f;
                ShowToast($"Synergy: {reaction}");
            }

            _foeHp = Mathf.Max(0, _foeHp - dmg);
            _foeFlash = 0.14f;
            SpawnNote(_foeTf.position + Vector3.up * 0.9f, string.IsNullOrEmpty(tag) ? $"-{dmg}" : $"-{dmg} {tag}", Color.white);

            if (_foeHp <= 0 && _foeAlive)
            {
                _foeAlive = false;
                _lockedOn = false;
                var w = FoeWaves[_waveIdx];
                var commit = PlayerProgression.CommitKill(_progression, _bag, _combat.Stats, w.Tier);
                _combat.Hp = Mathf.Min(_combat.MaxHp, _combat.Hp + commit.Restore.Hp);
                _combat.Mp = Mathf.Min(_combat.MaxMp, _combat.Mp + commit.Restore.Mp);
                SpawnAbsorbOrbs(_foeTf.position + Vector3.up * 0.4f);
                SpawnDecal(_foeTf.position, new Color(0.55f, 0.36f, 0.96f, 0.35f), 1.3f);
                _sfx.Play(commit.LevelsGained > 0 ? "levelup" : "absorb");
                _shake = 0.7f;
                SpawnNote(_heroTf.position + Vector3.up * 1.3f, $"+{commit.Restore.Hp} HP  +{commit.Restore.Mp} MP", new Color(0.57f, 1f, 0.85f));
                ShowToast(commit.LevelsGained > 0
                    ? $"LEVEL {_progression.Level}!   +{commit.CoinsAdded} S   {commit.LootLabel}   (R: Next Wave)"
                    : $"Predator   +{commit.CoinsAdded} S   {commit.LootLabel}   (R: Next Wave)");
                _foeTf.gameObject.SetActive(false);
            }
        }

        private void SpawnSlashArc(Vector2 dir, float scale, Color color)
        {
            var go = new GameObject("SlashArc");
            go.transform.position = _heroTf.position + new Vector3(dir.x * 0.85f, 0.45f + dir.y * 0.65f, 0f);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _slashSprite;
            sr.color = color;
            sr.sortingOrder = 15;
            _vfx.Add(new VfxSprite
            {
                Go = go, Sr = sr, StartColor = color,
                StartScale = Vector3.one * (scale * 0.65f),
                EndScale = Vector3.one * (scale * 1.15f),
                Life = 0.16f, Duration = 0.16f
            });
        }

        private void SpawnVfxRing(Vector3 pos, Color color, float startScale, float endScale, float duration)
        {
            var go = new GameObject("RingVfx");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _ringSprite;
            sr.color = color;
            sr.sortingOrder = 13;
            _vfx.Add(new VfxSprite
            {
                Go = go, Sr = sr, StartColor = color,
                StartScale = Vector3.one * startScale,
                EndScale = Vector3.one * endScale,
                Life = duration, Duration = duration
            });
        }

        private void SpawnAfterimage()
        {
            if (_heroSprite == null || _heroSprite.sprite == null) return;
            var go = new GameObject("Afterimage");
            go.transform.position = _heroTf.position;
            go.transform.localScale = _heroTf.localScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _heroSprite.sprite;
            sr.flipX = _heroSprite.flipX;
            var col = _form == "slime" ? new Color(0.45f, 1f, 0.98f, 0.55f) : new Color(0.65f, 0.45f, 1f, 0.55f);
            sr.color = col;
            sr.sortingOrder = 7;
            _vfx.Add(new VfxSprite
            {
                Go = go, Sr = sr, StartColor = col,
                StartScale = go.transform.localScale, EndScale = go.transform.localScale,
                Life = 0.22f, Duration = 0.22f
            });
        }

        private void SpawnDecal(Vector3 pos, Color color, float scale)
        {
            var go = new GameObject("Decal");
            go.transform.position = new Vector3(pos.x, pos.y - 0.1f, 0.3f);
            go.transform.localScale = new Vector3(scale, scale * 0.55f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = color;
            sr.sortingOrder = -4;
            _decals.Add(go);
            if (_decals.Count > MaxDecals)
            {
                Destroy(_decals[0]);
                _decals.RemoveAt(0);
            }
        }

        private void SpawnAbsorbOrbs(Vector3 origin)
        {
            for (int i = 0; i < 8; i++)
            {
                var go = new GameObject("GluttonyOrb");
                go.transform.position = origin;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _circleSprite;
                sr.color = i < 4 ? Cyan : VioletLight;
                sr.sortingOrder = 16;
                go.transform.localScale = Vector3.one * (0.26f - i * 0.016f);
                _orbs.Add(new AbsorbOrb { Go = go, Start = origin, T = -i * 0.04f, Duration = 0.45f });
            }
        }

        private void UpdateOrbs(float dt)
        {
            for (int i = _orbs.Count - 1; i >= 0; i--)
            {
                var o = _orbs[i];
                o.T += dt;
                float u = Mathf.Clamp01(o.T / o.Duration);
                o.Go.transform.position = Vector3.Lerp(o.Start, _heroTf.position + Vector3.up * 0.3f, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 1.4f;
                if (u >= 1f) { Destroy(o.Go); _orbs.RemoveAt(i); }
            }
        }

        private void UpdateVfx(float dt)
        {
            for (int i = _vfx.Count - 1; i >= 0; i--)
            {
                var v = _vfx[i];
                v.Life -= dt;
                float t = 1f - Mathf.Clamp01(v.Life / v.Duration);
                v.Go.transform.localScale = Vector3.Lerp(v.StartScale, v.EndScale, t);
                Color c = v.StartColor;
                c.a *= (1f - t);
                v.Sr.color = c;
                if (v.Life <= 0f) { Destroy(v.Go); _vfx.RemoveAt(i); }
            }
        }

        private void SpawnNote(Vector3 pos, string text, Color color)
        {
            _notes.Add(new FloatingNote { WorldPos = pos, Text = text, Color = color, Life = 1.0f, Duration = 1.0f });
        }

        private void UpdateNotes(float dt)
        {
            for (int i = _notes.Count - 1; i >= 0; i--)
            {
                var n = _notes[i];
                n.Life -= dt;
                n.WorldPos += Vector3.up * 0.9f * dt;
                if (n.Life <= 0f) _notes.RemoveAt(i);
            }
        }

        private void UpdateAmbientVisuals()
        {
            if (_heroAnim != null)
                _heroAnim.SetColor(_combat.FlashTimer > 0f ? Color.white : _combat.Guarding ? Gold : Color.white);
            if (_heroAura != null)
            {
                float pulse = _combat.Charging ? 1.65f + Mathf.Sin(_animTime * 22f) * 0.14f : 1.05f + Mathf.Sin(_animTime * 3.5f) * 0.08f;
                _heroAura.transform.localScale = Vector3.one * pulse;
                _heroAura.color = _combat.Charging ? Gold : _combat.Guarding ? VioletLight : new Color(0.45f, 1f, 0.98f, 0.28f);
            }
            if (_foeAlive && _foeAnim != null)
                _foeAnim.SetColor(_foeFlash > 0f ? Color.white : _foeTelegraph > 0f ? Gold : _foeStagger > 0f ? VioletLight : Color.white);

            if (_shunaAnim != null)
                _shunaAnim.Play(Vector2.Distance(_heroTf.position, _shunaTf.position) < 2.6f ? "wave" : "idle", true);

            if (_shrineLight != null)
                _shrineLight.intensity = 0.68f + Mathf.Sin(_animTime * 2.8f) * 0.12f;

            // Gentle float on the Shrine diamond crystal
            if (_shrineTf != null && _shrineTf.childCount > 0)
            {
                var crystal = _shrineTf.GetChild(0);
                crystal.localPosition = new Vector3(0f, 0.64f + Mathf.Sin(_animTime * 3.1f) * 0.06f, -0.1f);
            }

            for (int i = 0; i < _wisps.Count; i++)
            {
                var p = _wisps[i].position;
                _wisps[i].position = new Vector3(p.x, p.y + Mathf.Sin(_animTime * 2.0f + i) * 0.0018f, p.z);
            }
        }

        private Vec2 GetAim(Vector2 fallbackMove)
        {
            if (_lockedOn && _foeAlive)
            {
                Vector2 diff = _foeTf.position - _heroTf.position;
                if (diff.sqrMagnitude > 0.001f) return new Vec2(diff.x, diff.y).Normalized();
            }
            Vector2 d = fallbackMove.sqrMagnitude > 0.04f ? fallbackMove.normalized : _heroAim;
            return new Vec2(d.x, d.y).Normalized();
        }

        private void ShowToast(string msg)
        {
            _toast = msg;
            _toastTimer = 3.2f;
        }

        private void OnGUI()
        {
            // HiDPI-safe virtual 1280x720 scaling so HUD looks identical on 1080p, QHD 1440p, and 4K.
            float scaleX = Screen.width / VirtualW;
            float scaleY = Screen.height / VirtualH;
            float s = Mathf.Min(scaleX, scaleY);
            float vw = Screen.width / s;
            float vh = Screen.height / s;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));

            DrawHud(vw, vh);
            DrawWorldBars(s, vh);
            if (_toastTimer > 0f) DrawToast(vw);
            if (_dialogueOpen) DrawDialogueBar(vw, vh);
            if (_shrineOpen) DrawShrineOverlay(vw, vh);

            GUI.matrix = Matrix4x4.identity;
        }

        private void DrawHud(float w, float h)
        {
            DrawPanel(new Rect(18, 16, 308, 114), CardObsidian, Violet);
            DrawLabel(new Rect(32, 24, 185, 22), $"RIMURU  ·  {_form.ToUpper()}", Gold, 13, FontStyle.Bold);
            DrawLabel(new Rect(200, 24, 112, 22), $"Lv {_progression.Level}  {_progression.Coins} S", VioletLight, 12, FontStyle.Bold, TextAnchor.MiddleRight);

            float hpFrac = _combat.MaxHp > 0 ? (float)_combat.Hp / _combat.MaxHp : 0f;
            float mpFrac = _combat.MaxMp > 0 ? _combat.Mp / _combat.MaxMp : 0f;
            float stFrac = _combat.Stats.MaxStamina > 0 ? _combat.Stamina / _combat.Stats.MaxStamina : 0f;

            DrawBar(new Rect(32, 52, 280, 16), hpFrac, new Color(0.92f, 0.28f, 0.36f), $"HP  {_combat.Hp}/{_combat.MaxHp}");
            DrawBar(new Rect(32, 74, 280, 16), mpFrac, new Color(0.24f, 0.68f, 0.98f), $"MP  {Mathf.FloorToInt(_combat.Mp)}/{Mathf.RoundToInt(_combat.MaxMp)}");
            Color stColor = stFrac < 0.25f ? Color.Lerp(Gold, Danger, 0.5f + 0.5f * Mathf.Sin(_animTime * 10f)) : new Color(0.32f, 0.90f, 0.62f);
            DrawBar(new Rect(32, 96, 280, 16), stFrac, stColor, $"STA  {Mathf.FloorToInt(_combat.Stamina)}/{Mathf.RoundToInt(_combat.Stats.MaxStamina)}");

            if (_combat.ComboHits > 1)
            {
                DrawPanel(new Rect(340, 16, 122, 42), CardObsidian, Gold);
                DrawLabel(new Rect(340, 20, 122, 34), $"{_combat.ComboHits} HIT", Gold, 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            float barW = 5 * 82 - 8;
            float bx = (w - barW) * 0.5f;
            float by = h - 78;
            for (int i = 0; i < 5; i++)
            {
                Rect slot = new Rect(bx + i * 82, by, 74, 54);
                string sid = _progression.Hotbar[i];
                var def = _skills.Get(sid);
                bool cd = _skillCooldowns[i] > 0f;
                DrawPanel(slot, CardObsidian, cd ? BorderSlate : Violet);
                DrawLabel(new Rect(slot.x + 6, slot.y + 4, 24, 16), $"{i + 1}", Gold, 11, FontStyle.Bold);
                string label = def != null ? def.Name.Split(' ')[0] : "—";
                DrawLabel(new Rect(slot.x + 4, slot.y + 20, slot.width - 8, 18), label, Ink, 11, FontStyle.Normal, TextAnchor.MiddleCenter);
                string costText = cd ? $"{_skillCooldowns[i]:0.0}s" : def != null ? $"{def.EffectiveMpCost(_combat.Stats):0} MP" : "";
                DrawLabel(new Rect(slot.x + 4, slot.y + 36, slot.width - 8, 14), costText, cd ? Danger : VioletLight, 10, FontStyle.Normal, TextAnchor.MiddleCenter);
            }

            Rect pill = new Rect(w - 506, h - 28, 490, 22);
            DrawPanel(pill, new Color(0.04f, 0.05f, 0.08f, 0.82f), BorderSlate);
            DrawLabel(pill, "Tab: Shrine/Codex  ·  T: Story  ·  Q: Form  ·  E: Rest  ·  F: Lock  ·  B: Scene  ·  R: Next Wave", VioletLight, 10, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void DrawWorldBars(float guiScale, float vh)
        {
            var cam = Camera.main;
            if (cam == null) return;

            if (_foeAlive)
            {
                Vector3 sp = cam.WorldToScreenPoint(_foeTf.position + Vector3.up * 1.4f);
                float gx = sp.x / guiScale;
                float gy = vh - sp.y / guiScale;
                DrawLabel(new Rect(gx - 90, gy - 26, 180, 16), FoeWaves[_waveIdx].Label, Gold, 11, FontStyle.Bold, TextAnchor.MiddleCenter);
                DrawBar(new Rect(gx - 52, gy - 10, 104, 10), (float)_foeHp / _foeMaxHp, _foeTelegraph > 0f ? Gold : Danger, "");
                if (_lockedOn)
                    DrawLabel(new Rect(gx - 42, gy - 42, 84, 16), "▼ LOCK", Cyan, 10, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            Vector3 shrineSp = cam.WorldToScreenPoint(_shrineTf.position + Vector3.up * 1.25f);
            DrawLabel(new Rect(shrineSp.x / guiScale - 70, vh - shrineSp.y / guiScale - 10, 140, 20), "REST SHRINE [E]", Gold, 11, FontStyle.Bold, TextAnchor.MiddleCenter);

            foreach (var n in _notes)
            {
                Vector3 sp = cam.WorldToScreenPoint(n.WorldPos);
                Color c = n.Color;
                c.a = Mathf.Clamp01(n.Life / n.Duration);
                DrawLabel(new Rect(sp.x / guiScale - 75, vh - sp.y / guiScale - 12, 150, 24), n.Text, c, 13, FontStyle.Bold, TextAnchor.MiddleCenter);
            }
        }

        private void DrawToast(float w)
        {
            float toastW = Mathf.Min(700f, w - 390f);
            Rect r = new Rect(354f, 18f, toastW, 32f);
            DrawPanel(r, CardObsidian, Violet);
            DrawLabel(r, _toast, Gold, 12, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void DrawDialogueBar(float w, float h)
        {
            string key = AnimePortraitCatalog.Roster[_dialogueIdx];
            var info = AnimePortraitCatalog.ResolveInfo(key);
            var tex = AnimePortraitLoader.Load(key);

            Rect box = new Rect(w * 0.5f - 360, h - 228, 720, 136);
            DrawPanel(box, CardObsidian, Violet);
            DrawRect(new Rect(box.x, box.y, box.width, 4), Violet);

            if (tex != null)
            {
                Rect pr = new Rect(box.x + 16, box.y + 16, 104, 104);
                DrawPanel(pr, BgObsidian, Violet);
                GUI.DrawTexture(new Rect(pr.x + 2, pr.y + 2, pr.width - 4, pr.height - 4), tex, ScaleMode.ScaleToFit);
            }

            DrawLabel(new Rect(box.x + 138, box.y + 18, 320, 24), info.Name, Gold, 16, FontStyle.Bold);
            DrawLabel(new Rect(box.x + 138, box.y + 42, 320, 18), info.Role, VioletLight, 12);
            DrawLabel(new Rect(box.x + 138, box.y + 68, box.width - 170, 50), info.Quote, Ink, 14, FontStyle.Normal, TextAnchor.UpperLeft, true);

            if (Mathf.Sin(_animTime * 6f) > 0f)
                DrawLabel(new Rect(box.xMax - 36, box.yMax - 32, 24, 24), "▸", Gold, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel(new Rect(box.xMax - 180, box.y + 16, 164, 18), "[T/Space] Next · [Esc] Close", VioletLight, 10, FontStyle.Normal, TextAnchor.MiddleRight);
        }

        private void DrawShrineOverlay(float w, float h)
        {
            DrawRect(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.04f, 0.78f));
            Rect panel = new Rect(w * 0.5f - 430, h * 0.5f - 250, 860, 500);
            DrawPanel(panel, BgObsidian, Violet);
            DrawRect(new Rect(panel.x, panel.y, 4, panel.height), Violet);

            DrawLabel(new Rect(panel.x + 24, panel.y + 16, 360, 30), $"‹  {RestShrineService.PageTitles[(int)_shrinePage]}  ›", Gold, 18, FontStyle.Bold);
            DrawLabel(new Rect(panel.xMax - 340, panel.y + 20, 316, 24),
                $"Lv {_progression.Level}  ·  XP {_progression.Xp}/{PlayerProgression.XpToNext(_progression.Level)}  ·  {_progression.Coins} S",
                VioletLight, 13, FontStyle.Bold, TextAnchor.MiddleRight);
            DrawRect(new Rect(panel.x + 20, panel.y + 52, panel.width - 40, 1), BorderSlate);

            var rows = GetShrineRows();
            _shrineCursor = Mathf.Clamp(_shrineCursor, 0, Mathf.Max(0, rows.Count - 1));
            int top = Mathf.Clamp(_shrineCursor - 4, 0, Mathf.Max(0, rows.Count - 11));
            for (int i = top; i < Mathf.Min(top + 11, rows.Count); i++)
            {
                Rect rr = new Rect(panel.x + 24, panel.y + 72 + (i - top) * 32, 360, 28);
                bool sel = i == _shrineCursor;
                if (sel)
                {
                    DrawRect(rr, new Color(0.14f, 0.16f, 0.25f, 1f));
                    DrawRect(new Rect(rr.x, rr.y, 3, rr.height), Violet);
                }
                DrawLabel(new Rect(rr.x + 12, rr.y, rr.width - 16, rr.height), FormatRowLabel(rows[i]), sel ? Gold : Ink, 13);
            }

            string portraitKey = _shrinePage == ShrinePage.CodexAndBonds && rows.Count > 0
                ? rows[_shrineCursor]
                : _shrinePage == ShrinePage.Apothecary ? "shuna"
                : _shrinePage == ShrinePage.RoadsideTrader ? "gobta"
                : _shrinePage == ShrinePage.Equipment || _shrinePage == ShrinePage.Satchel ? "rimuru_" + _form
                : "great_sage";

            var pInfo = AnimePortraitCatalog.ResolveInfo(portraitKey);
            var tex = AnimePortraitLoader.Load(portraitKey);
            Rect pr = new Rect(panel.x + 416, panel.y + 72, 128, 128);
            DrawPanel(pr, CardObsidian, Violet);
            if (tex != null)
                GUI.DrawTexture(new Rect(pr.x + 3, pr.y + 3, pr.width - 6, pr.height - 6), tex, ScaleMode.ScaleToFit);

            if (pInfo != null)
            {
                DrawLabel(new Rect(pr.xMax + 18, pr.y + 4, 270, 26), pInfo.Name, Gold, 16, FontStyle.Bold);
                DrawLabel(new Rect(pr.xMax + 18, pr.y + 30, 270, 20), pInfo.Role, VioletLight, 12);
                DrawLabel(new Rect(pr.xMax + 18, pr.y + 58, 270, 22), $"Attr pts: {_progression.StatPoints}   Skill pts: {_progression.SkillPoints}", Cyan, 12);
                DrawLabel(new Rect(pr.xMax + 18, pr.y + 82, 270, 22), $"Potions: {_progression.PotionCharges}/{_progression.MaxPotionCharges}", Ink, 12);
                DrawLabel(new Rect(panel.x + 416, pr.yMax + 20, 412, 84), pInfo.Description, Ink, 13, FontStyle.Normal, TextAnchor.UpperLeft, true);
                DrawLabel(new Rect(panel.x + 416, pr.yMax + 108, 412, 70), pInfo.Quote, Gold, 12, FontStyle.Italic, TextAnchor.UpperLeft, true);
            }

            DrawLabel(new Rect(panel.x + 24, panel.yMax - 40, panel.width - 48, 24),
                "A / D or Left / Right: Pages   ·   W / S: Select   ·   Enter: Confirm   ·   Esc / Tab: Close",
                VioletLight, 11, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private string FormatRowLabel(string id)
        {
            switch (_shrinePage)
            {
                case ShrinePage.Attributes: return $"{id.ToUpperInvariant()}   {_progression.Stats[id]}";
                case ShrinePage.SkillRanks: return $"{_skills.Title(id)}   {(_progression.SkillRanks.TryGetValue(id, out var r) ? r : 1)}/5";
                case ShrinePage.Equipment:
                    if (string.IsNullOrEmpty(_shrineSlot))
                        return $"{id.ToUpperInvariant()}  /  {GoodsCatalog.Label(_progression.Equipped[id])}";
                    return string.IsNullOrEmpty(id) ? "Unequip" : GoodsCatalog.Label(id);
                case ShrinePage.Satchel:
                    return id == "charge" ? $"Hipokute Charge ({_progression.PotionCharges})" : $"{GoodsCatalog.Label(id)} x{_bag[id]}";
                case ShrinePage.CodexAndBonds:
                    var c = AnimePortraitCatalog.ResolveInfo(id);
                    return c != null ? $"{c.Name}  —  {c.Role}" : id;
                case ShrinePage.Apothecary:
                case ShrinePage.Blacksmith:
                case ShrinePage.ArcaneCharms:
                case ShrinePage.RoadsideTrader:
                case ShrinePage.Sell:
                    return $"{GoodsCatalog.Label(id)}   {GoodsCatalog.Price(id, _shrinePage == ShrinePage.Sell)} S";
                default: return id;
            }
        }

        private void DrawPanel(Rect r, Color fill, Color border)
        {
            DrawRect(r, fill);
            DrawRect(new Rect(r.x, r.y, r.width, 1), border);
            DrawRect(new Rect(r.x, r.yMax - 1, r.width, 1), border);
            DrawRect(new Rect(r.x, r.y, 1, r.height), border);
            DrawRect(new Rect(r.xMax - 1, r.y, 1, r.height), border);
        }

        private void DrawBar(Rect r, float frac, Color fill, string label)
        {
            DrawPanel(r, BgObsidian, BorderSlate);
            DrawRect(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(frac), r.height - 2), fill);
            if (!string.IsNullOrEmpty(label))
                DrawLabel(r, label, Ink, 10, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void DrawRect(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, _solidTex);
            GUI.color = Color.white;
        }

        private void DrawLabel(Rect r, string text, Color color, int size, FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            var gs = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = style, alignment = align, wordWrap = wrap };
            gs.normal.textColor = color;
            GUI.Label(r, text, gs);
        }

        private static Sprite CreateSquareSprite(int size)
        {
            var tex = new Texture2D(size, size);
            var cols = new Color[size * size];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateCircleSprite(int size)
        {
            var tex = new Texture2D(size, size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt(((x - half) / half) * ((x - half) / half) + ((y - half) / half) * ((y - half) / half));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - d) * 8f)));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateRingSprite(int size, int thickness)
        {
            var tex = new Texture2D(size, size);
            float half = (size - 1) * 0.5f;
            float inner = 1f - (thickness / half);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt(((x - half) / half) * ((x - half) / half) + ((y - half) / half) * ((y - half) / half));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, (d <= 1f && d >= inner) ? 1f : 0f));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateShrinePedestalSprite()
        {
            // Crisp 32x40 pixel-art carved obsidian shrine pedestal with violet rune & mossy trim.
            int w = 32, h = 40;
            var tex = new Texture2D(w, h) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            Color stoneDark = new Color(0.14f, 0.16f, 0.23f, 1f);
            Color stoneMid = new Color(0.24f, 0.27f, 0.37f, 1f);
            Color stoneHi = new Color(0.38f, 0.42f, 0.55f, 1f);
            Color outline = new Color(0.05f, 0.06f, 0.09f, 1f);
            Color moss = new Color(0.20f, 0.52f, 0.38f, 1f);
            Color rune = new Color(0.62f, 0.42f, 1.00f, 1f);

            void Fill(int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (x >= 0 && x < w && y >= 0 && y < h) tex.SetPixel(x, y, c);
            }

            // Two stepped base slabs
            Fill(2, 1, 29, 7, outline);
            Fill(3, 2, 28, 6, stoneDark);
            Fill(3, 5, 28, 6, stoneHi);
            Fill(5, 7, 26, 12, outline);
            Fill(6, 8, 25, 11, stoneMid);
            Fill(6, 10, 25, 11, stoneHi);

            // Pillar body
            Fill(9, 12, 22, 29, outline);
            Fill(10, 12, 21, 28, stoneDark);
            Fill(11, 13, 19, 27, stoneMid);
            Fill(11, 27, 20, 28, stoneHi);

            // Flared altar cap
            Fill(6, 28, 25, 34, outline);
            Fill(7, 29, 24, 33, stoneMid);
            Fill(7, 32, 24, 33, stoneHi);

            // Glowing violet vertical rune & crossbars
            Fill(15, 15, 16, 25, rune);
            Fill(13, 19, 18, 20, rune);
            Fill(14, 24, 17, 24, new Color(0.45f, 1f, 0.98f, 1f));

            // Subtle forest moss tufts
            Fill(4, 6, 7, 7, moss);
            Fill(22, 11, 24, 12, moss);
            Fill(8, 33, 10, 34, moss);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.1f), 32f);
        }

        private static Sprite CreateDiamondSprite(int size)
        {
            var tex = new Texture2D(size, size) { filterMode = FilterMode.Point };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Abs(x - half) / half + Mathf.Abs(y - half) / half;
                    if (d <= 0.92f)
                        tex.SetPixel(x, y, d < 0.42f ? Color.white : new Color(1f, 0.85f, 0.48f, 1f));
                    else
                        tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateSlashArcSprite(int size)
        {
            var tex = new Texture2D(size, size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    bool rightArc = nx > 0.05f && d <= 0.98f && d >= 0.62f;
                    float taper = rightArc ? Mathf.Clamp01((nx - 0.05f) * 1.6f) * (1f - Mathf.Abs(d - 0.80f) / 0.19f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(taper * 1.4f)));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
