# TENSURA · Tempest Origins

Surya Rao · LucidForge Studios · Unofficial fan project · Rights review pending

![Tempest Origins Full 3D Title Screen](docs/3d/3d_title.png)

**Full Cel-Shaded 3D Upgrade (Option B · `0.14.0`).** Built with **Blender `5.3.1`** headless `.glb` pipeline (`cedar_tree`, `rune_arch`, `crystal_cluster`, `brazier`, `tempest_gate`, `boulder`, `rimuru_human_3d`, `ifrit_3d`, `direwolf_3d`), custom 3-band anime cel-shading (`toon_cel.gdshader`), wobbling glossy 3D slime (`slime_3d.gdshader`), inverted-hull ink outlines (`ink_outline.gdshader`), 3rd-person **orbitable camera** (right-drag orbit, wheel zoom), live Full 3D Title diorama, and **Practice → Play Full 3D (Option B)** across 3 connected realms. [Full 3D guide & roadmap](docs/3d/README.md) · [Tempest 3D](docs/3d/3d_tempest.png) · [Ifrit 3D](docs/3d/3d_ember.png)

**HD-2D Visual, Transition & Audio Upgrade.** Live 3D HD-2D Storm Dragon Sanctuary behind the obsidian + violet Title Screen (plus **Practice → HD-2D Showcase**), ACES bloom/fog, animated GLSL water & rotating arcane ring, hexagonal crystal spires, razor-sharp crescent slashes (`slash_arc.gdshader`), diagonal/iris/crystal JRPG transitions, upgraded obsidian/violet HUD & dialogue frames, layered dash afterimages, and multi-voice chord-pad + melody + delay offline music across all 8 regional themes. [HD-2D guide & screenshots](docs/hd2d/README.md) · [Sanctuary VFX](docs/hd2d/sanctuary.png)

**M13 · QA and Windows export (`0.13.0`).** All **M00–M14** milestones are complete at the automated-verification & export level (**13 scripts, 144/144 tests, 5,615 asserts**, `combat-30`/`combat-60` **17/17**, zero errors/warnings/orphans/leaks, **24/24** authored maps). Clean-room `python tools/ci.py --export` packages `builds/TempestOrigins-M13-Windows.zip` (`TempestOrigins.exe`, `.pck`, `NOTICES.txt`). Live hardware playtesting, art approvals, canon verification and IP/rights clearance remain open before any public release.

[M13 QA & export](docs/m13/README.md) · [M13 evidence](docs/m13/evidence.txt) · [M14 multiplayer design](docs/m14/README.md) · [M12 endgame](docs/m12/README.md) · [M11 presentation](docs/m11/README.md) · [M10 side quests](docs/m10/README.md)

**M12 · Endgame and polish.** Choose **Practice → Boss rush** for the isolated 5-boss noncanon rematch gauntlet (timer, S/A/B/C rating, Survival waves, modifiers, Astral Echo). After epilogue credits, village travel unlocks the noncanon **Developer Sanctuary** (`developer_room`) with Surya Rao / LucidForge Studios credits, completion %, and 10 achievements (3 hidden).

**M11 · Presentation and accessibility.** Open **Settings → Audio mixer** for independent Music, SFX and UI sliders across eight original procedural offline looping regional themes with 1.0s crossfade and a Great Sage chime. Open **Settings → Access & display** for screen shake, reduced flashes, high-contrast status tags (`[PSN]`, `[WEB]`, `[SHD]`), text speed, optional CRT scanlines (off by default), and fullscreen. Press **Tab** in dialogue for the 24-line history log.

**M10 · Side quests and exploration.** Press **O** (or **LT + L3**) for twenty branching Jura requests, **Y** (or **LT + Start**) from the village to revisit discovered roads, and explore Cedar Hollow (slime shortcut after naming), four retryable puzzles, fishing, fourteen clue trails, seventeen landmarks, watch periods, weather, three roadside traders, and three optional noncanon rare challengers with safe east escape.

**M09 · Chapters 2–7 and epilogue.** Continue a Chapter 1 slot and choose **Enter Jura** at the forest exit. Follow the green marker and press Enter at objectives or the village square. Use I for the field diary, M for the map and B for a quick item. Bring Ifrit and the Orc Disaster under control, then press G at the gold seal. The campaign saves at each new stop.

[Campaign guide and playtest](docs/m09/README.md) · [Evidence](docs/m09/evidence.txt) · [Open canon and licensing checks](docs/m09/canon.csv) · [Village festival](docs/m08/festival.png)

**M08 · Settlement and economy.** Choose **Practice → Settlement**. Open the ledger with M, preview the wolf pact and repair the first shelters. Hire households, gather supplies, try the smithy and follow the village through five stages. Use T to locate a highlighted building. The exercise previews later story events in a separate profile.

[Village guide and screenshots](docs/m08/README.md) · [Test and build evidence](docs/m08/evidence.txt) · [Canon and rights checks](docs/m08/canon.csv)

**M07 · Companions and customization.** Choose **Practice → Companions**. Recruit an ally, try a bond task and use V after a hit to link support. P opens the party menu outside combat. Use H for orders, C for human form and N to ride Ranga in slime form. Chapter 1 keeps its own unlocks and save slots. P opens slime styling there.

[Play guide and screenshots](docs/m07/README.md) · [Build evidence](docs/m07/evidence.txt) · [Companion canon checks](docs/m07/canon.csv)

**M06 · Second Life and Storm Dragon Cave.** Choose **New game**, pick an empty slot and follow the station platform east. Use **Continue** for the latest checkpoint or **Save slots** to choose another story. **Practice** keeps the cave survey and serpent trial separate. The character gallery includes later story spoilers.

[Chapter 1 review and controls](docs/m06/README.md) · [Canon and rights checks](docs/m06/canon.csv) · [Character lineup](docs/m05/lineup.png) · [Art pipeline](docs/m05/README.md)

Walk with WASD, run with Shift and interact with Enter. Tap J to chain strikes, hold and release K to charge, press Space to dodge and hold L to guard. Tab locks onto an enemy. Use G for Predator, T for Great Sage and Q, E, R and F to cast. M opens the map. Read the green objective marker and use aqua crystals to save. All 304 planned features remain tracked.

[M04 controls and review](docs/m04/README.md) · [Combat](docs/m03/README.md) · [Cave survey](docs/m02/README.md) · [Foundation](docs/m01/README.md) · [Board and open clearances](spec/v3/TASKS.md) · [Original specification](spec/v3/README.md) · [M00 research](docs/m00/README.md)

## Run in this cloud workspace

Use Python 3.11+ and standard Godot 4.7.2. The art tools and CI also use [Pillow 13.0.0](tools/art/requirements.txt), already installed here. The verified archives are cached locally. From the repository root run

```sh
python3 tools/prepare.py
godot --headless --path game --import
godot --path game
```

The last command requires a graphical display. For headless validation use `python3 tools/ci.py`. For a checked Windows package on Linux use `python3 tools/ci.py --export`. Outputs and logs stay under ignored `builds/`.

On a new machine, the approved add-ons and templates can be cached with `python3 tools/prepare.py --fetch --templates` after download authorization. Omit `--templates` for development without export. Alternatively supply the three matching archives offline as `.cache/dialogue_manager.zip`, `.cache/gut.zip` and `.cache/templates.tpz`. [The active lock](dependencies.lock.json) identifies exact sources, hashes and terms. Run preparation again after changing the V3 data. Never edit the generated catalog or add-ons by hand.

Read [MASTER_PROMPT](spec/v3/MASTER_PROMPT.md), [AGENTS](spec/v3/AGENTS.md), the PRD and the current milestone before development. The owner authorized uploading the project, including the supplied kit and art, to the public work branch. Public visibility grants no franchise or asset license. Character review, distribution rights and release approval remain open.
