# M02 · Movement and maps

**Private build 0.2.0 · Surya Rao / LucidForge Studios · 2026-12-20**

[Verification log](evidence.txt) · [Milestone board](../../spec/v3/TASKS.md) · [Echo stone](echo.png) · [Survey menu](survey.png) · [Echo Depths map](depths.png)

![Mirror Pool from the exported package](pool.png)

Choose **Explore the cave**. Follow the worn stone paths and use the gold arrows to cross between Cave Entrance, Mirror Pool, Echo Depths and Sealed Chamber. The four gold echo stones are optional. Look for a narrow slit in the rock near the first stone. An aqua beacon sets the anchor for the survey menu. Returning to the title resets the survey. Campaign slots stay untouched.

| Action | Keyboard | Controller binding |
|---|---|---|
| Move | WASD | Left stick |
| Run | Hold Shift | Hold right shoulder |
| Passage, beacon or echo | Enter | A |
| Map and pause movement | M or Esc | Back, Start or B |
| Choose and confirm | Up/down, Enter | D-pad, A |
| Close map | Esc | B |

## Implementation boundaries

- **03-01–05, 03-13.** Four authored rooms use the V3 map IDs and dimensions, 48×32, 48×32, 64×40 and 40×32 tiles. The other 20 maps remain definitions for later milestones. Registry indexes all 28 directed or reversible links. The survey permits only the four c1 rooms. Prologue direction, chapter shortcuts and the post-credits room are tested as graph rules. The forest path stays closed. No campaign flags, combat, forms or powers unlock.
- **10-21.** Local ActionCommand input drives a CharacterBody2D with normalized eight-way motion, four facings, 90/130 px/s walk/run and 0.22 stick dead zone. Physics runs at 60 ticks. A small steering assist centers vertical digital input at a narrow opening. The camera smooths then rounds to integer pixels and clamps at room edges. Reduced motion removes smoothing, bobbing and transition fades.
- **03-08/09.** The survey map and minimap show only the current room. The pink dot is the player. White passages, gold echoes and aqua anchors are also identified in the menu. Session anchors support return travel without disk writes. M06 owns the story slice and playable save integration.
- **14-16/17/20/22.** The local CI gate boots the survey, runs all tests and checks all four maps and atlas imports in the Windows export. Six pending prototype entries were added to the asset registry. The M00 snapshot test checks them separately from the 87 missing production assets. The 304-row backlog remains byte-identical.

## Authoring and provenance

The [room plans](../../tools/caverns.txt) are hand-authored. One symbol covers 2×2 16 px tiles. A period is open stone, a colon marks the route, # rock, ~ water, C crystal and = bridge. E is the arrival marker, + the anchor, * the optional echo and angle brackets the portals. A g leaves only the right 16 px open for the slime. The baked atlas supplies ground and decoration. CaveMap builds tile collision, navigation polygons, named markers and the Y-sorted actor layer. CaveEffects draws the separate overhead animation.

Use `python3 tools/cavern_art.py` only to regenerate the four PNGs and corresponding scene definitions after editing plans. It overwrites those generated files. Pillow 13.0.0 (MIT-CMU) was already installed and is optional for authoring. The game and CI consume committed outputs. No new runtime package or external art was downloaded. The player is an original procedural prototype based on the supplied slime study. Echo texts and landmarks are original survey material. Character accuracy, external license checks and distribution rights remain open on the board.

## Verification and review

Source commit `eb856f7`. The pre-M02 rollback point is `b6e6a10`. Revert the review and source commits in reverse order to restore M01.

- Passed 8 planning tests and 24 GUT tests with 220 assertions. The separate deliberate failure returned 1 as expected. The new suite measures cardinal and diagonal displacement and tests input dead zone, bridge and water physics, a narrow passage, camera limits, menu pause, destinations, duplicate discoveries, both directions of all three transitions, the sealed exit and anchor recall. The 90-second check uses grid path lengths at walk speed, not timed player sessions.
- Linux keyboard playtest covered a hidden echo, checkpoint, bridge, return passage and survey menu. With the exported PCK in a network-isolated Linux Godot window, entered via the title, reached Mirror Pool and Echo Depths, recalled the entrance and exited normally. All four rooms were exercised in headless tests.
- Captures at 480×270 and 1920×1080 showed uniform 4×4 blocks at rest and after a movement input. This is a sampled scale check. The virtual display lacked V-Sync. Owner hardware performance and continuous motion still need review.
- Rebuild on Linux with `python3 tools/ci.py --export` using the [cached setup](../../README.md). The Windows ZIP contains the x64 executable, PCK and notices. Extract together. The native EXE was not run here.

### Windows checklist · pending

- [ ] Launch offline, enter the cave at 1× and 4× and check readability, edge snapping and smooth scrolling in all four rooms.
- [ ] Test physical stick drift, diagonals, run, interact, controller reconnection, menu selection and reduced motion.
- [ ] Visit every echo, walk both ways across every bridge, try a blocked bank, recall an anchor, check the sealed exit and confirm no campaign slot changes.
- [ ] Record frame timing, input latency, defects and art feedback before approving the next stage.

M03 action combat and enemy AI awaits owner approval.
