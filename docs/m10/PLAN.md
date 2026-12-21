# M10 · Side quests and exploration

Scope follows [the prompt](../../spec/v3/prompts/M10.md), [PRD](../../spec/v3/docs/01_PRD.md), [world](../../spec/v3/docs/05_World.md), [systems](../../spec/v3/docs/08_Systems.md), [architecture](../../spec/v3/docs/09_Architecture.md) and [M00 mapping](../m00/implementation.md). Preserve [all 304 IDs](../../spec/v3/data/feature_backlog.csv). No change to mandatory story, later arcs, M11 presentation or M12 endgame. The optional 6–8 hour target needs timed testing.

## Coverage to verify

- 03-01–09 regions, semi-open maps, secrets, caves, dungeons, chests, fast travel, map and minimap. Reuse reached M09 maps and cave history. Respect world.json edges, the C5 Jura grove gate, named spawns, safe returns and one-way prologue. Reserve the developer room for after credits and M12.
- 03-10–17 weather, day/night, puzzles, form traversal, gathering, rare monsters, regional populations and landmarks. Plan deterministic local conditions, a slime shortcut with safe exit, fishing waters and optional noncanon challengers. Keep presentation work separate.
- 03-18–25 environmental lore, schedules, chapter changes, mount, fishing, hidden merchants, collectibles and free roam. Give every scheduled contact a fallback. Never require grinding.
- 04-02 twenty original side quests. 04-06–17 choices, optional talks, relationships, backstories, flashbacks, recaps, journal, lore, consequences, optional scenes, contextual dialogue and form reactions. 06-10–12 bonds, companion requests and talks. 14-05 quest data. Reuse M07 party, M08 inventory and M09 saves, EventBus and field UI.
- [Canon and rights](../m09/canon.csv) remain open. Supplementary stories are original and provisional. Respect Shizu before human form, ogre naming before recruitment, both Geld identities and the pre-Milim endpoint. No later powers, copied dialogue, unlicensed downloads or new runtime dependencies. Track episode/time or edition/page and approvals separately.

## Small independently pushed slices

1. Author a 20-row JSON request catalog, validate stable IDs, map, gate, speaker, item, action and text, add targeted checks. Include it via tools/prepare.py and Registry.
2. Add event-driven quest state, branch receipts and one-time capacity-safe rewards under game/quests. Test invalid and repeated operations.
3. Persist optional records in Chronicle with backward-compatible M09 reads. Validate gates and receipts. Roll back inventory and progress on failed writes.
4. Hook up an optional journal, acceptance, location hints, field interactions, dialogue choices, claims and map cues in Journey. Test a complete side route without story advancement.
5. Expand exploration via discovered routes, schedules with fallback and a hidden grove. Verify exits, chapter locks and replay after credits.
6. Deepen individual activities, companion consequences, puzzles, regional secrets, rare encounters and optional bosses. Split each into a separate tested checkpoint. Review remaining IDs before declaring coverage.
7. Maintain TASKS, CHANGELOG, decisions, provenance and acceptance matrix. Defer manual graphics, screenshots, timed playthrough, full regression and exports per owner. Stop for M10 approval before M11.

## Contracts

Catalog JSON uses an array with id, title, speaker, gate (completed Road stop), map, action, hint, opening, two choices, two corresponding outcomes and reward (Goods item ID). Reject duplicates, dangling references and invalid stages. Use immutable Registry definitions. Save plain JSON under quests in a story slot. Missing optional data means inactive. Each ID moves inactive → active → completed → claimed with a validated decision. Keep nontradeable evidence separate from inventory. Validate space before inserting rewards, save only at safe checkpoints and roll back failures. Journal hints must survive departure and return. Do not modify practice files or canonical flags. Use offline GUT checks for each change.
