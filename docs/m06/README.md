# M06 · Second Life and Storm Dragon Cave

Surya Rao · LucidForge Studios · Private vertical slice · 2026-12-21

![The station at sunset](rain.png)

[Verification log](evidence.txt) · [Canon and rights ledger](canon.csv) · [Open decisions](../../spec/v3/TASKS.md) · [M05 art approvals](../m05/reviews.csv)

## Start and resume

Extract all three files in `builds/TempestOrigins-M06-Windows.zip` together. Run `TempestOrigins.exe` on Windows x64. For the project build see the [workspace instructions](../../README.md).

Choose **New game** and an empty slot. Once you have a save, **Continue** opens the most recently modified readable slot. **Save slots** opens any of five slots. Empty slots start new stories. Occupied slots resume their checkpoints. There is no in-game deletion or overwrite of an occupied slot with a new story. **Practice** and **Character art** have no campaign rewards.

The game saves on starting a slot, awakening, changing cave rooms, entering or clearing the optional challenge, making the pact and leaving the chamber. Rest at an aqua crystal outside combat to record additional progress. Each rest restores HP and MP and resets temporary effects. Defeat, manual reload or returning from the title restores the last checkpoint. Changes since that checkpoint can be lost. An unreadable primary with a good backup offers explicit recovery. A completed slot reopens its recap.

| Action | Keyboard or mouse | Controller |
|---|---|---|
| Move and run | WASD and Shift | Left stick and RB |
| Interact and advance | Enter, click for dialogue | A |
| Select and confirm | Arrows and Enter | D-pad and A |
| Skip speech with confirmation | Esc then Enter | B then A |
| Attack and charge | J or left click, hold K or right click | X, hold Y |
| Dodge, guard, lock | Space, L, Tab | B, LB, right stick click |
| Predator and Great Sage | G and T | D-pad down and left stick click |
| Equipped skills | Q, E, R, F | RT with X, Y, A, B |
| Map and field guide | M then Tab | Back then right stick click |

Remaps take priority. Check the actual slot labels. Skipping stops at decisions. During dialogue, menus and duets, the simulation pauses. Choose **Reload checkpoint** from the map to leave a difficult encounter.

## Route with spoilers

1. **Second Life.** Walk east along the [platform](platform.png). Speak to the clerk, check the timetable or return a call before the crossing. All three are optional. Esc opens the platform menu. Memories can change the closing line. Combat becomes available after [awakening](awake.png).
2. **Cave Entrance.** Gather the green herb. Follow the green map dot to the amber beetle. A charged blow breaks through its shell. At or below 25% HP, or after defeating it, approach the violet mark and use Predator. Stand at the gold ring east of the bridge and cast Body Slam.
3. **Mirror Pool.** Cast Water Blade from the blue ring, then absorb a web spider if you still need Sticky Thread. Reach the east passage by walking north off the bridge and around the upper shore. At the violet pool, you can elect to fight the serpent for a scale. No practice preset, recipe or finisher carries over.
4. **Echo Depths.** Move north around the lake and cross the upper path. Turn south into the [brood keeper encounter](keeper.png). Avoid the red lanes. The keeper shifts from a single shot to a split shot and a three-way fan. Watch for the hatchling. Rest nearby when clear, then follow the lower path east. Use Sticky Thread at the lilac ring. If a skill is missing from your four slots, equip it in Great Sage.
5. **Sealed Chamber.** Enter the gold circle and [speak with Veldora](pact.png). Ask about his prison and solitude for optional relationship points. Offer friendship, choose how to describe your bond and complete the conversation. The shared name, Rimuru's naming and the pact are fixed. Take the east passage around the central crystal and confirm departure for the [forest-edge scene](dawn.png) and [recap](recap.png). Chapter 2 stays locked.
6. **Four notes for a friend.** Each room has a gold echo stone. Some sit beyond a narrow slime gap. Follow the [visible phrase](duet.png) with the arrows or D-pad. Enter replays it and Esc leaves it. There is no time limit on answering. All four give one echo pearl. Collect them before the pact for an extra exchange. Neither this quest nor the serpent blocks the ending.

## Scope and evidence

| Backlog | Implementation and check |
|---|---|
| 04-01 to 04-05 | One-way prologue, fixed pact, branching conversations, optional echo quest, skippable original scenes. Tested pause, decisions, cancellation, repeat claims and recap reload. |
| 03-04 | Four authored rooms with field goals, map guidance and safe anchors. Grid tests cover objectives and patrols. Actual casts check skill, position and resource cost. |
| 09-17 | Chapter-only keeper phases at 70% and 35%, shared warning and projectile angles, hatchling and optional serpent. Test phase transitions, cleanup and retry. |
| 12-01 to 12-03 | Title, five slots, Continue and backup recovery. Tests cover invalid state, held progress, equipment, mastery, absorption claims and rewards. |

The 304-row backlog and authoritative chapter, map, character and skill definitions remain unchanged. Scope stops at the first chapter. Stage outcomes, dialogue, art and the field exercises remain private adaptations. See [the ledger](canon.csv) for specific outstanding checks. No new tool, package, franchise media, copied dialogue or third-party asset was obtained. Existing Godot and add-on pins remain unchanged. The M05 per-study animation review still applies.

## Test results and limits

The clean export gate passed 82 GUT tests and 2,343 assertions, including 14 chapter tests. All eight planning checks passed. All 17 combat tests passed again under each 30 and 60 FPS cap. The deliberate failing test returned the expected nonzero status. CI imported the project twice and booted the exported title, prologue, chapter, gallery and trial. All three ZIP entries match the staged files byte for byte.

- In an isolated Linux Godot profile, keyboard play covered the platform, [herb lesson](herb.png), all three field skills, real-time keeper fight, crystal save, optional conversations, pact and forest exit. That expedited run recorded **3 min 32 sec** with dialogue skips, no echo stones and no serpent. The later duet and tutorial refinements were checked separately. The 5-minute prologue and 20-minute cave targets remain unverified and the critical path may be too short.
- The final exported PCK used a copy of that run's pre-pact checkpoint with networking isolated. I solved the chamber duet, reviewed [the choices](choice.png), took the alternate bond, completed the pact, checked the [quiet scene](quiet.png) and [recap](recap.png), loaded the [completed slot](bond.png) and started a fresh second slot through the herb lesson. The virtual display lacked VSync. The audio driver was muted, so sound quality still needs listening tests.
- The first playthrough exposed framing and marker overlap in the dragon scene. The final build frames the face and places the last echo on the south bank. Automated tests also cover declining or winning the pit, canceled and incorrect notes, death rollback and the four-stone reward. The optional serpent victory test exercises the outcome using a win fixture. The combat suite exercises the actual boss phases.
- On Windows x64, test fresh offline launch, saves and explicit recovery, physical controller focus, combat remapping, difficulty, audio, frame pacing and monitor scaling. Collect first-time playthrough durations with dialogue, optional content and retry counts recorded separately. Native Windows and hardware checks are pending.

## Changes and rollback

The story lives in `game/chapter/` and `game/world/maps/modern_world.tscn`. Routing, title, saves, cave HUD, Sage guidance, encounter and warning rendering integrate it into existing systems. `game/tests/test_chapter.gd` and `tools/ci.py` exercise the new flow. The asset registry, validation, board, change log and decision log are updated.

The pre-M06 rollback commit is `1e6ac2b`. Save infrastructure is in `5465164`, story and gameplay in `e226786` and tests and export checks in `f2ce91f`. Preserve M06 saves separately before trying an earlier build. M05 only understands prologue checkpoints. M07 Companions and customization awaits approval.
