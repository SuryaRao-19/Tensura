# Season 1 progress

Use branch `unity-6`. The owner authorized .NET-verified pushes from Linux while Unity verification is pending. Keep the Godot rollback on `work` intact. All runtime content stays offline. No rights approval is implied.

## P1 · Foundation and saves

Implementation `4bc85549f5b7b8fe6ad9d12caf4a4ab74eb0c770` builds on `bea7299`. Boot starts a persistent kernel, input map and scene transition. The initial route still enters Chapter 1. Slot 0 is reserved for autosave. Manual slots are 1–3. The first boot imports the standalone chapter into slot 1 and the earlier sandbox into slot 2 when both exist. Originals stay in place. Invalid or occupied destinations are never automatically replaced. A failed primary read selects the backup. The next successful save keeps the healthy backup.

- .NET SDK 10.0.405 passed 46/46 xUnit tests, zero skipped and zero compiler warnings. The baseline was 30/30. The same 46 passed in a separate standalone build using the Unity conditional serializer and SDK-bundled Newtonsoft.Json. This also caught a legacy list duplication bug, now fixed.
- Tested graph structure and coverage for 47 nodes, eight branches and 30 skills, migration, backup rotation, interrupted writes and chapter continuity.
- Unity 6000.7.1f1 import, scene and input checks, Win64 build and Player.log remain pending. This host lacks the Windows Editor. The build target is ignored at `unity/builds/TempestOrigins.exe`. Use `TempestOrigins.EditorTools.TempestEditorSetup.BuildWindows` with the editor closed and no lockfile.
- Next is P2, the retained main menu and playable checkpoint bridge. Do not infer chapter availability from imported progress alone.

## P2 · Main menu and Chapter 1 bridge

Implementation `ab092409f287b26d7769b5d5b3ec615df22698e4` follows the P1 verification commit `540fc48156c284f1417e5f8261d532c0c6b6be56`.

- Start at `Boot.unity`. The kernel loads the local mixer, settings and input overrides. MainMenu uses uGUI and TextMeshPro with the existing portraits and terrain, animated seal, particles and parallax. The editor imports missing TMP essentials from the installed uGUI package. Keep the package notices with those resources.
- New Game chooses a difficulty and one of three manual slots. Confirm occupied slots before replacement. Continue picks the newest playable checkpoint. Load Game identifies unreadable saves and requests confirmation before using a backup. Chapter replays never write the story slot or autosave. Slot 0 is reserved and indexed.
- Chapter Select lists Acts 00–11. Only 00 and 01 can run now, through the existing prologue and cave controller on WorldStage. Imported progress beyond Act 01 stays preserved. The gallery gates portraits by Act and Human Form. Event art and weaknesses populate from actual discoveries. There is no new CG pack. The old Chapter1 and Sanctuary scenes stay in build settings. Existing in-world HUD, dialogue and pause panels still use the legacy UI pending their own phases.
- Settings cover display, audio, gameplay, accessibility and field bindings. The three audio groups share a master, with synthesized voice cues. Test slider adjustment, rebind cancellation, D-pad focus, muted startup, reduced motion, difficulty persistence, slot recovery and the prologue-to-cave round trip on target hardware.
- .NET 10 passed **64/64**, zero failures, zero skipped and zero compiler warnings. The conditional Newtonsoft path passed the same 64 tests in a separate standalone run. Roslyn parsed all 20 project scripts changed since `bea7299` as C# 9 with Unity editor symbols. Tests check scene order, root script references and mixer channel names. These checks do not compile against Unity assemblies or exercise a running editor.
- **Pending** on Windows are Unity import, TMP resources, Win64 build, Editor.log and Player.log checks, visual and controller QA. No Unity binary was produced here. No new paid packages or runtime network calls. Licensing and canon reviews remain open.
- **Next P3** is the dual-portrait conversation stage for Acts 00–01. Preserve checkpoint compatibility. BossBattle presentation is scheduled for P7 and rebuilt field content begins in P8.
