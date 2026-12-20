# M05 · Character art pipeline

Surya Rao · LucidForge Studios · Private review · 2026-12-20

[Open the full lineup](lineup.png) · [Per-stage checks and decisions](reviews.csv) · [Test evidence](evidence.txt)

![Sealed dragon in the character gallery](dragon.png)

## Review the designs

Open **Character art** from the title screen. The gallery includes story spoilers. It runs separately from the cave, trial and saves. Slime remains the only live player form. To review outside Godot, extract `builds/TempestOrigins-M05-Art.zip`. Start with `lineup.png`, then open each folder's `review.png`. Native strips and pivot metadata sit alongside the proof. The lineup scales large figures down to fit. Use the individual proof and gallery for pixel checks.

| Action | Keyboard | Controller |
|---|---|---|
| Previous or next study | Left or Right | D-pad left or right |
| Change facing | Up or Down | D-pad up or down |
| Cycle expression, first removing an equipped mask | Enter | A |
| Toggle aligned gear | G | RB |
| Inspect silhouette | S | Y |
| Switch between native game pixels and enlargement | Z | X |
| Preview aura or eligible weapon finish | A or W | LB or left stick click |
| Return to title | Esc | B |

The mouse wheel changes studies. Click the portrait to change expression or a direction label to pick a view. The game viewport is 480 × 270. At 960 × 540, each game pixel covers two display pixels per axis even in the 1× view. Large bosses already appear at native scale.

[Human study](human.png) · [Shizu with mask](shizu.png) · [Named Benimaru with aura and alternate metal](benimaru.png) · [Side silhouette at game scale](native.png)

## What needs approval

All 29 revision 01 studies await review. The supplied [silhouettes](../../spec/v3/references/character_concepts.png) and [21 briefs](../../spec/v3/data/characters.json) informed the private adaptations. The network proxy rejected all 19 distinct candidate character URLs. The responses establish neither page validity nor visual accuracy. Licensed Season 1 episodes 1–15 and timecodes remain outstanding. No outside artwork, dialogue or audio was imported.

1. Compare front, both profiles and back with the matching early story stage. Check hair, eyes, horn placement, handedness, clothing, palette and readable silhouette. Examine small figures at game scale. Record episode and time separately from the owner decision.
2. Prioritize cave slime, sealed Veldora, Shizu's mask and scar, and the post-Shizu form. Review Rigurd and all six ogres before and after naming. Keep Orc Lord, Disaster and successor separate. Check each row's specific question in [reviews.csv](reviews.csv).
3. Record the owner's decision against the precise revision and digest. A changed study requires fresh review. Keep source evidence, permission to animate and permission to distribute independent. All art remains private pending rights clearance. The [board](../../spec/v3/TASKS.md) retains all open link, canon, pack license and hardware tasks.

## Feature coverage

| Backlog | Working M05 scope | Still open |
|---|---|---|
| 10-01 to 10-03 | Four views for 29 stages and 145 distinct 128 × 128 expression frames | Licensed comparisons, owner sign-off, motion and gameplay integration |
| 05-05 to 05-10 | Stage outfits, mask, cloak and accessory layers on selected poses, weapon recolor and optional aura | Equipment progression and persistent customization in later milestones |
| 14-22 | Source regeneration checks, registration, frame validation, approval gate, combat timing and packed gallery boot | Review each production motion sheet and recheck layer alignment |

All 304 backlog rows retain their original contents and status. No chapter or save migration is included.

## Authoring and export

Use standard Godot 4.7.2 and Python 3.11+. The existing free Pillow 13.0.0 installation (MIT-CMU) is pinned in [requirements.txt](../../tools/art/requirements.txt) for CI and art tools. It is absent from the game. The Godot, Dialogue Manager and GUT pins remain unchanged.

- Edit the palette and stage definitions in `tools/art/designs.py`. Integer drawing commands live in `ink.py`, `turns.py` and `portraits.py`. Regenerate with `python3 tools/art/build.py`. This rewrites four atlases, the JSON catalog and the lineup. It leaves owner decisions untouched.
- Run `python3 tools/art/build.py --check` and `python3 tools/art/pack.py --check` for read-only checks. Changes invalidate the corresponding review digest. Preserve prior decisions in version control, advance changed revisions, reset those reviews to pending and record fresh digests with the packer's digest function. The gallery catalog always labels studies pending. Only the separate review ledger controls the exporter.
- Run `python3 tools/art/review_bundle.py` to reproduce the review ZIP. Each study contains base, equipment, equipped, portraits, an optional portrait mask, review board and local JSON. Strip order is front, left, back, right. Expressions are neutral, happy, concerned, angry and sad.
- Use 32 × 48 for humanoids, 24 × 24 for slime, 64 × 64 for wolf and shield-bearing successor, 96 × 96 for Ifrit and Orc Lord, 112 × 112 for Disaster and 160 × 160 for sealed Veldora. Feet use a bottom-center pivot with one clear row under the stance. Use binary alpha and nearest filtering. The current studies use 13–23 colors each.
- After explicit turnaround approval, supply transparent RGBA frames under `FRAMES/idle/front/00.png` and corresponding clip and direction folders. Run `python3 tools/art/pack.py --stage ID --source FRAMES --output OUT`. The packer checks the recorded digest and owner decision before reading motion input. It emits PNG and JSON with eight columns and four rows per clip, leaving unused cells transparent.

| Clip | Frames | Authoring FPS |
|---|---:|---:|
| Idle | 4 | 6 |
| Walk | 6 | 10 |
| Run | 6 | 14 |
| Attack | 8 | 12 |
| Cast | 6 | 12 |
| Hurt | 3 | 12 |
| Defeat | 6 | 10 |

Cast, hurt and defeat speeds are provisional. The attack's zero-based indices 2 and 3 correspond to the active phase. `PoseClock` maps each existing Strike phase to presentation frames and never writes hitboxes. A neutral geometric fixture exercises all 156 frame placements. No character motion was authored before approval.

## Verification and handoff

`python3 tools/ci.py --export` passed clean imports, 8 planning tests, 68 GUT tests with 2,151 assertions, all 17 combat checks at each of the 30 and 60 FPS caps, deliberate runner failure detection and Windows x64 packaging. Both ZIP archives passed integrity checks. All three Windows archive entries match the staged files byte for byte. See [evidence](evidence.txt) and local `builds/logs/`.

The first full run caught a redraw of an empty test hazard during respawn. Replacing the empty test dictionaries with valid pool fixtures resolved it without changing combat. Interactive testing caught a detached gallery trying to read its viewport after exit. The fix keeps the viewport through the event. Repeated exits passed in the final packed build.

The Linux Godot runtime opened the exported PCK in an isolated network namespace. Keyboard playtesting covered Veldora, unmasking Shizu, changing expression and facing, exiting twice, entering the cave and [opening Great Sage](return.png). The source playtest also covered weapon finish, aura and native silhouette. The virtual display reported unavailable VSync. No script errors remained in the final playtest.

On target hardware, extract all three files from `builds/TempestOrigins-M05-Windows.zip` together. Launch `TempestOrigins.exe` offline. Confirm gallery readability at native game scale, physical pad navigation, repeated return to title, cave combat and trial input. Native Windows execution and physical controller checks remain open.

Changes include `tools/art/`, `game/art/`, `game/assets/studies/`, `game/data/art_studies.json`, title and scene routing, export configuration, project version, GUT coverage, planning checks, CI and the V3 tracking documents. The pre-M05 rollback point is `919df34`. Fixture fix `23895ab` and implementation `9883a1d` are local. M06, the playable chapter 1 vertical slice, awaits owner approval.
