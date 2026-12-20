extends Node
## No playable chapter or skill is granted by importing a planning definition.

const SCHEMA := 2
var checkpoint_safe := false
var state := initial()


func initial() -> Dictionary:
	return {
		"schema_version": SCHEMA, "chapter_id": "prologue", "map_id": "modern_world",
		"spawn_id": "entry", "player": {"hp": 100, "mp": 40, "level": 1},
		"skills": [], "forms": [], "inventory": {}, "quests": {}, "flags": {},
		"buildings": {}, "companion": "", "playtime": 0, "equipment": {},
		"relationships": {}, "cooldowns": {}
	}


func snapshot(slot: int) -> Dictionary:
	var result := state.duplicate(true)
	result.slot = slot
	return result


func restore(data: Dictionary) -> void:
	state = data.duplicate(true)
	state.erase("slot")
	checkpoint_safe = false
	EventBus.checkpoint_loaded.emit(int(data.slot))
