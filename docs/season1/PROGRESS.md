# Season 1 progress

Use branch `unity-6`. The owner authorized .NET-verified pushes from Linux while Unity verification is pending. Keep the Godot rollback on `work` intact. All runtime content stays offline. No rights approval is implied.

## P1 · Foundation and saves

Implementation `4bc85549f5b7b8fe6ad9d12caf4a4ab74eb0c770` builds on `bea7299`. Boot starts a persistent kernel, input map and scene transition. The initial route still enters Chapter 1. Slot 0 is reserved for autosave. Manual slots are 1–3. The first boot imports the standalone chapter into slot 1 and the earlier sandbox into slot 2 when both exist. Originals stay in place. Invalid or occupied destinations are never automatically replaced. A failed primary read selects the backup. The next successful save keeps the healthy backup.

- .NET SDK 10.0.405 passed 46/46 xUnit tests, zero skipped and zero compiler warnings. The baseline was 30/30. The same 46 passed in a separate standalone build using the Unity conditional serializer and SDK-bundled Newtonsoft.Json. This also caught a legacy list duplication bug, now fixed.
- Tested graph structure and coverage for 47 nodes, eight branches and 30 skills, migration, backup rotation, interrupted writes and chapter continuity.
- Unity 6000.7.1f1 import, scene and input checks, Win64 build and Player.log remain pending. This host lacks the Windows Editor. The build target is ignored at `unity/builds/TempestOrigins.exe`. Use `TempestOrigins.EditorTools.TempestEditorSetup.BuildWindows` with the editor closed and no lockfile.
- Next is P2, the retained main menu and playable checkpoint bridge. Do not infer chapter availability from imported progress alone.
