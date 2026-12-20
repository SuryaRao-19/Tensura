# World structure
24 authored maps; topology in data/world.json and references/world_map.png. This is compressed gameplay geography, not a claim about official distances. Hub: goblin_village, renamed Tempest after story flag. Every map has a named entrance, return portal, checkpoint, navigation region, collision layer and optional discovery. Use TileMapLayer, Y-sort and separate overhead layer. No procedural main story.

- **modern_world** (24×16 tiles): chapter prologue; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **cave_entry** (48×32 tiles): chapter c1; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **cave_pool** (48×32 tiles): chapter c1; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **cave_depths** (64×40 tiles): chapter c1; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **veldora_chamber** (40×32 tiles): chapter c1; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **jura_path** (64×48 tiles): chapter c2; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **goblin_village** (64×48 tiles): chapter c2; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **wolf_glade** (48×40 tiles): chapter c2; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **trade_road** (64×40 tiles): chapter c3; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **dwargon_gate** (48×32 tiles): chapter c3; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **dwargon_market** (64×48 tiles): chapter c3; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **smithy** (24×20 tiles): chapter c3; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **forest_camp** (48×32 tiles): chapter c4; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **ifrit_arena** (40×32 tiles): chapter c4; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Boss arena: lock exits only during fight; restore on defeat.
- **ogre_ruins** (64×48 tiles): chapter c5; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **training_ground** (32×24 tiles): chapter c5; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **marsh_gate** (64×48 tiles): chapter c6; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **lizard_camp** (48×32 tiles): chapter c6; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **marsh_crossing** (64×48 tiles): chapter c6; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **battlefield** (80×56 tiles): chapter c7; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **orc_arena** (48×40 tiles): chapter c7; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Boss arena: lock exits only during fight; restore on defeat.
- **council** (32×24 tiles): chapter epilogue; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **secret_grove** (40×32 tiles): chapter c5; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
- **developer_room** (24×20 tiles): chapter epilogue; entry/exit markers, one landmark, one optional interaction, safe spawn outside enemy aggro. Keep traversal under 90 seconds between critical objectives.
## Hub progression
Stage 0 tents; stage 1 repaired shelters and wolf pens; stage 2 smithy and market; stage 3 training and research; stage 4 council and festival. Buildings: council, smithy, workshop, market, training, research, residence, tavern, storage, farm, stable, infirmary. Upgrade costs use wood/stone/ore; main story grants enough resources. Changes persist as building stage IDs, not serialized nodes. Fast travel only to discovered safe anchors. Day/night cosmetic initially; NPC schedules cannot block critical quests.
