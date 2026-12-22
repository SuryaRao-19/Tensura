using System.Collections.Generic;
using System.IO;
using System.Linq;
using TempestOrigins.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Full 5-zone playable HD-2D vertical slice for Unity 6.7 LTS:
    ///   - Live atmospheric Title Screen (Continue Save / New Journey)
    ///   - 5 connected zones driven by EncounterCatalog with smooth fade transitions
    ///   - Multi-enemy packs w/ deterministic [F]/[R3] lock-on cycling &amp; chain Storm Shock
    ///   - Zone NPCs (Shuna, Gobta, Benimaru, Veldora's Seal) + 21 anime portraits
    ///   - Live SaveModel persistence, [H] Quick-Heal, [M] Audio Mute, [C] Quests, [Tab] Shrine/Codex
    /// </summary>
    public sealed class TempestSandboxBootstrap : MonoBehaviour
    {
        private sealed class FoeEntity
        {
            public GameObject Root;
            public Transform Tf;
            public Hd2dSpriteAnimator Anim;
            public SpriteRenderer Sr;
            public Light2D Light;
            public FoeSpawnDef Def;
            public int Hp;
            public int MaxHp;
            public PoiseMeter Poise;
            public LagBar HpLag = new LagBar();
            public float Telegraph;
            public float AttackCooldown;
            public float VolleyCooldown;
            public float Flash;
            public float Stagger;
            public bool Phase2;
            public bool Alive = true;
            public EnemyStatusSnapshot Status = new EnemyStatusSnapshot();
        }

        private sealed class GroundLoot
        {
            public GameObject Go;
            public Vector2 Vel;
            public float Age;
            public int Coins;
            public string ItemId;
        }

        private sealed class CrystalProp
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public int Hp = 2;
            public bool Alive = true;
        }

        private sealed class Projectile
        {
            public GameObject Go;
            public Vector2 Velocity;
            public string SkillId;
            public int Power;
            public bool FromEnemy;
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

        private sealed class LightningBolt
        {
            public LineRenderer Line;
            public float Life;
            public float Duration;
        }

        private sealed class AmbientMote
        {
            public Transform Tf;
            public SpriteRenderer Sr;
            public float Phase;
            public float Speed;
            public float BaseAlpha;
        }

        private const float VirtualW = 1280f;
        private const float VirtualH = 720f;
        private const int MaxDecals = 18;

        private GameSessionController _session;
        private CombatVfxPool _pool;
        private GameSettingsData _settings;
        private string _settingsPath;
        private ProgressionData _progression => _session.Progression;
        private CombatState _combat => _session.Combat;
        private StrongholdState _stronghold => _session.Stronghold;
        private Dictionary<string, int> _bag => _session.Bag;
        private SkillCatalog _skills => _session.Skills;
        private WorldDataCatalog _worldData => _session.WorldData;
        private List<string> _knownSkills => _session.KnownSkills;
        private HashSet<string> _completedQuests => _session.CompletedQuests;
        private HashSet<string> _claimedNpcGifts => _session.ClaimedNpcGifts;
        private string _form { get => _session.Form; set => _session.Form = value; }
        private bool _hasExistingSave => _session.HasExistingSave;
        private bool _veldoraPactClaimed { get => _session.VeldoraPactClaimed; set => _session.VeldoraPactClaimed = value; }
        private bool _ifritDefeated { get => _session.IfritDefeated; set => _session.IfritDefeated = value; }
        private bool _orcDefeated { get => _session.OrcDefeated; set => _session.OrcDefeated = value; }
        private bool _blackSerpentDefeated { get => _session.BlackSerpentDefeated; set => _session.BlackSerpentDefeated = value; }
        private bool _humanFormUnlocked { get => _session.HumanFormUnlocked; set => _session.HumanFormUnlocked = value; }
        private int _storyIndex { get => _session.StoryBeatIndex; set => _session.StoryBeatIndex = value; }
        private bool _creditsOpen;
        private bool _storySceneOpen;
        private int _storyLineIdx;
        private bool _storyChoiceReplyActive;
        private string _storyChoiceReplyText = string.Empty;
        private int _storyKillsBaseline;
        private int _killsCount { get => _session.KillsCount; set => _session.KillsCount = value; }
        private int _synergiesTriggered { get => _session.SynergiesTriggered; set => _session.SynergiesTriggered = value; }

        private readonly LagBar _heroHpLag = new LagBar();
        private ParticleBurstSystem _particles;
        private ProceduralSfx _sfx;

        private bool _onTitleScreen = true;
        private int _zoneIdx;
        private int _pendingZoneIdx = -1;
        private float _fadeAlpha;
        private int _fadeDir;

        private SpriteRenderer _bgRenderer;
        private Light2D _globalLight;

        private Transform _heroTf;
        private Hd2dSpriteAnimator _heroAnim;
        private SpriteRenderer _heroSprite;
        private SpriteRenderer _heroAura;
        private Light2D _heroLight;
        private Vector2 _heroAim = Vector2.right;
        private float _afterimageTimer;
        private float _dustTimer;
        private float _attackAnimLeft;
        private int _lockedIndex = -1;

        private Transform _shunaTf;
        private Hd2dSpriteAnimator _shunaAnim;
        private SpriteRenderer _shunaSprite;

        private Transform _shrineTf;
        private SpriteRenderer _shrineSprite;
        private Light2D _shrineLight;

        private Transform _portalTf;
        private SpriteRenderer _portalSprite;
        private Light2D _portalLight;
        private bool _playerDefeated;

        private Transform _sealTf;
        private SpriteRenderer _sealSprite;
        private Light2D _sealLight;

        private Transform _poisonTf;

        private readonly List<FoeEntity> _foes = new List<FoeEntity>();
        private readonly List<GroundLoot> _loots = new List<GroundLoot>();
        private readonly List<CrystalProp> _crystals = new List<CrystalProp>();
        private readonly List<GameObject> _squareProps = new List<GameObject>();
        private readonly List<AabbObstacle> _obstacles = new List<AabbObstacle>();
        private readonly List<Transform> _wisps = new List<Transform>();

        private static readonly Dictionary<string, Vector2> BuildingPlots = new Dictionary<string, Vector2>
        {
            ["smithy"] = new Vector2(-3.2f, 2.0f),
            ["herb_farm"] = new Vector2(3.1f, 2.0f),
            ["residence"] = new Vector2(-3.2f, -2.0f),
            ["research"] = new Vector2(3.1f, -2.0f)
        };
        private readonly List<AmbientMote> _motes = new List<AmbientMote>();
        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly List<AbsorbOrb> _orbs = new List<AbsorbOrb>();
        private readonly List<VfxSprite> _vfx = new List<VfxSprite>();
        private readonly List<GameObject> _decals = new List<GameObject>();
        private readonly List<FloatingNote> _notes = new List<FloatingNote>();
        private readonly List<LightningBolt> _bolts = new List<LightningBolt>();
        private float _stepAudioTimer;
        private readonly float[] _skillCooldowns = new float[5];

        private bool _dialogueOpen;
        private int _dialogueIdx;
        private bool _shrineOpen;
        private bool _questOpen;
        private bool _strongholdOpen;
        private bool _settingsOpen;
        private int _settingsCursor;
        private int _strongholdCursor;
        private int _questCursor;
        private ShrinePage _shrinePage = ShrinePage.CodexAndBonds;
        private int _shrineCursor;
        private string _shrineSlot = string.Empty;
        private string _toast = "Great Sage   /   Welcome back to Tempest Origins";
        private float _toastTimer;

        private Sprite _circleSprite;
        private Sprite _ringSprite;
        private Sprite _slashSprite;
        private Sprite _crystalSprite;
        private Sprite _diamondSprite;
        private Texture2D _solidTex;
        private Texture2D _vignetteTex;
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
        private static readonly Color PoisonGreen = new Color(0.44f, 0.86f, 0.22f, 0.50f);

        private void Awake()
        {
            string savePath = Path.Combine(Application.persistentDataPath, "tempest_unity_save.json");
            _settingsPath = Path.Combine(Application.persistentDataPath, "tempest_settings.json");
            _settings = GameSettingsService.Load(_settingsPath);
            _solidTex = new Texture2D(1, 1);
            _solidTex.SetPixel(0, 0, Color.white);
            _solidTex.Apply();

            _circleSprite = CreateCircleSprite(64);
            _ringSprite = CreateRingSprite(128, 5);
            _slashSprite = CreateSlashArcSprite(96);
            _crystalSprite = CreateCrystalClusterSprite();
            _diamondSprite = CreateDiamondSprite(16);
            _vignetteTex = CreateVignetteTexture(128);
            _sfx = gameObject.AddComponent<ProceduralSfx>();
            _particles = gameObject.AddComponent<ParticleBurstSystem>();
            _pool = gameObject.AddComponent<CombatVfxPool>();

            var skillAsset = Resources.Load<TextAsset>("Data/skills");
            var skills = SkillCatalog.FromJson(skillAsset != null ? skillAsset.text : "[]");

            var ch = Resources.Load<TextAsset>("Data/chapters");
            var qu = Resources.Load<TextAsset>("Data/quests");
            var wd = Resources.Load<TextAsset>("Data/world");
            var worldData = WorldDataCatalog.FromJson(
                ch != null ? ch.text : "[]",
                qu != null ? qu.text : "[]",
                wd != null ? wd.text : "{}");

            _session = new GameSessionController(savePath, skills, worldData);
            _sfx.ApplyAudioLevels(_settings.MasterVolume, _settings.Muted);

            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5.2f;
                cam.backgroundColor = BgObsidian;
                _camBasePos = cam.transform.position;
            }

            foreach (var l in Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                if (l.lightType == Light2D.LightType.Global) _globalLight = l;

            BuildArena();
            BuildHero();
            BuildShrineAndNpc();
            BuildPortalAndSeal();
            BuildPoisonHazard();
            BuildAmbientMotes();
            ApplyZone(EncounterCatalog.IndexOf(_session.LastZoneId), showBanner: false);
        }

        private void ResetNewJourney() => _session.ResetNewJourney();

        private bool CommitDiskSave()
        {
            _session.LastZoneId = EncounterCatalog.Zones[_zoneIdx].Id;
            return _session.CommitSave();
        }

        private void RecomputeCombatStats() => _session.RecomputeCombatStats();

        private void BuildArena()
        {
            var root = new GameObject("SanctuaryArena").transform;
            root.SetParent(transform, false);

            var bgGo = new GameObject("CavernBackdrop");
            bgGo.transform.SetParent(root, false);
            bgGo.transform.position = new Vector3(0f, 0f, 2f);
            _bgRenderer = bgGo.AddComponent<SpriteRenderer>();
            _bgRenderer.sortingOrder = -2000;

            var ring = new GameObject("SanctuaryRuneRing");
            ring.transform.SetParent(root, false);
            ring.transform.position = new Vector3(0f, -0.35f, 0.5f);
            var rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = _ringSprite;
            rsr.color = new Color(0.545f, 0.361f, 0.965f, 0.22f);
            rsr.sortingOrder = -1200;
            ring.transform.localScale = new Vector3(5.6f, 3.8f, 1f);

            Vector3[] lanternPositions =
            {
                new Vector3(-6.2f, 3.1f, 0f), new Vector3(6.2f, 3.1f, 0f),
                new Vector3(-6.2f, -3.0f, 0f), new Vector3(6.2f, -3.0f, 0f)
            };
            for (int i = 0; i < lanternPositions.Length; i++)
            {
                var wgo = new GameObject($"EmberWisp_{i}");
                wgo.transform.SetParent(root, false);
                wgo.transform.position = lanternPositions[i];
                var anim = wgo.AddComponent<Hd2dSpriteAnimator>();
                anim.Initialize("ember_wisp", 48, 48, new Dictionary<string, (int, int, float)> { ["float"] = (0, 4, 8f) }, 42f);
                anim.SetColor(i % 2 == 0 ? Cyan : VioletLight);
                anim.SetSortingOrder(1500);

                var light = wgo.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.color = i % 2 == 0 ? new Color(0.45f, 0.92f, 1.0f) : new Color(0.68f, 0.44f, 1.0f);
                light.intensity = 0.62f;
                light.pointLightOuterRadius = 4.4f;
                light.pointLightInnerRadius = 0.4f;
                _wisps.Add(wgo.transform);
            }
        }

        private void BuildAmbientMotes()
        {
            var root = new GameObject("MagiculeMotes").transform;
            root.SetParent(transform, false);
            for (int i = 0; i < 28; i++)
            {
                var go = new GameObject($"Mote_{i}");
                go.transform.SetParent(root, false);
                go.transform.position = new Vector3(Random.Range(-7.5f, 7.5f), Random.Range(-3.8f, 3.8f), 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _circleSprite;
                float alpha = Random.Range(0.22f, 0.55f);
                sr.color = i % 2 == 0 ? new Color(0.45f, 1f, 0.98f, alpha) : new Color(0.70f, 0.48f, 1f, alpha);
                sr.sortingOrder = 1800;
                go.transform.localScale = Vector3.one * Random.Range(0.06f, 0.14f);
                _motes.Add(new AmbientMote { Tf = go.transform, Sr = sr, Phase = Random.Range(0f, Mathf.PI * 2f), Speed = Random.Range(0.18f, 0.46f), BaseAlpha = alpha });
            }
        }

        private void BuildHero()
        {
            var go = new GameObject("Rimuru");
            go.transform.position = new Vector3(-2.4f, -0.2f, 0f);
            _heroTf = go.transform;
            _heroSprite = go.AddComponent<SpriteRenderer>();
            _heroAnim = go.AddComponent<Hd2dSpriteAnimator>();
            ApplyHeroFormSprite();

            var sh = new GameObject("HeroShadow");
            sh.transform.SetParent(go.transform, false);
            sh.transform.localPosition = new Vector3(0f, -0.05f, 0.1f);
            var ssr = sh.AddComponent<SpriteRenderer>();
            ssr.sprite = _circleSprite; ssr.color = new Color(0f, 0f, 0f, 0.44f); ssr.sortingOrder = -900;
            sh.transform.localScale = new Vector3(1.1f, 0.36f, 1f);

            var auraGo = new GameObject("Aura");
            auraGo.transform.SetParent(go.transform, false);
            auraGo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            _heroAura = auraGo.AddComponent<SpriteRenderer>();
            _heroAura.sprite = _ringSprite; _heroAura.color = new Color(0.45f, 1f, 0.98f, 0.32f); _heroAura.sortingOrder = -800;
            auraGo.transform.localScale = Vector3.one * 1.15f;

            _heroLight = go.AddComponent<Light2D>();
            _heroLight.lightType = Light2D.LightType.Point;
            _heroLight.color = new Color(0.45f, 0.88f, 1f);
            _heroLight.intensity = 0.45f;
            _heroLight.pointLightOuterRadius = 3.2f;
        }

        private void ApplyHeroFormSprite()
        {
            if (_form == "slime")
            {
                _heroAnim.Initialize("rimuru_slime", 48, 40, new Dictionary<string, (int, int, float)>
                {
                    ["idle"] = (0, 4, 8f), ["move"] = (1, 6, 9f), ["attack"] = (2, 4, 14f)
                }, 38f);
                _heroTf.localScale = Vector3.one * 1.2f;
            }
            else
            {
                _heroAnim.Initialize("rimuru_human", 64, 64, new Dictionary<string, (int, int, float)>
                {
                    ["idle"] = (0, 4, 7f), ["move"] = (1, 6, 10f), ["attack"] = (2, 4, 12f), ["cast"] = (3, 4, 10f)
                }, 38f);
                _heroTf.localScale = Vector3.one * 1.15f;
            }
        }

        private void BuildShrineAndNpc()
        {
            var go = new GameObject("RestShrine");
            go.transform.position = new Vector3(-5.1f, 1.25f, 0f);
            _shrineTf = go.transform;
            _shrineSprite = go.AddComponent<SpriteRenderer>();
            _shrineSprite.sprite = CreateShrinePedestalSprite();
            go.transform.localScale = Vector3.one * 1.45f;

            var gem = new GameObject("ShrineCrystal");
            gem.transform.SetParent(go.transform, false);
            gem.transform.localPosition = new Vector3(0f, 0.62f, -0.1f);
            var gsr = gem.AddComponent<SpriteRenderer>();
            gsr.sprite = CreateDiamondSprite(24); gsr.color = Gold; gsr.sortingOrder = 1200;
            gem.transform.localScale = Vector3.one * 0.42f;

            _shrineLight = go.AddComponent<Light2D>();
            _shrineLight.lightType = Light2D.LightType.Point;
            _shrineLight.color = Gold; _shrineLight.intensity = 0.68f; _shrineLight.pointLightOuterRadius = 3.9f;

            var npcGo = new GameObject("ZoneNpc");
            npcGo.transform.position = new Vector3(-3.9f, 0.8f, 0f);
            _shunaTf = npcGo.transform;
            _shunaSprite = npcGo.AddComponent<SpriteRenderer>();
            _shunaAnim = npcGo.AddComponent<Hd2dSpriteAnimator>();
            _shunaAnim.Initialize("shuna", 64, 64, new Dictionary<string, (int, int, float)> { ["idle"] = (0, 4, 7f), ["wave"] = (1, 4, 7f) }, 38f);
            npcGo.transform.localScale = Vector3.one * 1.12f;
        }

        private void BuildPortalAndSeal()
        {
            var portalGo = new GameObject("ZonePortal");
            portalGo.transform.position = new Vector3(6.2f, 0.1f, 0f);
            _portalTf = portalGo.transform;
            _portalSprite = portalGo.AddComponent<SpriteRenderer>();
            _portalSprite.sprite = _ringSprite; _portalSprite.color = VioletLight;
            portalGo.transform.localScale = new Vector3(1.1f, 1.85f, 1f);

            var portalCore = new GameObject("PortalVortex");
            portalCore.transform.SetParent(portalGo.transform, false);
            var pcsr = portalCore.AddComponent<SpriteRenderer>();
            pcsr.sprite = _circleSprite; pcsr.color = new Color(0.28f, 0.14f, 0.62f, 0.68f); pcsr.sortingOrder = -700;
            portalCore.transform.localScale = Vector3.one * 0.88f;

            _portalLight = portalGo.AddComponent<Light2D>();
            _portalLight.lightType = Light2D.LightType.Point;
            _portalLight.color = Violet; _portalLight.intensity = 0.85f; _portalLight.pointLightOuterRadius = 3.2f;

            var sealGo = new GameObject("VeldoraSeal");
            sealGo.transform.position = new Vector3(-3.2f, 1.2f, 0f);
            _sealTf = sealGo.transform;
            _sealSprite = sealGo.AddComponent<SpriteRenderer>();
            _sealSprite.sprite = _ringSprite; _sealSprite.color = Cyan;
            sealGo.transform.localScale = Vector3.one * 2.1f;
            _sealLight = sealGo.AddComponent<Light2D>();
            _sealLight.lightType = Light2D.LightType.Point;
            _sealLight.color = Cyan; _sealLight.intensity = 0.9f; _sealLight.pointLightOuterRadius = 4.6f;
        }

        private void BuildPoisonHazard()
        {
            var go = new GameObject("PoisonPool");
            go.transform.position = new Vector3(1.1f, -2.5f, 0.2f);
            _poisonTf = go.transform;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite; sr.color = PoisonGreen; sr.sortingOrder = -1000;
            go.transform.localScale = new Vector3(2.3f, 1.35f, 1f);
        }

        private void RequestZoneTransition(int nextIdx)
        {
            if (_fadeDir != 0) return;
            _pendingZoneIdx = ((nextIdx % EncounterCatalog.Zones.Count) + EncounterCatalog.Zones.Count) % EncounterCatalog.Zones.Count;
            _fadeDir = 1;
        }

        private void ApplyZone(int idx, bool showBanner = true)
        {
            _zoneIdx = ((idx % EncounterCatalog.Zones.Count) + EncounterCatalog.Zones.Count) % EncounterCatalog.Zones.Count;
            var z = EncounterCatalog.Zones[_zoneIdx];
            _session.LastZoneId = z.Id;
            ClearProjectilesAndDecals();
            ClearFoes();

            var tex = Resources.Load<Texture2D>("Environments/" + z.EnvironmentKey);
            if (tex != null)
            {
                tex.filterMode = FilterMode.Bilinear;
                float ppu = tex.width / 18.8f;
                _bgRenderer.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
                _bgRenderer.color = new Color(0.74f, 0.72f, 0.86f, 1f);
            }

            if (_globalLight != null)
            {
                _globalLight.color = new Color(z.TintR, z.TintG, z.TintB, 1f);
                _globalLight.intensity = z.GlobalIntensity;
            }
            if (_sfx != null)
                _sfx.SetZoneMusic(z.Id);

            // Tint ambient motes per realm: golden pollen (village), embers (crucible), magicules (caves)
            for (int i = 0; i < _motes.Count; i++)
            {
                var m = _motes[i];
                Color c = z.Id == "tempest_square" ? new Color(1f, 0.88f, 0.45f, m.BaseAlpha)
                    : z.Id == "serpent_pit" ? new Color(1f, 0.46f, 0.18f, m.BaseAlpha)
                    : (i % 2 == 0 ? new Color(0.45f, 1f, 0.98f, m.BaseAlpha) : new Color(0.70f, 0.48f, 1f, m.BaseAlpha));
                m.Sr.color = c;
            }

            _poisonTf.gameObject.SetActive(z.HasPoisonPool);
            _sealTf.gameObject.SetActive(z.HasVeldoraSeal);
            _shrineTf.position = z.Id == "sanctuary" ? new Vector3(-5.1f, 1.25f, 0f) : new Vector3(-5.4f, -0.2f, 0f);
            _heroTf.position = new Vector3(-2.6f, -0.2f, 0f);

            // Canon cast timing: Shuna appears in Tempest Square only after Ogre Survivors (Ch. 5)!
            string activeNpcKey = z.Id == "tempest_square" && _storyIndex >= 10 ? "shuna" : z.NpcKey;
            bool hasNpc = !string.IsNullOrEmpty(activeNpcKey);
            _shunaTf.gameObject.SetActive(hasNpc);
            if (hasNpc)
            {
                _shunaAnim.Initialize(activeNpcKey, 64, 64,
                    new Dictionary<string, (int, int, float)> { ["idle"] = (0, 4, 7f), ["wave"] = (1, 4, 7f) }, 38f);
                _shunaAnim.SetColor(Color.white);
            }

            foreach (var spawn in z.Spawns)
                SpawnFoe(spawn);

            // Once Ifrit falls (or Story reaches Ch.7), Ember Crucible hosts Orc Disaster Geld!
            if (z.Id == "serpent_pit" && (_ifritDefeated || _storyIndex >= 12) && !_orcDefeated)
            {
                ClearFoes();
                SpawnFoe(new FoeSpawnDef("orc_disaster", "Orc Disaster Geld", "boss", 310, 96, 96, 1.44f, 4, 3.1f, -0.1f));
            }

            RebuildZonePropsAndCollisions(z);
            if (z.Id != "tempest_square")
                SpawnZoneCrystals();
            else
                foreach (var c in _crystals) if (c.Go != null) c.Go.SetActive(false);

            _lockedIndex = _foes.Count > 0 ? 0 : -1;

            if (showBanner)
            {
                _sfx.Play("shrine");
                ShowToast($"Entered {z.Title}   /   {_foes.Count} {( _foes.Count == 1 ? "foe" : "foes" )}");
            }
        }

        private void SpawnFoe(FoeSpawnDef def)
        {
            var go = new GameObject($"Foe_{def.Label}");
            go.transform.position = new Vector3(def.X, def.Y, 0f);
            go.transform.localScale = Vector3.one * def.Scale;

            var sr = go.AddComponent<SpriteRenderer>();
            var anim = go.AddComponent<Hd2dSpriteAnimator>();
            anim.Initialize(def.Key, def.FrameW, def.FrameH, new Dictionary<string, (int, int, float)>
            {
                ["idle"] = (0, 4, 7f),
                ["move"] = (1, def.WalkFrames, 9f)
            }, 38f);

            var sh = new GameObject("Shadow");
            sh.transform.SetParent(go.transform, false);
            sh.transform.localPosition = new Vector3(0f, -0.05f, 0.1f);
            var ssr = sh.AddComponent<SpriteRenderer>();
            ssr.sprite = _circleSprite; ssr.color = new Color(0f, 0f, 0f, 0.45f); ssr.sortingOrder = -900;
            sh.transform.localScale = new Vector3(1.25f, 0.40f, 1f);

            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = def.Tier == "boss" ? new Color(1f, 0.48f, 0.16f) : def.Tier == "rare" ? Cyan : def.Tier == "elite" ? VioletLight : new Color(0.95f, 0.36f, 0.32f);
            light.intensity = 0.45f;
            light.pointLightOuterRadius = 2.8f;

            int scaledMaxHp = Mathf.Max(20, Mathf.RoundToInt(def.MaxHp * _settings.EnemyHpMultiplier()));
            float poiseMax = def.Tier == "boss" ? 210f : def.Tier == "rare" ? 150f : def.Tier == "elite" ? 125f : 90f;
            _foes.Add(new FoeEntity
            {
                Root = go, Tf = go.transform, Anim = anim, Sr = sr, Light = light,
                Def = def, Hp = scaledMaxHp, MaxHp = scaledMaxHp, Poise = new PoiseMeter(poiseMax),
                AttackCooldown = Random.Range(1.2f, 2.0f),
                VolleyCooldown = 3.0f
            });
        }

        private void SpawnZoneCrystals()
        {
            foreach (var c in _crystals) if (c.Go != null) Destroy(c.Go);
            _crystals.Clear();
            Vector2[] spots = { new Vector2(-1.4f, 2.4f), new Vector2(4.4f, 2.1f), new Vector2(-2.2f, -2.6f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var go = new GameObject($"MagiculeCrystal_{i}");
                go.transform.position = new Vector3(spots[i].x, spots[i].y, 0f);
                go.transform.localScale = Vector3.one * 1.15f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _crystalSprite;
                sr.sortingOrder = 500 + Mathf.RoundToInt(-spots[i].y * 100f);
                _crystals.Add(new CrystalProp { Go = go, Sr = sr, Hp = 2, Alive = true });
            }
        }

        private void RebuildZonePropsAndCollisions(ZoneCatalogDef z)
        {
            foreach (var go in _squareProps) if (go != null) Destroy(go);
            _squareProps.Clear();
            _obstacles.Clear();

            // Rest Shrine physical footprint
            _obstacles.Add(new AabbObstacle(_shrineTf.position.x, _shrineTf.position.y, 0.65f, 0.48f));

            if (z.Id != "tempest_square")
                return;

            foreach (var b in StrongholdState.Catalog)
            {
                if (!BuildingPlots.TryGetValue(b.Id, out var plot)) continue;
                var go = new GameObject($"Stronghold_{b.Id}");
                go.transform.position = new Vector3(plot.x, plot.y, 0f);
                var sr = go.AddComponent<SpriteRenderer>();

                if (_stronghold.Has(b.Id))
                {
                    var tex = Resources.Load<Texture2D>("Buildings/" + b.Id);
                    if (tex != null)
                    {
                        tex.filterMode = FilterMode.Point;
                        sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.14f), 42f);
                    }
                    sr.sortingOrder = 500 + Mathf.RoundToInt(-plot.y * 100f);
                    go.transform.localScale = Vector3.one * 1.15f;

                    var l = go.AddComponent<Light2D>();
                    l.lightType = Light2D.LightType.Point;
                    l.color = b.Id == "smithy" ? new Color(1f, 0.56f, 0.22f)
                        : b.Id == "herb_farm" ? new Color(0.45f, 1f, 0.78f)
                        : b.Id == "research" ? VioletLight : Gold;
                    l.intensity = 0.75f;
                    l.pointLightOuterRadius = 3.6f;

                    _obstacles.Add(new AabbObstacle(plot.x, plot.y + 0.15f, 0.95f, 0.55f));
                }
                else
                {
                    sr.sprite = _ringSprite;
                    sr.color = new Color(0.545f, 0.361f, 0.965f, 0.32f);
                    sr.sortingOrder = -900;
                    go.transform.localScale = new Vector3(1.9f, 1.15f, 1f);
                }
                _squareProps.Add(go);
            }
        }

        private void ClearFoes()
        {
            foreach (var f in _foes) if (f.Root != null) Destroy(f.Root);
            _foes.Clear();
            _lockedIndex = -1;
        }

        private void ClearProjectilesAndDecals()
        {
            foreach (var p in _projectiles) _pool.Return(p.Go);
            _projectiles.Clear();
            foreach (var d in _decals) _pool.Return(d);
            _decals.Clear();
            foreach (var l in _loots) if (l.Go != null) _pool.Return(l.Go);
            _loots.Clear();
        }

        private void Update()
        {
            float rawDt = Time.deltaTime;
            _animTime += rawDt;
            _toastTimer = Mathf.Max(0f, _toastTimer - rawDt);

            for (int i = 0; i < _skillCooldowns.Length; i++)
                _skillCooldowns[i] = Mathf.Max(0f, _skillCooldowns[i] - rawDt);

            UpdateAmbientMotes(rawDt);
            UpdateCameraShake(rawDt);
            UpdateFadeCurtain(rawDt);

            if (_onTitleScreen)
            {
                HandleTitleInput();
                UpdateYSorting();
                UpdateAmbientVisuals();
                return;
            }

            if (_hitstop > 0f) { _hitstop = Mathf.Max(0f, _hitstop - rawDt); return; }

            HandleGlobalHotkeys();

            if (_shrineOpen) { HandleShrineInput(); UpdateAmbientVisuals(); return; }
            if (_creditsOpen) { UpdateAmbientVisuals(); return; }
            if (_storySceneOpen) { HandleStorySceneInput(); UpdateAmbientVisuals(); return; }
            if (_settingsOpen) { HandleSettingsInput(); UpdateAmbientVisuals(); return; }
            if (_strongholdOpen) { HandleStrongholdInput(); UpdateAmbientVisuals(); return; }
            if (_questOpen) { HandleQuestInput(); UpdateAmbientVisuals(); return; }
            if (_playerDefeated)
            {
                var kbDef = Keyboard.current;
                if (kbDef != null && (kbDef.eKey.wasPressedThisFrame || kbDef.enterKey.wasPressedThisFrame || kbDef.rKey.wasPressedThisFrame))
                {
                    _playerDefeated = false;
                    RestShrineService.RestAndRefill(_progression, EncounterCatalog.Zones[_zoneIdx].Id, _combat, CommitDiskSave);
                    ApplyZone(0, showBanner: false);
                    _sfx.Play("shrine");
                    ShowToast("Awakened at Sanctuary Rest Shrine  ·  Pools & Charges Refilled");
                }
                UpdateAmbientVisuals();
                return;
            }
            if (_dialogueOpen)
            {
                var kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.tKey.wasPressedThisFrame))
                    _dialogueIdx = (_dialogueIdx + 1) % AnimePortraitCatalog.LegacyRoster.Count;
                if (kb != null && kb.escapeKey.wasPressedThisFrame) _dialogueOpen = false;
                UpdateAmbientVisuals();
                return;
            }

            StepGameplay(rawDt);
            UpdateProjectiles(rawDt);
            UpdateGroundLoot(rawDt);
            UpdateOrbs(rawDt);
            UpdateVfx(rawDt);
            UpdateBolts(rawDt);
            UpdateNotes(rawDt);
            UpdateYSorting();
            UpdateAmbientVisuals();

            _heroHpLag.SetTarget(_combat.MaxHp > 0 ? (float)_combat.Hp / _combat.MaxHp : 0f, rawDt);
            foreach (var f in _foes)
            {
                if (!f.Alive) continue;
                f.HpLag.SetTarget((float)f.Hp / f.MaxHp, rawDt);
                f.Poise.Tick(rawDt);
            }
        }

        private void HandleTitleInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            {
                _onTitleScreen = false;
                _sfx.Play("shrine");
                if (!_hasExistingSave || _storyIndex == 0)
                    OpenCurrentStoryBeat();
                else
                    ShowToast($"Great Sage   /   Resumed {StoryScript.GetBeat(_storyIndex).ChapterBanner}");
            }
            else if (kb.nKey.wasPressedThisFrame)
            {
                ResetNewJourney();
                CommitDiskSave();
                _onTitleScreen = false;
                OpenCurrentStoryBeat();
            }
        }

        private void UpdateFadeCurtain(float dt)
        {
            if (_fadeDir == 0) return;
            _fadeAlpha += _fadeDir * dt * 3.4f;
            if (_fadeDir == 1 && _fadeAlpha >= 1f)
            {
                _fadeAlpha = 1f;
                ApplyZone(_pendingZoneIdx, showBanner: true);
                _fadeDir = -1;
            }
            else if (_fadeDir == -1 && _fadeAlpha <= 0f)
            {
                _fadeAlpha = 0f;
                _fadeDir = 0;
            }
        }

        private void UpdateYSorting()
        {
            if (_heroSprite != null) _heroSprite.sortingOrder = 500 + Mathf.RoundToInt(-_heroTf.position.y * 100f);
            foreach (var f in _foes)
                if (f.Alive && f.Sr != null) f.Sr.sortingOrder = 500 + Mathf.RoundToInt(-f.Tf.position.y * 100f);
            if (_shunaSprite != null && _shunaTf.gameObject.activeSelf) _shunaSprite.sortingOrder = 500 + Mathf.RoundToInt(-_shunaTf.position.y * 100f);
            if (_shrineSprite != null) _shrineSprite.sortingOrder = 500 + Mathf.RoundToInt(-_shrineTf.position.y * 100f);
            if (_portalSprite != null) _portalSprite.sortingOrder = 500 + Mathf.RoundToInt(-_portalTf.position.y * 100f);
            if (_sealSprite != null && _sealTf.gameObject.activeSelf) _sealSprite.sortingOrder = 500 + Mathf.RoundToInt(-_sealTf.position.y * 100f);
        }

        private void UpdateAmbientMotes(float dt)
        {
            for (int i = 0; i < _motes.Count; i++)
            {
                var m = _motes[i];
                var p = m.Tf.position;
                p.y += m.Speed * dt;
                p.x += Mathf.Sin(_animTime * 0.9f + m.Phase) * 0.14f * dt;
                if (p.y > 4.2f) { p.y = -4.0f; p.x = Random.Range(-7.5f, 7.5f); }
                m.Tf.position = p;
                var c = m.Sr.color;
                c.a = m.BaseAlpha * (0.55f + 0.45f * Mathf.Sin(_animTime * 2.2f + m.Phase));
                m.Sr.color = c;
            }
        }

        private void UpdateCameraShake(float dt)
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (_shake > 0f && _settings.ScreenShake)
            {
                _shake = Mathf.Max(0f, _shake - dt * 2.8f);
                Vector2 offset = Random.insideUnitCircle * (_shake * 0.18f);
                cam.transform.position = _camBasePos + new Vector3(offset.x, offset.y, 0f);
            }
            else { _shake = 0f; cam.transform.position = _camBasePos; }
        }

        private void OpenCurrentStoryBeat()
        {
            if (StoryScript.IsComplete(_storyIndex))
            {
                ShowToast("Campaign complete — Free Roam active!");
                return;
            }
            var beat = StoryScript.GetBeat(_storyIndex);
            int targetZone = EncounterCatalog.IndexOf(beat.ZoneId);
            if (_zoneIdx != targetZone)
                ApplyZone(targetZone, showBanner: false);
            // Prologue plays over the rainy Tokyo crossing backdrop before awakening in the cave!
            if (beat.Id == "prologue_awake")
            {
                var cityTex = Resources.Load<Texture2D>("Environments/modern_world");
                if (cityTex != null && _bgRenderer != null)
                {
                    cityTex.filterMode = FilterMode.Bilinear;
                    _bgRenderer.sprite = Sprite.Create(cityTex, new Rect(0, 0, cityTex.width, cityTex.height), new Vector2(0.5f, 0.5f), cityTex.width / 18.8f);
                    _bgRenderer.color = Color.white;
                }
                foreach (var f in _foes) if (f.Root != null) f.Root.SetActive(false);
                _shrineTf.gameObject.SetActive(false);
                _portalTf.gameObject.SetActive(false);
                _poisonTf.gameObject.SetActive(false);
            }
            else
            {
                _shrineTf.gameObject.SetActive(true);
                _portalTf.gameObject.SetActive(true);
            }
            _storySceneOpen = true;
            _storyLineIdx = 0;
            _storyChoiceReplyActive = false;
            _storyChoiceReplyText = string.Empty;
            _storyKillsBaseline = _killsCount;
            _sfx.Play("shrine");
        }

        private void HandleStorySceneInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            var beat = StoryScript.GetBeat(_storyIndex);

            if (_storyChoiceReplyActive)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                    FinishCurrentStoryBeat(beat);
                return;
            }

            if (_storyLineIdx >= beat.Lines.Count - 1 && beat.HasDecision)
            {
                if (kb.digit1Key.wasPressedThisFrame) ChooseStoryOption(beat, 0);
                else if (kb.digit2Key.wasPressedThisFrame) ChooseStoryOption(beat, 1);
                return;
            }

            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            {
                if (_storyLineIdx < beat.Lines.Count - 1)
                {
                    _storyLineIdx++;
                    _sfx.Play("ui_click");
                }
                else FinishCurrentStoryBeat(beat);
            }
        }

        private void ChooseStoryOption(StoryBeat beat, int choiceIdx)
        {
            _storyChoiceReplyActive = true;
            _storyChoiceReplyText = beat.ChoiceReplies[choiceIdx];
            _sfx.Play("ui_click");
        }

        private void FinishCurrentStoryBeat(StoryBeat beat)
        {
            _storySceneOpen = false;
            _storyChoiceReplyActive = false;

            if (beat.GrantsVeldoraPact && !_veldoraPactClaimed)
            {
                _veldoraPactClaimed = true;
                PlayerProgression.GainXp(_progression, 80);
                _progression.Coins += 45;
                _sfx.Play("levelup");
                ShowToast("Veldora Pact!  +80 XP  +45 S");
            }
            if (beat.AutoBuildSmithy && !_stronghold.Has("smithy"))
            {
                _stronghold.Built.Add("smithy");
                _sfx.Play("levelup");
            }
            if (beat.UnlocksHumanForm && !_humanFormUnlocked)
            {
                _humanFormUnlocked = true;
                ShowToast("Mimicry complete! Human Form [Q] unlocked");
            }
            if (!string.IsNullOrEmpty(beat.GrantSkillId) && !_knownSkills.Contains(beat.GrantSkillId))
            {
                _knownSkills.Add(beat.GrantSkillId);
                for (int i = 0; i < _progression.Hotbar.Count; i++)
                    if (string.IsNullOrEmpty(_progression.Hotbar[i])) { _progression.Hotbar[i] = beat.GrantSkillId; break; }
            }
            RecomputeCombatStats();

            bool hasGate = !string.IsNullOrEmpty(beat.RequiredBossKey) || beat.RequiredKillsDelta > 0;
            if (!hasGate)
            {
                _storyIndex = Mathf.Min(StoryScript.Beats.Count, _storyIndex + 1);
                CommitDiskSave();
                if (beat.TriggersEpilogue)
                {
                    _creditsOpen = true;
                    _sfx.Play("levelup");
                }
                else if (!StoryScript.IsComplete(_storyIndex))
                {
                    var next = StoryScript.GetBeat(_storyIndex);
                    // Ensure switching off Prologue reloads the real cave_pool backdrop cleanly.
                    if (beat.Id == "prologue_awake")
                        ApplyZone(EncounterCatalog.IndexOf(next.ZoneId), showBanner: false);
                    if (string.IsNullOrEmpty(next.RequiredBossKey) && next.RequiredKillsDelta == 0)
                        OpenCurrentStoryBeat();
                    else
                        RequestZoneTransition(EncounterCatalog.IndexOf(next.ZoneId));
                }
            }
            else
            {
                CommitDiskSave();
                ShowToast($"{beat.ChapterBanner}   /   {beat.Objective}");
            }
        }

        private void CheckStoryGateAdvance(string defeatedBossKey = "")
        {
            if (StoryScript.IsComplete(_storyIndex) || _storySceneOpen) return;
            var beat = StoryScript.GetBeat(_storyIndex);

            bool bossCleared = !string.IsNullOrEmpty(beat.RequiredBossKey) && beat.RequiredBossKey == defeatedBossKey;
            bool killsCleared = beat.RequiredKillsDelta > 0 && (_killsCount - _storyKillsBaseline) >= beat.RequiredKillsDelta;
            if (bossCleared || killsCleared)
            {
                _storyIndex = Mathf.Min(StoryScript.Beats.Count, _storyIndex + 1);
                CommitDiskSave();
                OpenCurrentStoryBeat();
            }
        }

        private void HandleGlobalHotkeys()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;

            if (kb != null)
            {
                if (kb.mKey.wasPressedThisFrame)
                {
                    _settings.Muted = _sfx.ToggleMute();
                    GameSettingsService.Save(_settingsPath, _settings);
                    ShowToast(_settings.Muted ? "Audio muted [M]" : "Audio enabled [M]");
                }
                else if (kb.oKey.wasPressedThisFrame && !_shrineOpen && !_questOpen)
                {
                    _settingsOpen = !_settingsOpen; _strongholdOpen = false; _dialogueOpen = false;
                    _sfx.Play("ui_click");
                }
                else if (kb.gKey.wasPressedThisFrame && !_shrineOpen && !_questOpen)
                {
                    _strongholdOpen = !_strongholdOpen; _settingsOpen = false; _dialogueOpen = false;
                    _sfx.Play("shrine");
                }
                else if (kb.tabKey.wasPressedThisFrame)
                {
                    _shrineOpen = !_shrineOpen; _dialogueOpen = false; _questOpen = false; _strongholdOpen = false; _settingsOpen = false; _shrineSlot = string.Empty;
                    _sfx.Play("shrine");
                }
                else if (kb.cKey.wasPressedThisFrame && !_shrineOpen && !_strongholdOpen && !_settingsOpen)
                {
                    _questOpen = !_questOpen; _dialogueOpen = false;
                    _sfx.Play("shrine");
                }
                else if (kb.eKey.wasPressedThisFrame && !_shrineOpen && !_questOpen)
                {
                    var z = EncounterCatalog.Zones[_zoneIdx];
                    if (Vector2.Distance(_heroTf.position, _portalTf.position) < 2.0f)
                        RequestZoneTransition(_zoneIdx + 1);
                    else if (_sealTf.gameObject.activeSelf && Vector2.Distance(_heroTf.position, _sealTf.position) < 2.3f)
                    {
                        if (!_veldoraPactClaimed)
                        {
                            _veldoraPactClaimed = true;
                            PlayerProgression.GainXp(_progression, 80);
                            _progression.Coins += 45;
                            RecomputeCombatStats();
                            CommitDiskSave();
                            _sfx.Play("levelup");
                            SpawnVfxRing(_sealTf.position, Cyan, 0.5f, 3.6f, 0.55f);
                            ShowToast("Veldora Pact!  +80 XP  +45 S");
                        }
                        else ShowToast("Veldora: \"Kuahaha! Face Ifrit in the Ember Crucible!\"");
                    }
                    else if (_shunaTf.gameObject.activeSelf && Vector2.Distance(_heroTf.position, _shunaTf.position) < 2.1f && !string.IsNullOrEmpty(z.NpcKey))
                    {
                        HandleNpcInteract(z.NpcKey);
                    }
                    else if (Vector2.Distance(_heroTf.position, _shrineTf.position) < 2.4f)
                    {
                        _shrineOpen = true; _shrinePage = ShrinePage.Rest; _shrineCursor = 0; _shrineSlot = string.Empty;
                        _sfx.Play("shrine");
                    }
                }
                else if (kb.escapeKey.wasPressedThisFrame && (_shrineOpen || _dialogueOpen || _questOpen || _strongholdOpen || _settingsOpen))
                {
                    if (_shrineOpen && _shrineSlot.Length > 0) _shrineSlot = string.Empty;
                    else { _shrineOpen = false; _dialogueOpen = false; _questOpen = false; _strongholdOpen = false; _settingsOpen = false; }
                }
                else if (kb.yKey.wasPressedThisFrame && !_shrineOpen && !_questOpen && !_settingsOpen)
                    OpenCurrentStoryBeat();
                else if (kb.tKey.wasPressedThisFrame && !_shrineOpen && !_questOpen) _dialogueOpen = !_dialogueOpen;
                else if (kb.bKey.wasPressedThisFrame && !_shrineOpen && !_questOpen) RequestZoneTransition(_zoneIdx + 1);
                else if (kb.qKey.wasPressedThisFrame && !_shrineOpen && !_questOpen)
                {
                    if (!_humanFormUnlocked && _form == "slime" && !StoryScript.IsComplete(_storyIndex))
                    {
                        ShowToast("Complete Chapter 4 (Flame and Mask) to unlock Human Form");
                        return;
                    }
                    _form = _form == "slime" ? "human" : "slime";
                    ApplyHeroFormSprite();
                    RecomputeCombatStats();
                    SpawnVfxRing(_heroTf.position + Vector3.up * 0.4f, _form == "slime" ? Cyan : VioletLight, 0.3f, 2.0f, 0.35f);
                    _sfx.Play("synergy");
                    ShowToast(_form == "slime" ? "Slime Form  /  +20% Magic Resist · +25% Gluttony" : "Human Form  /  +10% Crit · +20% Parry · +15% Katana");
                }
                else if (kb.hKey.wasPressedThisFrame && !_shrineOpen && !_questOpen)
                {
                    int beforeHp = _combat.Hp;
                    string healErr = RestShrineService.ConsumeProvision(_progression, _bag, _combat, "charge");
                    if (healErr.Length == 0)
                    {
                        CommitDiskSave();
                        _sfx.Play("absorb");
                        SpawnVfxRing(_heroTf.position + Vector3.up * 0.4f, new Color(0.45f, 1f, 0.72f), 0.3f, 2.0f, 0.35f);
                        SpawnNote(_heroTf.position + Vector3.up * 1.1f, $"+{_combat.Hp - beforeHp} HP", new Color(0.57f, 1f, 0.85f));
                        ShowToast($"Hipokute Charge ({_progression.PotionCharges}/{_progression.MaxPotionCharges} left)");
                    }
                    else ShowToast(healErr);
                }
                else if (kb.rKey.wasPressedThisFrame && !_shrineOpen && !_questOpen)
                    RequestZoneTransition(_zoneIdx);
                else if (kb.fKey.wasPressedThisFrame && !_shrineOpen && !_questOpen)
                    CycleLockTarget();
            }

            if (pad != null && pad.rightStickButton.wasPressedThisFrame)
            {
                if (pad.leftTrigger.ReadValue() > 0.5f) _shrineOpen = !_shrineOpen;
                else CycleLockTarget();
            }
        }

        private void HandleSettingsInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            const int count = 5;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) _settingsCursor = (_settingsCursor - 1 + count) % count;
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) _settingsCursor = (_settingsCursor + 1) % count;
            int dir = (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) ? 1
                : (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) ? -1 : 0;
            if (dir == 0) return;
            ApplySettingStep(_settingsCursor, dir);
        }

        private void ApplySettingStep(int idx, int dir)
        {
            switch (idx)
            {
                case 0:
                    _settings.MasterVolume = Mathf.Clamp01(_settings.MasterVolume + dir * 0.1f);
                    _sfx.ApplyAudioLevels(_settings.MasterVolume, _settings.Muted);
                    break;
                case 1:
                    _settings.Muted = !_settings.Muted;
                    _sfx.ApplyAudioLevels(_settings.MasterVolume, _settings.Muted);
                    break;
                case 2:
                    _settings.Difficulty = (GameDifficulty)(((int)_settings.Difficulty + dir + 3) % 3);
                    break;
                case 3:
                    _settings.ScreenShake = !_settings.ScreenShake;
                    break;
                case 4:
                    _settings.DamageNumbers = !_settings.DamageNumbers;
                    break;
            }
            GameSettingsService.Save(_settingsPath, _settings);
            _sfx.Play("ui_click");
        }

        private void HandleStrongholdInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            int n = StrongholdState.Catalog.Count;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) _strongholdCursor = (_strongholdCursor - 1 + n) % n;
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) _strongholdCursor = (_strongholdCursor + 1) % n;
            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            {
                var b = StrongholdState.Catalog[_strongholdCursor];
                string err = _stronghold.Build(b.Id, _progression);
                if (err.Length == 0)
                {
                    RecomputeCombatStats();
                    CommitDiskSave();
                    RebuildZonePropsAndCollisions(EncounterCatalog.Zones[_zoneIdx]);
                    _sfx.Play("levelup");
                    _particles.EmitUpwardEmbers(_shrineTf.position + Vector3.up * 0.4f, Gold, 22, 0.9f);
                    ShowToast($"Built {b.Name}!  ({b.Benefit})");
                }
                else ShowToast(err);
            }
        }

        private void HandleNpcInteract(string npcKey)
        {
            if (!_claimedNpcGifts.Contains(npcKey))
            {
                _claimedNpcGifts.Add(npcKey);
                if (npcKey == "gobta")
                {
                    GoodsCatalog.Exchange(_bag, GoodsCatalog.EmptyBag, new Dictionary<string, int> { ["salve"] = 1 });
                    CommitDiskSave(); _sfx.Play("absorb");
                    ShowToast("Gobta: \"Hey boss, take this salve — watch out for the pack!\" (+1 Salve)");
                    return;
                }
                if (npcKey == "benimaru")
                {
                    PlayerProgression.GainXp(_progression, 65);
                    _progression.Coins += 35;
                    CommitDiskSave(); _sfx.Play("levelup");
                    ShowToast("Benimaru: \"Sharp footwork. Hold the line!\" (+65 XP, +35 S)");
                    return;
                }
            }
            var info = AnimePortraitCatalog.ResolveInfo(npcKey);
            if (info != null) ShowToast($"{info.Name}: {info.Quote}");
        }

        private void CycleLockTarget()
        {
            var flags = _foes.Select(f => f.Alive).ToList();
            _lockedIndex = EncounterCatalog.CycleLockTarget(_lockedIndex, flags);
            ShowToast(_lockedIndex >= 0 ? $"Target Locked: {_foes[_lockedIndex].Def.Label}" : "No living targets");
        }

        private void HandleQuestInput()
        {
            var kb = Keyboard.current;
            if (kb == null || _worldData.Quests.Count == 0) return;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) _questCursor = (_questCursor - 1 + _worldData.Quests.Count) % _worldData.Quests.Count;
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) _questCursor = (_questCursor + 1) % _worldData.Quests.Count;
            var q = _worldData.Quests[_questCursor];
            if (_completedQuests.Contains(q.Id)) return;
            if (kb.digit1Key.wasPressedThisFrame) ResolveSideQuest(q, 0);
            if (kb.digit2Key.wasPressedThisFrame) ResolveSideQuest(q, 1);
        }

        private void ResolveSideQuest(SideQuestDef q, int choiceIdx)
        {
            _completedQuests.Add(q.Id);
            string bagErr = GoodsCatalog.Exchange(_bag, GoodsCatalog.EmptyBag, new Dictionary<string, int> { [q.Reward] = 1 });
            int bonusCoins = 20 + (bagErr.Length > 0 ? GoodsCatalog.Price(q.Reward, resale: true) : 0);
            string rewardLabel = bagErr.Length > 0 ? "sold " + GoodsCatalog.Label(q.Reward) : GoodsCatalog.Label(q.Reward);
            int lvl = PlayerProgression.GainXp(_progression, 35);
            _progression.Coins = Mathf.Min(GoodsCatalog.WalletCap, _progression.Coins + bonusCoins);
            if (lvl > 0) RecomputeCombatStats();
            CommitDiskSave();
            _sfx.Play(lvl > 0 ? "levelup" : "absorb");
            ShowToast($"{q.Outcomes[choiceIdx]}   (+{rewardLabel}, +35 XP, +{bonusCoins} S)");
        }

        private void HandleShrineInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) { _shrinePage = (ShrinePage)(((int)_shrinePage - 1 + 12) % 12); _shrineCursor = 0; _shrineSlot = string.Empty; }
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) { _shrinePage = (ShrinePage)(((int)_shrinePage + 1) % 12); _shrineCursor = 0; _shrineSlot = string.Empty; }
            var rows = GetShrineRows();
            if (rows.Count == 0) return;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) _shrineCursor = (_shrineCursor - 1 + rows.Count) % rows.Count;
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) _shrineCursor = (_shrineCursor + 1) % rows.Count;
            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) ConfirmShrineChoice(rows[_shrineCursor]);
        }

        private List<string> GetShrineRows()
        {
            switch (_shrinePage)
            {
                case ShrinePage.Rest: return new List<string> { "Rest, refill pools & save" };
                case ShrinePage.Attributes: return new List<string> { "vitality", "strength", "agility", "magicule", "stamina" };
                case ShrinePage.SkillRanks: var sk = new List<string> { "predator" }; sk.AddRange(_knownSkills); return sk;
                case ShrinePage.Travel: return EncounterCatalog.AllZoneIds.ToList();
                case ShrinePage.Equipment:
                    if (string.IsNullOrEmpty(_shrineSlot)) return new List<string> { "weapon", "shield", "armor", "accessory" };
                    var opts = new List<string>();
                    if (!string.IsNullOrEmpty(_progression.Equipped[_shrineSlot])) opts.Add(string.Empty);
                    foreach (var kv in _bag) if (PlayerProgression.Fits(_shrineSlot, kv.Key)) opts.Add(kv.Key);
                    return opts;
                case ShrinePage.Satchel:
                    var sat = new List<string> { "charge" };
                    foreach (var kv in _bag) if (GoodsCatalog.Items[kv.Key].Category == ItemCategory.Provision || GoodsCatalog.Items[kv.Key].Category == ItemCategory.ManaBrew) sat.Add(kv.Key);
                    return sat;
                case ShrinePage.Sell: return new List<string>(_bag.Keys);
                case ShrinePage.CodexAndBonds: return new List<string>(AnimePortraitCatalog.LegacyRoster);
                default: return new List<string>(RestShrineService.GetStock(_shrinePage, EncounterCatalog.Zones[_zoneIdx].Id, _progression.Level, hasSmithy: true));
            }
        }

        private void ConfirmShrineChoice(string id)
        {
            switch (_shrinePage)
            {
                case ShrinePage.Rest:
                    ShowToast(RestShrineService.RestAndRefill(_progression, EncounterCatalog.Zones[_zoneIdx].Id, _combat, CommitDiskSave));
                    _particles.EmitUpwardEmbers(_shrineTf.position + Vector3.up * 0.35f, Gold, 26, 0.85f);
                    SpawnVfxRing(_shrineTf.position + Vector3.up * 0.3f, Gold, 0.4f, 4.2f, 0.55f);
                    _sfx.Play("shrine"); RequestZoneTransition(_zoneIdx); break;
                case ShrinePage.Travel:
                    _shrineOpen = false; RequestZoneTransition(EncounterCatalog.IndexOf(id)); break;
                case ShrinePage.Attributes:
                case ShrinePage.SkillRanks:
                    if (PlayerProgression.Spend(_progression, id, _knownSkills))
                    {
                        RecomputeCombatStats(); CommitDiskSave(); _sfx.Play("levelup");
                        ShowToast($"Upgraded {id} & saved");
                    }
                    else ShowToast("No points available or rank capped");
                    break;
                case ShrinePage.Equipment:
                    if (string.IsNullOrEmpty(_shrineSlot)) { _shrineSlot = id; _shrineCursor = 0; }
                    else
                    {
                        string err = RestShrineService.EquipGear(_progression, _bag, _shrineSlot, id, CommitDiskSave);
                        RecomputeCombatStats(); _shrineSlot = string.Empty; ShowToast(err);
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
                    var stock = RestShrineService.GetStock(_shrinePage, EncounterCatalog.Zones[_zoneIdx].Id, _progression.Level, hasSmithy: true);
                    ShowToast(RestShrineService.BuyOrSell(_progression, _bag, stock, id, _shrinePage == ShrinePage.Sell, CommitDiskSave));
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
                move.Normalize(); _heroAim = move;
                _dustTimer -= dt;
                if (_dustTimer <= 0f) { _dustTimer = 0.22f; SpawnVfxRing(_heroTf.position + Vector3.down * 0.05f, new Color(0.75f, 0.78f, 0.90f, 0.25f), 0.12f, 0.42f, 0.28f); }
                _stepAudioTimer -= dt;
                if (_stepAudioTimer <= 0f)
                {
                    _stepAudioTimer = 0.30f;
                    _sfx.Play(EncounterCatalog.Zones[_zoneIdx].Id == "tempest_square" ? "step_grass" : "step_stone", 0.12f);
                }
            }

            bool anyAlive = _foes.Any(f => f.Alive);
            _combat.Step(dt, guardHeld, anyAlive);
            var motion = _combat.Motion(new Vec2(move.x * 4.5f, move.y * 4.5f), dt);
            var z = EncounterCatalog.Zones[_zoneIdx];
            Vector3 rawNext = _heroTf.position + new Vector3(motion.X * dt, motion.Y * dt, 0f);
            var resolved = RoomCollision.Resolve(new Vec2(rawNext.x, rawNext.y), 0.42f, _obstacles, z.ClampMinX, z.ClampMaxX, z.ClampMinY, z.ClampMaxY);
            _heroTf.position = new Vector3(resolved.X, resolved.Y, 0f);

            if (_combat.DashLeft > 0f) { _afterimageTimer -= dt; if (_afterimageTimer <= 0f) { _afterimageTimer = 0.04f; SpawnAfterimage(); } }

            _heroAnim.SetFlipX(_heroAim.x < -0.05f);
            if (_attackAnimLeft > 0f) { _attackAnimLeft -= dt; _heroAnim.Play("attack", false); }
            else if (move.sqrMagnitude > 0.04f || _combat.DashLeft > 0f) _heroAnim.Play("move", true);
            else _heroAnim.Play("idle", true);

            var strike = _combat.CurrentStrike;
            if (strike != null && strike.Phase == StrikePhase.Active && strike.Serial != _lastProcessedStrikeSerial)
            {
                _lastProcessedStrikeSerial = strike.Serial;
                _attackAnimLeft = 0.25f;
                SpawnSlashArc(new Vector2(strike.Direction.X, strike.Direction.Y), strike.Heavy ? 2.15f : 1.45f,
                    strike.Predator ? Gold : strike.Heavy ? VioletLight : Cyan);
                if (strike.Heavy) _sfx.Play("heavy");

                float worldReach = strike.Reach / 19f + 0.85f;
                HitNearbyCrystals(_heroTf.position, worldReach);
                bool connected = false;
                foreach (var f in _foes)
                {
                    if (!f.Alive) continue;
                    if (Vector2.Distance(f.Tf.position, _heroTf.position) <= worldReach)
                    {
                        connected = true;
                        bool staggeredBonus = f.Stagger > 0f;
                        int dmg = StrikeTimeline.ComputeDamage(strike.Power, Mathf.RoundToInt(_combat.Stats.Melee),
                            strike.Heavy ? 1.45f : 1.0f, defense: f.Status.ShredTimer > 0f ? 2 : 8,
                            crit: (strike.Predator ? 1.85f : strike.Critical ? 1.5f : 1.0f) * (staggeredBonus ? 1.4f : 1.0f));
                        var res = _combat.RegisterHitLanded(strike, f.Status);
                        float poiseHit = strike.Predator ? 95f : strike.Heavy ? 62f : 22f;
                        if (f.Poise.ApplyDamage(poiseHit))
                        {
                            f.Stagger = 1.6f;
                            _particles.EmitBurst(f.Tf.position + Vector3.up * 0.4f, Gold, 18, 2.2f, 5.2f);
                            SpawnNote(f.Tf.position + Vector3.up * 1.6f, "STAGGER!", Gold);
                        }
                        _particles.EmitBurst(f.Tf.position + Vector3.up * 0.35f, strike.Predator ? Gold : Cyan, 10, 1.5f, 3.8f, 0.30f);
                        DamageFoe(f, dmg, strike.Predator ? "PREDATOR!" : strike.Critical ? "CRIT" : "", res.Reaction);
                        if (res.MpRecovered > 0) SpawnNote(_heroTf.position + Vector3.up * 0.9f, $"+{res.MpRecovered} MP", Cyan);
                    }
                }
                if (connected)
                {
                    _hitstop = strike.Predator || strike.Heavy ? 0.065f : 0.032f;
                    _shake = strike.Predator ? 0.9f : strike.Heavy ? 0.65f : 0.30f;
                    _sfx.Play("hit");
                }
            }

            _poisonHazardTick -= dt;
            if (_poisonTf.gameObject.activeSelf && _poisonHazardTick <= 0f && Vector2.Distance(_heroTf.position, _poisonTf.position) < 1.15f)
            {
                _poisonHazardTick = 0.75f;
                string outcome = _combat.ReceiveHit(4, Vec2.Right, heavy: false, status: "poison");
                if (!string.IsNullOrEmpty(outcome)) { _sfx.Play("hurt"); SpawnNote(_heroTf.position + Vector3.up * 1.0f, outcome == "-4" ? "POISON -4" : outcome, PoisonGreen); }
            }

            foreach (var f in _foes) StepFoeAI(f, dt);

            if (_combat.Hp <= 0 && !_playerDefeated)
            {
                _playerDefeated = true; _lockedIndex = -1; _sfx.Play("hurt");
                ShowToast("Fallen in battle — Press E or Enter to wake at the Rest Shrine");
            }
        }

        private void StepFoeAI(FoeEntity f, float dt)
        {
            if (!f.Alive) return;
            f.Flash = Mathf.Max(0f, f.Flash - dt);
            f.Status.AcidTimer = Mathf.Max(0f, f.Status.AcidTimer - dt);
            f.Status.SoakedTimer = Mathf.Max(0f, f.Status.SoakedTimer - dt);
            f.Status.ShredTimer = Mathf.Max(0f, f.Status.ShredTimer - dt);

            Vector2 toHero = _heroTf.position - f.Tf.position;
            f.Anim.SetFlipX(toHero.x < 0f);
            f.Anim.SetColor(f.Flash > 0f ? Color.white : f.Telegraph > 0f ? Gold : f.Stagger > 0f ? VioletLight : Color.white);

            if (f.Stagger > 0f) { f.Stagger = Mathf.Max(0f, f.Stagger - dt); f.Anim.Play("idle", true); return; }

            bool isBoss = f.Def.Tier == "boss";
            if (isBoss && !f.Phase2 && f.Hp <= f.MaxHp / 2)
            {
                f.Phase2 = true;
                SpawnVfxRing(f.Tf.position + Vector3.up * 0.5f, new Color(1f, 0.45f, 0.14f), 0.4f, 4.2f, 0.55f);
                _shake = 0.9f; _sfx.Play("synergy");
                ShowToast("IFRIT PHASE 2   /   Flame Nova & Ember Volleys!");
            }

            if (isBoss)
            {
                f.VolleyCooldown -= dt;
                if (f.VolleyCooldown <= 0f)
                {
                    f.VolleyCooldown = f.Phase2 ? 2.4f : 3.8f;
                    int count = f.Phase2 ? 5 : 3;
                    float baseAng = Mathf.Atan2(toHero.y, toHero.x);
                    for (int i = 0; i < count; i++)
                    {
                        float spread = (i - (count - 1) * 0.5f) * 0.30f;
                        SpawnEnemyEmber(f.Tf.position + Vector3.up * 0.45f, new Vector2(Mathf.Cos(baseAng + spread), Mathf.Sin(baseAng + spread)));
                    }
                    _sfx.Play("cast");
                }
            }

            float dist = toHero.magnitude;
            if (f.Telegraph > 0f)
            {
                f.Telegraph -= dt;
                f.Anim.Play("move", true);
                if (f.Telegraph <= 0f)
                {
                    if (dist < (isBoss ? 2.8f : 2.3f))
                    {
                        int scaledHit = Mathf.Max(1, Mathf.RoundToInt((isBoss ? 22 : f.Def.Tier == "rare" ? 18 : 14) * _settings.EnemyDamageMultiplier()));
                        string res = _combat.ReceiveHit(scaledHit, new Vec2(toHero.x, toHero.y), heavy: isBoss);
                        if (!string.IsNullOrEmpty(res))
                        {
                            Color c = res == "Parry" ? Gold : res == "Perfect dodge" ? Cyan : res == "Block" ? VioletLight : Danger;
                            SpawnNote(_heroTf.position + Vector3.up * 1.1f, res, c);
                            if (res == "Parry")
                            {
                                f.Stagger = 1.45f; f.Poise.ApplyDamage(f.Poise.MaxPoise);
                                _hitstop = 0.085f; _shake = 0.85f; _sfx.Play("parry");
                                _particles.EmitBurst(_heroTf.position + Vector3.up * 0.45f, Gold, 22, 2.5f, 5.8f, 0.42f);
                                SpawnVfxRing(_heroTf.position + Vector3.up * 0.45f, Gold, 0.35f, 2.8f, 0.32f);
                                ShowToast("Parry! Strike J or K for Predator Counter");
                            }
                            else if (res == "Perfect dodge") _sfx.Play("dodge");
                            else { _shake = 0.45f; _sfx.Play("hurt"); }
                        }
                    }
                    f.AttackCooldown = f.Phase2 ? 1.45f : 1.95f;
                }
                return;
            }

            f.AttackCooldown -= dt;
            if (dist > 1.6f)
            {
                var z = EncounterCatalog.Zones[_zoneIdx];
                Vector3 rawFoe = f.Tf.position + (Vector3)(toHero.normalized * (isBoss ? 1.5f : 1.25f) * dt);
                var foeRes = RoomCollision.Resolve(new Vec2(rawFoe.x, rawFoe.y), 0.45f, _obstacles, z.ClampMinX, z.ClampMaxX, z.ClampMinY, z.ClampMaxY);
                f.Tf.position = new Vector3(foeRes.X, foeRes.Y, 0f);
                f.Anim.Play("move", true);
            }
            else
            {
                f.Anim.Play("idle", true);
                if (f.AttackCooldown <= 0f)
                {
                    f.Telegraph = 0.58f;
                    SpawnVfxRing(f.Tf.position + Vector3.up * 0.2f, isBoss ? new Color(1f, 0.45f, 0.14f) : Gold, 0.4f, isBoss ? 2.8f : 2.2f, 0.58f);
                }
            }
        }

        private void SpawnEnemyEmber(Vector3 origin, Vector2 dir)
        {
            var go = _pool.Rent("EmberShot", _circleSprite, new Color(1f, 0.46f, 0.15f, 1f), origin, Vector3.one * 0.34f, 1400);
            _projectiles.Add(new Projectile { Go = go, Velocity = dir * 5.2f, Power = 10, FromEnemy = true, Life = 2.1f });
        }

        private void TryCastSkill(int slot)
        {
            if (slot < 0 || slot >= _progression.Hotbar.Count) return;
            string skillId = _progression.Hotbar[slot];
            if (string.IsNullOrEmpty(skillId) || _skillCooldowns[slot] > 0f) return;
            var def = _skills.Get(skillId);
            if (def == null) return;
            float cost = def.EffectiveMpCost(_combat.Stats);
            if (_combat.Mp < cost) { ShowToast($"Not enough MP for {def.Name}"); return; }

            _combat.Mp -= cost; _skillCooldowns[slot] = def.CooldownSeconds;
            int rank = _progression.SkillRanks.TryGetValue(skillId, out var r) ? r : 1;
            var kind = SkillBehaviorEngine.Classify(def);

            if (kind == SkillExecutionKind.SelfHeal)
            {
                int heal = SkillBehaviorEngine.ComputeSkillHeal(def, rank, _combat.Stats);
                _combat.Hp = Mathf.Min(_combat.MaxHp, _combat.Hp + heal);
                _sfx.Play("absorb");
                _particles.EmitUpwardEmbers(_heroTf.position + Vector3.up * 0.35f, new Color(0.45f, 1f, 0.72f), 14, 0.55f);
                SpawnVfxRing(_heroTf.position + Vector3.up * 0.4f, new Color(0.45f, 1f, 0.72f), 0.3f, 2.2f, 0.38f);
                SpawnNote(_heroTf.position + Vector3.up * 1.1f, $"+{heal} HP", new Color(0.57f, 1f, 0.85f));
                return;
            }

            if (kind == SkillExecutionKind.AoENova)
            {
                _sfx.Play("synergy");
                _shake = 0.65f;
                Color novaCol = skillId.Contains("flame") || skillId.Contains("fire") ? new Color(1f, 0.48f, 0.16f) : Gold;
                SpawnVfxRing(_heroTf.position + Vector3.up * 0.35f, novaCol, 0.45f, 4.4f, 0.42f);
                _particles.EmitBurst(_heroTf.position + Vector3.up * 0.35f, novaCol, 18, 2.4f, 5.2f, 0.38f);
                foreach (var f in _foes)
                {
                    if (!f.Alive || Vector2.Distance(f.Tf.position, _heroTf.position) > 4.4f) continue;
                    float elem = SkillBehaviorEngine.ElementalMultiplier(skillId, f.Def.Key);
                    int dmg = StrikeTimeline.ComputeDamage(def.EffectivePower(rank), Mathf.RoundToInt(_combat.Stats.Magic), 1.15f, f.Status.ShredTimer > 0f ? 2 : 6, element: elem);
                    var st = new StrikeTimeline(950 + slot, "hero", Vec2.Right, 0f, 0.1f, 0f, def.EffectivePower(rank), 4f) { SkillId = skillId };
                    var res = _combat.RegisterHitLanded(st, f.Status);
                    DamageFoe(f, dmg, elem > 1.1f ? "WEAK!" : elem < 0.9f ? "RESIST" : "", res.Reaction);
                }
                return;
            }

            _sfx.Play("cast");

            var aim = GetAim(Vector2.zero);
            var projSprite = skillId == "water_blade" ? _slashSprite : _circleSprite;
            var projColor = skillId switch { "acid_shot" => new Color(0.50f, 0.95f, 0.25f), "lightning_arc" => Gold, "fire_bolt" => new Color(1.0f, 0.45f, 0.18f), _ => Cyan };
            var projGo = _pool.Rent($"Proj_{skillId}", projSprite, projColor,
                _heroTf.position + new Vector3(aim.X * 0.7f, 0.45f + aim.Y * 0.6f, 0f),
                Vector3.one * (skillId == "water_blade" ? 0.95f : 0.48f), 1400);
            projGo.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.Y, aim.X) * Mathf.Rad2Deg);
            _projectiles.Add(new Projectile { Go = projGo, Velocity = new Vector2(aim.X, aim.Y) * 9.0f, SkillId = skillId, Power = def.EffectivePower(rank), Life = 1.4f });
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = _projectiles.Count - 1; i >= 0; i--)
            {
                var p = _projectiles[i];
                p.Life -= dt;
                p.Go.transform.position += (Vector3)(p.Velocity * dt);
                bool hit = false;

                if (p.FromEnemy)
                {
                    if (Vector2.Distance(p.Go.transform.position, _heroTf.position + Vector3.up * 0.35f) < 0.72f)
                    {
                        hit = true;
                        string res = _combat.ReceiveHit(p.Power, new Vec2(-p.Velocity.x, -p.Velocity.y));
                        if (!string.IsNullOrEmpty(res)) { SpawnNote(_heroTf.position + Vector3.up * 1.1f, res, res == "Parry" ? Gold : Danger); _sfx.Play(res == "Parry" ? "parry" : "hurt"); }
                    }
                }
                else
                {
                    foreach (var f in _foes)
                    {
                        if (!f.Alive || Vector2.Distance(p.Go.transform.position, f.Tf.position + Vector3.up * 0.35f) >= 0.98f) continue;
                        hit = true;
                        var strike = new StrikeTimeline(900 + i, "hero", new Vec2(p.Velocity.x, p.Velocity.y), 0f, 0.1f, 0f, p.Power, 1f) { SkillId = p.SkillId };
                        var res = _combat.RegisterHitLanded(strike, f.Status);
                        string applied = SkillBehaviorEngine.StatusAppliedBy(p.SkillId);
                        if (applied == "soaked") f.Status.SoakedTimer = 4.0f;
                        if (applied == "bound") f.Status.BoundTimer = 3.5f;
                        if (applied == "acid") SpawnDecal(f.Tf.position, new Color(0.45f, 0.88f, 0.22f, 0.38f), 1.1f);
                        if (p.SkillId == "fire_bolt" || p.SkillId == "lightning_arc") SpawnDecal(f.Tf.position, new Color(0.10f, 0.05f, 0.06f, 0.48f), 1.1f);
                        float elem = SkillBehaviorEngine.ElementalMultiplier(p.SkillId, f.Def.Key);
                        int dmg = StrikeTimeline.ComputeDamage(p.Power, Mathf.RoundToInt(_combat.Stats.Magic), 1.1f, f.Status.ShredTimer > 0f ? 2 : 6, element: elem);
                        _sfx.Play("hit");
                        string elemTag = elem > 1.1f ? "WEAK!" : elem < 0.9f ? "RESIST" : (applied == "soaked" ? "SOAKED" : applied == "bound" ? "BOUND" : "");
                        DamageFoe(f, dmg, elemTag, res.Reaction);

                        // Chain Storm Shock jagged lightning bolt to nearby living foes
                        if (res.Reaction == SynergyReaction.StormShock)
                        {
                            foreach (var other in _foes)
                            {
                                if (other == f || !other.Alive || Vector2.Distance(other.Tf.position, f.Tf.position) > 4.2f) continue;
                                other.Stagger = 1.1f;
                                SpawnLightningBolt(f.Tf.position + Vector3.up * 0.45f, other.Tf.position + Vector3.up * 0.45f, Cyan);
                                SpawnVfxRing(other.Tf.position + Vector3.up * 0.4f, Cyan, 0.25f, 1.8f, 0.30f);
                                DamageFoe(other, 14, "CHAIN", SynergyReaction.None);
                            }
                        }
                        break;
                    }
                }
                if (hit || p.Life <= 0f)
                {
                    if (i < _projectiles.Count && _projectiles[i] == p)
                    {
                        _pool.Return(p.Go);
                        _projectiles.RemoveAt(i);
                    }
                    else
                    {
                        int idx = _projectiles.IndexOf(p);
                        if (idx >= 0) { _pool.Return(p.Go); _projectiles.RemoveAt(idx); }
                    }
                }
            }
        }

        private void DamageFoe(FoeEntity f, int dmg, string tag, SynergyReaction reaction)
        {
            if (reaction != SynergyReaction.None)
            {
                _synergiesTriggered++; dmg = Mathf.RoundToInt(dmg * 1.25f);
                SpawnVfxRing(f.Tf.position + Vector3.up * 0.45f, Gold, 0.3f, 2.5f, 0.35f);
                SpawnNote(f.Tf.position + Vector3.up * 1.35f, reaction.ToString(), Gold);
                _sfx.Play("synergy"); _shake = 0.6f; ShowToast($"Synergy: {reaction}");
            }

            f.Hp = Mathf.Max(0, f.Hp - dmg); f.Flash = 0.14f;
            SpawnNote(f.Tf.position + Vector3.up * 0.9f, string.IsNullOrEmpty(tag) ? $"-{dmg}" : $"-{dmg} {tag}", Color.white);

            if (f.Hp <= 0 && f.Alive)
            {
                f.Alive = false; _killsCount++;
                if (f.Def.Key == "black_serpent") _blackSerpentDefeated = true;
                if (f.Def.Key == "ifrit") _ifritDefeated = true;
                if (f.Def.Key == "orc_disaster") _orcDefeated = true;
                var commit = PlayerProgression.CommitKill(_progression, _bag, _combat.Stats, f.Def.Tier);
                _combat.Hp = Mathf.Min(_combat.MaxHp, _combat.Hp + commit.Restore.Hp);
                _combat.Mp = Mathf.Min(_combat.MaxMp, _combat.Mp + commit.Restore.Mp);
                if (commit.LevelsGained > 0 || f.Def.Tier == "boss") CommitDiskSave();

                SpawnAbsorbOrbs(f.Tf.position + Vector3.up * 0.4f);
                _particles.EmitBurst(f.Tf.position + Vector3.up * 0.4f, VioletLight, 20, 1.8f, 4.8f, 0.48f);
                SpawnGroundLoot(f.Tf.position + Vector3.up * 0.2f, f.Def.Tier == "boss" ? 45 : 12, f.Def.Tier == "boss" ? "scale" : "crystal");
                SpawnDecal(f.Tf.position, new Color(0.55f, 0.36f, 0.96f, 0.35f), 1.3f);
                _sfx.Play(commit.LevelsGained > 0 ? "levelup" : "absorb"); _shake = 0.7f;
                SpawnNote(_heroTf.position + Vector3.up * 1.3f, $"+{commit.Restore.Hp} HP  +{commit.Restore.Mp} MP", new Color(0.57f, 1f, 0.85f));
                ShowToast(commit.LevelsGained > 0 ? $"LEVEL {_progression.Level}!   +{commit.CoinsAdded} S   {commit.LootLabel}" : $"Predator   +{commit.CoinsAdded} S   {commit.LootLabel}");
                f.Root.SetActive(false);

                if (_lockedIndex >= 0 && !_foes[_lockedIndex].Alive)
                    _lockedIndex = EncounterCatalog.CycleLockTarget(_lockedIndex, _foes.Select(x => x.Alive).ToList());

                CheckStoryGateAdvance(f.Def.Key);
            }
        }

        private void HitNearbyCrystals(Vector3 origin, float reach)
        {
            foreach (var c in _crystals)
            {
                if (!c.Alive || Vector2.Distance(c.Go.transform.position, origin) > reach) continue;
                c.Hp -= 1;
                _particles.EmitBurst(c.Go.transform.position + Vector3.up * 0.3f, Cyan, 10, 1.6f, 4.0f, 0.32f);
                _sfx.Play("hit");
                if (c.Hp <= 0)
                {
                    c.Alive = false;
                    c.Go.SetActive(false);
                    _sfx.Play("shatter");
                    _particles.EmitBurst(c.Go.transform.position + Vector3.up * 0.35f, VioletLight, 18, 2.0f, 4.8f, 0.45f);
                    SpawnGroundLoot(c.Go.transform.position + Vector3.up * 0.2f, Random.Range(7, 14), Random.value > 0.5f ? "herb" : "crystal");
                }
            }
        }

        private void SpawnGroundLoot(Vector3 origin, int coins, string itemId)
        {
            var go = _pool.Rent("GroundLoot", _diamondSprite, coins >= 20 ? Gold : Cyan, origin, Vector3.one * 0.28f, 1450);
            _loots.Add(new GroundLoot { Go = go, Vel = new Vector2(Random.Range(-1.8f, 1.8f), Random.Range(1.8f, 3.1f)), Coins = coins, ItemId = itemId });
        }

        private void UpdateGroundLoot(float dt)
        {
            for (int i = _loots.Count - 1; i >= 0; i--)
            {
                var l = _loots[i];
                l.Age += dt;
                if (l.Age < 0.36f)
                {
                    l.Vel.y -= 8.5f * dt;
                    l.Go.transform.position += (Vector3)(l.Vel * dt);
                }
                else
                {
                    float dist = Vector2.Distance(l.Go.transform.position, _heroTf.position);
                    if (dist < 3.6f)
                    {
                        float pull = Mathf.Lerp(4.2f, 10.5f, 1f - dist / 3.6f);
                        l.Go.transform.position = Vector3.MoveTowards(l.Go.transform.position, _heroTf.position + Vector3.up * 0.25f, pull * dt);
                    }
                    if (dist < 0.65f)
                    {
                        _progression.Coins = Mathf.Min(GoodsCatalog.WalletCap, _progression.Coins + l.Coins);
                        _combat.Mp = Mathf.Min(_combat.MaxMp, _combat.Mp + 6f);
                        string bagErr = GoodsCatalog.Exchange(_bag, GoodsCatalog.EmptyBag, new Dictionary<string, int> { [l.ItemId] = 1 });
                        _sfx.Play("coin");
                        SpawnNote(_heroTf.position + Vector3.up * 1.25f, $"+{l.Coins} S  {(bagErr.Length == 0 ? GoodsCatalog.Label(l.ItemId) : "")}", Gold);
                        _pool.Return(l.Go);
                        _loots.RemoveAt(i);
                    }
                }
            }
        }

        private void SpawnLightningBolt(Vector3 a, Vector3 b, Color color)
        {
            var go = new GameObject("LightningBolt");
            var lr = go.AddComponent<LineRenderer>();
            const int segs = 7;
            lr.positionCount = segs;
            lr.startWidth = 0.14f;
            lr.endWidth = 0.08f;
            lr.sortingOrder = 1650;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.startColor = Color.white;
            lr.endColor = color;
            for (int i = 0; i < segs; i++)
            {
                float t = (float)i / (segs - 1);
                Vector3 pt = Vector3.Lerp(a, b, t);
                if (i > 0 && i < segs - 1)
                    pt += new Vector3(Random.Range(-0.28f, 0.28f), Random.Range(-0.28f, 0.28f), 0f);
                lr.SetPosition(i, pt);
            }
            _bolts.Add(new LightningBolt { Line = lr, Life = 0.22f, Duration = 0.22f });
        }

        private void UpdateBolts(float dt)
        {
            for (int i = _bolts.Count - 1; i >= 0; i--)
            {
                var bolt = _bolts[i];
                bolt.Life -= dt;
                float u = Mathf.Clamp01(bolt.Life / bolt.Duration);
                bolt.Line.widthMultiplier = u;
                if (bolt.Life <= 0f)
                {
                    if (bolt.Line != null)
                    {
                        Destroy(bolt.Line.material);
                        Destroy(bolt.Line.gameObject);
                    }
                    _bolts.RemoveAt(i);
                }
            }
        }

        private void SpawnSlashArc(Vector2 dir, float scale, Color color)
        {
            var go = _pool.Rent("SlashArc", _slashSprite, color,
                _heroTf.position + new Vector3(dir.x * 0.85f, 0.45f + dir.y * 0.65f, 0f),
                Vector3.one * (scale * 0.65f), 1500);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            var sr = go.GetComponent<SpriteRenderer>();
            _vfx.Add(new VfxSprite { Go = go, Sr = sr, StartColor = color, StartScale = Vector3.one * (scale * 0.65f), EndScale = Vector3.one * (scale * 1.15f), Life = 0.16f, Duration = 0.16f });
        }

        private void SpawnVfxRing(Vector3 pos, Color color, float startScale, float endScale, float duration)
        {
            var go = _pool.Rent("RingVfx", _ringSprite, color, pos, Vector3.one * startScale, 1300);
            var sr = go.GetComponent<SpriteRenderer>();
            _vfx.Add(new VfxSprite { Go = go, Sr = sr, StartColor = color, StartScale = Vector3.one * startScale, EndScale = Vector3.one * endScale, Life = duration, Duration = duration });
        }

        private void SpawnAfterimage()
        {
            if (_heroSprite == null || _heroSprite.sprite == null) return;
            var col = _form == "slime" ? new Color(0.45f, 1f, 0.98f, 0.52f) : new Color(0.65f, 0.45f, 1f, 0.52f);
            var go = _pool.Rent("Afterimage", _heroSprite.sprite, col, _heroTf.position, _heroTf.localScale, _heroSprite.sortingOrder - 1);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.flipX = _heroSprite.flipX;
            _vfx.Add(new VfxSprite { Go = go, Sr = sr, StartColor = col, StartScale = go.transform.localScale, EndScale = go.transform.localScale, Life = 0.22f, Duration = 0.22f });
        }

        private void SpawnDecal(Vector3 pos, Color color, float scale)
        {
            var go = _pool.Rent("Decal", _circleSprite, color, new Vector3(pos.x, pos.y - 0.1f, 0.3f), new Vector3(scale, scale * 0.55f, 1f), -950);
            _decals.Add(go); if (_decals.Count > MaxDecals) { _pool.Return(_decals[0]); _decals.RemoveAt(0); }
        }

        private void SpawnAbsorbOrbs(Vector3 origin)
        {
            for (int i = 0; i < 8; i++)
            {
                var go = _pool.Rent("GluttonyOrb", _circleSprite, i < 4 ? Cyan : VioletLight, origin, Vector3.one * (0.26f - i * 0.016f), 1600);
                _orbs.Add(new AbsorbOrb { Go = go, Start = origin, T = -i * 0.04f, Duration = 0.45f });
            }
        }

        private void UpdateOrbs(float dt)
        {
            for (int i = _orbs.Count - 1; i >= 0; i--)
            {
                var o = _orbs[i]; o.T += dt; float u = Mathf.Clamp01(o.T / o.Duration);
                o.Go.transform.position = Vector3.Lerp(o.Start, _heroTf.position + Vector3.up * 0.3f, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 1.4f;
                if (u >= 1f) { _pool.Return(o.Go); _orbs.RemoveAt(i); }
            }
        }

        private void UpdateVfx(float dt)
        {
            for (int i = _vfx.Count - 1; i >= 0; i--)
            {
                var v = _vfx[i]; v.Life -= dt; float t = 1f - Mathf.Clamp01(v.Life / v.Duration);
                v.Go.transform.localScale = Vector3.Lerp(v.StartScale, v.EndScale, t);
                Color c = v.StartColor; c.a *= (1f - t); v.Sr.color = c;
                if (v.Life <= 0f) { _pool.Return(v.Go); _vfx.RemoveAt(i); }
            }
        }

        private void SpawnNote(Vector3 pos, string text, Color color)
        {
            if (!_settings.DamageNumbers && text.StartsWith("-")) return;
            _notes.Add(new FloatingNote { WorldPos = pos, Text = text, Color = color, Life = 1.0f, Duration = 1.0f });
        }

        private void UpdateNotes(float dt)
        {
            for (int i = _notes.Count - 1; i >= 0; i--)
            {
                var n = _notes[i]; n.Life -= dt; n.WorldPos += Vector3.up * 0.9f * dt;
                if (n.Life <= 0f) _notes.RemoveAt(i);
            }
        }

        private void UpdateAmbientVisuals()
        {
            if (_heroAnim != null) _heroAnim.SetColor(_combat.FlashTimer > 0f ? Color.white : _combat.Guarding ? Gold : Color.white);
            if (_heroAura != null)
            {
                float pulse = _combat.Charging ? 1.65f + Mathf.Sin(_animTime * 22f) * 0.14f : 1.05f + Mathf.Sin(_animTime * 3.5f) * 0.08f;
                _heroAura.transform.localScale = Vector3.one * pulse;
                _heroAura.color = _combat.Charging ? Gold : _combat.Guarding ? VioletLight : new Color(0.45f, 1f, 0.98f, 0.28f);
            }
            if (_shunaAnim != null && _shunaTf.gameObject.activeSelf)
                _shunaAnim.Play(Vector2.Distance(_heroTf.position, _shunaTf.position) < 2.6f ? "wave" : "idle", true);
            if (_shrineLight != null) _shrineLight.intensity = 0.68f + Mathf.Sin(_animTime * 2.8f) * 0.12f;
            if (_shrineTf != null && _shrineTf.childCount > 0) _shrineTf.GetChild(0).localPosition = new Vector3(0f, 0.64f + Mathf.Sin(_animTime * 3.1f) * 0.06f, -0.1f);
            if (_portalTf != null) _portalTf.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_animTime * 1.4f) * 14f);
            if (_sealTf != null && _sealTf.gameObject.activeSelf) _sealTf.localScale = Vector3.one * (2.05f + Mathf.Sin(_animTime * 2.4f) * 0.12f);
        }

        private Vec2 GetAim(Vector2 fallbackMove)
        {
            if (_lockedIndex >= 0 && _lockedIndex < _foes.Count && _foes[_lockedIndex].Alive)
            {
                Vector2 diff = _foes[_lockedIndex].Tf.position - _heroTf.position;
                if (diff.sqrMagnitude > 0.001f) return new Vec2(diff.x, diff.y).Normalized();
            }
            Vector2 d = fallbackMove.sqrMagnitude > 0.04f ? fallbackMove.normalized : _heroAim;
            return new Vec2(d.x, d.y).Normalized();
        }

        private void ShowToast(string msg) { _toast = msg; _toastTimer = 3.4f; }

        private void OnGUI()
        {
            float s = Mathf.Min(Screen.width / VirtualW, Screen.height / VirtualH);
            float vw = Screen.width / s;
            float vh = Screen.height / s;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));

            if (_onTitleScreen)
                DrawTitleScreen(vw, vh);
            else
            {
                if (_vignetteTex != null) GUI.DrawTexture(new Rect(0, 0, vw, vh), _vignetteTex);
                DrawHud(vw, vh);
                DrawWorldMapStrip(vw);
                DrawQuestTracker(vw);
                DrawWorldBars(s, vh);
                if (_toastTimer > 0f) DrawToast(vw);
                if (_dialogueOpen) DrawDialogueBar(vw, vh);
                if (_storySceneOpen) DrawStorySceneOverlay(vw, vh);
                if (_questOpen) DrawQuestOverlay(vw, vh);
                if (_strongholdOpen) DrawStrongholdOverlay(vw, vh);
                if (_settingsOpen) DrawSettingsOverlay(vw, vh);
                if (_shrineOpen) DrawShrineOverlay(vw, vh);
                if (_creditsOpen) DrawCreditsOverlay(vw, vh);
                if (_playerDefeated) DrawDefeatOverlay(vw, vh);
            }

            if (_fadeAlpha > 0.01f)
                DrawRect(new Rect(0, 0, vw, vh), new Color(0.03f, 0.04f, 0.06f, _fadeAlpha));

            GUI.matrix = Matrix4x4.identity;
        }

        private void DrawTitleScreen(float w, float h)
        {
            DrawRect(new Rect(0, 0, w, h), new Color(0.03f, 0.04f, 0.07f, 0.42f));
            Rect card = new Rect(w * 0.5f - 280, h * 0.5f - 140, 560, 280);
            DrawPanel(card, CardObsidian, Violet);
            DrawRect(new Rect(card.x, card.y, card.width, 4), Violet);

            DrawLabel(new Rect(card.x, card.y + 34, card.width, 20), "CHRONICLES OF JURA  ·  UNITY 6.7 URP", VioletLight, 12, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel(new Rect(card.x, card.y + 62, card.width, 52), "TEMPEST ORIGINS", Gold, 40, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel(new Rect(card.x, card.y + 116, card.width, 24), "5 Connected Zones  ·  21 Anime Portraits  ·  Gluttony ARPG", Ink, 13, FontStyle.Normal, TextAnchor.MiddleCenter);

            if (DrawClickablePill(new Rect(card.x + 120, card.y + 162, 320, 42),
                _hasExistingSave ? $"CONTINUE STORY  (Lv {_progression.Level})" : "BEGIN STORY", Gold))
            {
                _onTitleScreen = false;
                _sfx.Play("shrine");
                if (!_hasExistingSave || _storyIndex == 0)
                    OpenCurrentStoryBeat();
                else
                    ShowToast($"Great Sage   /   Resumed {StoryScript.GetBeat(_storyIndex).ChapterBanner}");
            }

            if (_hasExistingSave && DrawClickablePill(new Rect(card.x + 170, card.y + 212, 220, 26), "New Story [N]", VioletLight))
            {
                ResetNewJourney();
                CommitDiskSave();
                _onTitleScreen = false;
                OpenCurrentStoryBeat();
            }
            DrawLabel(new Rect(card.x, card.y + 244, card.width, 22), "Private fan project  ·  100% offline & free", new Color(0.6f, 0.65f, 0.78f), 10, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void DrawHud(float w, float h)
        {
            DrawPanel(new Rect(18, 16, 308, 114), CardObsidian, Violet);
            DrawLabel(new Rect(32, 24, 185, 22), $"RIMURU  ·  {_form.ToUpper()}", Gold, 13, FontStyle.Bold);
            DrawLabel(new Rect(200, 24, 112, 22), $"Lv {_progression.Level}  {_progression.Coins} S", VioletLight, 12, FontStyle.Bold, TextAnchor.MiddleRight);

            float hpFrac = _combat.MaxHp > 0 ? (float)_combat.Hp / _combat.MaxHp : 0f;
            float mpFrac = _combat.MaxMp > 0 ? _combat.Mp / _combat.MaxMp : 0f;
            float stFrac = _combat.Stats.MaxStamina > 0 ? _combat.Stamina / _combat.Stats.MaxStamina : 0f;
            DrawLagBar(new Rect(32, 52, 280, 16), hpFrac, _heroHpLag.Value, new Color(0.92f, 0.28f, 0.36f), $"HP  {_combat.Hp}/{_combat.MaxHp}");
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
                DrawLabel(new Rect(slot.x + 4, slot.y + 20, slot.width - 8, 18), def != null ? def.Name.Split(' ')[0] : "—", Ink, 11, FontStyle.Normal, TextAnchor.MiddleCenter);
                DrawLabel(new Rect(slot.x + 4, slot.y + 36, slot.width - 8, 14), cd ? $"{_skillCooldowns[i]:0.0}s" : def != null ? $"{def.EffectiveMpCost(_combat.Stats):0} MP" : "", cd ? Danger : VioletLight, 10, FontStyle.Normal, TextAnchor.MiddleCenter);
            }

            // Mouse-clickable bottom-right action toolbar
            if (DrawClickablePill(new Rect(w - 600, h - 30, 82, 24), $"Heal ({_progression.PotionCharges})", Cyan))
            {
                int b = _combat.Hp;
                string err = RestShrineService.ConsumeProvision(_progression, _bag, _combat, "charge");
                if (err.Length == 0) { CommitDiskSave(); _sfx.Play("absorb"); SpawnNote(_heroTf.position + Vector3.up * 1.1f, $"+{_combat.Hp - b} HP", new Color(0.57f, 1f, 0.85f)); }
                else ShowToast(err);
            }
            if (DrawClickablePill(new Rect(w - 512, h - 30, 108, 24), $"Stronghold {_stronghold.Built.Count}/4", Gold)) { _strongholdOpen = !_strongholdOpen; _settingsOpen = false; _shrineOpen = false; _sfx.Play("ui_click"); }
            if (DrawClickablePill(new Rect(w - 398, h - 30, 82, 24), "Quests [C]", VioletLight)) { _questOpen = !_questOpen; _settingsOpen = false; _shrineOpen = false; _sfx.Play("ui_click"); }
            if (DrawClickablePill(new Rect(w - 310, h - 30, 88, 24), "Shrine [Tab]", VioletLight)) { _shrineOpen = !_shrineOpen; _settingsOpen = false; _strongholdOpen = false; _sfx.Play("ui_click"); }
            if (DrawClickablePill(new Rect(w - 216, h - 30, 92, 24), "Settings [O]", Ink)) { _settingsOpen = !_settingsOpen; _strongholdOpen = false; _shrineOpen = false; _sfx.Play("ui_click"); }
            if (DrawClickablePill(new Rect(w - 118, h - 30, 102, 24), _settings.Muted ? "Audio: OFF" : "Audio: ON", _settings.Muted ? Danger : Cyan))
            {
                _settings.Muted = _sfx.ToggleMute();
                GameSettingsService.Save(_settingsPath, _settings);
            }

            if (hpFrac > 0f && hpFrac <= 0.30f && !_playerDefeated)
            {
                float a = 0.08f + 0.08f * Mathf.Sin(_animTime * 6.5f);
                DrawRect(new Rect(0, 0, w, 6), new Color(0.95f, 0.22f, 0.28f, a * 2.5f));
                DrawRect(new Rect(0, h - 6, w, 6), new Color(0.95f, 0.22f, 0.28f, a * 2.5f));
            }
        }

        private void DrawDefeatOverlay(float w, float h)
        {
            DrawRect(new Rect(0, 0, w, h), new Color(0.05f, 0.01f, 0.02f, 0.72f));
            Rect card = new Rect(w * 0.5f - 250, h * 0.5f - 78, 500, 156);
            DrawPanel(card, CardObsidian, Danger);
            DrawLabel(new Rect(card.x, card.y + 24, card.width, 40), "YOU FELL IN BATTLE", Danger, 24, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel(new Rect(card.x, card.y + 72, card.width, 28), "Silver, XP, and equipment are preserved.", Ink, 13, FontStyle.Normal, TextAnchor.MiddleCenter);
            DrawLabel(new Rect(card.x, card.y + 106, card.width, 28), "Press [E] or [Enter] to wake at the Rest Shrine", Gold, 13, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private bool DrawClickablePill(Rect r, string label, Color accent)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            DrawPanel(r, hover ? new Color(0.18f, 0.20f, 0.30f, 0.96f) : new Color(0.06f, 0.07f, 0.11f, 0.88f), hover ? Gold : accent);
            DrawLabel(r, label, hover ? Gold : accent, 10, FontStyle.Bold, TextAnchor.MiddleCenter);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        private void DrawSettingsOverlay(float w, float h)
        {
            DrawRect(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.04f, 0.78f));
            Rect panel = new Rect(w * 0.5f - 280, h * 0.5f - 185, 560, 370);
            DrawPanel(panel, BgObsidian, Violet);
            DrawRect(new Rect(panel.x, panel.y, 4, panel.height), Cyan);
            DrawLabel(new Rect(panel.x + 24, panel.y + 18, 360, 28), "SETTINGS", Gold, 20, FontStyle.Bold);
            if (DrawClickablePill(new Rect(panel.xMax - 96, panel.y + 18, 72, 26), "Close", VioletLight)) { _settingsOpen = false; _sfx.Play("ui_click"); }
            DrawRect(new Rect(panel.x + 20, panel.y + 54, panel.width - 40, 1), BorderSlate);

            string[] labels = { "Master Volume", "Mute Audio", "Difficulty", "Screen Shake", "Damage Numbers" };
            string[] values =
            {
                $"{Mathf.RoundToInt(_settings.MasterVolume * 100f)}%",
                _settings.Muted ? "MUTED" : "ON",
                _settings.Difficulty.ToString().ToUpperInvariant(),
                _settings.ScreenShake ? "ON" : "OFF",
                _settings.DamageNumbers ? "ON" : "OFF"
            };

            for (int i = 0; i < labels.Length; i++)
            {
                bool sel = i == _settingsCursor;
                Rect rr = new Rect(panel.x + 24, panel.y + 72 + i * 48, panel.width - 48, 38);
                DrawPanel(rr, sel ? new Color(0.14f, 0.16f, 0.25f, 1f) : CardObsidian, sel ? Gold : BorderSlate);
                DrawLabel(new Rect(rr.x + 16, rr.y, 240, rr.height), labels[i], sel ? Gold : Ink, 14, FontStyle.Bold);
                if (DrawClickablePill(new Rect(rr.xMax - 190, rr.y + 6, 36, 26), "‹", VioletLight)) { _settingsCursor = i; ApplySettingStep(i, -1); }
                DrawLabel(new Rect(rr.xMax - 150, rr.y, 102, rr.height), values[i], Cyan, 13, FontStyle.Bold, TextAnchor.MiddleCenter);
                if (DrawClickablePill(new Rect(rr.xMax - 44, rr.y + 6, 36, 26), "›", VioletLight)) { _settingsCursor = i; ApplySettingStep(i, 1); }
            }
            DrawLabel(new Rect(panel.x + 24, panel.yMax - 32, panel.width - 48, 22), "Saved automatically to tempest_settings.json   ·   [O / Esc] Close", VioletLight, 10, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void DrawWorldMapStrip(float w)
        {
            float stripW = 240f;
            float sx = w - stripW - 18f;
            float sy = 16f;
            DrawPanel(new Rect(sx, sy, stripW, 38), CardObsidian, BorderSlate);
            DrawRect(new Rect(sx + 20, sy + 18, stripW - 40, 2), BorderSlate);
            for (int i = 0; i < EncounterCatalog.Zones.Count; i++)
            {
                float nx = sx + 20 + i * ((stripW - 40) / (EncounterCatalog.Zones.Count - 1));
                bool cur = i == _zoneIdx;
                var zid = EncounterCatalog.Zones[i].Id;
                bool done = (zid == "veldora_chamber" && _veldoraPactClaimed) || (zid == "serpent_pit" && _ifritDefeated);
                Color col = cur ? Gold : done ? Cyan : VioletLight;
                DrawRect(new Rect(nx - (cur ? 6 : 4), sy + 19 - (cur ? 6 : 4), cur ? 12 : 8, cur ? 12 : 8), col);
            }
            DrawLabel(new Rect(sx, sy + 24, stripW, 14), EncounterCatalog.Zones[_zoneIdx].Title.ToUpperInvariant(), Gold, 8, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void DrawStrongholdOverlay(float w, float h)
        {
            DrawRect(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.04f, 0.78f));
            Rect panel = new Rect(w * 0.5f - 320, h * 0.5f - 185, 640, 370);
            DrawPanel(panel, BgObsidian, Violet);
            DrawRect(new Rect(panel.x, panel.y, 4, panel.height), Gold);
            DrawLabel(new Rect(panel.x + 24, panel.y + 18, 380, 28), "TEMPEST STRONGHOLD", Gold, 20, FontStyle.Bold);
            DrawLabel(new Rect(panel.xMax - 200, panel.y + 22, 176, 22), $"Silver: {_progression.Coins} S", Cyan, 13, FontStyle.Bold, TextAnchor.MiddleRight);
            DrawRect(new Rect(panel.x + 20, panel.y + 54, panel.width - 40, 1), BorderSlate);

            for (int i = 0; i < StrongholdState.Catalog.Count; i++)
            {
                var b = StrongholdState.Catalog[i];
                bool built = _stronghold.Has(b.Id);
                bool sel = i == _strongholdCursor;
                Rect rr = new Rect(panel.x + 24, panel.y + 72 + i * 62, panel.width - 48, 52);
                DrawPanel(rr, sel ? new Color(0.14f, 0.16f, 0.25f, 1f) : CardObsidian, built ? Cyan : sel ? Gold : BorderSlate);
                DrawLabel(new Rect(rr.x + 16, rr.y + 6, 360, 22), b.Name, built ? Cyan : Gold, 14, FontStyle.Bold);
                DrawLabel(new Rect(rr.x + 16, rr.y + 28, 380, 18), b.Benefit, Ink, 11);
                DrawLabel(new Rect(rr.xMax - 150, rr.y + 14, 134, 24), built ? "✓ BUILT" : $"{b.SilverCost} S", built ? Cyan : _progression.Coins >= b.SilverCost ? Gold : Danger, 13, FontStyle.Bold, TextAnchor.MiddleRight);
            }
            DrawLabel(new Rect(panel.x + 24, panel.yMax - 34, panel.width - 48, 22), "W / S: Select   ·   Enter / Space: Build   ·   G / Esc: Close", VioletLight, 11, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void DrawCreditsOverlay(float w, float h)
        {
            DrawRect(new Rect(0, 0, w, h), new Color(0.02f, 0.02f, 0.05f, 0.84f));
            Rect card = new Rect(w * 0.5f - 310, h * 0.5f - 170, 620, 340);
            DrawPanel(card, BgObsidian, Gold);
            DrawRect(new Rect(card.x, card.y, card.width, 4), Gold);
            DrawLabel(new Rect(card.x, card.y + 32, card.width, 22), "EPILOGUE  ·  BIRTH OF TEMPEST", VioletLight, 13, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel(new Rect(card.x, card.y + 62, card.width, 44), "TEMPEST ORIGINS", Gold, 34, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel(new Rect(card.x + 36, card.y + 116, card.width - 72, 62),
                "With the Orc Disaster subdued and Veldora's pact sworn, the Jura-Tempest Federation rises beneath a calm sky. All 21 bonds, stronghold upgrades, and gear carry into free roam.",
                Ink, 13, FontStyle.Normal, TextAnchor.MiddleCenter);
            DrawLabel(new Rect(card.x, card.y + 190, card.width, 26),
                $"Level {_progression.Level}  ·  {_killsCount} Defeated  ·  {_synergiesTriggered} Synergies  ·  {_stronghold.Built.Count}/4 Stronghold",
                Cyan, 12, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (DrawClickablePill(new Rect(card.x + 170, card.y + 242, 280, 42), "CONTINUE FREE ROAM", Gold))
            {
                _creditsOpen = false;
                _sfx.Play("shrine");
            }
        }

        private void DrawStorySceneOverlay(float w, float h)
        {
            var beat = StoryScript.GetBeat(_storyIndex);
            var line = beat.Lines[Mathf.Clamp(_storyLineIdx, 0, beat.Lines.Count - 1)];
            var pInfo = AnimePortraitCatalog.ResolveInfo(line.PortraitKey);
            var tex = AnimePortraitLoader.Load(line.PortraitKey);

            Rect box = new Rect(w * 0.5f - 400, h - 252, 800, 174);
            DrawPanel(box, BgObsidian, Violet);
            DrawRect(new Rect(box.x, box.y, box.width, 4), Gold);
            DrawLabel(new Rect(box.x + 18, box.y + 10, 520, 18), beat.ChapterBanner, VioletLight, 10, FontStyle.Bold);
            DrawLabel(new Rect(box.xMax - 120, box.y + 10, 102, 18), $"{_storyLineIdx + 1}/{beat.Lines.Count}", Cyan, 10, FontStyle.Bold, TextAnchor.MiddleRight);

            if (tex != null)
            {
                Rect pr = new Rect(box.x + 16, box.y + 34, 122, 122);
                DrawPanel(pr, CardObsidian, Violet);
                GUI.DrawTexture(new Rect(pr.x + 2, pr.y + 2, pr.width - 4, pr.height - 4), tex, ScaleMode.ScaleToFit);
            }

            DrawLabel(new Rect(box.x + 156, box.y + 34, 340, 24), _storyChoiceReplyActive ? "Great Sage · Outcome" : line.Speaker, Gold, 16, FontStyle.Bold);
            DrawLabel(new Rect(box.x + 156, box.y + 56, 340, 16), pInfo != null ? pInfo.Role : "", VioletLight, 11);
            DrawLabel(new Rect(box.x + 156, box.y + 76, box.width - 180, 48), _storyChoiceReplyActive ? _storyChoiceReplyText : line.Text, Ink, 14, FontStyle.Normal, TextAnchor.UpperLeft, true);

            if (!_storyChoiceReplyActive && _storyLineIdx >= beat.Lines.Count - 1 && beat.HasDecision)
            {
                if (DrawClickablePill(new Rect(box.x + 156, box.yMax - 40, 300, 28), $"[1]  {beat.Choices[0]}", Gold))
                    ChooseStoryOption(beat, 0);
                if (DrawClickablePill(new Rect(box.x + 472, box.yMax - 40, 300, 28), $"[2]  {beat.Choices[1]}", Gold))
                    ChooseStoryOption(beat, 1);
            }
            else if (DrawClickablePill(new Rect(box.xMax - 178, box.yMax - 38, 160, 26), _storyLineIdx < beat.Lines.Count - 1 ? "Next [Space/Enter] ▸" : "Continue ▸", Gold))
            {
                if (_storyChoiceReplyActive || _storyLineIdx >= beat.Lines.Count - 1) FinishCurrentStoryBeat(beat);
                else { _storyLineIdx++; _sfx.Play("ui_click"); }
            }
        }

        private void DrawQuestTracker(float w)
        {
            var beat = StoryScript.GetBeat(_storyIndex);
            Rect card = new Rect(w - 266, 62, 248, 118);
            DrawPanel(card, CardObsidian, BorderSlate);
            DrawRect(new Rect(card.x, card.y, 3, card.height), Gold);
            DrawLabel(new Rect(card.x + 12, card.y + 6, 224, 18), beat.ChapterBanner, Gold, 10, FontStyle.Bold);
            DrawLabel(new Rect(card.x + 12, card.y + 28, 224, 40),
                StoryScript.IsComplete(_storyIndex) ? "Epilogue complete — Free Roam across all 6 realms." : beat.Objective,
                Ink, 11, FontStyle.Normal, TextAnchor.UpperLeft, true);
            DrawLabel(new Rect(card.x + 12, card.y + 70, 224, 16),
                $"Story Progress: {Mathf.Min(_storyIndex, StoryScript.Beats.Count)}/{StoryScript.Beats.Count}",
                Cyan, 10, FontStyle.Bold);
            if (!StoryScript.IsComplete(_storyIndex) && DrawClickablePill(new Rect(card.x + 12, card.y + 90, 224, 22), "Open Story Scene [Y]", VioletLight))
                OpenCurrentStoryBeat();
        }

        private void DrawWorldBars(float guiScale, float vh)
        {
            var cam = Camera.main;
            if (cam == null) return;

            for (int i = 0; i < _foes.Count; i++)
            {
                var f = _foes[i];
                if (!f.Alive) continue;
                Vector3 sp = cam.WorldToScreenPoint(f.Tf.position + Vector3.up * 1.4f);
                float gx = sp.x / guiScale;
                float gy = vh - sp.y / guiScale;
                string statusTag = f.Status.SoakedTimer > 0f ? " [SOAKED]" : f.Status.AcidTimer > 0f ? " [ACID]" : f.Status.ShredTimer > 0f ? " [SHRED]" : "";
                DrawLabel(new Rect(gx - 110, gy - 30, 220, 16), f.Def.Label + statusTag, Gold, 11, FontStyle.Bold, TextAnchor.MiddleCenter);
                DrawLagBar(new Rect(gx - 56, gy - 14, 112, 10), (float)f.Hp / f.MaxHp, f.HpLag.Value, f.Telegraph > 0f ? Gold : Danger, "");
                DrawBar(new Rect(gx - 56, gy - 3, 112, 4), f.Poise.Fraction, f.Stagger > 0f ? Cyan : new Color(0.95f, 0.78f, 0.30f), "");
                if (i == _lockedIndex) DrawLabel(new Rect(gx - 42, gy - 46, 84, 16), "▼ LOCK", Cyan, 10, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            Vector3 shrineSp = cam.WorldToScreenPoint(_shrineTf.position + Vector3.up * 1.25f);
            bool nearShrine = Vector2.Distance(_heroTf.position, _shrineTf.position) < 2.4f;
            DrawLabel(new Rect(shrineSp.x / guiScale - 74, vh - shrineSp.y / guiScale - 10, 148, 20), nearShrine ? "▸ REST SHRINE [E]" : "REST SHRINE [E]", nearShrine ? Cyan : Gold, 11, FontStyle.Bold, TextAnchor.MiddleCenter);

            var z = EncounterCatalog.Zones[_zoneIdx];
            if (_shunaTf.gameObject.activeSelf && !string.IsNullOrEmpty(z.NpcKey))
            {
                Vector3 nSp = cam.WorldToScreenPoint(_shunaTf.position + Vector3.up * 1.55f);
                bool nearNpc = Vector2.Distance(_heroTf.position, _shunaTf.position) < 2.1f;
                var info = AnimePortraitCatalog.ResolveInfo(z.NpcKey);
                if (info != null) DrawLabel(new Rect(nSp.x / guiScale - 70, vh - nSp.y / guiScale - 10, 140, 18), (nearNpc ? "▸ " : "") + info.Name.ToUpperInvariant() + " [E]", nearNpc ? Cyan : VioletLight, 10, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            Vector3 pSp = cam.WorldToScreenPoint(_portalTf.position + Vector3.up * 1.25f);
            bool nearPortal = Vector2.Distance(_heroTf.position, _portalTf.position) < 2.0f;
            string nextZone = EncounterCatalog.Zones[(_zoneIdx + 1) % EncounterCatalog.Zones.Count].Title;
            DrawLabel(new Rect(pSp.x / guiScale - 96, vh - pSp.y / guiScale - 10, 192, 20), $"{(nearPortal ? "▸ " : "")}TO {nextZone.ToUpperInvariant()} [E]", nearPortal ? Gold : VioletLight, 10, FontStyle.Bold, TextAnchor.MiddleCenter);

            if (_sealTf.gameObject.activeSelf)
            {
                Vector3 sSp = cam.WorldToScreenPoint(_sealTf.position + Vector3.up * 1.25f);
                DrawLabel(new Rect(sSp.x / guiScale - 80, vh - sSp.y / guiScale - 10, 160, 20), "VELDORA'S SEAL [E]", Cyan, 11, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            if (z.Id == "tempest_square")
            {
                foreach (var b in StrongholdState.Catalog)
                {
                    if (!BuildingPlots.TryGetValue(b.Id, out var plot)) continue;
                    Vector3 bSp = cam.WorldToScreenPoint(new Vector3(plot.x, plot.y + (_stronghold.Has(b.Id) ? 1.5f : 0.0f), 0f));
                    string txt = _stronghold.Has(b.Id) ? b.Name.ToUpperInvariant() : $"{b.Name.ToUpperInvariant()} [G]";
                    DrawLabel(new Rect(bSp.x / guiScale - 95, vh - bSp.y / guiScale - 10, 190, 18), txt, _stronghold.Has(b.Id) ? Cyan : VioletLight, 10, FontStyle.Bold, TextAnchor.MiddleCenter);
                }
            }

            foreach (var n in _notes)
            {
                Vector3 sp = cam.WorldToScreenPoint(n.WorldPos);
                Color c = n.Color; c.a = Mathf.Clamp01(n.Life / n.Duration);
                DrawLabel(new Rect(sp.x / guiScale - 80, vh - sp.y / guiScale - 12, 160, 24), n.Text, c, 13, FontStyle.Bold, TextAnchor.MiddleCenter);
            }
        }

        private void DrawToast(float w)
        {
            float toastW = Mathf.Min(680f, w - 390f);
            Rect r = new Rect(354f, 18f, toastW, 32f);
            DrawPanel(r, CardObsidian, Violet);
            DrawLabel(r, _toast, Gold, 12, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void DrawDialogueBar(float w, float h)
        {
            string key = AnimePortraitCatalog.LegacyRoster[_dialogueIdx];
            var info = AnimePortraitCatalog.ResolveInfo(key);
            var tex = AnimePortraitLoader.Load(key);
            Rect box = new Rect(w * 0.5f - 360, h - 228, 720, 136);
            DrawPanel(box, CardObsidian, Violet); DrawRect(new Rect(box.x, box.y, box.width, 4), Violet);
            if (tex != null) { Rect pr = new Rect(box.x + 16, box.y + 16, 104, 104); DrawPanel(pr, BgObsidian, Violet); GUI.DrawTexture(new Rect(pr.x + 2, pr.y + 2, pr.width - 4, pr.height - 4), tex, ScaleMode.ScaleToFit); }
            DrawLabel(new Rect(box.x + 138, box.y + 18, 320, 24), info.Name, Gold, 16, FontStyle.Bold);
            DrawLabel(new Rect(box.x + 138, box.y + 42, 320, 18), info.Role, VioletLight, 12);
            DrawLabel(new Rect(box.x + 138, box.y + 68, box.width - 170, 50), info.Quote, Ink, 14, FontStyle.Normal, TextAnchor.UpperLeft, true);
            if (Mathf.Sin(_animTime * 6f) > 0f) DrawLabel(new Rect(box.xMax - 36, box.yMax - 32, 24, 24), "▸", Gold, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel(new Rect(box.xMax - 180, box.y + 16, 164, 18), "[T/Space] Next · [Esc] Close", VioletLight, 10, FontStyle.Normal, TextAnchor.MiddleRight);
        }

        private void DrawQuestOverlay(float w, float h)
        {
            DrawRect(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.04f, 0.78f));
            Rect panel = new Rect(w * 0.5f - 430, h * 0.5f - 240, 860, 480);
            DrawPanel(panel, BgObsidian, Violet); DrawRect(new Rect(panel.x, panel.y, 4, panel.height), Violet);
            DrawLabel(new Rect(panel.x + 24, panel.y + 16, 400, 30), "CHRONICLE & SIDE QUESTS", Gold, 18, FontStyle.Bold);
            DrawLabel(new Rect(panel.xMax - 240, panel.y + 20, 216, 24), $"{_completedQuests.Count}/{_worldData.Quests.Count} Completed", Cyan, 12, FontStyle.Bold, TextAnchor.MiddleRight);
            DrawRect(new Rect(panel.x + 20, panel.y + 52, panel.width - 40, 1), BorderSlate);

            var qs = _worldData.Quests;
            if (qs.Count == 0) return;
            int top = Mathf.Clamp(_questCursor - 4, 0, Mathf.Max(0, qs.Count - 11));
            for (int i = top; i < Mathf.Min(top + 11, qs.Count); i++)
            {
                var q = qs[i]; Rect rr = new Rect(panel.x + 24, panel.y + 70 + (i - top) * 32, 340, 28);
                if (i == _questCursor) { DrawRect(rr, new Color(0.14f, 0.16f, 0.25f, 1f)); DrawRect(new Rect(rr.x, rr.y, 3, rr.height), Violet); }
                DrawLabel(new Rect(rr.x + 10, rr.y, rr.width - 14, rr.height), (_completedQuests.Contains(q.Id) ? "✓ " : "○ ") + q.Title, _completedQuests.Contains(q.Id) ? Cyan : i == _questCursor ? Gold : Ink, 12);
            }

            var selQ = qs[_questCursor];
            var pInfo = AnimePortraitCatalog.ResolveInfo(selQ.Speaker);
            var tex = AnimePortraitLoader.Load(selQ.Speaker);
            Rect pr = new Rect(panel.x + 390, panel.y + 70, 118, 118);
            DrawPanel(pr, CardObsidian, Violet);
            if (tex != null) GUI.DrawTexture(new Rect(pr.x + 2, pr.y + 2, pr.width - 4, pr.height - 4), tex, ScaleMode.ScaleToFit);
            DrawLabel(new Rect(pr.xMax + 16, pr.y + 4, 310, 24), selQ.Title, Gold, 16, FontStyle.Bold);
            DrawLabel(new Rect(pr.xMax + 16, pr.y + 30, 310, 18), pInfo != null ? $"{pInfo.Name} · {pInfo.Role}" : selQ.Speaker, VioletLight, 12);
            DrawLabel(new Rect(pr.xMax + 16, pr.y + 56, 310, 20), $"Reward: {GoodsCatalog.Label(selQ.Reward)} + 35 XP + 20 S", Cyan, 12);
            DrawLabel(new Rect(panel.x + 390, pr.yMax + 18, 440, 64), selQ.Opening, Ink, 13, FontStyle.Normal, TextAnchor.UpperLeft, true);

            if (_completedQuests.Contains(selQ.Id))
                DrawLabel(new Rect(panel.x + 390, pr.yMax + 96, 440, 40), "Completed — reward added to your satchel & saved.", Cyan, 13, FontStyle.Bold);
            else
            {
                DrawPanel(new Rect(panel.x + 390, pr.yMax + 92, 440, 34), CardObsidian, Violet);
                DrawLabel(new Rect(panel.x + 404, pr.yMax + 92, 420, 34), $"[1]  {selQ.Choices[0]}", Gold, 12);
                DrawPanel(new Rect(panel.x + 390, pr.yMax + 134, 440, 34), CardObsidian, Violet);
                DrawLabel(new Rect(panel.x + 404, pr.yMax + 134, 420, 34), $"[2]  {selQ.Choices[1]}", Gold, 12);
            }
            DrawLabel(new Rect(panel.x + 24, panel.yMax - 36, panel.width - 48, 22), "W / S: Select Quest   ·   1 / 2: Choose Response   ·   C / Esc: Close", VioletLight, 11, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private void DrawShrineOverlay(float w, float h)
        {
            DrawRect(new Rect(0, 0, w, h), new Color(0.01f, 0.02f, 0.04f, 0.78f));
            Rect panel = new Rect(w * 0.5f - 430, h * 0.5f - 250, 860, 500);
            DrawPanel(panel, BgObsidian, Violet); DrawRect(new Rect(panel.x, panel.y, 4, panel.height), Violet);
            DrawLabel(new Rect(panel.x + 24, panel.y + 16, 360, 30), $"‹  {RestShrineService.PageTitles[(int)_shrinePage]}  ›", Gold, 18, FontStyle.Bold);
            DrawLabel(new Rect(panel.xMax - 340, panel.y + 20, 316, 24), $"Lv {_progression.Level}  ·  XP {_progression.Xp}/{PlayerProgression.XpToNext(_progression.Level)}  ·  {_progression.Coins} S", VioletLight, 13, FontStyle.Bold, TextAnchor.MiddleRight);
            DrawRect(new Rect(panel.x + 20, panel.y + 52, panel.width - 40, 1), BorderSlate);

            var rows = GetShrineRows();
            _shrineCursor = Mathf.Clamp(_shrineCursor, 0, Mathf.Max(0, rows.Count - 1));
            int top = Mathf.Clamp(_shrineCursor - 4, 0, Mathf.Max(0, rows.Count - 11));
            for (int i = top; i < Mathf.Min(top + 11, rows.Count); i++)
            {
                Rect rr = new Rect(panel.x + 24, panel.y + 72 + (i - top) * 32, 360, 28);
                bool sel = i == _shrineCursor;
                if (sel) { DrawRect(rr, new Color(0.14f, 0.16f, 0.25f, 1f)); DrawRect(new Rect(rr.x, rr.y, 3, rr.height), Violet); }
                DrawLabel(new Rect(rr.x + 12, rr.y, rr.width - 16, rr.height), FormatRowLabel(rows[i]), sel ? Gold : Ink, 13);
            }

            string portraitKey = _shrinePage == ShrinePage.CodexAndBonds && rows.Count > 0 ? rows[_shrineCursor]
                : _shrinePage == ShrinePage.Apothecary ? "shuna"
                : _shrinePage == ShrinePage.Blacksmith ? "kaijin"
                : _shrinePage == ShrinePage.ArcaneCharms ? "treyni"
                : _shrinePage == ShrinePage.RoadsideTrader ? "gobta"
                : _shrinePage == ShrinePage.Equipment || _shrinePage == ShrinePage.Satchel ? "rimuru_" + _form
                : "great_sage";

            var pInfo = AnimePortraitCatalog.ResolveInfo(portraitKey);
            var tex = AnimePortraitLoader.Load(portraitKey);
            Rect pr = new Rect(panel.x + 416, panel.y + 72, 128, 128);
            DrawPanel(pr, CardObsidian, Violet);
            if (tex != null) GUI.DrawTexture(new Rect(pr.x + 3, pr.y + 3, pr.width - 6, pr.height - 6), tex, ScaleMode.ScaleToFit);
            if (pInfo != null)
            {
                DrawLabel(new Rect(pr.xMax + 18, pr.y + 4, 270, 26), pInfo.Name, Gold, 16, FontStyle.Bold);
                DrawLabel(new Rect(pr.xMax + 18, pr.y + 30, 270, 20), pInfo.Role, VioletLight, 12);
                DrawLabel(new Rect(pr.xMax + 18, pr.y + 58, 270, 22), $"Attr pts: {_progression.StatPoints}   Skill pts: {_progression.SkillPoints}", Cyan, 12);
                DrawLabel(new Rect(pr.xMax + 18, pr.y + 82, 270, 22), $"Potions: {_progression.PotionCharges}/{_progression.MaxPotionCharges}", Ink, 12);

                if (_shrinePage == ShrinePage.Equipment && !string.IsNullOrEmpty(_shrineSlot) && rows.Count > 0)
                {
                    var diffs = GameSettingsService.CompareGear(_progression, _shrineSlot, rows[_shrineCursor], _form, _stronghold.ToBuffs());
                    DrawLabel(new Rect(panel.x + 416, pr.yMax + 16, 412, 20), $"STAT DIFF  (Worn: {GoodsCatalog.Label(_progression.Equipped[_shrineSlot])})", Gold, 12, FontStyle.Bold);
                    int dy = 0;
                    foreach (var dl in diffs)
                    {
                        if (dy >= 7) break;
                        DrawLabel(new Rect(panel.x + 416, pr.yMax + 40 + dy * 20, 412, 18), dl.ToString(), dl.IsImprovement ? Cyan : Danger, 12, FontStyle.Bold);
                        dy++;
                    }
                    if (dy == 0) DrawLabel(new Rect(panel.x + 416, pr.yMax + 40, 412, 18), "No stat change", VioletLight, 12);
                }
                else
                {
                    DrawLabel(new Rect(panel.x + 416, pr.yMax + 20, 412, 84), pInfo.Description, Ink, 13, FontStyle.Normal, TextAnchor.UpperLeft, true);
                    DrawLabel(new Rect(panel.x + 416, pr.yMax + 108, 412, 70), pInfo.Quote, Gold, 12, FontStyle.Italic, TextAnchor.UpperLeft, true);
                }
            }
            DrawLabel(new Rect(panel.x + 24, panel.yMax - 40, panel.width - 48, 24), "A / D or Left / Right: Pages   ·   W / S: Select   ·   Enter: Confirm   ·   Esc / Tab: Close", VioletLight, 11, FontStyle.Normal, TextAnchor.MiddleCenter);
        }

        private string FormatRowLabel(string id)
        {
            switch (_shrinePage)
            {
                case ShrinePage.Attributes: return $"{id.ToUpperInvariant()}   {_progression.Stats[id]}";
                case ShrinePage.SkillRanks: return $"{_skills.Title(id)}   {(_progression.SkillRanks.TryGetValue(id, out var r) ? r : 1)}/5";
                case ShrinePage.Travel: return EncounterCatalog.Zones[EncounterCatalog.IndexOf(id)].Title;
                case ShrinePage.Equipment:
                    if (string.IsNullOrEmpty(_shrineSlot)) return $"{id.ToUpperInvariant()}  /  {GoodsCatalog.Label(_progression.Equipped[id])}";
                    return string.IsNullOrEmpty(id) ? "Unequip" : GoodsCatalog.Label(id);
                case ShrinePage.Satchel: return id == "charge" ? $"Hipokute Charge ({_progression.PotionCharges})" : $"{GoodsCatalog.Label(id)} x{_bag[id]}";
                case ShrinePage.CodexAndBonds: var c = AnimePortraitCatalog.ResolveInfo(id); return c != null ? $"{c.Name}  —  {c.Role}" : id;
                case ShrinePage.Apothecary:
                case ShrinePage.Blacksmith:
                case ShrinePage.ArcaneCharms:
                case ShrinePage.RoadsideTrader:
                case ShrinePage.Sell: return $"{GoodsCatalog.Label(id)}   {GoodsCatalog.Price(id, _shrinePage == ShrinePage.Sell)} S";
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

        private void DrawLagBar(Rect r, float frac, float lagFrac, Color fill, string label)
        {
            DrawPanel(r, BgObsidian, BorderSlate);
            DrawRect(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(lagFrac), r.height - 2), new Color(0.96f, 0.94f, 0.88f, 0.78f));
            DrawRect(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(frac), r.height - 2), fill);
            if (!string.IsNullOrEmpty(label)) DrawLabel(r, label, Ink, 10, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void DrawBar(Rect r, float frac, Color fill, string label)
        {
            DrawPanel(r, BgObsidian, BorderSlate);
            DrawRect(new Rect(r.x + 1, r.y + 1, (r.width - 2) * Mathf.Clamp01(frac), r.height - 2), fill);
            if (!string.IsNullOrEmpty(label)) DrawLabel(r, label, Ink, 10, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private void DrawRect(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, _solidTex); GUI.color = Color.white; }

        private void DrawLabel(Rect r, string text, Color color, int size, FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            var gs = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = style, alignment = align, wordWrap = wrap };
            gs.normal.textColor = color;
            GUI.Label(r, text, gs);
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
            int w = 32, h = 40;
            var tex = new Texture2D(w, h) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, clear);

            Color stoneDark = new Color(0.14f, 0.16f, 0.23f, 1f), stoneMid = new Color(0.24f, 0.27f, 0.37f, 1f);
            Color stoneHi = new Color(0.38f, 0.42f, 0.55f, 1f), outline = new Color(0.05f, 0.06f, 0.09f, 1f);
            Color moss = new Color(0.20f, 0.52f, 0.38f, 1f), rune = new Color(0.62f, 0.42f, 1.00f, 1f);

            void Fill(int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                        if (x >= 0 && x < w && y >= 0 && y < h) tex.SetPixel(x, y, c);
            }

            Fill(2, 1, 29, 7, outline); Fill(3, 2, 28, 6, stoneDark); Fill(3, 5, 28, 6, stoneHi);
            Fill(5, 7, 26, 12, outline); Fill(6, 8, 25, 11, stoneMid); Fill(6, 10, 25, 11, stoneHi);
            Fill(9, 12, 22, 29, outline); Fill(10, 12, 21, 28, stoneDark); Fill(11, 13, 19, 27, stoneMid); Fill(11, 27, 20, 28, stoneHi);
            Fill(6, 28, 25, 34, outline); Fill(7, 29, 24, 33, stoneMid); Fill(7, 32, 24, 33, stoneHi);
            Fill(15, 15, 16, 25, rune); Fill(13, 19, 18, 20, rune); Fill(14, 24, 17, 24, new Color(0.45f, 1f, 0.98f, 1f));
            Fill(4, 6, 7, 7, moss); Fill(22, 11, 24, 12, moss); Fill(8, 33, 10, 34, moss);

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.1f), 32f);
        }

        private static Texture2D CreateVignetteTexture(int size)
        {
            var tex = new Texture2D(size, size) { wrapMode = TextureWrapMode.Clamp };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((d - 0.62f) * 0.82f);
                    tex.SetPixel(x, y, new Color(0.02f, 0.02f, 0.04f, a * 0.72f));
                }
            tex.Apply();
            return tex;
        }

        private static Sprite CreateCrystalClusterSprite()
        {
            int w = 24, h = 28;
            var tex = new Texture2D(w, h) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) tex.SetPixel(x, y, clear);

            Color outline = new Color(0.06f, 0.05f, 0.14f, 1f);
            Color deep = new Color(0.32f, 0.24f, 0.78f, 1f);
            Color bright = new Color(0.42f, 0.90f, 0.98f, 1f);
            Color glint = new Color(0.88f, 1f, 1f, 1f);

            void Shard(int cx, int baseY, int topY, int halfW, Color body)
            {
                for (int y = baseY; y <= topY; y++)
                {
                    float t = (float)(y - baseY) / Mathf.Max(1, topY - baseY);
                    int hw = Mathf.RoundToInt(halfW * (1f - t * 0.9f));
                    for (int x = cx - hw - 1; x <= cx + hw + 1; x++)
                    {
                        if (x < 0 || x >= w || y < 0 || y >= h) continue;
                        if (x == cx - hw - 1 || x == cx + hw + 1 || y == topY) tex.SetPixel(x, y, outline);
                        else tex.SetPixel(x, y, x < cx ? glint : x == cx ? bright : body);
                    }
                }
            }

            Shard(7, 2, 16, 3, deep);
            Shard(16, 2, 18, 3, deep);
            Shard(12, 2, 24, 4, bright);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.1f), 28f);
        }

        private static Sprite CreateDiamondSprite(int size)
        {
            var tex = new Texture2D(size, size) { filterMode = FilterMode.Point };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Abs(x - half) / half + Mathf.Abs(y - half) / half;
                    tex.SetPixel(x, y, d <= 0.92f ? (d < 0.42f ? Color.white : new Color(1f, 0.85f, 0.48f, 1f)) : new Color(0f, 0f, 0f, 0f));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateSlashArcSprite(int size)
        {
            var tex = new Texture2D(size, size);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    bool rightArc = nx > 0.05f && d <= 0.98f && d >= 0.62f;
                    float taper = rightArc ? Mathf.Clamp01((nx - 0.05f) * 1.6f) * (1f - Mathf.Abs(d - 0.80f) / 0.19f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(taper * 1.4f)));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
