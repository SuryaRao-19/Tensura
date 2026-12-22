using System;
using System.Linq;
using TempestOrigins.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using static TempestOrigins.Runtime.MenuCanvas;

namespace TempestOrigins.Runtime
{
    public sealed partial class MainMenu
    {
        private void Options()
        {
            Begin("Settings", Home);
            string[] titles = { "Display", "Audio", "Gameplay", "Accessibility", "Controls" };
            Action[] pages = { () => Video(), Sound, () => Gameplay(), () => Accessibility(), () => Controls() };
            for (int i = 0; i < titles.Length; i++)
                ui.Button(titles[i], 70, 230 + i*83, 710, 64, pages[i]);
            End();
        }

        private static string OnOff(bool on) => on ? "On" : "Off";

        private void SaveOption()
        {
            if (!kernel.SaveSettings()) status.text = "Could not save settings. Check available disk space.";
        }

        private void Option(int row, string name, string value, Action change, Action<int> refresh)
        {
            ui.Button(name + "      /      " + value, 70, 220 + 80*row, 746, 61, () =>
            {
                change();
                refresh(row);
                SaveOption();
            });
        }

        private void Video(int selected = 0)
        {
            Begin("Display", Options);
            var s = Settings;
            var size = GameKernel.Sizes[s.ResolutionIndex];
            string[] modes = { "Borderless", "Windowed", "Exclusive fullscreen" };
            int[] caps = { 30, 60, 120, -1 };
            void Apply(int row) { kernel.ApplyDisplay(); Video(row); }
            Option(0, "Resolution", s.ResolutionIndex == 0 ? "Desktop" : $"{size.x} x {size.y}",
                () => s.ResolutionIndex = (s.ResolutionIndex+1)%GameKernel.Sizes.Length, Apply);
            Option(1, "Window", modes[s.WindowMode], () => s.WindowMode = (s.WindowMode+1)%modes.Length, Apply);
            Option(2, "Vertical sync", OnOff(s.VerticalSync), () => s.VerticalSync = !s.VerticalSync, Apply);
            Option(3, "Frame limit", s.FrameCap == -1 ? "Unlimited" : s.FrameCap.ToString(),
                () => { s.VerticalSync = false; s.FrameCap = caps[(Array.IndexOf(caps,s.FrameCap)+1)%caps.Length]; }, Apply);
            Option(4, "World bloom", OnOff(s.Bloom), () => s.Bloom = !s.Bloom, Video);
            Text(ui.Page, "Selecting a frame limit turns off vertical sync.", 72, 636, 720, 46, 19, Muted);
            End(selected);
        }

        private void Sound()
        {
            Begin("Audio", Options);
            void Apply() { audioBus.ApplySettings(Settings); SaveOption(); }
            ui.Slider("Master", 215, Settings.MasterVolume, v => { Settings.MasterVolume = v; Apply(); });
            ui.Slider("Music", 300, Settings.MusicVolume, v => { Settings.MusicVolume = v; Apply(); });
            ui.Slider("Effects", 385, Settings.EffectsVolume, v => { Settings.EffectsVolume = v; Apply(); audioBus.Play("ui_click"); });
            ui.Slider("Voice", 470, Settings.VoiceVolume, v => { Settings.VoiceVolume = v; Apply(); audioBus.Play("voice"); });
            Option(4, "Mute", OnOff(Settings.Muted), () => Settings.Muted = !Settings.Muted,
                row => { audioBus.ApplySettings(Settings); Sound(); ui.Select(row); });
            End();
        }

        private void Gameplay(int selected = 0)
        {
            Begin("Gameplay", Options);
            var s = Settings;
            string[] assists = { "Off", "Generous +80 ms", "Auto-Block" };
            Option(0, "New game difficulty", SeasonSaves.Difficulties[(int)s.Difficulty],
                () => s.Difficulty = (GameDifficulty)(((int)s.Difficulty+1)%4), Gameplay);
            Option(1, "Auto-Parry Assist", assists[(int)s.Assist],
                () => s.Assist = (ParryAssist)(((int)s.Assist+1)%3), Gameplay);
            Option(2, "Screen shake", OnOff(s.ScreenShake), () => s.ScreenShake = !s.ScreenShake, Gameplay);
            Option(3, "Damage numbers", OnOff(s.DamageNumbers), () => s.DamageNumbers = !s.DamageNumbers, Gameplay);
            End(selected);
        }

        private void Accessibility(int selected = 0)
        {
            Begin("Accessibility", Options);
            var s = Settings;
            Option(0, "Subtitle size", s.SubtitlePercent + "%", () =>
                s.SubtitlePercent = s.SubtitlePercent >= 130 ? 80 : s.SubtitlePercent + 10, Accessibility);
            Option(1, "High contrast dialogue", OnOff(s.HighContrast), () => s.HighContrast = !s.HighContrast, Accessibility);
            Option(2, "Reduced motion", OnOff(s.ReducedMotion), () => s.ReducedMotion = !s.ReducedMotion, Accessibility);
            Option(3, "Telegraph shapes", OnOff(s.TelegraphShapes), () => s.TelegraphShapes = !s.TelegraphShapes, Accessibility);
            Text(ui.Page, "Reduced motion pauses the menu artwork and disables camera shake.", 72, 566, 738, 66, 19, Muted);
            End(selected);
        }

        private void Controls(int page = 0, int device = 0, int selected = 0)
        {
            Begin("Controls", Options);
            var input = kernel.Input;
            var actions = input.Actions.ToArray();
            const int count = 8;
            ui.Button(device == 0 ? "Keyboard" : "Gamepad", 70, 200, 310, 48, () => Controls(page, 1-device));
            ui.Button($"Page {page+1} of {(actions.Length+count-1)/count}", 392, 200, 220, 48,
                () => Controls((page+1)%((actions.Length+count-1)/count), device, 1));
            ui.Button("Reset all", 624, 200, 192, 48, () => { input.Reset(); Controls(page, device, 2); });
            int index = 0;
            foreach (var action in actions.Skip(page*count).Take(count))
            {
                int row = index++;
                string binding = action.GetBindingDisplayString(device);
                ui.Button(action.name + "     /     " + binding, 70, 266 + row*57, 746, 49, () =>
                {
                    status.text = "Press a new control. Escape cancels. Listening for 8 seconds.";
                    ui.Module.enabled = false;
                    input.Rebind(action, device, result =>
                    {
                        ignoreCancel = Time.frameCount + 1;
                        ui.Module.enabled = true;
                        Controls(page, device, row+3);
                        status.text = result;
                    });
                });
            }
            End(selected);
        }
    }
}
