# Tensura · Surya Rao / LucidForge Studios

> **ACTIVE UNITY 6.7 SEASON 1 HANDOFF (`origin/unity-6`):**  
> Start here for Codex: [docs/season1/CODEX_PROMPT.md](season1/CODEX_PROMPT.md) · [docs/season1/ARCHITECTURE.md](season1/ARCHITECTURE.md) · [docs/season1/DATA_SCHEMAS.md](season1/DATA_SCHEMAS.md) · Starter 47-node Skill Tree: `unity/TempestOrigins/Assets/Resources/Data/skill_tree.json`.  
> *(Branch `work` remains the frozen Godot 4.7.2 rollback baseline below.)*

Repository SuryaRao-19/Tensura, branch **work**. All **M00–M14** milestones are complete at the automated-verification & export level (`0.13.0`):
- **M10** (`af307e4`): Side quests & exploration + optional noncanon rare challengers (`135/135` tests).
- **M11** (`2f9d02b`): Presentation, procedural offline audio, independent Music/SFX/UI sliders, accessibility settings (`141/141` tests).
- **M12** (`fd90e57`): Endgame (`EndgameBook`, Boss Rush, Survival, modifiers, Secret Echo, achievements, completion %, post-credits `developer_room.tscn` — 24/24 maps) (`144/144` tests).
- **M13**: Clean-room `tools/ci.py --export` passed (zero errors/warnings/orphans/leaks, `144/144` tests, `5,615` asserts, `combat-30`/`combat-60` `17/17`, native `TempestOrigins.exe` exit 0, `builds/TempestOrigins-M13-Windows.zip` staged locally).
- **M14**: Future multiplayer architecture spec only (`docs/m14/README.md`, zero networking in v1).

Remaining human sign-offs (see [docs/m13/README.md](m13/README.md) & `spec/v3/TASKS.md`):
- Graphical/audio/controller playtest of `builds/TempestOrigins.exe`, timed playthroughs, M05 art approvals (29 studies), licensed canon checks, and IP/rights clearance before any public release.

## Unified RPG campaign after 12097a9

Use branch `work`. The four changes build on the design documents at `12097a9`. Keep the original 304 feature rows and M05 studies frozen. Run `python tools/ci.py --export` from the repository root after preparing the pinned offline cache. The build folder stays local.

| Slice | Checkpoint | Tests | Assertions |
| --- | --- | ---: | ---: |
| Progression and migration | e60ea9e | 157/157 | 5,934 |
| Combat and rewards | d350348 | 160/160 | 5,955 |
| Shrines and commerce | 8b577bf | 163/163 | 5,990 |
| Unified campaign stage | This commit | 165/165 | 6,056 |

All four export gates passed. Final replays passed at 30 and 60 FPS with 17/17 tests each. The Windows x64 package contains the executable, PCK and notices. The verified PCK SHA-256 is `9a4fd29ba569e972d044b959ff4c40d72633cc6a219cbb5a7a63c218f44188b3`.

### Playtest route

1. Pick New game or Continue. In the cave, use Enter at the hovering blue crystal to rest. U or R3 opens equipment and the satchel in the field. At a shrine, the same shortcut opens all services. Look for a beacon at the road entrance and in the village square.
2. Use left and right for pages, up and down for rows, Enter or A to choose, and Esc or B to go back. Visit two shrines, rest at both and travel back. Travel respects chapter gates. Early shops use Great Sage until the corresponding service opens.
3. Assign five skills with T or L3. The keyboard defaults are Q, E, R, F and X. On a controller, hold RT and press X, Y, A, B or RB. Land melee hits to recover MP. Tap guard before impact, then strike during the counter window. Use G to claim a weakened cave foe's skill. Combat rewards apply once per defeat. A full stack or bag converts the material to its resale price.
4. Test Slime and Human after Shizu. Check shield timing, perk changes, armor, equipment swaps, and MP capacity after a save and reload. The exhibition in the post-credits sanctuary takes a copy of the build. Its results stay separate from story progress.

The Linux smoke test used Mesa software rendering. Windows frame pacing, audio and physical controller validation still need target hardware. V-Sync was unavailable on the isolated virtual display. Painted replacements for study portraits, episode evidence and distribution rights remain open.
