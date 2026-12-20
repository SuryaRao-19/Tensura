extends Node
## Never promote orphaned temp files. Recovery from a backup is always explicit.

const SLOTS := 5
var directory := "user://saves"


func path(slot: int) -> String:
	return directory.path_join("slot_%d.json" % slot)


func _decode(file: String, slot: int) -> Dictionary:
	if not FileAccess.file_exists(file):
		return {}
	var json := JSON.new()
	if json.parse(FileAccess.get_file_as_string(file)) != OK or not json.data is Dictionary:
		return {}
	var data: Dictionary = json.data
	# JSON numbers are floats. Never compare unlike Variant types from untrusted input.
	if not data.get("slot") is float or data.slot != slot or not data.get("schema_version") is float:
		return {}
	if data.get("schema_version") == 1:
		data.schema_version = 2
		data.playtime = 0
	if data.get("schema_version") != GameState.SCHEMA:
		return {}
	for key: String in ["chapter_id", "map_id", "spawn_id", "companion"]:
		if not data.get(key) is String:
			return {}
	var map := Registry.lookup("maps", data.map_id)
	if not map or not Registry.lookup("chapters", data.chapter_id) or data.spawn_id != map.field("spawn"):
		return {}
	# Until M02+ provides reviewed routes and progression, accept only the initial checkpoint.
	if data.chapter_id != "prologue" or data.map_id != "modern_world" or data.companion != "":
		return {}
	for key: String in ["skills", "forms"]:
		if not data.get(key) is Array or not data[key].is_empty():
			return {}
	for key: String in ["inventory", "quests", "flags", "buildings", "relationships", "cooldowns", "equipment"]:
		if not data.get(key) is Dictionary or not data[key].is_empty():
			return {}
	if not data.get("player") is Dictionary or data.player.size() != 3:
		return {}
	if data.size() != GameState.initial().size() + 1:
		return {}
	for value: Variant in [data.player.get("hp"), data.player.get("mp"), data.player.get("level"), data.get("playtime")]:
		if not (value is int or value is float) or not is_finite(value) or value < 0 or floor(value) != value:
			return {}
	if data.player.level != 1 or data.player.hp < 1 or data.player.hp > 100 or data.player.mp > 40:
		return {}
	return data


func _write_verified(file: String, data: Dictionary, slot: int) -> Error:
	var out := FileAccess.open(file, FileAccess.WRITE)
	if not out:
		return FileAccess.get_open_error()
	out.store_string(JSON.stringify(data))
	out.close()
	if _decode(file, slot).is_empty():
		return ERR_INVALID_DATA
	return OK


func store(slot: int) -> Error:
	if slot < 1 or slot > SLOTS:
		return ERR_INVALID_PARAMETER
	if not GameState.checkpoint_safe:
		return ERR_BUSY
	var error := DirAccess.make_dir_recursive_absolute(directory)
	if error != OK:
		return error
	var file := path(slot)
	if FileAccess.file_exists(file) and _decode(file, slot).is_empty():
		return ERR_FILE_CORRUPT
	error = _write_verified(file + ".tmp", GameState.snapshot(slot), slot)
	if error != OK:
		return error
	if FileAccess.file_exists(file):
		error = DirAccess.copy_absolute(file, file + ".bak.tmp")
		if error != OK or _decode(file + ".bak.tmp", slot).is_empty():
			return ERR_FILE_CANT_WRITE
		error = DirAccess.rename_absolute(file + ".bak.tmp", file + ".bak")
		if error != OK:
			return error
	return DirAccess.rename_absolute(file + ".tmp", file)


func load_slot(slot: int, from_backup := false) -> Error:
	if slot < 1 or slot > SLOTS:
		return ERR_INVALID_PARAMETER
	var file := path(slot)
	var data := _decode(file + (".bak" if from_backup else ""), slot)
	if data.is_empty():
		return ERR_FILE_CORRUPT
	GameState.restore(data)
	return OK


func slot_status(slot: int) -> String:
	var file := path(slot)
	if not _decode(file, slot).is_empty():
		return "Prologue"
	if not _decode(file + ".bak", slot).is_empty():
		return "Backup available"
	return "Unreadable" if FileAccess.file_exists(file) else "Empty"


# Separate from the five campaign slots. Only noncanon training recipes persist.
func read_research(file := "") -> Dictionary:
	if file == "":
		file = directory.path_join("training.json")
	if not FileAccess.file_exists(file):
		return {"recipes":[]}
	var json := JSON.new()
	if json.parse(FileAccess.get_file_as_string(file)) != OK or not json.data is Dictionary:
		return {}
	var data: Dictionary = json.data
	if data.get("version") != 1 or not data.get("recipes") is Array:
		return {}
	var unique := []
	for id: Variant in data.recipes:
		if not id is String or not SkillBook.RECIPES.has(id) or id in unique:
			return {}
		unique.append(id)
	return {"recipes":unique}


func record_recipe(id: String) -> bool:
	var current := read_research()
	if not current.has("recipes") or id in current.recipes or not SkillBook.RECIPES.has(id):
		return false
	current.recipes.append(id)
	if DirAccess.make_dir_recursive_absolute(directory) != OK:
		return false
	var file := directory.path_join("training.json")
	var temp := file + ".tmp"
	var out := FileAccess.open(temp, FileAccess.WRITE)
	if not out:
		return false
	out.store_string(JSON.stringify({"version":1, "recipes":current.recipes}))
	out.close()
	if read_research(temp) != current:
		return false
	if FileAccess.file_exists(file):
		if DirAccess.copy_absolute(file, file + ".bak.tmp") != OK or read_research(file+".bak.tmp").is_empty():
			return false
		if DirAccess.rename_absolute(file+".bak.tmp", file+".bak") != OK:
			return false
	return DirAccess.rename_absolute(temp, file) == OK
