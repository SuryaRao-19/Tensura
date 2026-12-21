# V3
Replaced turn-based design with action RPG; added canon research, character briefs, world graph, feature backlog, dependency manifest, visual mockups and milestone prompts. No game code implemented.

## M00 · 2026-12-20

Audited the V3 source kit and all candidate links. Added planning validation, isolated tool results, proposed pins, risks and implementation sequence in docs/m00. Registered the three concept PNGs as reference only. Original production requests and priorities retained. No game runtime, vendor add-ons or release assets added.

## M01 · 2026-12-20

Added Godot 4.7.2 project, seven services, local action command, validated catalog, checkpoint and settings persistence, dialogue adapter, original title scene, offline tests and clean Windows export gate. Pinned the two approved MIT add-ons. Preserved all 304 original feature rows. No campaign progression or external art introduced.

## M02 · 2026-12-20

Added a private survey of four authored Storm Dragon Cave rooms with 16 px terrain, walk/run input, pixel camera, water collision, slime passages, optional echoes, session anchors and gated routes. Added map navigation tests, art provenance and export checks. No campaign slots, chapter data or feature rows changed.

## M03 · 2026-12-20

Added real-time strikes, dodge, defense, counters, status effects, damage feedback and a field guide to the cave survey. Introduced patrolling beetles, ranged spiders, an elite with a hatchling and a separate three-phase serpent trial. Added difficulty and combat key settings, original temporary visuals and synthesized cues. Added 17 combat tests, two frame-rate runs and release package checks. Preserved all 304 feature rows and existing canon and licensing review tasks.

## M04 · 2026-12-20

Added manual Predator absorption, offline Great Sage, four active slots, six five-rank branches, two to four passive slots, two presets and free respec. Added MP, skill cooldowns, capped mastery, elemental combinations, a trial finisher and five original synthesis recipes. A separate training record persists confirmed recipes. Added guarded form changes and collision checks without opening story forms. Registered original interface art and added 19 automated tests. All 304 feature rows, the skill seed and the dependency lock remain unchanged.

## M05 · 2026-12-20

Added a private character gallery, editable pixel drawing sources, 29 stage studies for 21 briefs, 116 directional poses, 145 portraits, separate gear and mask layers, optional finishes and an aura preview. Added stage review records, animation export checks, strike timing tests and an offline art review bundle. Updated the combat test fixtures to supply valid hazards during asynchronous redraws. Kept all 304 planned features, campaign gates and live player art intact.

## M06 · 2026-12-21

Added Second Life and a playable Storm Dragon Cave story, with five campaign slots, checkpoint recovery, Continue, room objectives, herbs, skill interactions, optional echo duets and serpent challenge, a three-phase brood keeper, Veldora conversations, pact and forest-edge recap. Added 14 campaign tests and packaged-scene checks. Kept Practice and the character gallery separate. Preserved all 304 feature rows and existing runtime dependencies.

## M07 · Companions and customization · 2026-12-21

Added separate companion practice with seven recruitable allies, postgame successor lock, orders, navigation, support links, rescue, a mount, optional bond tasks and conversations. Added human gear, layered appearance, ten outfit combinations and three party presets. Chapter 1 saves bounded slime styling and accepts old checkpoints. Registered four prototype assets. Added thirteen party tests, one campaign checkpoint test and packaged party checks. Kept all 304 feature rows and the dependency lock unchanged. See docs/m07 for evidence and limits.

## M08 · Settlement and economy · 2026-12-21

Added a walkable settlement exercise with five stages, twelve projects, seven story previews, household jobs, gathering, trade and the founding festival. Added 50 items, 30 recipes, equipment comparison, protected story keepsakes, storage, quick use and validated profile backups. Added 15 tests, a packed village launch check, four asset records and the docs/m08 review package. Preserved all 304 feature rows and the dependency lock.

## M09 · Main campaign chapters 2–7 and epilogue · 2026-12-21

Connected the Chapter 1 recap to 22 story stops, 16 additional maps and the settlement. Added seven decisions with callbacks, optional conversations and clues, the field diary, five phased fights and two explicit Predator finishes. The same story slot now carries the party, appearance, upgrades, equipment, quick items, buildings and choices into credits and free roam. Added nine automated tests, package checks and four provisional asset records. Retained all 304 backlog rows and the dependency lock. See docs/m09 for the review build evidence and outstanding checks.

## M10 · Side quests and exploration · 2026-12-21

Added twenty original branching Jura requests validated in Registry with rollback-safe save receipts and claim-derived bonds. Connected the request board, pink markers, revisited routes, hidden Cedar Hollow slime shortcut, four retryable puzzles, three-step fishing, fourteen clue trails, seventeen one-time landmark discoveries, watch periods, regional weather, three scheduled traders with honesty-box fallbacks, and three optional noncanon rare challengers with safe east escape and one-time rewards. Added 15 automated quest/exploration tests (135/135 total passing, 30/60 FPS combat verified). Retained all 304 backlog rows, story gates and the dependency lock. Manual screenshots and export deferred. See docs/m10.

## M11 · Presentation and accessibility · 2026-12-21

Added independent Music/SFX/UI bus sliders, eight original procedural offline looping regional themes with 1.0s crossfade, and a Great Sage UI chime. Added backward-compatible accessibility settings for screen shake, reduced flashes, high-contrast color-independent status tags, dialogue typewriter speed, 24-line Tab dialogue history log, optional CRT scanlines (off by default), and fullscreen toggle. Added Settings subpages (`Audio mixer`, `Access & display`) and `test_presentation.gd` (6/6; 141/141 total passing, 30/60 FPS combat verified). Retained all 304 backlog rows and the dependency lock. See docs/m11.

## M12 · Endgame and polish · 2026-12-21

Added `EndgameBook` (`user://endgame_record.json`, isolated from story saves), Boss Rush (5-boss noncanon rematch gauntlet with timer and S/A/B/C grading), Survival wave scaling, optional modifiers (`no_heal`, `brisk`, `tough`), noncanon `Astral Echo` secret challenger, 10 achievements (3 hidden until unlocked), weighted completion % readout, NG+ blueprint note, playable `endgame_arena.tscn` (`Practice → Boss rush`), and `developer_room.tscn` completing all 24 authored maps (strictly locked before credits). Added `test_endgame.gd` (3/3; 144/144 total passing across 13 scripts, 5,615 asserts, 30/60 FPS combat verified). Also recorded the M13 Windows QA checklist (`docs/m13/README.md`) and M14 design-only multiplayer boundary spec (`docs/m14/README.md`, zero networking in v1). Retained all 304 backlog rows and the dependency lock.

## M13 · QA and Windows export · 2026-12-21

Updated `tools/ci.py` for M10–M13 modules, all 24 maps, Windows + Linux template paths, CRLF-safe license SHA-256 verification, and `TempestOrigins-M13-Windows.zip` packaging. Fixed `AudioService` `Dummy` audio-driver exit leak (2 ObjectDB instances). Verified clean-room `tools/ci.py --export` with zero errors/warnings/orphans: 144/144 tests (5,615 asserts), `combat-30`/`combat-60` 17/17, negative control sentinel, all 10 source and packed scenes, PE x64 header, `GDPC` magic, and native `TempestOrigins.exe` exit 0. Bumped version to `0.13.0`. Manual graphics/audio/controller playtest, art approvals, canon checks, and IP clearance remain open. See docs/m13.
- RPG A — Added bounded progression, equipment, 12 goods, trade rollback and optional campaign migration.
- RPG B — Integrated stamina, shield timing, five skills, elemental reactions and single-claim rewards into campaign encounters. Overflow drops sell at half price.
- RPG C — Added shrine checkpoints, safe travel, upgrades, four stalls, equipment and consumables using the campaign wallet.
- RPG D — The main campaign shares an orthographic 3D ground layer with animated pixel characters, lit beacons, trails and settlement props. The post-credits sanctuary hosts the exhibition. Requests and discoveries now reward progression. The field guide replaces the separate prototype launchers.
