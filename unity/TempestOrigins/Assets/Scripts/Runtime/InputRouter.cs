using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TempestOrigins.Runtime
{
    public sealed class InputRouter : IDisposable
    {
        private readonly InputActionMap map = new InputActionMap("Field");
        private readonly Dictionary<Key, InputAction> keys = new Dictionary<Key, InputAction>();
        private InputActionRebindingExtensions.RebindingOperation operation;
        public bool Listening => operation != null;
        public IEnumerable<InputAction> Actions => map.actions;

        public InputRouter()
        {
            Add("Up", Key.W, "dpad/up", "leftStick/up");
            Add("Left", Key.A, "dpad/left", "leftStick/left");
            Add("Down", Key.S, "dpad/down", "leftStick/down");
            Add("Right", Key.D, "dpad/right", "leftStick/right");
            Add("Light", Key.J, "buttonWest");
            Add("Heavy", Key.K, "buttonNorth");
            Add("Guard", Key.LeftShift, "leftShoulder");
            Add("Dodge", Key.Space, "buttonEast");
            Add("Interact", Key.E, "buttonSouth");
            Add("Predator", Key.P, "rightStickPress");
            Add("Skill 1", Key.Digit1, "leftTrigger");
            Add("Skill 2", Key.Digit2, "rightTrigger");
            Add("Skill 3", Key.Digit3, "rightShoulder");
            Add("Shrine", Key.Tab, "select");
            Add("Settings", Key.O, "start");
            Add("Mute", Key.M, "leftStickPress");
            map.Enable();
        }

        private static string Index(InputAction action, int device) => "Season1.Controls." + action.name + "." + device;

        private void Add(string name, Key key, string pad, string stick = null)
        {
            var action = map.AddAction(name, InputActionType.Button);
            string nameOnKeyboard = key.ToString().Replace("Digit", "").ToLowerInvariant();
            action.AddBinding("<Keyboard>/" + nameOnKeyboard);
            action.AddBinding("<Gamepad>/" + pad);
            if (stick != null) action.AddBinding("<Gamepad>/" + stick);
            for (int i = 0; i < 2; i++)
            {
                string path = PlayerPrefs.GetString(Index(action, i), "");
                if (path.Length > 0) action.ApplyBindingOverride(i, path);
            }
            keys.Add(key, action);
        }

        private bool gamepad;

        public string Label(Key key)
        {
            return keys.TryGetValue(key, out var action) ? action.GetBindingDisplayString(gamepad ? 1 : 0) : key.ToString();
        }

        public bool? Read(Key key, bool held)
        {
            if (!keys.TryGetValue(key, out var action)) return null;
            bool pressed = held ? action.IsPressed() : action.WasPressedThisFrame();
            if (pressed) gamepad = action.activeControl?.device is Gamepad;
            return pressed;
        }

        public void Rebind(InputAction action, int device, Action<string> finished)
        {
            if (Listening || action.actionMap != map || device < 0 || device > 1) return;
            string previous = action.bindings[device].overridePath;
            map.Disable();
            void Finish(string message)
            {
                operation.Dispose();
                operation = null;
                map.Enable();
                finished(message);
            }
            operation = action.PerformInteractiveRebinding(device)
                .WithControlsHavingToMatchPath(device == 0 ? "<Keyboard>" : "<Gamepad>")
                .WithCancelingThrough("<Keyboard>/escape").WithControlsExcluding("<Keyboard>/enter")
                .WithControlsExcluding("<Keyboard>/upArrow").WithControlsExcluding("<Keyboard>/downArrow")
                .WithControlsExcluding("<Keyboard>/leftArrow").WithControlsExcluding("<Keyboard>/rightArrow").WithTimeout(8f)
                .OnCancel(_ => Finish("Binding unchanged"))
                .OnComplete(_ =>
                {
                    string path = action.bindings[device].effectivePath;
                    foreach (var other in map.actions)
                        for (int i = 0; i < other.bindings.Count; i++)
                            if ((other != action || i != device) &&
                                string.Equals(other.bindings[i].effectivePath, path, StringComparison.OrdinalIgnoreCase))
                            {
                                if (previous == null) action.RemoveBindingOverride(device);
                                else action.ApplyBindingOverride(device, previous);
                                Finish("Already bound to " + other.name);
                                return;
                            }
                    PlayerPrefs.SetString(Index(action, device), path);
                    PlayerPrefs.Save();
                    Finish("Updated " + action.name);
                });
            operation.Start();
        }

        public void Reset()
        {
            foreach (var action in map.actions)
            {
                action.RemoveAllBindingOverrides();
                for (int i = 0; i < 2; i++) PlayerPrefs.DeleteKey(Index(action, i));
            }
            PlayerPrefs.Save();
        }

        public void Dispose()
        {
            operation?.Dispose();
            map.Dispose();
        }
    }
}
