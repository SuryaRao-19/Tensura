extends Node

var path := "user://settings.cfg"
const LEVELS := ["Relaxed", "Normal", "Hard"]
const DEFAULT_KEYS := {"light": KEY_J, "heavy": KEY_K, "dodge": KEY_SPACE, "guard": KEY_L, "target": KEY_TAB}
var keys := DEFAULT_KEYS.duplicate()
var difficulty := 1
var volume := 80
var reduced_motion := false


func _ready() -> void:
	var config := ConfigFile.new()
	if config.load(path) == OK:
		var saved: Variant = config.get_value("combat", "keys", {})
		if saved is Dictionary and valid_keys(saved):
			keys = saved
		var mode: Variant = config.get_value("combat", "difficulty", 1)
		if mode is int:
			difficulty = clampi(mode, 0, 2)
		var level: Variant = config.get_value("audio", "volume", 80)
		if level is int:
			volume = clampi(level, 0, 100)
		var reduce: Variant = config.get_value("display", "reduced_motion", false)
		if reduce is bool:
			reduced_motion = reduce


func apply(level: int, reduce: bool) -> Error:
	var config := ConfigFile.new()
	config.set_value("combat", "keys", keys)
	config.set_value("combat", "difficulty", difficulty)
	config.set_value("audio", "volume", clampi(level, 0, 100))
	config.set_value("display", "reduced_motion", reduce)
	var error := config.save(path)
	if error == OK:
		volume = clampi(level, 0, 100)
		reduced_motion = reduce
		EventBus.volume_changed.emit(volume)
	return error


func valid_keys(mapping: Dictionary) -> bool:
	if mapping.size() != DEFAULT_KEYS.size():
		return false
	var used := [KEY_W, KEY_A, KEY_S, KEY_D, KEY_M]
	for action: String in DEFAULT_KEYS:
		var code: Variant = mapping.get(action)
		if not code is int or code in used:
			return false
		if not (code in [KEY_SPACE, KEY_TAB] or KEY_A <= code and code <= KEY_Z or KEY_0 <= code and code <= KEY_9):
			return false
		used.append(code)
	return true


func key_label(action: String) -> String:
	return OS.get_keycode_string(keys[action])


func save_keys(mapping: Dictionary) -> Error:
	if not valid_keys(mapping):
		return ERR_INVALID_PARAMETER
	var previous := keys
	keys = mapping.duplicate()
	var error := apply(volume, reduced_motion)
	if error != OK:
		keys = previous
	return error
