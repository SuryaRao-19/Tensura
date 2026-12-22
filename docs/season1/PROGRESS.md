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

## P3 · Act 00–01 conversation stage

Implementation `a1a66ff4f02734f6910ea1d3f2a004865eb541d2` follows `3ee7813` on `unity-6`. The owner authorized .NET-verified pushes with Windows Unity checks pending.

- The prologue and Veldora sequences now read 11 conversations from `Resources/Data/dialogues`. All 49 migrated speaker and text pairs match the previous revision. The live room, Echo, optional serpent and pact responses use the same dialogue player. Both naming replies return to the shared pact sequence.
- The uGUI and TextMeshPro stage handles portrait focus, reactions, a central Great Sage hologram, room tints, a typewriter and synthetic voice blips. It uses the existing portrait art and crops the station and chamber backdrops to 16:9 for the event layer and gallery. Dedicated event illustrations, expression sheets, canon evidence and rights approval remain open.
- Press Enter, E or gamepad A to reveal or advance. Use arrows or the D-pad to select a reply. A or gamepad X toggles Auto. Hold Ctrl or RT to skip previously read lines. H or gamepad Y hides the interface. L or View opens the 120-entry session log. Scroll with the wheel, arrows or D-pad. The clickable controls provide mouse navigation. Auto and skip both wait for an explicit reply.
- Story slots store completed-line identifiers on normal checkpoints. Older v3 slots default to an empty read set. Replay copies the read set without carrying over choices or writing to the original slot. The chapter recap now uses the isolated replay route.
- .NET SDK 10.0.405 passed **81/81** xUnit tests, zero skipped and zero compiler warnings, on each of the System.Text.Json and standalone Newtonsoft paths. Roslyn parsed the 12 changed project scripts under C# 9 with Unity editor symbols. No new packages. The 304-row feature backlog is unchanged.
- **Pending Windows QA** includes Unity 6000.7.1f1 import and compilation, Win64 build, log review, overlay order, voice levels, gamepad and mouse focus, and legibility at 130% subtitle size with high contrast and reduced motion. Test the station memories, crossing, awakening, cave hints, optional serpent, Veldora topics, both naming replies, Echo Pearl variant and post-reload replay. This Linux host has no Unity Editor.
- **Next P4** covers expression art, neutral fallback badges and the missing Season 1 portraits. Keep early-Act casting gates intact. Existing gameplay HUD, station exploration and recap overlays still use the older UI.

## P4 · Season 1 expression portraits

Implementation `3d6124e69057b8971d650c22966b2bc3abfd70a8` follows `e059e8b` on `unity-6`. The owner authorized .NET verification with Windows Unity checks pending.

- The 34-character catalog now includes all 13 missing Season 1 entries. The gallery adds Vesta at Act 03, Milim, Phobio and Youm at 09 and the remaining nine at 11. Human Rimuru still requires the form unlock and Act 04. The legacy sandbox keeps its 21 entries. Early story casting and all 304 feature rows are unchanged.
- The stage and gallery share `Resources/AnimePortraits/<key>/<expression>`. The 11 leads have eight expressions each. Shizu and human Rimuru each have an additional masked pose, with unmasked mapped to neutral. The other 23 have neutral art. The stage uses a labelled neutral fallback for missing moods, then tries the original flat painting. The gallery arrows cycle available poses only.
- The 113 transparent 768×768 RGBA files are generated fan illustrations. Source poses were isolated from sheets and resampled for Unity using local Node and ImageMagick tooling. Veldora uses dragon form and Great Sage uses a holographic eye. The mask designs, supporting character likenesses, debut timing against episode sources and fan-art distribution rights still need review. No new packages or runtime networking.
- Reviewed all 113 exported poses on dark backgrounds, checked alpha and transparent margins with ImageMagick and checked distinct file hashes, metadata, resolution, fallback and debut gates with xUnit. .NET SDK 10.0.405 passed **90/90** on each of System.Text.Json and standalone Newtonsoft, zero skipped, failed or compiler warnings. Roslyn parsed the seven changed Unity scripts as C# 9.
- **Pending Windows QA** includes Unity 6000.7.1f1 import, compilation, Win64 build and logs. Check texture edges, scale, expression transitions, the Great Sage overlay, gallery focus with mouse and gamepad and badge placement with a missing mood. This Linux host has no Unity Editor.
- **Next P5** is the branching skill tree, progression gates, ranks, loadouts, respec and constellation UI.

## P5 · Constellation skill tree

- **Checkpoint 1** adds node metadata, prerequisite and sample checks, SP purchases and shrine refund accounting. The JSON price buys the first rank. Each upgrade costs 1 SP up to the node cap. Respec preserves legacy ranks and free grants. Old v3 files gain Great Sage when read. .NET passed 94/94. Next are preset editing, field integration and constellation controls. Windows Unity QA remains pending.
- **Checkpoint 2** follows `34c7704`. Three independent presets validate six actives, three passives and two unlocked assists. New cave samples auto-equip once. Gluttony enhances Predator directly. The kernel commits validated drafts only after a successful write and keeps replay changes in memory. .NET passed 96/96.
- **Checkpoint 3 (P5.3 + Windows Unity 6.7 Build Verified):** Added retained uGUI + TextMeshPro [ConstellationOverlayUI.cs](../../unity/TempestOrigins/Assets/Scripts/Runtime/ConstellationOverlayUI.cs) wired into the Shrine in `Chapter1GameController.cs` (47-node pan/zoom constellation, prerequisite edges, rank/SP/gate inspector, 3 loadout presets, respec refund preview, draft-until-Apply via `GameKernel.ApplyTraining`, plus live `SkillTraining.DevourThreshold` and `SkillTraining.Power` combat wiring). Verified **.NET 96/96 passed (0 warnings)** and **Unity `6000.7.1f1` Win64 build SUCCEEDED** (`0` CS errors, `184 MB` `unity/builds/TempestOrigins.exe`, `Boot -> MainMenu -> WorldStage -> Chapter1 -> Sanctuary`, 38 TMP essentials unpacked locally & `.gitignore`d). Next phase is **P6 (`BossBattleEngine.cs` — pure C# JRPG Choice-Based Boss Battle Core + Active Parry/Dodge timing math)**.
