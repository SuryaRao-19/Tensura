using System;
using TempestOrigins.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Bridges Unity 6 Input System + Rigidbody2D to the pure C# CombatState and PlayerProgression core.
    /// Keeps R3 strictly bound to target lock-on; LT + R3 opens the Equipment/Gear screen.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerController2D : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float baseMoveSpeed = 4.2f;

        [Header("Form")]
        [SerializeField] private string startingForm = "slime";

        public ProgressionData Progression { get; private set; }
        public CombatState Combat { get; private set; }
        public string Form { get; private set; }
        public Transform LockedTarget { get; private set; }

        public event Action<int> OnSkillSlotRequested;
        public event Action OnToggleGearRequested;
        public event Action OnToggleLockOnRequested;

        private Rigidbody2D _body;
        private Vector2 _moveInput;
        private Vector2 _aimDirection = Vector2.right;
        private bool _guardHeld;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.gravityScale = 0f;
            _body.freezeRotation = true;

            Form = startingForm;
            Progression = PlayerProgression.Initial();
            var derived = PlayerProgression.ComputeStats(Progression, Form);
            Combat = new CombatState(derived, () => UnityEngine.Random.value);
        }

        private void Update()
        {
            ReadDevices();
        }

        private void FixedUpdate()
        {
            if (Combat == null)
                return;

            float dt = Time.fixedDeltaTime;
            Combat.Step(dt, _guardHeld, fighting: true);

            var walkVec = new Vec2(_moveInput.x * baseMoveSpeed, _moveInput.y * baseMoveSpeed);
            var velocity = Combat.Motion(walkVec, dt);
            _body.linearVelocity = new Vector2(velocity.X, velocity.Y);
        }

        public void RefreshDerivedStats(bool fillPools = false, BuffSnapshot buffs = null)
        {
            Combat.Stats = PlayerProgression.ComputeStats(Progression, Form, buffs);
            if (fillPools)
            {
                Combat.Hp = Combat.MaxHp;
                Combat.Mp = Combat.MaxMp;
                Combat.Stamina = Combat.Stats.MaxStamina;
            }
            else
            {
                Combat.Hp = Mathf.Min(Combat.Hp, Combat.MaxHp);
                Combat.Mp = Mathf.Min(Combat.Mp, Combat.MaxMp);
                Combat.Stamina = Mathf.Min(Combat.Stamina, Combat.Stats.MaxStamina);
            }
        }

        public void SetForm(string form)
        {
            Form = form == "human" ? "human" : "slime";
            RefreshDerivedStats(fillPools: false);
        }

        public void SetLockedTarget(Transform target)
        {
            LockedTarget = target;
        }

        private void ReadDevices()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;

            Vector2 move = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;

                if (kb.jKey.wasPressedThisFrame)
                    Combat.Queue(new ActionCommand("light", ToCoreAim()));
                if (kb.kKey.wasPressedThisFrame)
                    Combat.Queue(new ActionCommand("heavy", ToCoreAim()));
                if (kb.kKey.wasReleasedThisFrame)
                    Combat.Held = false;
                if (kb.spaceKey.wasPressedThisFrame)
                    Combat.Queue(new ActionCommand("dodge", ToCoreAim(move)));

                if (kb.digit1Key.wasPressedThisFrame) OnSkillSlotRequested?.Invoke(0);
                if (kb.digit2Key.wasPressedThisFrame) OnSkillSlotRequested?.Invoke(1);
                if (kb.digit3Key.wasPressedThisFrame) OnSkillSlotRequested?.Invoke(2);
                if (kb.digit4Key.wasPressedThisFrame) OnSkillSlotRequested?.Invoke(3);
                if (kb.digit5Key.wasPressedThisFrame) OnSkillSlotRequested?.Invoke(4);
                if (kb.tabKey.wasPressedThisFrame) OnToggleGearRequested?.Invoke();
                if (kb.fKey.wasPressedThisFrame) OnToggleLockOnRequested?.Invoke();
            }

            bool padGuard = false;
            if (pad != null)
            {
                var stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                    move = stick;

                if (pad.buttonWest.wasPressedThisFrame)
                    Combat.Queue(new ActionCommand("light", ToCoreAim()));
                if (pad.buttonNorth.wasPressedThisFrame)
                    Combat.Queue(new ActionCommand("heavy", ToCoreAim()));
                if (pad.buttonNorth.wasReleasedThisFrame)
                    Combat.Held = false;
                if (pad.buttonSouth.wasPressedThisFrame)
                    Combat.Queue(new ActionCommand("dodge", ToCoreAim(move)));

                padGuard = pad.leftShoulder.isPressed;

                // Match verified Godot fix: R3 locks target; LT + R3 opens equipment/gear ledger.
                if (pad.rightStickButton.wasPressedThisFrame)
                {
                    if (pad.leftTrigger.ReadValue() > 0.5f)
                        OnToggleGearRequested?.Invoke();
                    else
                        OnToggleLockOnRequested?.Invoke();
                }
            }

            _moveInput = move.sqrMagnitude > 1f ? move.normalized : move;
            if (_moveInput.sqrMagnitude > 0.04f)
                _aimDirection = _moveInput.normalized;

            _guardHeld = padGuard || (kb != null && kb.leftShiftKey.isPressed);
        }

        private Vec2 ToCoreAim(Vector2 fallback = default)
        {
            if (LockedTarget != null)
            {
                Vector2 diff = (Vector2)LockedTarget.position - (Vector2)transform.position;
                if (diff.sqrMagnitude > 0.001f)
                    return new Vec2(diff.x, diff.y).Normalized();
            }
            Vector2 dir = fallback.sqrMagnitude > 0.04f ? fallback.normalized : _aimDirection;
            return new Vec2(dir.x, dir.y).Normalized();
        }
    }
}
