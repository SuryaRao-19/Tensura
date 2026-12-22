using System.Collections.Generic;
using TempestOrigins.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Self-contained first playable URP 2D/HD-2D Sanctuary arena for Unity 6.7.
    /// Zero missing prefabs required: generates stone ground tiles, shrine lights,
    /// playable Rimuru (slime/human toggle), sparring Cave Beetle, poison hazard,
    /// Gluttony orb absorption, JRPG anime-portrait dialogue, and 12-page Shrine UI.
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

        private sealed class FloatingNote
        {
            public Vector3 WorldPos;
            public string Text;
            public Color Color;
            public float Life;
            public float Duration;
        }

        private ProgressionData _progression;
        private CombatState _combat;
        private Dictionary<string, int> _bag = new Dictionary<string, int>();
        private SkillCatalog _skills;
        private string _form = "slime";
        private readonly List<string> _knownSkills = new List<string>
        {
            "water_blade", "acid_shot", "body_slam", "lightning_arc", "fire_bolt"
        };

        private Transform _heroTf;
        private SpriteRenderer _heroSprite;
        private SpriteRenderer _heroAura;
        private Vector2 _heroAim = Vector2.right;
        private bool _lockedOn;

        private Transform _foeTf;
        private SpriteRenderer _foeSprite;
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

        private readonly List<Projectile> _projectiles = new List<Projectile>();
        private readonly List<AbsorbOrb> _orbs = new List<AbsorbOrb>();
        private readonly List<FloatingNote> _notes = new List<FloatingNote>();
        private readonly float[] _skillCooldowns = new float[5];

        private bool _dialogueOpen;
        private int _dialogueIdx;
        private bool _shrineOpen;
        private ShrinePage _shrinePage = ShrinePage.CodexAndBonds;
        private int _shrineCursor;
        private string _shrineSlot = string.Empty;
        private string _toast = "Great Sage   /   Move: WASD · Dodge: Space · Slash: J · Charge: K · Parry: Shift · Skills: 1-5";
        private float _toastTimer = 6.5f;
        private int _codexIdx;

        private Sprite _circleSprite;
        private Sprite _squareSprite;
        private Texture2D _solidTex;
        private float _animTime;
        private int _lastProcessedStrikeSerial = -1;
        private float _poisonHazardTick;

        private static readonly Color BgObsidian = new Color(0.043f, 0.051f, 0.063f, 1f);
        private static readonly Color CardObsidian = new Color(0.090f, 0.106f, 0.133f, 0.96f);
        private static readonly Color BorderSlate = new Color(0.188f, 0.212f, 0.239f, 1f);
        private static readonly Color Violet = new Color(0.545f, 0.361f, 0.965f, 1f);
        private static readonly Color VioletLight = new Color(0.655f, 0.545f, 0.980f, 1f);
        private static readonly Color Gold = new Color(1.000f, 0.851f, 0.573f, 1f);
        private static readonly Color Cyan = new Color(0.447f, 1.000f, 0.976f, 1f);
        private static readonly Color Danger = new Color(1.000f, 0.596f, 0.541f, 1f);
        private static readonly Color Ink = new Color(0.941f, 0.965f, 0.988f, 1f);
        private static readonly Color SlimeBlue = new Color(0.26f, 0.72f, 0.98f, 1f);
        private static readonly Color PoisonGreen = new Color(0.44f, 0.86f, 0.22f, 0.55f);

        private void Awake()
        {
            _solidTex = new Texture2D(1, 1);
            _solidTex.SetPixel(0, 0, Color.white);
            _solidTex.Apply();

            _circleSprite = CreateCircleSprite(64);
            _squareSprite = CreateSquareSprite(32);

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
            BuildShrine();
            BuildPoisonHazard();
            BuildFoe();

            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5.2f;
                cam.backgroundColor = BgObsidian;
            }
        }

        private void BuildArena()
        {
            var root = new GameObject("SanctuaryArena").transform;
            root.SetParent(transform, false);

            // Alternating obsidian stone tiles with subtle violet edge sheen
            for (int x = -8; x <= 8; x++)
            {
                for (int y = -5; y <= 5; y++)
                {
                    var go = new GameObject($"Tile_{x}_{y}");
                    go.transform.SetParent(root, false);
                    go.transform.position = new Vector3(x, y, 1f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _squareSprite;
                    bool alt = ((x + y) & 1) == 0;
                    bool border = Mathf.Abs(x) == 8 || Mathf.Abs(y) == 5;
                    sr.color = border
                        ? new Color(0.11f, 0.12f, 0.17f, 1f)
                        : alt ? new Color(0.068f, 0.078f, 0.105f, 1f) : new Color(0.056f, 0.064f, 0.088f, 1f);
                    sr.sortingOrder = -10;
                    go.transform.localScale = Vector3.one * 0.96f;
                }
            }

            // Central rune ring
            var ring = new GameObject("SanctuaryRuneRing");
            ring.transform.SetParent(root, false);
            ring.transform.position = new Vector3(0f, 0f, 0.5f);
            var rsr = ring.AddComponent<SpriteRenderer>();
            rsr.sprite = CreateRingSprite(128, 5);
            rsr.color = new Color(0.545f, 0.361f, 0.965f, 0.25f);
            rsr.sortingOrder = -8;
            ring.transform.localScale = Vector3.one * 4.5f;

            // Corner magicule lanterns with URP Light2D
            Vector3[] lanternPositions =
            {
                new Vector3(-6.2f, 3.4f, 0f),
                new Vector3(6.2f, 3.4f, 0f),
                new Vector3(-6.2f, -3.4f, 0f),
                new Vector3(6.2f, -3.4f, 0f)
            };
            for (int i = 0; i < lanternPositions.Length; i++)
            {
                var lgo = new GameObject($"MagiculeLantern_{i}");
                lgo.transform.SetParent(root, false);
                lgo.transform.position = lanternPositions[i];
                var sr = lgo.AddComponent<SpriteRenderer>();
                sr.sprite = _circleSprite;
                sr.color = i % 2 == 0 ? Cyan : VioletLight;
                sr.sortingOrder = 1;
                lgo.transform.localScale = Vector3.one * 0.36f;

                var light = lgo.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.color = i % 2 == 0 ? new Color(0.45f, 0.92f, 1.0f) : new Color(0.68f, 0.44f, 1.0f);
                light.intensity = 1.05f;
                light.pointLightOuterRadius = 4.6f;
                light.pointLightInnerRadius = 0.6f;
            }
        }

        private void BuildHero()
        {
            var go = new GameObject("Rimuru");
            go.transform.position = new Vector3(-1.4f, 0f, 0f);
            _heroTf = go.transform;

            _heroSprite = go.AddComponent<SpriteRenderer>();
            _heroSprite.sprite = _circleSprite;
            _heroSprite.color = SlimeBlue;
            _heroSprite.sortingOrder = 5;
            go.transform.localScale = new Vector3(0.86f, 0.68f, 1f);

            var auraGo = new GameObject("Aura");
            auraGo.transform.SetParent(go.transform, false);
            _heroAura = auraGo.AddComponent<SpriteRenderer>();
            _heroAura.sprite = CreateRingSprite(64, 4);
            _heroAura.color = new Color(0.45f, 1f, 0.98f, 0.35f);
            _heroAura.sortingOrder = 4;
            auraGo.transform.localScale = Vector3.one * 1.45f;

            _heroLight = go.AddComponent<Light2D>();
            _heroLight.lightType = Light2D.LightType.Point;
            _heroLight.color = new Color(0.45f, 0.85f, 1f);
            _heroLight.intensity = 0.9f;
            _heroLight.pointLightOuterRadius = 3.2f;
        }

        private void BuildShrine()
        {
            var go = new GameObject("RestShrine");
            go.transform.position = new Vector3(-4.6f, 1.6f, 0f);
            _shrineTf = go.transform;

            var baseSr = go.AddComponent<SpriteRenderer>();
            baseSr.sprite = _squareSprite;
            baseSr.color = new Color(0.22f, 0.24f, 0.32f, 1f);
            baseSr.sortingOrder = 2;
            go.transform.localScale = new Vector3(0.95f, 1.15f, 1f);

            var gem = new GameObject("ShrineCrystal");
            gem.transform.SetParent(go.transform, false);
            gem.transform.localPosition = new Vector3(0f, 0.35f, -0.1f);
            var gsr = gem.AddComponent<SpriteRenderer>();
            gsr.sprite = _circleSprite;
            gsr.color = Gold;
            gsr.sortingOrder = 3;
            gem.transform.localScale = Vector3.one * 0.42f;

            _shrineLight = go.AddComponent<Light2D>();
            _shrineLight.lightType = Light2D.LightType.Point;
            _shrineLight.color = Gold;
            _shrineLight.intensity = 1.25f;
            _shrineLight.pointLightOuterRadius = 4.2f;
        }

        private void BuildPoisonHazard()
        {
            var go = new GameObject("PoisonPool");
            go.transform.position = new Vector3(1.2f, -2.35f, 0.2f);
            _poisonTf = go.transform;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = PoisonGreen;
            sr.sortingOrder = -3;
            go.transform.localScale = new Vector3(2.2f, 1.4f, 1f);
        }

        private void BuildFoe()
        {
            var go = new GameObject("TempestBeetle");
            go.transform.position = new Vector3(3.4f, 0f, 0f);
            _foeTf = go.transform;

            _foeSprite = go.AddComponent<SpriteRenderer>();
            _foeSprite.sprite = _circleSprite;
            _foeSprite.color = new Color(0.88f, 0.32f, 0.26f, 1f);
            _foeSprite.sortingOrder = 5;
            go.transform.localScale = new Vector3(1.05f, 0.90f, 1f);

            _foeLight = go.AddComponent<Light2D>();
            _foeLight.lightType = Light2D.LightType.Point;
            _foeLight.color = new Color(1f, 0.38f, 0.24f);
            _foeLight.intensity = 0.7f;
            _foeLight.pointLightOuterRadius = 2.6f;
        }

        private void Update()
        {
            _animTime += Time.deltaTime;
            _toastTimer = Mathf.Max(0f, _toastTimer - Time.deltaTime);

            for (int i = 0; i < _skillCooldowns.Length; i++)
                _skillCooldowns[i] = Mathf.Max(0f, _skillCooldowns[i] - Time.deltaTime);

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
                {
                    _dialogueIdx = (_dialogueIdx + 1) % AnimePortraitCatalog.Roster.Count;
                }
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                    _dialogueOpen = false;
                UpdateAmbientVisuals();
                return;
            }

            StepGameplay(Time.deltaTime);
            UpdateProjectiles(Time.deltaTime);
            UpdateOrbs(Time.deltaTime);
            UpdateNotes(Time.deltaTime);
            UpdateAmbientVisuals();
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
                }
                else if (kb.eKey.wasPressedThisFrame && Vector2.Distance(_heroTf.position, _shrineTf.position) < 2.2f)
                {
                    _shrineOpen = !_shrineOpen;
                    _dialogueOpen = false;
                    _shrinePage = ShrinePage.Rest;
                    _shrineCursor = 0;
                    _shrineSlot = string.Empty;
                }
                else if (kb.escapeKey.wasPressedThisFrame && (_shrineOpen || _dialogueOpen))
                {
                    if (_shrineOpen && _shrineSlot.Length > 0)
                        _shrineSlot = string.Empty;
                    else
                    {
                        _shrineOpen = false;
                        _dialogueOpen = false;
                    }
                }
                else if (kb.tKey.wasPressedThisFrame && !_shrineOpen)
                {
                    _dialogueOpen = !_dialogueOpen;
                }
                else if (kb.qKey.wasPressedThisFrame && !_shrineOpen)
                {
                    _form = _form == "slime" ? "human" : "slime";
                    _combat.Stats = PlayerProgression.ComputeStats(_progression, _form);
                    _combat.Hp = Mathf.Min(_combat.Hp, _combat.MaxHp);
                    _combat.Mp = Mathf.Min(_combat.Mp, _combat.MaxMp);
                    _combat.Stamina = Mathf.Min(_combat.Stamina, _combat.Stats.MaxStamina);
                    ShowToast(_form == "slime"
                        ? "Slime Form   /   +20% Magic Resist · +25% Gluttony"
                        : "Human Form   /   +10% Crit · +20% Parry · +15% Katana Speed");
                }
                else if (kb.rKey.wasPressedThisFrame && !_shrineOpen)
                {
                    RespawnFoe();
                }
                else if (kb.fKey.wasPressedThisFrame && !_shrineOpen)
                {
                    _lockedOn = !_lockedOn && _foeAlive;
                    ShowToast(_lockedOn ? "Target Locked: Tempest Beetle" : "Lock-on cleared");
                }
            }

            if (pad != null && pad.rightStickButton.wasPressedThisFrame)
            {
                if (pad.leftTrigger.ReadValue() > 0.5f)
                    _shrineOpen = !_shrineOpen;
                else
                {
                    _lockedOn = !_lockedOn && _foeAlive;
                    ShowToast(_lockedOn ? "Target Locked: Tempest Beetle" : "Lock-on cleared");
                }
            }
        }

        private void HandleShrineInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
            {
                int next = ((int)_shrinePage - 1 + 12) % 12;
                _shrinePage = (ShrinePage)next;
                _shrineCursor = 0;
                _shrineSlot = string.Empty;
            }
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
            {
                int next = ((int)_shrinePage + 1) % 12;
                _shrinePage = (ShrinePage)next;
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
                case ShrinePage.Rest:
                    return new List<string> { "Rest and refill pools" };
                case ShrinePage.Attributes:
                    return new List<string> { "vitality", "strength", "agility", "magicule", "stamina" };
                case ShrinePage.SkillRanks:
                    var sk = new List<string> { "predator" };
                    sk.AddRange(_knownSkills);
                    return sk;
                case ShrinePage.Travel:
                    return new List<string>(_progression.ShrinesDiscovered);
                case ShrinePage.Equipment:
                    if (string.IsNullOrEmpty(_shrineSlot))
                        return new List<string> { "weapon", "shield", "armor", "accessory" };
                    var opts = new List<string>();
                    if (!string.IsNullOrEmpty(_progression.Equipped[_shrineSlot]))
                        opts.Add(string.Empty);
                    foreach (var kv in _bag)
                        if (PlayerProgression.Fits(_shrineSlot, kv.Key))
                            opts.Add(kv.Key);
                    return opts;
                case ShrinePage.Satchel:
                    var sat = new List<string> { "charge" };
                    foreach (var kv in _bag)
                        if (GoodsCatalog.Items[kv.Key].Category == ItemCategory.Provision ||
                            GoodsCatalog.Items[kv.Key].Category == ItemCategory.ManaBrew)
                            sat.Add(kv.Key);
                    return sat;
                case ShrinePage.Sell:
                    return new List<string>(_bag.Keys);
                case ShrinePage.CodexAndBonds:
                    return new List<string>(AnimePortraitCatalog.Roster);
                default:
                    return new List<string>(RestShrineService.GetStock(_shrinePage, "sanctuary", _progression.Level, hasSmithy: true, hasResearch: false));
            }
        }

        private void ConfirmShrineChoice(string id)
        {
            switch (_shrinePage)
            {
                case ShrinePage.Rest:
                    ShowToast(RestShrineService.RestAndRefill(_progression, "sanctuary", _combat, () => true));
                    RespawnFoe();
                    break;
                case ShrinePage.Attributes:
                case ShrinePage.SkillRanks:
                    if (PlayerProgression.Spend(_progression, id, _knownSkills))
                    {
                        _combat.Stats = PlayerProgression.ComputeStats(_progression, _form);
                        ShowToast($"Upgraded {id}");
                    }
                    else ShowToast("No points available or rank capped");
                    break;
                case ShrinePage.Equipment:
                    if (string.IsNullOrEmpty(_shrineSlot))
                    {
                        _shrineSlot = id;
                        _shrineCursor = 0;
                    }
                    else
                    {
                        string err = RestShrineService.EquipGear(_progression, _bag, _shrineSlot, id, () => true);
                        _combat.Stats = PlayerProgression.ComputeStats(_progression, _form);
                        _shrineSlot = string.Empty;
                        ShowToast(err);
                    }
                    break;
                case ShrinePage.Satchel:
                    string drinkErr = RestShrineService.ConsumeProvision(_progression, _bag, _combat, id);
                    ShowToast(string.IsNullOrEmpty(drinkErr) ? $"Used {id}" : drinkErr);
                    break;
                case ShrinePage.CodexAndBonds:
                    _codexIdx = AnimePortraitCatalog.Roster.Count > 0 ? Mathf.Max(0, IndexOfRoster(id)) : 0;
                    var info = AnimePortraitCatalog.ResolveInfo(id);
                    if (info != null) ShowToast(info.Quote);
                    break;
                case ShrinePage.Apothecary:
                case ShrinePage.Blacksmith:
                case ShrinePage.ArcaneCharms:
                case ShrinePage.RoadsideTrader:
                case ShrinePage.Sell:
                    var stock = RestShrineService.GetStock(_shrinePage, "sanctuary", _progression.Level, hasSmithy: true, hasResearch: false);
                    ShowToast(RestShrineService.BuyOrSell(_progression, _bag, stock, id, _shrinePage == ShrinePage.Sell, () => true));
                    break;
            }
        }

        private int IndexOfRoster(string key)
        {
            for (int i = 0; i < AnimePortraitCatalog.Roster.Count; i++)
                if (AnimePortraitCatalog.Roster[i] == key) return i;
            return 0;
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

                if (kb.jKey.wasPressedThisFrame) _combat.Queue(new ActionCommand("light", GetAim(move)));
                if (kb.kKey.wasPressedThisFrame) _combat.Queue(new ActionCommand("heavy", GetAim(move)));
                if (kb.kKey.wasReleasedThisFrame) _combat.Held = false;
                if (kb.spaceKey.wasPressedThisFrame) _combat.Queue(new ActionCommand("dodge", GetAim(move)));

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
                if (pad.buttonWest.wasPressedThisFrame) _combat.Queue(new ActionCommand("light", GetAim(move)));
                if (pad.buttonNorth.wasPressedThisFrame) _combat.Queue(new ActionCommand("heavy", GetAim(move)));
                if (pad.buttonNorth.wasReleasedThisFrame) _combat.Held = false;
                if (pad.buttonSouth.wasPressedThisFrame) _combat.Queue(new ActionCommand("dodge", GetAim(move)));
            }

            if (move.sqrMagnitude > 0.04f)
            {
                move.Normalize();
                _heroAim = move;
            }

            _combat.Step(dt, guardHeld, _foeAlive);
            var motion = _combat.Motion(new Vec2(move.x * 4.4f, move.y * 4.4f), dt);
            Vector3 nextPos = _heroTf.position + new Vector3(motion.X * dt, motion.Y * dt, 0f);
            nextPos.x = Mathf.Clamp(nextPos.x, -7.2f, 7.2f);
            nextPos.y = Mathf.Clamp(nextPos.y, -4.1f, 4.1f);
            _heroTf.position = nextPos;

            // Check hero melee strike hit
            var strike = _combat.CurrentStrike;
            if (strike != null && strike.Phase == StrikePhase.Active && strike.Serial != _lastProcessedStrikeSerial && _foeAlive)
            {
                Vector2 diff = _foeTf.position - _heroTf.position;
                float worldReach = strike.Reach / 20f;
                if (diff.magnitude <= worldReach + 0.65f)
                {
                    _lastProcessedStrikeSerial = strike.Serial;
                    int dmg = StrikeTimeline.ComputeDamage(
                        strike.Power,
                        Mathf.RoundToInt(_combat.Stats.Melee),
                        strike.Heavy ? 1.4f : 1.0f,
                        defense: 8,
                        crit: strike.Predator ? 1.85f : strike.Critical ? 1.5f : 1.0f);
                    var res = _combat.RegisterHitLanded(strike, _foeStatus);
                    DamageFoe(dmg, strike.Predator ? "PREDATOR!" : strike.Critical ? "CRIT" : "", res.Reaction);
                    if (res.MpRecovered > 0)
                        SpawnNote(_heroTf.position + Vector3.up * 0.6f, $"+{res.MpRecovered} MP", Cyan);
                }
            }

            // Poison puddle check — verifies poison never triggers Parry or Predator Counter
            _poisonHazardTick -= dt;
            if (_poisonHazardTick <= 0f && Vector2.Distance(_heroTf.position, _poisonTf.position) < 1.1f)
            {
                _poisonHazardTick = 0.75f;
                string outcome = _combat.ReceiveHit(4, Vec2.Right, heavy: false, status: "poison");
                if (!string.IsNullOrEmpty(outcome))
                    SpawnNote(_heroTf.position + Vector3.up * 0.7f, outcome == "-4" ? "POISON -4" : outcome, PoisonGreen);
            }

            StepFoeAI(dt);
        }

        private void StepFoeAI(float dt)
        {
            if (!_foeAlive)
                return;

            _foeFlash = Mathf.Max(0f, _foeFlash - dt);
            if (_foeStagger > 0f)
            {
                _foeStagger = Mathf.Max(0f, _foeStagger - dt);
                return;
            }

            Vector2 toHero = _heroTf.position - _foeTf.position;
            float dist = toHero.magnitude;

            if (_foeTelegraph > 0f)
            {
                _foeTelegraph -= dt;
                if (_foeTelegraph <= 0f)
                {
                    if (dist < 2.2f)
                    {
                        string res = _combat.ReceiveHit(14, new Vec2(toHero.x, toHero.y), heavy: false);
                        if (!string.IsNullOrEmpty(res))
                        {
                            Color c = res == "Parry" ? Gold : res == "Perfect dodge" ? Cyan : res == "Block" ? VioletLight : Danger;
                            SpawnNote(_heroTf.position + Vector3.up * 0.8f, res, c);
                            if (res == "Parry")
                            {
                                _foeStagger = 1.2f;
                                ShowToast("Parry! Press J or K for Predator Counter");
                            }
                        }
                    }
                    _foeAttackCooldown = 1.85f;
                }
                return;
            }

            _foeAttackCooldown -= dt;
            if (dist > 1.45f)
            {
                Vector2 dir = toHero.normalized;
                _foeTf.position += (Vector3)(dir * 1.4f * dt);
            }
            else if (_foeAttackCooldown <= 0f)
            {
                _foeTelegraph = 0.55f;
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

            var aim = GetAim(Vector2.zero);
            var projGo = new GameObject($"Proj_{skillId}");
            projGo.transform.position = _heroTf.position + new Vector3(aim.X * 0.6f, aim.Y * 0.6f, 0f);
            var sr = projGo.AddComponent<SpriteRenderer>();
            sr.sprite = _circleSprite;
            sr.color = skillId switch
            {
                "acid_shot" => new Color(0.50f, 0.95f, 0.25f),
                "lightning_arc" => Gold,
                "fire_bolt" => new Color(1.0f, 0.45f, 0.18f),
                _ => Cyan
            };
            sr.sortingOrder = 7;
            projGo.transform.localScale = Vector3.one * 0.45f;

            _projectiles.Add(new Projectile
            {
                Go = projGo,
                Velocity = new Vector2(aim.X, aim.Y) * 8.5f,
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
                if (_foeAlive && Vector2.Distance(p.Go.transform.position, _foeTf.position) < 0.85f)
                {
                    hit = true;
                    var strike = new StrikeTimeline(900 + i, "hero", new Vec2(p.Velocity.x, p.Velocity.y), 0f, 0.1f, 0f, p.Power, 1f)
                    {
                        SkillId = p.SkillId
                    };
                    var res = _combat.RegisterHitLanded(strike, _foeStatus);
                    if (p.SkillId == "water_blade") _foeStatus.SoakedTimer = 4.0f;
                    int dmg = StrikeTimeline.ComputeDamage(p.Power, Mathf.RoundToInt(_combat.Stats.Magic), 1.1f, 6);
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
            _foeHp = Mathf.Max(0, _foeHp - dmg);
            _foeFlash = 0.14f;
            if (reaction != SynergyReaction.None)
            {
                dmg = Mathf.RoundToInt(dmg * 1.25f);
                SpawnNote(_foeTf.position + Vector3.up * 1.15f, reaction.ToString(), Gold);
                ShowToast($"Synergy: {reaction}");
            }
            string label = string.IsNullOrEmpty(tag) ? $"-{dmg}" : $"-{dmg} {tag}";
            SpawnNote(_foeTf.position + Vector3.up * 0.7f, label, Color.white);

            if (_foeHp <= 0 && _foeAlive)
            {
                _foeAlive = false;
                _lockedOn = false;
                var commit = PlayerProgression.CommitKill(_progression, _bag, _combat.Stats, "normal");
                _combat.Hp = Mathf.Min(_combat.MaxHp, _combat.Hp + commit.Restore.Hp);
                _combat.Mp = Mathf.Min(_combat.MaxMp, _combat.Mp + commit.Restore.Mp);
                SpawnAbsorbOrbs(_foeTf.position);
                SpawnNote(_heroTf.position + Vector3.up * 1.0f, $"+{commit.Restore.Hp} HP  +{commit.Restore.Mp} MP", new Color(0.57f, 1f, 0.85f));
                ShowToast(commit.LevelsGained > 0
                    ? $"LEVEL {_progression.Level}!   +25 XP   +{commit.CoinsAdded} S   {commit.LootLabel}"
                    : $"Predator   +25 XP   +{commit.CoinsAdded} S   {commit.LootLabel}   (R: Respawn)");
                _foeTf.gameObject.SetActive(false);
            }
        }

        private void RespawnFoe()
        {
            _foeHp = _foeMaxHp;
            _foeAlive = true;
            _foeTelegraph = 0f;
            _foeStagger = 0f;
            _foeAttackCooldown = 1.6f;
            _foeStatus = new EnemyStatusSnapshot();
            _foeTf.position = new Vector3(3.4f, 0f, 0f);
            _foeTf.gameObject.SetActive(true);
            ShowToast("Tempest Beetle spawned");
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
                sr.sortingOrder = 8;
                go.transform.localScale = Vector3.one * (0.24f - i * 0.016f);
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
                Vector3 arc = Vector3.up * Mathf.Sin(u * Mathf.PI) * 1.3f;
                o.Go.transform.position = Vector3.Lerp(o.Start, _heroTf.position, u) + arc;
                if (u >= 1f)
                {
                    Destroy(o.Go);
                    _orbs.RemoveAt(i);
                }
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
            float bob = Mathf.Sin(_animTime * 4.5f) * 0.05f;
            if (_form == "slime")
            {
                _heroSprite.color = _combat.FlashTimer > 0f ? Color.white : _combat.Guarding ? Gold : SlimeBlue;
                _heroTf.localScale = new Vector3(0.86f - bob, 0.68f + bob, 1f);
            }
            else
            {
                _heroSprite.color = _combat.FlashTimer > 0f ? Color.white : _combat.Guarding ? Gold : VioletLight;
                _heroTf.localScale = new Vector3(0.62f, 1.08f + bob * 0.6f, 1f);
            }

            if (_heroAura != null)
            {
                float pulse = _combat.Charging ? 1.75f + Mathf.Sin(_animTime * 22f) * 0.15f : 1.4f + Mathf.Sin(_animTime * 3.5f) * 0.1f;
                _heroAura.transform.localScale = Vector3.one * pulse;
                _heroAura.color = _combat.Charging ? Gold : _combat.Guarding ? VioletLight : new Color(0.45f, 1f, 0.98f, 0.35f);
            }

            if (_foeAlive)
            {
                _foeSprite.color = _foeFlash > 0f ? Color.white
                    : _foeTelegraph > 0f ? Gold
                    : _foeStagger > 0f ? VioletLight
                    : new Color(0.88f, 0.32f, 0.26f, 1f);
            }

            if (_shrineLight != null)
                _shrineLight.intensity = 1.15f + Mathf.Sin(_animTime * 2.8f) * 0.15f;
        }

        private Vec2 GetAim(Vector2 fallbackMove)
        {
            if (_lockedOn && _foeAlive)
            {
                Vector2 diff = _foeTf.position - _heroTf.position;
                if (diff.sqrMagnitude > 0.001f)
                    return new Vec2(diff.x, diff.y).Normalized();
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
            float w = Screen.width;
            float h = Screen.height;

            DrawHud(w, h);
            DrawWorldBars();
            if (_toastTimer > 0f)
                DrawToast(w, h);
            if (_dialogueOpen)
                DrawDialogueBar(w, h);
            if (_shrineOpen)
                DrawShrineOverlay(w, h);
        }

        private void DrawHud(float w, float h)
        {
            // Top-left obsidian status card
            DrawPanel(new Rect(18, 16, 300, 114), CardObsidian, Violet);
            DrawLabel(new Rect(32, 24, 180, 22), $"RIMURU  ·  {_form.ToUpper()}", Gold, 13, FontStyle.Bold);
            DrawLabel(new Rect(200, 24, 108, 22), $"Lv {_progression.Level}  {_progression.Coins} S", VioletLight, 12, FontStyle.Bold, TextAnchor.MiddleRight);

            float hpFrac = _combat.MaxHp > 0 ? (float)_combat.Hp / _combat.MaxHp : 0f;
            float mpFrac = _combat.MaxMp > 0 ? _combat.Mp / _combat.MaxMp : 0f;
            float stFrac = _combat.Stats.MaxStamina > 0 ? _combat.Stamina / _combat.Stats.MaxStamina : 0f;

            DrawBar(new Rect(32, 52, 272, 16), hpFrac, new Color(0.92f, 0.28f, 0.36f), $"HP  {_combat.Hp}/{_combat.MaxHp}");
            DrawBar(new Rect(32, 74, 272, 16), mpFrac, new Color(0.24f, 0.68f, 0.98f), $"MP  {Mathf.FloorToInt(_combat.Mp)}/{Mathf.RoundToInt(_combat.MaxMp)}");
            Color stColor = stFrac < 0.25f ? Color.Lerp(Gold, Danger, 0.5f + 0.5f * Mathf.Sin(_animTime * 10f)) : new Color(0.32f, 0.90f, 0.62f);
            DrawBar(new Rect(32, 96, 272, 16), stFrac, stColor, $"STA  {Mathf.FloorToInt(_combat.Stamina)}/{Mathf.RoundToInt(_combat.Stats.MaxStamina)}");

            if (_combat.ComboHits > 1)
            {
                DrawPanel(new Rect(332, 16, 118, 42), CardObsidian, Gold);
                DrawLabel(new Rect(332, 20, 118, 34), $"{_combat.ComboHits} HIT", Gold, 16, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            // Bottom-center 5-slot skill hotbar
            float barW = 5 * 74 + 4 * 8;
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

            // Compact bottom-right key legend
            DrawLabel(new Rect(w - 370, h - 24, 356, 20), "Tab: Shrine/Codex  ·  T: Story  ·  Q: Form  ·  E: Rest  ·  F: Lock  ·  R: Respawn", VioletLight, 10, FontStyle.Normal, TextAnchor.MiddleRight);
        }

        private void DrawWorldBars()
        {
            var cam = Camera.main;
            if (cam == null) return;

            if (_foeAlive)
            {
                Vector3 sp = cam.WorldToScreenPoint(_foeTf.position + Vector3.up * 0.85f);
                Rect r = new Rect(sp.x - 42, Screen.height - sp.y - 10, 84, 10);
                DrawBar(r, (float)_foeHp / _foeMaxHp, _foeTelegraph > 0f ? Gold : Danger, "");
                if (_lockedOn)
                    DrawLabel(new Rect(sp.x - 42, Screen.height - sp.y - 26, 84, 16), "▼ LOCK", Gold, 10, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            Vector3 shrineSp = cam.WorldToScreenPoint(_shrineTf.position + Vector3.up * 1.15f);
            DrawLabel(new Rect(shrineSp.x - 70, Screen.height - shrineSp.y - 10, 140, 20), "REST SHRINE [E]", Gold, 11, FontStyle.Bold, TextAnchor.MiddleCenter);

            foreach (var n in _notes)
            {
                Vector3 sp = cam.WorldToScreenPoint(n.WorldPos);
                Color c = n.Color;
                c.a = Mathf.Clamp01(n.Life / n.Duration);
                DrawLabel(new Rect(sp.x - 65, Screen.height - sp.y - 12, 130, 24), n.Text, c, 13, FontStyle.Bold, TextAnchor.MiddleCenter);
            }
        }

        private void DrawToast(float w, float h)
        {
            Rect r = new Rect(w * 0.5f - 290, 18, 580, 32);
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
            DrawLabel(new Rect(box.x + 138, box.y + 42, 320, 18), info.Role, VioletLight, 12, FontStyle.Normal);
            DrawLabel(new Rect(box.x + 138, box.y + 68, box.width - 170, 50), info.Quote, Ink, 14, FontStyle.Normal, TextAnchor.UpperLeft, true);

            if (Mathf.Sin(_animTime * 6f) > 0f)
                DrawLabel(new Rect(box.xMax - 36, box.yMax - 32, 24, 24), "▸", Gold, 18, FontStyle.Bold, TextAnchor.MiddleCenter);
            DrawLabel(new Rect(box.xMax - 180, box.y + 16, 164, 18), $"[T/Space] Next · [Esc] Close", VioletLight, 10, FontStyle.Normal, TextAnchor.MiddleRight);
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

            // Right detail + painted anime bust portrait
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
            var gs = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = style,
                alignment = align,
                wordWrap = wrap
            };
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
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - d) * 8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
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
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = (d <= 1f && d >= inner) ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
