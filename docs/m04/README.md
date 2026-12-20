# M04 · Predator, Great Sage and skills

Surya Rao · LucidForge Studios · Private playtest · 2026-12-20

![Great Sage reports a web spider’s HP, weakness and absorption reward](sage.png)

## Playtest route

Extract all three files from `builds/TempestOrigins-M04-Windows.zip` together. Run `TempestOrigins.exe` on Windows x64 or follow the [Linux setup](../../README.md).

1. Choose **Explore the cave**. Move east with D. Tap Q for Water Blade, or hold K and release a charged attack. Leave the beetle at 25% HP or lower, or defeat it.
2. Approach the violet mark and press G. Predator grants a material, a point and Body Slam. The first open slot fills automatically. The same spawn cannot pay twice in a survey. Check the spider across the bridge for Sticky Thread. The elite and its hatchling in Echo Depths hold two more discoveries.
3. Open Great Sage with T. Select enemies with up and down, and change tabs with left and right. Under **Skills**, select a skill, press Enter, pick a slot and confirm. Equipping a slotted skill swaps the two slots. Cooldowns follow the skill.
4. In **Branches**, spend points on successive ranks and toggle learned traits with Tab. Save a preset in **Builds**. Respec for free at a room entrance, an aqua anchor or in the trial. A preset referencing refunded traits stays unavailable until those traits are learned again.
5. Return to the title through the map menu. Choose **Serpent trial** and open T immediately. In **Synthesis**, preview an ingredient pair and confirm with Enter a second time. Esc cancels. Equip a new skill from **Skills** before resuming.
6. For the hidden finisher, put Wind Cutter in R. Land Water Blade, Sticky Thread and Wind Cutter at range. Three gold marks under the boss bar indicate a full charge. Equip Tempest Burst, approach within 132 px and cast. It costs 12 MP and spends the charge. The trial never grants story progress.

[Absorption](absorb.png) · [Water Blade](water.png) · [Branches](branches.png) · [Synthesis](synthesis.png) · [Loadout](loadout.png) · [Tempest Cutter](cutter.png) · [Finisher](finisher.png)

| Action | Default keyboard | Controller |
|---|---|---|
| Great Sage, pause and resume | T | Left stick click |
| Predator | G within 48 px | D-pad down |
| Four active skills | Q, E, R, F | Hold RT and press X, Y, A, B |
| Form check | C | D-pad up |
| Navigate Sage | Arrows, Enter, Esc | D-pad, A, B |
| Equip or remove learned trait | Tab | X |
| Aim skills | Nearest visible enemy or Tab lock | Right stick or lock |

Existing combat remaps keep priority. If a skill key conflicts, the game chooses a free number key. The active slots and Sage prompt display their current keys. See [M03](../m03/README.md) for basic combat controls.

## Progression and boundaries

| Backlog | Working in M04 | Remaining scope |
|---|---|---|
| 02-01–03, 02-10, 09-19 | Player-triggered absorption, one reward per stable spawn ID, health, capacity and visibility checks. Offline Sage scans, advice and echo hints. | Reviewed campaign timing, scripted exceptions and quest integration |
| 02-04–09, 02-16–20, 02-25 | Six branches of five successive ranks, two presets, free refunds, four active slots, two to four traits, cooldowns, MP and mastery bonuses | Campaign persistence, full skill and passive roster, settlement research hall |
| 02-11–13, 02-21–24 | Elemental interactions, damage resistance, four enemy discoveries, five training recipes, skill reference, mastery milestones and trial-only finisher | Remaining campaign recipes, detailed evolution paths, encyclopedia and balance review |
| 02-14–15, 05-01–04 | Slime gameplay and tested transformation rules. A simulated post-Shizu flag allows a larger collision shape with shared HP and cooldowns. | Human visuals, playable mimicry and equipment await the story and art pipeline. Wolf and extra forms stay sealed pending canon review. |

The survey starts with 100 HP and 40 MP. MP regenerates at 1 per second out of combat before bonuses. Active costs run from 4 to 12 MP. Body Slam uses the 4 MP floor. A skill gains at most three mastery points per room ID in a session and 12 in total. Each three add three power. A miss gives no mastery. Water primes lightning, and thread primes fire. Poison refreshes with a three-tick cap. A shield replaces any earlier shield.

Branch costs are 1, 1, 2, 2 and 3 points. Each rank strengthens that branch’s trait. Passive capacity expands at five and ten invested points. The Swordsman trait improves melee power without granting a sword. The Predator and Companion branches provide recovery on absorption and defeat respectively. No companion is recruited here.

The cave and arena keep separate session books. Room changes preserve MP, learned skills, cooldowns and claimed IDs. Retry refills MP and clears the finisher charge. Leaving for the title ends the session. Only confirmed training recipe IDs persist in a versioned `user://saves/training.json`. The game rebuilds ingredient counts on load without repeating unlock signals. A failed write leaves the in-memory ingredients and skill list unchanged. Invalid primary files block additional writes. The previous valid version is backed up. There is no training recovery menu yet. The five campaign slots retain the M01 prologue restrictions.

The trial offers ten initial skills, five synthesis results and one charge-gated finisher. These combinations are original practice content. The [30-skill seed](../../spec/v3/data/skills.json) and [304-feature plan](../../spec/v3/data/feature_backlog.csv) remain intact. Canon evidence, franchise rights and asset checks remain on the [board](../../spec/v3/TASKS.md). The runes and interface are original private prototypes pending approval. No dependency or license pins changed.

## Verification and rollback

Source commit `c171f84`. Pre-M04 rollback point `3069c06`. Revert the M04 review and implementation commits in reverse order to restore M03. The optional training file is separate from version control and ignored by M03.

- `game/skills/` contains progression, input, analysis, effect resolution and drawing. The encounter, combat scripts, explorer collision and world scene integrate these systems. `game/ui/sage_panel.gd` and the cave HUD handle the paused overlay and live slots.
- Registry validates metadata, costs and required effects. SaveService owns the separate training record. `game/tests/test_skills.gd` and `tools/ci.py` check behavior and release contents. The planning tests validate both new asset entries.
- [Captured output and hashes](evidence.txt) from `python3 tools/ci.py --export` show eight planning tests and 60 GUT tests with 703 assertions, including 19 skill tests. The 17 combat regression tests passed separately under 30 and 60 FPS caps. The negative control failed as expected. The Windows package passed content, PE header, boot and ZIP checks.
- Live Linux tests covered out-of-range rejection, a beetle absorption, a spider hit, Sage pause, synthesis, equipping and casting Tempest Cutter, recipe restoration on restart and a 46-damage Tempest Burst into phase two. With networking disabled, the exported PCK loaded, expanded passive capacity, recorded Venom Web, stored a preset and refunded all spent points. The Linux renderer used llvmpipe without V-Sync and dummy audio.

### Windows playtest checklist

- [ ] Launch offline on Windows x64 and confirm UI readability, frame timing, audio and keyboard remaps.
- [ ] Use a physical pad to test RT chords, focus, reconnect, aiming and Sage pause in combat.
- [ ] Check acquisition pacing, charge visibility and balance against the M03 repeated-light-attack strategy.
- [ ] Cancel and confirm synthesis, restart, check remaining ingredients and verify that campaign slots are unchanged.

M05 Character art pipeline awaits owner approval.
