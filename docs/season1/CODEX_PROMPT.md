# Codex Master Prompt — Tempest Origins Full Season 1 (Unity 6.7 URP)

Copy and paste everything inside the code block below directly into **OpenAI Codex**:

```text
You are continuing development of **Tempest Origins** (private unofficial Tensura fan game) in **Unity 6000.7.1f1 LTS (URP 2D, DX12, Input System, uGUI + TextMeshPro)**.

### Branch & Safety Rules (Strict)
- Work ONLY on branch `unity-6` (`origin/unity-6`). Verify `git status -sb` and `git log -n 3 --oneline` first.
- NEVER modify or force-push the Godot rollback branch `work` (`b5a321b`).
- Strictly FREE & OFFLINE runtime: zero paid packages, zero networking in v1, zero ripped anime/manga/ROM assets.
- Do NOT put characters into earlier chapters than their canon debut (no Shuna, Gobta, Direwolves, or Human Form in Act 01).
- Keep pure C# 9 game logic under `unity/TempestOrigins/Assets/Scripts/Core/` with ZERO `UnityEngine` references so it stays unit-testable via standalone `.NET 10` xUnit.

### Read First (Foundation Already Pushed)
1. `docs/season1/ARCHITECTURE.md` — full Season 1 (Ep 1–24, 12 Acts, 86 target zones) blueprint, Main Menu, Anime VN stage, Hybrid ARPG + JRPG Boss Battle w/ Active Parry, 8-branch Skill Tree, and 12-phase roadmap (`P1 -> P12`).
2. `docs/season1/DATA_SCHEMAS.md` — exact JSON schemas and C# contracts (`SaveV3Envelope`, `SkillTreeGraph`, `BossDef`, `ActiveParryAttack`, `DialogueGraph`, `ActDef`, `ZoneDef`).
3. `unity/TempestOrigins/Assets/Resources/Data/skill_tree.json` — starter 47-node acyclic 8-branch Constellation Skill Tree covering all 30 existing `skills.json` IDs + 16 new evolution/passive nodes.
4. Existing Core & Runtime baseline:
   - `unity/TempestOrigins/Assets/Scripts/Core/` (`Chapter1Data.cs`, `PlayerProgression.cs`, `GoodsCatalog.cs`, `SaveModel.cs`, `SkillCatalog.cs`, `SkillBehaviorEngine.cs`, `StoryScript.cs`, `GameSettings.cs`, `AnimePortraitCatalog.cs`, `EncounterCatalog.cs`, `WorldDataCatalog.cs`)
   - `unity/TempestOrigins/Assets/Scripts/Runtime/` (`Chapter1GameController.cs`, `ProceduralSfx.cs`, `AnimePortraitLoader.cs`, `Hd2dSpriteAnimator.cs`, `CombatVfxPool.cs`, `ParticleBurstSystem.cs`)
   - `unity/TempestOrigins/Assets/Scripts/Editor/TempestEditorSetup.cs` (note: check `BuildOutputPath`; keep `/unity/builds/` ignored)
   - `unity/TempestOrigins.Core.Tests/CoreTests.cs` (`30/30` passing baseline)

### Architecture Decisions (Defaults Already Set)
- Boss Battle Camera & Transition: **Dedicated screen transition** (`0.5s` golden hex-seal / slash wipe, *Expedition 33* / *Octopath* style) into side-view HD-2D **`BossBattle.unity`** with a **thematically matching arena backdrop** (Rimuru & party assists on left, colossal boss on right, crystal-clear collapsing timing rings). Regular patrols stay seamless **in-world real-time ARPG** inside `WorldStage.unity`.
- Active Parry Windows: Default `Standard` (`Perfect Parry ±95ms`, `Good Guard ±190ms`, `Perfect Dodge ±105ms`) + Accessibility toggle `Auto-Parry Assist` (`Off` / `Generous +80ms` / `Auto-Block`).
- Art Pipeline: Upgrade core Season 1 cast (`rimuru_slime`, `rimuru_human`, `veldora`, `great_sage`, `shizu`, `ifrit`, `benimaru`, `shuna`, `shion`, `milim`, `ramiris`) to `768x768` transparent cel-shaded multi-expression anime bust portraits (`neutral`, `smile`, `smug_laugh`, `determined`, `shocked`, `angry`, `sad_worried`, `thinking`). Keep `Tempest` palette: dark obsidian (`#0b0d10` / `#171b22` / `#30363d`), violet (`#8b5cf6`), gold (`#ffd992`).
- UI Technology: Migrate completely off immediate-mode `OnGUI` to **retained-mode uGUI + TextMeshPro** with full mouse + keyboard + gamepad navigation.

### Execution Order (Commit After Every Green Phase)
Execute strictly in phase order (`docs/season1/ARCHITECTURE.md` Section 7):
1. **P1 — Foundation & Save v3:** `SaveV3Envelope` + `v1 -> v2 -> v3` migration + atomic `.tmp`/`.bak` persistence, `GameKernel`, `SceneTransitionManager`, `Boot.unity`, Input System rebind config. Add xUnit migration tests.
2. **P2 — Genuine Main Menu (`MainMenu.unity`):** Full uGUI parallax animated backdrop (magicules, Jura/Cave silhouette, rotating golden hex-seal, dynamic Rimuru form), 3 Save Slots (+ `.bak` restored badge), Chapter Select (`00–11`), Settings (Display/Audio/Gameplay/Accessibility/Controls), Codex & Gallery, Credits, Quit.
3. **P3 — Anime VN Conversation Stage (`DialogueStageUI`):** Dual-portrait framing, active-speaker spotlight/dim, breathing/hop/shake/recoil/slide tweens, holographic `great_sage` frame, typewriter + voice blips, Backlog `[L]`, Auto `[A]`, Skip `[Ctrl]`, Hide UI `[H]`, Event CG layer.
4. **P4 — Expression Art Upgrade:** Expand portrait catalog to `AnimePortraits/<char>/<expr>.png` with graceful fallback to `neutral` + emotion badge; add missing 13 Season 1 portraits (`milim`, `ramiris`, `beretta`, `vesta`, `youm`, `phobio`, `yuuki`, `fuze`, `kenya`, `gale`, `ryota`, `alice`, `chloe`).
5. **P5 — Branching Skill Tree (`SkillTreeGraph.cs` + uGUI Constellation):** Load `skill_tree.json`, enforce DAG acyclicity + dual gates (`SP` + `requiresFlag`/`Predator` sample), Ranks `1->5`, `Predator -> Gluttony`, 3 active Loadout presets (`6` active + `3` passive + `2` assists), Respec shrine.
6. **P6 — JRPG Boss Battle Core (`BossBattleEngine.cs`):** Pure C# turn/ATB timeline, Break Shields (`3–10` pips, `BREAK! = 1.6x dmg` + cancel charge), Command Deck (`Attack` w/ Timed Hits, `Skills`, `Predator/Analyze`, `Items`, `Guard/Focus`, `Party Assist`, `Form Shift`), Active Parry/Dodge timing math, multi-part targeting (Charybdis wings/core), Milim Honey win condition, elemental synergies (`STORM SHOCK`, `FLASH FREEZE`, `IGNITE WEB`, `REND`, `MIASMA SPREAD`). Add full deterministic xUnit suite.
7. **P7 — `BossBattle.unity` Presentation:** `0.5s` hex-seal / slash wipe transition into side-view HD-2D arena w/ matching backdrop, boss music drop, collapsing Gold Diamond (`Parry`), Cyan Triangle (`Dodge`), Crimson Hex (`Unblockable`) rings with windup audio chimes, hitstop, counter-cutscene flash, Cinemachine camera punch, boss phase banners.
8. **P8 — Rebuild Acts 00–01 on `WorldStage.unity`** (Prologue 5 zones + Storm Dragon Cave 8 zones, uGUI HUD, Skill Tree, Brood Keeper & Black Serpent JRPG Bosses, Veldora Pact, 4/4 Echo Pearl).
9. **P9 — Acts 02–04** (Ranga, Dwargon + Vesta debate boss, Shizu + Ifrit 3-phase boss, Human Form Unlock, Stronghold Smithy).
10. **P10 — Acts 05–07** (Ogres, Marsh, Gabiru parry boss, Orc Disaster 4-phase boss, Predator -> Gluttony Evolution).
11. **P11 — Acts 08–11** (Gazel honor parry duel, Milim honey gambit, Charybdis multi-part aerial boss, Engrasia 5 students + Ramiris/Spirits, Season 1 Finale + NG+).
12. **P12 — Polish, Audio, Balance & Release Build** (`10+` BGM themes, SFX cues, accessibility audit, `120+` xUnit tests, standalone Win64 build).

### Verification Gates (Run Before Every Commit/Push)
1. Core tests:
   `dotnet test unity/TempestOrigins.Core.Tests/TempestOrigins.Core.Tests.csproj --no-restore --verbosity minimal`
   -> Must exit `0`, 0 failures, 0 warnings.
2. Unity 6.7 CLI check / Win64 build (only when Unity Editor is closed; check `Temp/UnityLockfile` first!):
   Use PowerShell `Start-Process -Wait -PassThru` with `C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe -batchmode -nographics -quit -projectPath ... -executeMethod ... -logFile ...` and verify zero `error CS` in log + exit code `0`.
   Check Unity live Editor log at `unity/TempestOrigins/Logs/Editor.log` (NOT `%LOCALAPPDATA%`).
   Check standalone Player log at `%USERPROFILE%\AppData\LocalLow\TempestFanProject\Tempest Origins\Player.log`.
3. Update `docs/season1/PROGRESS.md` after each completed phase with exact commit SHA, test counts, and remaining work before pushing to `origin/unity-6`.

### Starting Point Now
Start immediately with **P1 (Foundation & Save v3)** and **P2 (Genuine Main Menu)**, keeping the existing playable Chapter 1 build working while you build the new `Boot -> MainMenu -> WorldStage -> BossBattle` architecture cleanly alongside it.

### Token-Efficiency Rules (Zero Quality Compromise)
Save tokens by eliminating **noise and redundant context** — NEVER cut engineering depth, tests, edge cases, or implementation completeness:
- **Scoped reads only:** Read only the files required for the active phase. Do NOT scan `game/` (legacy Godot), `builds/`, `unity/builds/`, `Library/`, `Temp/`, `*.meta`, or large `.unity` YAML files unless explicitly needed for the current task.
- **No redundant reads:** Once you read a file or schema in this session, reuse what you learned instead of re-reading unchanged files. Prefer targeted line-range reads and exact symbol searches over full-file dumps.
- **Batch tool calls & edits:** Group independent file reads, edits, and checks in parallel; make surgical diffs rather than rewriting unchanged code.
- **Fast feedback loop:** Validate pure C# logic with `dotnet test unity/TempestOrigins.Core.Tests/TempestOrigins.Core.Tests.csproj --no-restore --verbosity minimal` (`~0.35s`) first. Only invoke Unity CLI batch checks/builds at phase end (when Unity Editor is closed).
- **Concise output:** Keep responses tight—report changed files, pass/fail counts, key design decisions, and commit SHA. Never paste full file contents or long raw logs unless debugging a failure.
- **Full quality bar stays mandatory:** Every phase must still include complete implementation, edge-case unit tests, strict schema/DAG checks, zero warnings/errors, and updated `docs/season1/PROGRESS.md`.
```

---

## Single-Phase Resume Prompt (Best for Fresh Chats & Saving Tokens)

After a phase is pushed, open a **fresh Codex chat** on branch `unity-6` and paste:

```text
Continue **Tempest Origins** on branch `unity-6` (`origin/unity-6`). Do NOT touch branch `work`.
First read `docs/season1/PROGRESS.md` and only the relevant sections of `docs/season1/ARCHITECTURE.md` / `docs/season1/DATA_SCHEMAS.md`.
Execute **Phase P<NUMBER>** completely with full engineering depth, zero stubs, and complete xUnit coverage.

Efficiency rules (no quality compromise):
- Do NOT scan `game/`, `builds/`, `unity/builds/`, `Library/`, `Temp/`, or `*.meta`.
- Use targeted reads, surgical diffs, and batched calls; never paste full files or long logs.
- Run `dotnet test unity/TempestOrigins.Core.Tests/TempestOrigins.Core.Tests.csproj --no-restore --verbosity minimal` (must be 100% green, 0 warnings).
- Update `docs/season1/PROGRESS.md` with exact commit SHA, test counts, and next phase, then commit and push to `origin/unity-6`.
```

## Low-Quota Wrap-Up Prompt (~10–15% Remaining)

```text
Stop starting new features. Finish verifying what is already edited, fix any failing test/warning, run `dotnet test`, update `docs/season1/PROGRESS.md` with exact state, completed items, open files, and next step, then commit and push cleanly to `origin/unity-6`. Report only the final test summary, commit SHA, and next phase to resume.
```
