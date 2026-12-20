# M03 · Action combat and enemy AI

Private playtest for Surya Rao · LucidForge Studios · 2026-12-20

![The serpent locks a lunge while the red lane shows the danger area](trial.png)

## Play

Extract all three files from `builds/TempestOrigins-M03-Windows.zip` into one folder and run `TempestOrigins.exe`. For Linux, use the [source setup](../../README.md). **Explore the cave** starts the existing four-room survey. **Serpent trial** starts a separate training encounter. No campaign slot, chapter, quest, item or skill is awarded. Leaving resets the session.

| Action | Keyboard and mouse | Controller |
|---|---|---|
| Walk and run | WASD and Shift | Left stick and RB |
| Aim | Point and click, or auto-aim with keys | Right stick |
| Light combo | J or left click | X |
| Heavy | Hold K or right click for 0.5 s, then release | Hold and release Y |
| Dodge | Space with movement or current facing | B with movement or current facing |
| Guard and parry | L | LB |
| Lock or release | Tab or middle click | Right stick click |
| Interact or retry | Enter | A |
| Pause and map | M or Esc | Back or Start |
| Field guide while paused | Tab | Right stick click |

Settings offers Relaxed, Normal and Hard. Difficulty scales enemy HP and damage while preserving warning timing. Rebind the five combat keys under **Settings → Combat keys**. The HUD follows changes. Mouse, movement and pad layouts remain fixed for this milestone.

Chain light attacks by pressing again near the end of recovery. A dodge cancels recovery. Guard within 120 ms of impact or evade through a hit to prime a critical counter. A held guard reduces ordinary damage but a lunge can break it. Break green crystals to heal. The aqua bar under HP shows dodge readiness.

- **Cave survey** — approach the bridge to find a beetle. Its shell resists light blows during pursuit. Sidestep webs or expect slower movement. The elite spider in Echo Depths calls one hatchling. The Sealed Chamber remains peaceful. Set an aqua anchor with Enter. A retry keeps discoveries and resets enemies and hazards. Ordinary transfers keep HP and reset temporary combat state.
- **Serpent trial** — leave the red lane, attack during recovery and avoid the green poison pools. The boss changes patterns at 70% and 35% HP. Each transition clears hazards. After victory or defeat, Enter restarts and Esc returns to the title.

[Remapped strike](strike.png) · [Field guide](guide.png) · [Phase three](phase3.png) · [Victory](victory.png)

## Engineering scope

| Backlog | Implemented and exercised | Follow-up |
|---|---|---|
| 01-01–12, 01-15–22 | Timed attack phases, one victim claim per strike, directional aim, defense, critical counters, knockback, poison, webs, recovery, feedback, breakable healing crystals and environmental hazards | Review attack readability and balance with final animation |
| 01-13–14, 01-23–25 | Damage formula includes clamped multipliers. Beetles have a specific heavy weakness. | Elemental loadouts, skill and companion combos and ultimate integration depend on progression and later unlocks |
| 01-26–29 | Phase transitions, three difficulty choices, lock-on and training | Collect first-time player timing and feedback |
| 09-01–18 | Patrol, detection, chase, retreat, melee defense, web shots, a nearby ally alert, a one-time reinforcement, an elite variant, distance-dependent boss attacks and a short field guide | Test more group layouts, expand the guide with the campaign roster and review narrow corners |

The original [304-row plan](../../spec/v3/data/feature_backlog.csv) stays intact. The trial is noncanonical. Absorption and Sage remain gated. All new art and sound entries in the [registry](../../spec/v3/data/asset_registry.csv) are private prototypes. No new add-ons or external assets were used. Existing [canon, license and art reviews](../../spec/v3/TASKS.md) remain open.

- `game/combat/` contains command bindings, strike timing, player defense, enemy states, encounter resolution, pixel masks and combat effects. Simulation runs at 60 physics ticks/s. One strike timeline drives the drawn arc and hit checks. The 40 ms hold affects player animation only.
- `game/world/`, `game/actors/player/explorer.gd`, `game/ui/` and the settings and scene services integrate movement, menus, room lifetimes and retries. `tools/cavern_art.py` now regenerates the arena as well as the four atlases. `game/audio/combat_cues.gd` synthesizes six sounds locally.
- `game/tests/test_combat.gd`, `test_shell.gd`, `tools/ci.py` and `docs/m00/check.py` cover behavior, packaging and registry integrity.

## Verification

Source commit `f41493c`. The pre-M03 rollback point is `9bace69`. To undo this milestone, revert the M03 review commit first and the source commit second.

Run `python3 tools/ci.py --export` on the prepared cloud machine. See the [captured output and package hashes](evidence.txt). The clean run passed eight planning tests and 41 GUT tests with 341 assertions. The isolated negative control returned 1 as expected. Both 30 and 60 FPS headless caps passed the same 17 combat tests and 121 assertions each. These runs check behavior under frame caps. They do not benchmark GPU performance.

Coverage includes input buffering, combo and cancel timing, 39.6 px dodge distance at two step sizes, immunity and cooldown boundaries, pause, friendly-fire rejection, parry, status expiry, key persistence, simulated pad input, walls, warnings, a safe lunge lane, phase cleanup, local hitstop, an elite summon, death, anchor restoration and victory without campaign changes.

Linux window checks included rebinding J to U, landing a strike, retrying after defeat, opening the field guide and restoring defaults. With networking isolated, the exported PCK loaded in Linux Godot, entered the trial, paused, reached phase three, retried after defeat and cleared Normal with 52 HP. The ZIP passed integrity and Windows x64 header checks. Native Windows execution remains pending.

## Outstanding checks

- Normal could be cleared with repeated light attacks following an opening guard and heavy input. Review recovery and positioning incentives before campaign integration.
- Test Windows offline launch, physical controller drift and reconnect, mouse aiming, reduced motion and frame times on target hardware. Linux used software rendering without V-Sync and dummy audio. Audibility and mix still need review.
- Review actor silhouettes, map corners, overlapping warning lanes and final animation timing. General input remapping and broader accessibility work remain on the board.

Stop for owner review before **M04 · Predator, Sage and skills**.
