# M07 · Companions and customization

Surya Rao · LucidForge Studios · Godot 4.7.2 · Owner review

![Shuna linking Lotus Ward after a player hit](link.png)

[Verification log](evidence.txt) · [Canon and rights ledger](canon.csv) · [Open decisions](../../spec/v3/TASKS.md) · [All 304 commitments](../../spec/v3/data/feature_backlog.csv)

## Try a linked attack

1. Choose **Practice → Companions**. This exercise assumes the events through naming in Chapter 5. It contains spoilers and uses a separate profile.
2. Choose **Shuna** under Roster. Open Bonds for a [short conversation](shuna.png). Close with Esc. Press H once from Follow to enter Assist.
3. Run east toward the beetle. Press Q to hit it with Water Blade. While the target survives, press V within 1.6 seconds to link Lotus Ward. Watch the barrier and the eight-second support timer. The target must be within 160 pixels of the companion with a clear path.
4. Once safe, open P. Choose **Presets → Outfit kit**, then refine the look under Style. Choose Equipment and compare the three stat totals. Store the build in an empty slot, then try another ally. Recall the first slot to get your original party back.
5. Select **Field** for a fresh encounter at the entrance, pool, depths or [serpent pit](pit.png). The support timer carries across encounters and roster changes. M opens the map and the return-to-title menu.

In **Chapter 1**, P opens the slime wardrobe and a locked roster. Use a crystal to record the current palette, aura and title. Existing Chapter 1 records without a style still load with default colors. The campaign still ends at the forest. Why companions are locked there is documented in [the gate ledger](canon.csv).

## Controls

| Action | Keyboard | Controller |
|---|---|---|
| Party outside combat or Chapter 1 style | P | D-pad right |
| Call support or rescue a nearby ally | V | D-pad left |
| Cycle Follow, Assist and Hold | H | LT + D-pad left |
| Ride or dismount Ranga | N | LT + D-pad right |
| Switch slime and human in practice | C | D-pad up |
| Tabs and rows | Left or right, up or down | D-pad |
| Select or cycle, reverse a value | Enter, Backspace | A, X |
| Rotate preview, preview other form | Z, F | Y, LB |
| Close or dismiss dialogue | Esc | B |

Click a tab or row with the mouse. Click the preview to rotate and the footer to close. The keyboard column gives defaults. The field HUD displays replacement keys when a saved combat binding conflicts. [Chapter 1 controls](../m06/README.md) still apply to movement, guarding and strikes. Practice uses four cave skills and does not grant Predator rewards or trial research.

## The roster

![Ranga and the practice roster](roster.png)

| Companion | Original support action | Optional bond task |
|---|---|---|
| Ranga | Gale Fang staggers a regular target | Clear Entrance |
| Gobta | Tripwire snares and opens a counter | Link in Entrance |
| Benimaru | Ember Circle damages nearby foes | Clear Mirror Pool |
| Shion | Mountain Split delivers a heavy blow | Link in Depths |
| Souei | Shadow Thread binds a regular target | Link in Mirror Pool |
| Hakurou | Draw Cut delivers a critical heavy hit | Link in Serpent Pit |
| Shuna | Lotus Ward heals both partners and grants a barrier | Clear Depths |
| Successor Geld | Iron Shelter is reserved for verified postgame use | Locked |

One ally can be active. Follow stays nearby and fights engaged targets. Assist closes on enemies. Hold defends the current spot. Companions have no collision body. They use the map grid and can relocate to safe ground if stuck. An overlapping ally fades so the player stays visible. A downed ally recovers after two quiet seconds. Move within 38 pixels with clear sight to spend a support charge on rescue. [Ride Ranga](ride.png) as a slime outside combat when space permits. Riding increases travel speed by 35% and suspends ally attacks and support.

Each ally earns one mark for a link and one for a clear in each of four areas. Repeat encounters cannot duplicate those marks. Marks increase basic and support damage. Completing the displayed [personal objective](mission.png) adds three support power. Invite the ally to hear a first [original line](bond.png). Two marks unlock the second. These optional tasks never change story outcomes.

## Appearance and equipment

![Custom outfit in four directions](wardrobe.png)

- **[Outfit kits](presets.png)** apply ten coordinated combinations of the existing character study and independent layers. The last two unlock at one mark and a completed two-talk bond. Style lets you edit the palette, trim, mask, cloak, scarf, sword, aura and title. Restore original resets appearance without stripping equipment.
- **Rewards** include Bloom at two marks, Twin strike for a link and Pack leader for seven recruits. These are practice rewards. Chapter 1 offers eight slime colors, four aura settings and two titles.
- **[Equipment](gear.png)** grants melee, armor and skill modifiers in human form. The slots are weapon, body and two distinct accessories. Each recruited companion keeps an individual charm for travel, damage, defense or rescue.
- **Presets** store an ally, order, all charms, gear and appearance. They leave current HP, timers and form alone. The local practice profile saves on menu close and new bond marks. It keeps a validated backup. If the primary is damaged, the game tries the backup in read-only mode and leaves both files intact. Practice profiles live in Godot user data under `party_practice.json`. Form, active encounter and health reset on a new run.

## Scope and review

| Backlog | Implementation and boundaries |
|---|---|
| 01-24, 06-01–09, 06-13–15 | One ally, seven usable support kits, orders, timing, charms, recovery, mount and presets in practice. Later campaign encounters and recruitment scenes belong to M09. |
| 06-10–12 | Bond objectives and talks in practice. The campaign quest journal and wider side stories remain on the roadmap. |
| 05-01–04, 05-19 | Slime and post-Shizu human practice, clearance checks and change effect. Wolf transformation and additional forms await evidence. Riding Ranga does not unlock a form. |
| 05-05–18, 05-20 | Outfit combinations, gear, profile titles, build slots and achievement cosmetics. The ten kits reuse one human silhouette. Full production costumes and the endgame achievement system remain open. |

The four directional poses and portraits use M05 revision 01. They remain static pending individual turnaround and animation approvals. The [review ledger](canon.csv) records unverified stage details. Public repository visibility was explicitly approved by the owner, including the supplied kit and art. Franchise rights, license clearance and final character approval remain outstanding. No new runtime dependencies, external assets, services or downloads were added in M07.

## Build and rollback

See the [build instructions](../../README.md). The local export is `builds/TempestOrigins-M07-Windows.zip`. Extract its three files together. The Windows executable requires a native smoke test. Linux ran the [packaged practice scene](packed.png) with the pinned engine. Physical controller testing and balance across difficulties remain open.

Runtime changes are in [game/party](../../game/party), the player, Encounter, skill input, exploration, ChapterRecord, campaign, title, HUD, Sage, router and project version. Tests, export checks, the M00 registry check and the asset register accompany them. To compare against M06, check out `14682c819797405ed32322f3402791a726a6971d` in a separate worktree with an isolated user-data directory. Preserve current saves. M06 predates the optional style field. M08 Settlement and Economy awaits owner approval.
