using System;
using System.Linq;
using TempestOrigins.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static TempestOrigins.Runtime.MenuCanvas;

namespace TempestOrigins.Runtime
{
    public sealed partial class MainMenu : MonoBehaviour
    {
        private GameKernel kernel;
        private SeasonMenu model;
        private MenuCanvas ui;
        private MenuBackdrop background;
        private ProceduralSfx audioBus;
        private Action back;
        private TextMeshProUGUI status;
        private GameSettingsData Settings => kernel.Settings;
        private int difficulty;
        private int ignoreCancel;
        private string Difficulty => SeasonSaves.Difficulties[difficulty];

        private void Start()
        {
            kernel = GameKernel.Instance;
            if (kernel == null) { SceneManager.LoadScene("Boot"); return; }
            model = new SeasonMenu(kernel.Saves);
            var cam = new GameObject("Menu camera", typeof(Camera), typeof(AudioListener));
            cam.transform.SetParent(transform, false);
            cam.GetComponent<Camera>().cullingMask = 0;
            audioBus = gameObject.AddComponent<ProceduralSfx>();
            audioBus.ApplySettings(Settings);
            audioBus.SetZoneMusic(model.Highest >= 2 ? "tempest_square" : "cave");
            ui = new MenuCanvas(transform, () => audioBus.Play("ui_click"));
            background = new MenuBackdrop(ui.Stage, model.Portrait, model.Highest);
            Home();
            status.text = kernel.Notice;
        }

        private void Update()
        {
            if (ui == null || kernel.Transition.Busy || kernel.Input.Listening) return;
            Vector2 aim = Gamepad.current?.leftStick.ReadValue() ?? Vector2.zero;
            if (Mouse.current != null && aim.sqrMagnitude < 0.01f)
            {
                var point = Mouse.current.position.ReadValue();
                aim = new Vector2(point.x / Mathf.Max(Screen.width, 1), point.y / Mathf.Max(Screen.height, 1)) * 2 - Vector2.one;
            }
            background.Update(Time.unscaledDeltaTime, Vector2.ClampMagnitude(aim, 1), Settings.ReducedMotion);
            if (ui.Events.currentSelectedGameObject == null && ui.Events.firstSelectedGameObject != null)
                ui.Events.SetSelectedGameObject(ui.Events.firstSelectedGameObject);
            if (Time.frameCount > ignoreCancel && (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.buttonEast.wasPressedThisFrame == true)) back?.Invoke();
        }

        private void Begin(string heading, Action previous, int width = 900)
        {
            back = previous;
            ui.Clear();
            var page = ui.Page;
            Box(page, 0, 0, width, 900, Settings.HighContrast ? Color.black : new Color32(11,13,16,242));
            Box(page, width - 2, 0, 2, 900, Border);
            Box(page, 68, 65, 32, 4, Gold);
            Text(page, "L U C I D F O R G E     /     S E A S O N    0 1", 115, 46, 490, 40, 17, Gold, true);
            Text(page, heading, 67, 94, width - 105, 79, 50, Color.white, true);
            Box(page, 70, 178, width - 140, 1, Border);
            status = Text(page, "", 70, 816, width - 115, 58, 18, Gold);
        }

        private void End(int focus = 0)
        {
            if (back != null) ui.Button("Back", 70, 750, 230, 50, back);
            ui.Select(focus);
        }

        private void Home()
        {
            Begin("TEMPEST ORIGINS", null, 640);
            difficulty = (int)Settings.Difficulty;
            var last = model.Latest;
            ui.Button("Continue", 70, 213, 494, 62, last == null ? null : () => Open(last), last != null);
            Text(ui.Page, last == null ? "Begin a new journey" : SeasonMenu.Describe(last), 79, 277, 475, 40, 17, Gold);
            string[] titles = { "New Game", "Load Game", "Chapter Select", "Boss Trials (JRPG)", "Codex & Gallery", "Settings", "Credits", "Quit" };
            Action[] pages = { () => Slots(true), () => Slots(false), Chapters, BossTrials, Codex, Options, Credits, Quit };
            for (int i = 0; i < titles.Length; i++)
                ui.Button(titles[i], 70, 326 + i * 58, 494, 48, pages[i], i == 0 && last == null);
            Text(ui.Page, "T E M P E S T    /    " + (model.Portrait == "rimuru_human" ? "HUMAN" : "SLIME"),
                992, 804, 420, 32, 18, Gold, true);
            End();
        }

        private void Open(SeasonStore.Slot slot)
        {
            if (slot.Restored)
            {
                Begin("Recover checkpoint", () => Slots(false));
                Text(ui.Page, "The main file could not be read. Load the verified backup?\n" + SeasonMenu.Describe(slot),
                    70, 240, 740, 110, 23, Gold);
                ui.Button("Load backup", 70, 396, 470, 60, () => status.text = kernel.Play(slot.Data));
                End(1);
                return;
            }
            status.text = kernel.Play(slot.Data);
        }

        private void Slots(bool create, int selected = 0)
        {
            Begin(create ? "New Game" : "Load Game", Home);
            if (create)
                ui.Button("Difficulty     /     " + Difficulty, 70, 210, 485, 52,
                    () => { difficulty = (difficulty+1) % 4; Slots(true); });
            foreach (var slot in model.Slots)
            {
                int top = 284 + (slot.Id - 1) * 141;
                string desc = SeasonMenu.Describe(slot);
                bool playable = SeasonMenu.Playable(slot.Data);
                if (slot.Data != null && !playable) desc += "   /   World pending";
                Action invoke = create ? () => NewGame(slot) : playable ? () => Open(slot) : null;
                ui.Button($"Slot 0{slot.Id}      {desc}", 70, top, 754, 72, invoke);
                if (slot.Data != null)
                    Text(ui.Page, slot.Data.ZoneId.Replace('_', ' ') + "   /   " + slot.Data.SavedAtUtc.Split('T')[0]
                        + "   /   " + slot.Data.CollectedEchoes.Count + " echoes", 92, top + 76, 710, 36, 18, Muted);
            }
            End(selected);
        }

        private void NewGame(SeasonStore.Slot slot)
        {
            void StartSlot() => status.text = kernel.Play(SeasonSaves.New(slot.Id, Difficulty), create: true);
            if (!slot.Exists) { StartSlot(); return; }
            Begin("Replace slot 0" + slot.Id + "?", () => Slots(true, slot.Id));
            Text(ui.Page, SeasonMenu.Describe(slot) + "\nStart over on " + Difficulty + "? Current progress will be replaced.",
                70, 240, 745, 106, 23, Gold);
            ui.Button("Replace and begin", 70, 390, 490, 62, StartSlot);
            End(1);
        }

        private void Chapters()
        {
            Begin("Chapter Select  ·  Season 1 (Ep 1–24)", Home, 1110);
            Text(ui.Page, "Acts 00–01: Full HD-2D Cave Exploration   •   Acts 02–11: Full Story + JRPG Boss Arcs.", 70, 190, 960, 54, 20, Muted);
            for (int i = 0; i < SeasonMenu.Titles.Length; i++)
            {
                int act = i;
                string tag = act <= 7 ? "   /   Explore" : "   /   Story + Boss";
                Action invoke = act <= 1
                    ? () => status.text = kernel.Play(model.Replay(act, Difficulty), replay: true)
                    : act == 2
                        ? () => { if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter2"); else SceneManager.LoadScene("Chapter2"); }
                        : act == 3
                            ? () => { if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter3"); else SceneManager.LoadScene("Chapter3"); }
                            : act == 4
                                ? () => { if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter4"); else SceneManager.LoadScene("Chapter4"); }
                                : act == 5
                                    ? () => { if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter5"); else SceneManager.LoadScene("Chapter5"); }
                                    : act == 6
                                        ? () => { if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter6"); else SceneManager.LoadScene("Chapter6"); }
                                        : act == 7
                                            ? () => { if (GameKernel.Instance != null) GameKernel.Instance.Transition.Go("Chapter7"); else SceneManager.LoadScene("Chapter7"); }
                                            : () => ActLaunchContext.Launch(act);
                ui.Button($"{act:00}    {SeasonMenu.Titles[i]}{tag}", 70 + 490*(i/6), 266 + 73*(i%6), 468, 62, invoke, primary: act == 0 || act == 7 || act == 11);
            }
            End();
        }

        private void BossTrials()
        {
            Begin("Boss Trials  ·  JRPG Mode", Home, 1140);
            Text(ui.Page, "Side-view HD-2D Boss Battles with Break Shields, Timed Hits, and Active Parry / Dodge rings.",
                70, 190, 980, 44, 19, Muted);
            var bosses = new (string Id, string Title, string Hint)[]
            {
                ("black_serpent", "Black Serpent", "Act 01 • 4 Shields • Venom"),
                ("direwolf_alpha", "Direwolf Alpha", "Act 02 • 4 Shields • Gale"),
                ("armorsaurus", "Armorsaurus", "Act 03 • 6 Shields • Armor"),
                ("ifrit", "Ifrit — Flame Spirit", "Act 04 • 6 Shields • 3 Phases"),
                ("ogre_vanguard", "Ogre Vanguard", "Act 05 • 6 Shields • Tag Duel"),
                ("gabiru", "Gabiru", "Act 06 • 4 Shields • Parry"),
                ("orc_disaster", "Orc Disaster (Geld)", "Act 07 • 8 Shields • Gluttony"),
                ("gazel", "King Gazel Dwargo", "Act 08 • 5 Shields • 4-Beat Duel"),
                ("milim", "Milim Nava", "Act 09 • Honey Gambit!"),
                ("charybdis", "Charybdis", "Act 10 • 9 Shields • Sky Calamity"),
                ("elemental_colossus", "Elemental Colossus", "Act 11 • 8 Shields • Spirit Trial")
            };
            for (int i = 0; i < bosses.Length; i++)
            {
                var b = bosses[i];
                int col = i / 6;
                int row = i % 6;
                int x = 70 + col * 500;
                int y = 250 + row * 80;
                ui.Button(b.Title, x, y, 470, 46, () => BossLaunchContext.Launch(b.Id, "MainMenu", true), primary: b.Id == "ifrit" || b.Id == "charybdis");
                Text(ui.Page, b.Hint, x + 18, y + 48, 440, 24, 14, Gold);
            }
            End();
        }

        private void Codex()
        {
            Begin("Codex & Gallery", Home);
            ui.Button("Portraits", 70, 235, 686, 64, () => Browse("Portraits", model.Portraits, 0));
            ui.Button("Event art", 70, 316, 686, 64, () => Browse("Event art", model.Art, 0));
            ui.Button("Lore & memories", 70, 397, 686, 64, () => Browse("Lore", model.Memories, 0));
            ui.Button("Boss weaknesses", 70, 478, 686, 64, () => Browse("Boss weaknesses", model.Weaknesses, 0));
            End();
        }

        private void Browse(string category, string[] entries, int index, int selected = 0, int pose = 0)
        {
            Begin(category, Codex, 1180);
            if (entries.Length == 0)
            {
                Text(ui.Page, "No discoveries yet. Explore the world to fill this page.", 72, 255, 890, 70, 24, Muted);
                End();
                return;
            }
            string key = entries[index];
            var info = category == "Portraits" ? AnimePortraitCatalog.ResolveInfo(key) : null;
            var poses = AnimePortraitCatalog.ExpressionsFor(info?.Key);
            string badge = "";
            Texture art = info != null ? AnimePortraitLoader.LoadExpression(key, poses[pose], out badge) : null;
            if (category == "Event art" && key.All(c => char.IsLetterOrDigit(c) || c == '_'))
                art = DialogueStageUI.EventArt(key);
            string title = info?.Name ?? key.Replace('_', ' ');
            string detail = info == null ? "" : info.Role + "\n\n" + info.Description;
            if (category == "Lore" && Chapter1Data.PrologueMemories.TryGetValue(key, out var memory))
                detail = string.Join("\n", memory.Select(line => line.Text));
            if (category == "Event art" && art == null) detail = "Artwork pending";
            if (art != null && category == "Event art")
                Art(ui.Page, art, 606, 275, 544, 306, Color.white).GetComponent<UnityEngine.UI.RawImage>().uvRect = DialogueStageUI.Crop(art);
            else if (art != null) Art(ui.Page, art, 640, 196, 446, 446, Color.white);
            if (info != null && art == null) detail += "\n\nArtwork unavailable";
            if (badge.Length > 0)
            {
                var panel = Box(ui.Page, 760, 583, 206, 40, new Color32(11, 13, 16, 242));
                Text(panel, badge, 12, 0, 182, 40, 21, Gold, true).alignment = TextAlignmentOptions.Center;
            }
            Text(ui.Page, $"{index+1:00}    /    {entries.Length:00}", 73, 225, 510, 42, 21, Gold);
            if (key == "rimuru_slime" && model.Highest < 7)
                detail = "Slime\n\nBorn in the Storm Dragon's cave. Water Blade cuts a path through the dark. Predator can absorb weakened foes.";
            Text(ui.Page, title, 72, 284, 545, 70, 37, Color.white, true);
            Text(ui.Page, detail, 72, 356, 544, 258, 22, Muted);
            if (entries.Length > 1)
            {
                ui.Button("Previous", 70, 648, 226, 52, () => Browse(category, entries, (index+entries.Length-1)%entries.Length));
                ui.Button("Next", 312, 648, 226, 52, () => Browse(category, entries, (index+1)%entries.Length, 1));
            }
            if (poses.Count > 1)
            {
                int first = entries.Length > 1 ? 2 : 0;
                string label = AnimePortraitCatalog.Label(poses[pose]);
                ui.Button("<", 640, 648, 60, 52, () =>
                    Browse(category, entries, index, first, (pose + poses.Count - 1) % poses.Count));
                Text(ui.Page, $"{label}   {pose+1}/{poses.Count}", 700, 648, 326, 52, 21, Gold, true)
                    .alignment = TextAlignmentOptions.Center;
                ui.Button(">", 1026, 648, 60, 52, () =>
                    Browse(category, entries, index, first + 1, (pose + 1) % poses.Count));
            }
            End(selected);
        }

        private void Credits()
        {
            Begin("Credits", Home);
            Text(ui.Page, "Surya Rao\nLucidForge Studios", 70, 242, 740, 137, 39, Gold, true);
            Text(ui.Page, "Tempest Origins\nPrivate unofficial fan project\n\nInspired by the work of Fuse and Mitz Vah.\nBuilt with Unity, URP, Input System and TextMeshPro.\nMusic and sound effects are synthesized locally.",
                70, 392, 756, 275, 22, Muted);
            End();
        }

        private void Quit()
        {
            Begin("Leave Tempest?", Home);
            ui.Button("Quit to desktop", 70, 277, 560, 62, () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });
            End(1);
        }
    }
}
