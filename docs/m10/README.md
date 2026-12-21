# M10 · Side quests and exploration

**Surya Rao · LucidForge Studios**

Private fan prototype. All 304 planned features remain tracked.

## What M10 adds

- **Twenty original Jura requests (`spec/v3/data/quests.json`, `game/quests/requests.gd`, `board.gd`)**: Gated by completed story stops, immutable via `Registry`, branching two-choice decisions with bond tracking, one-time capacity-safe rewards, rollback on write failure, and full backward compatibility with M09 save slots.
- **Request board and field markers (`journey.gd`)**: Press **O** (or **LT + L3**) from the village or peaceful field areas. Pink markers show active requests, and active letters can reopen visited routes without skipping story gates.
- **Hidden Cedar Hollow (`secret_grove.tscn`, `trail.gd`)**: Unlocked after naming via the Jura Path turn-off marker. Protects the slime-only passage under the roots and returns cleanly east to Jura Path.
- **Puzzles, fishing and trails (`field_tasks.gd`)**: Four retryable environmental puzzles (`chime`, `grain`, `drum`, `bench`), a three-step readable fishing encounter (`float`) with zero timed casting, and fourteen two-stop clue trails with form- and companion-aware lines.
- **Landmarks, watches, weather and traders (`landmarks.gd`)**: Village **Y** (or **LT + Start**) opens discovered roads. Seventeen one-time landmark discoveries record diary rubbings and rewards. Three deterministic watch periods (`Morning`, `Dusk`, `Night`), regional weather (`Clear`, `Rain`, `Mist`, `Cinders`, `Sheltered`), and three hidden roadside traders with honesty-box fallbacks.
- **Optional noncanon rare challengers (`rare_foes.gd`)**: Three regional challengers (`Gilded Carapace` on `jura_path`, `Ash Weaver` on `trade_road`, `Reed Stalker` on `marsh_crossing`) triggered only by inspecting their violet track marker during excursions:
  - Peak watch status shown with off-watch fallback (no waiting required).
  - East exit stays open for safe escape even while a rare battle is active.
  - One-time scoped item reward saved under `data.quests.rares` with capacity check and rollback on write failure.
  - Rematches remain available without duplicating rewards.
  - Noncanon field guide and diary entries. Zero story flags changed.

## Verification

See [evidence.txt](evidence.txt). Run on Windows with Godot `4.7.2.stable.official.ed1daf0bf` and GUT `9.7.1`:

- `spec/v3/tools/validate.py` — passed
- `docs/m00/check.py` — 8/8 OK
- `tools/art/build.py --check` — passed
- `tools/art/pack.py --check` — passed
- Full GUT suite (`res://tests`, including `test_quests.gd` 15/15) — **11 scripts, 135/135 passed, 5,444 asserts**
- `test_combat.gd` at 30 FPS — **17/17 passed** (121 asserts)
- `test_combat.gd` at 60 FPS — **17/17 passed** (121 asserts)

## Backlog coverage notes

- `03-01–09`: Reached campaign maps, Cedar Hollow secret route, landmarks/chests, village road travel, minimap/map markers. Developer room stays locked for epilogue/M12.
- `03-10–17`: Local watch periods, weather overlays, four puzzles, slime-only passage, fishing, three optional noncanon rare challengers, regional landmarks.
- `03-18–25`: Environmental lore, trader schedules with honesty-box fallback, free roam.
- `04-02`, `04-06–17`, `06-10–12`, `14-05`: Twenty branching requests, claim-derived bonds, diary rubbings, form/companion lines, validated quest catalog.

## Known gaps & deferred checks

- Manual graphical playtests, fresh screenshots, timed 6–8 hour side-content pacing runs, and Windows x64 release export with M10 content remain deferred until the presentation/QA pass.
- Licensed canon verification, M05 character animation approvals, physical controller checks, and franchise/asset distribution rights remain open.
- Rollback point before M10: `c3bb936` (M09). M08 rollback: `75fd91d`.
