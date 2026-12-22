using System;
using TempestOrigins.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static TempestOrigins.Runtime.MenuCanvas;

namespace TempestOrigins.Runtime
{
    // One retained stage per world. The field controller is the only clock and
    // consumes a finished conversation before allowing the next world update.
    public sealed class DialogueStageUI
    {
        private enum Command { None, Advance, History, Auto, Hide, Older, Newer, Choice, Skip }
        private readonly DialogueSession session;
        private readonly GameSettingsData settings;
        private readonly ProceduralSfx audio;
        private readonly GameObject root;
        private readonly RectTransform panel, log, actors;
        private readonly RawImage cg;
        private readonly Image shade;
        private readonly TextMeshProUGUI header, speaker, body, page, logTitle, advance, auto, skip, logButton, hideButton, returnButton;
        private readonly Image[] choiceBoxes = new Image[4];
        private readonly TextMeshProUGUI[] labels = new TextMeshProUGUI[4];
        private readonly TextMeshProUGUI[] history = new TextMeshProUGUI[DialogueSession.PageSize];
        private readonly DialoguePortrait left, right, sage;
        private Command pending;
        private int pendingChoice;
        private bool skipOn;
        private float clock, nextBlip;
        private Color light;
        private bool prologue;
        private bool padMode;
        private int entered;

        public DialogueStageUI(Transform owner, DialogueSession playback, GameSettingsData options, ProceduralSfx sfx)
        {
            session = playback;
            settings = options;
            audio = sfx;
            root = new GameObject("Dialogue Stage");
            root.transform.SetParent(owner, false);
            var canvas = new MenuCanvas(root.transform, null, overlay: true);
            var stage = canvas.Stage;
            cg = Art(stage, null, 0, 0, 1600, 900, Color.white).GetComponent<RawImage>();
            shade = Box(stage, 0, 0, 1600, 900, Ink).GetComponent<Image>();
            Click(shade, Command.Advance);
            actors = Rect(stage, "Cast", 0, 0, 1600, 900);
            left = new DialoguePortrait(actors, -1);
            right = new DialoguePortrait(actors, 1);
            sage = new DialoguePortrait(actors, 0);

            panel = Rect(stage, "Dialogue", 0, 0, 1600, 900);
            Box(panel, 48, 38, 606, 47, Panel);
            Box(panel, 48, 38, 5, 47, Gold);
            header = Text(panel, "", 73, 39, 555, 44, 19, Gold, true);
            logButton = Button(panel, "Log  [L]", 898, 38, 147, Command.History);
            auto = Button(panel, "", 1053, 38, 147, Command.Auto);
            skip = Button(panel, "", 1208, 38, 185, Command.Skip);
            hideButton = Button(panel, "Hide  [H]", 1401, 38, 151, Command.Hide);
            Box(panel, 80, 626, 1440, 234, settings.HighContrast ? Color.black : new Color32(11, 13, 22, 248));
            Box(panel, 80, 626, 1440, 3, Purple);
            Box(panel, 80, 583, 423, 48, Panel);
            Box(panel, 80, 583, 5, 48, Purple);
            speaker = Text(panel, "", 108, 584, 381, 45, 25, Gold, true);
            body = Text(panel, "", 126, 641, 1348, 149, 30, Color.white);
            body.alignment = TextAlignmentOptions.TopLeft;
            page = Text(panel, "", 126, 797, 800, 43, 18, Muted);
            advance = Button(panel, "Continue", 1202, 795, 272, Command.Advance);

            for (int i = 0; i < labels.Length; i++)
            {
                labels[i] = Button(panel, "", 250+560*(i%2), 436+67*(i/2), 540, Command.Choice, i, 58);
                choiceBoxes[i] = labels[i].transform.parent.GetComponent<Image>();
            }

            log = Box(stage, 120, 68, 1360, 764, new Color32(11, 13, 16, 253));
            Box(log, 0, 0, 1360, 4, Gold);
            logTitle = Text(log, "", 58, 32, 815, 52, 30, Gold, true);
            for (int i = 0; i < history.Length; i++)
            {
                Box(log, 58, 98 + 139*i, 1244, 1, Border);
                history[i] = Text(log, "", 64, 101 + 139*i, 1230, 133, 23, Color.white);
            }
            Button(log, "Older", 60, 686, 192, Command.Older);
            Button(log, "Newer", 265, 686, 192, Command.Newer);
            returnButton = Button(log, "Return   [L]", 1060, 686, 238, Command.History);
            root.SetActive(false);
        }

        private void Click(Image target, Command command, int choice = 0)
        {
            target.raycastTarget = true;
            var button = target.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = command == Command.Advance ? Selectable.Transition.None : Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.highlightedColor = new Color32(214, 199, 255, 255);
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                if (session.LogOpen && command != Command.History && command != Command.Older && command != Command.Newer) return;
                pending = command;
                pendingChoice = choice;
            });
        }

        private TextMeshProUGUI Button(Transform parent, string text, int x, int y, int width, Command command,
            int choice = 0, int height = 47)
        {
            var box = Box(parent, x, y, width, height, Panel);
            Click(box.GetComponent<Image>(), command, choice);
            var label = Text(box, text, 10, 0, width-20, height, 20, Color.white, true);
            label.alignment = TextAlignmentOptions.Center;
            return label;
        }

        public static Texture2D EventArt(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            var art = Resources.Load<Texture2D>("EventCG/" + key);
            if (art == null && (key == "modern_world" || key == "veldora_chamber"))
                art = Resources.Load<Texture2D>("Environments/" + key);
            return art;
        }

        public static Rect Crop(Texture image)
        {
            float ratio = image.width * 9f / (image.height * 16f);
            float w = Mathf.Min(1, 1 / ratio), h = Mathf.Min(1, ratio);
            return new Rect((1-w)/2, (1-h)/2, w, h);
        }

        public void Open(string title, bool isPrologue, string room, bool keepCast)
        {
            root.SetActive(true);
            pending = Command.None;
            entered = Time.frameCount;
            prologue = isPrologue;
            header.text = title;
            if (!keepCast) { left.Clear(); right.Clear(); sage.Clear(); }
            string key = session.Current.cg;
            if (isPrologue && key == "" && session.Current.id != "prologue_awaken") key = "modern_world";
            cg.texture = EventArt(key);
            cg.enabled = cg.texture != null;
            if (cg.enabled) cg.uvRect = Crop(cg.texture);
            light = room == "veldora_chamber" ? new Color32(161, 132, 255, 132) : new Color32(92, 218, 255, 118);
            if (session.Current.bgm != "") audio.SetZoneMusic(session.Current.bgm);
            ShowLine();
        }

        public void Close()
        {
            root.SetActive(false);
            pending = Command.None;
            skipOn = false;
        }

        private void ShowLine()
        {
            var line = session.Line;
            if (!session.WasRead) skipOn = false;
            left.Cue(line, line.side == "left", light, clock);
            right.Cue(line, line.side == "right", light, clock);
            sage.Cue(line, line.side == "center_holo", light, clock);
            speaker.text = line.speaker;
            speaker.color = line.side == "center_holo" ? new Color32(123, 245, 255, 255) : Gold;
            body.fontSizeMax = 30 * settings.SubtitlePercent / 100f;
            body.text = line.text;
            bool dark = prologue && (session.Current.id == "prologue_awaken" ||
                (session.Current.id == "prologue_crossing" && session.Index >= 4));
            shade.color = dark ? new Color32(8, 13, 30, 249) : new Color32(12, 10, 26, 104);
            Refresh();
        }

        private void Refresh()
        {
            panel.gameObject.SetActive(!session.Hidden && !session.LogOpen);
            log.gameObject.SetActive(session.LogOpen);
            actors.gameObject.SetActive(!session.LogOpen);
            if (session.LogOpen)
            {
                returnButton.text = padMode ? "Return   [B]" : "Return   [L]";
                logTitle.text = $"Conversation log     /     {session.Page+1} of {session.Pages}";
                int end = session.History.Count - session.Page * history.Length;
                int start = Math.Max(0, end - history.Length);
                for (int i = 0; i < history.Length; i++)
                {
                    if (i+start >= end)
                    {
                        history[i].text = i == 0 ? "Completed lines will appear here." : "";
                        continue;
                    }
                    var entry = session.History[i+start];
                    history[i].text = entry.Speaker + "\n" + entry.Text;
                }
                return;
            }
            if (session.CanChoose) skipOn = false;
            logButton.text = padMode ? "Log  [View]" : "Log  [L]";
            hideButton.text = padMode ? "Hide  [Y]" : "Hide  [H]";
            auto.text = (session.Auto ? "Auto ON" : "Auto") + (padMode ? "  [X]" : "  [A]");
            skip.text = skipOn ? "Skipping read" : padMode ? "Skip read  [RT]" : "Skip read  [Ctrl]";
            page.text = $"{session.Index+1:00}    /    {session.Current.nodes.Length:00}     " +
                (session.CanChoose ? "Choose a reply" : session.WasRead ? "Read" : "");
            advance.transform.parent.gameObject.SetActive(!session.CanChoose);
            advance.text = (session.Revealed ? "Continue" : "Reveal line") + (padMode ? "    [A]" : "    [Enter]");
            for (int i = 0; i < labels.Length; i++)
            {
                bool show = session.CanChoose && i < session.Current.choices.Length;
                choiceBoxes[i].gameObject.SetActive(show);
                if (!show) continue;
                choiceBoxes[i].color = session.Selection == i ? Purple : Panel;
                labels[i].text = (session.Selection == i ? ">   " : "") + session.Current.choices[i].label;
            }
            Animate();
        }

        private void Animate()
        {
            left.Animate(clock, settings.ReducedMotion);
            right.Animate(clock, settings.ReducedMotion);
            sage.Animate(clock, settings.ReducedMotion);
            // The cursor is UTF-16, TMP counts a surrogate pair as one character.
            int count = session.Visible;
            for (int i = 0; i < session.Visible; i++)
                if (char.IsLowSurrogate(session.Line.text[i])) count--;
            body.maxVisibleCharacters = count;
        }

        public void Step(float delta)
        {
            if (entered == Time.frameCount || session.Finished) return;
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool KeyDown(Key key) => kb != null && kb[key].wasPressedThisFrame;
            bool ok = KeyDown(Key.Enter) || KeyDown(Key.Space) || KeyDown(Key.E) || pad?.buttonSouth.wasPressedThisFrame == true;
            bool cancel = KeyDown(Key.Escape) || pad?.buttonEast.wasPressedThisFrame == true;
            bool hide = KeyDown(Key.H) || pad?.buttonNorth.wasPressedThisFrame == true;
            bool backlog = KeyDown(Key.L) || pad?.selectButton.wasPressedThisFrame == true;
            bool prev = KeyDown(Key.UpArrow) || KeyDown(Key.LeftArrow) || KeyDown(Key.W)
                || pad?.dpad.up.wasPressedThisFrame == true || pad?.dpad.left.wasPressedThisFrame == true;
            bool next = KeyDown(Key.DownArrow) || KeyDown(Key.RightArrow) || KeyDown(Key.S)
                || pad?.dpad.down.wasPressedThisFrame == true || pad?.dpad.right.wasPressedThisFrame == true;
            bool row = KeyDown(Key.UpArrow) || KeyDown(Key.DownArrow) || KeyDown(Key.W) || KeyDown(Key.S)
                || pad?.dpad.up.wasPressedThisFrame == true || pad?.dpad.down.wasPressedThisFrame == true;
            if (kb?.anyKey.wasPressedThisFrame == true || pending != Command.None) padMode = false;
            else if (ok || cancel || hide || backlog || prev || next || pad?.buttonWest.wasPressedThisFrame == true
                     || pad?.rightTrigger.wasPressedThisFrame == true) padMode = true;
            var command = pending;
            pending = Command.None;
            int index = session.Index;
            int visible = session.Visible;
            bool wasRevealed = session.Revealed;
            bool skip = skipOn || kb?.ctrlKey.isPressed == true || pad?.rightTrigger.isPressed == true;
            if (session.Hidden)
            {
                if (hide || ok || cancel || command == Command.Advance) { session.ToggleHide(); Refresh(); }
                return;
            }
            if (session.LogOpen)
            {
                float wheel = Mouse.current?.scroll.ReadValue().y ?? 0;
                if (backlog || ok || cancel || command == Command.History) session.ToggleLog();
                else if (prev || wheel > 0 || command == Command.Older) session.Scroll(1);
                else if (next || wheel < 0 || command == Command.Newer) session.Scroll(-1);
                else return;
                Refresh();
                return;
            }
            clock += delta;
            if (backlog || command == Command.History) session.ToggleLog();
            else if (hide || command == Command.Hide) session.ToggleHide();
            else if (KeyDown(Key.A) || pad?.buttonWest.wasPressedThisFrame == true || command == Command.Auto)
                session.ToggleAuto();
            else if (command == Command.Skip) skipOn = !session.CanChoose && session.WasRead && !skipOn;
            else if (session.CanChoose)
            {
                skipOn = false;
                if (command == Command.Choice) session.Choose(pendingChoice);
                else if (prev || next)
                {
                    if (row) session.MoveRow(prev ? -1 : 1);
                    else session.Move(prev ? -1 : 1);
                    audio.Play("ui_click");
                }
                else if (ok) session.Choose(session.Selection);
                else { Animate(); return; }
            }
            else if (ok || command == Command.Advance) session.Advance();
            else
            {
                session.Tick(delta, skip);
                if (!skip && index == session.Index && session.Visible > visible && clock >= nextBlip)
                {
                    char c = session.Line.text[session.Visible-1];
                    if (char.IsLetterOrDigit(c))
                    {
                        audio.Blip(session.Line.voice, c);
                        nextBlip = clock + 0.074f;
                    }
                }
                if (index == session.Index && session.Revealed == wasRevealed) { Animate(); return; }
            }
            if (session.Finished) return;
            if (index != session.Index) ShowLine();
            else Refresh();
        }
    }
}
