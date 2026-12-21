extends Node

var path := "user://settings.cfg"
const LEVELS := ["Relaxed", "Normal", "Hard"]
const CONTRAST_MODES := ["Standard", "High contrast"]
const TEXT_SPEEDS := ["Instant", "Fast", "Normal"]
const DEFAULT_KEYS := {"light": KEY_J, "heavy": KEY_K, "dodge": KEY_SPACE, "guard": KEY_L, "target": KEY_TAB}
var keys := DEFAULT_KEYS.duplicate()
var difficulty := 1
var volume := 80
var music_volume := 75
var sfx_volume := 85
var ui_volume := 80
var reduced_motion := false
var shake_enabled := true
var reduced_flashes := false
var color_access := 0
var text_speed := 0
var crt_filter := false
var fullscreen := false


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
		for key: String in ["music_volume", "sfx_volume", "ui_volume"]:
			var bus_val: Variant = config.get_value("audio", key, get(key))
			if bus_val is int:
				set(key, clampi(bus_val, 0, 100))
		var reduce: Variant = config.get_value("display", "reduced_motion", false)
		if reduce is bool:
			reduced_motion = reduce
		var shake: Variant = config.get_value("display", "shake_enabled", true)
		if shake is bool:
			shake_enabled = shake
		var flashes: Variant = config.get_value("display", "reduced_flashes", false)
		if flashes is bool:
			reduced_flashes = flashes
		var contrast: Variant = config.get_value("display", "color_access", 0)
		if contrast is int:
			color_access = clampi(contrast, 0, 1)
		var speed: Variant = config.get_value("display", "text_speed", 0)
		if speed is int:
			text_speed = clampi(speed, 0, 2)
		var crt: Variant = config.get_value("display", "crt_filter", false)
		if crt is bool:
			crt_filter = crt
		var full: Variant = config.get_value("display", "fullscreen", false)
		if full is bool:
			fullscreen = full


func save_all() -> Error:
	var config := ConfigFile.new()
	config.set_value("combat", "keys", keys)
	config.set_value("combat", "difficulty", difficulty)
	config.set_value("audio", "volume", clampi(volume, 0, 100))
	config.set_value("audio", "music_volume", clampi(music_volume, 0, 100))
	config.set_value("audio", "sfx_volume", clampi(sfx_volume, 0, 100))
	config.set_value("audio", "ui_volume", clampi(ui_volume, 0, 100))
	config.set_value("display", "reduced_motion", reduced_motion)
	config.set_value("display", "shake_enabled", shake_enabled)
	config.set_value("display", "reduced_flashes", reduced_flashes)
	config.set_value("display", "color_access", clampi(color_access, 0, 1))
	config.set_value("display", "text_speed", clampi(text_speed, 0, 2))
	config.set_value("display", "crt_filter", crt_filter)
	config.set_value("display", "fullscreen", fullscreen)
	var error := config.save(path)
	if error == OK:
		EventBus.volume_changed.emit(volume)
		EventBus.presentation_changed.emit()
	return error


func apply(level: int, reduce: bool) -> Error:
	var prev_vol := volume
	var prev_reduce := reduced_motion
	volume = clampi(level, 0, 100)
	reduced_motion = reduce
	var error := save_all()
	if error != OK:
		volume = prev_vol
		reduced_motion = prev_reduce
	return error


func set_bus_volume(bus_key: String, percent: int) -> Error:
	if bus_key not in ["music_volume", "sfx_volume", "ui_volume"]:
		return ERR_INVALID_PARAMETER
	var previous: int = get(bus_key)
	set(bus_key, clampi(percent, 0, 100))
	var error := save_all()
	if error != OK:
		set(bus_key, previous)
	return error


func toggle_display(field: String, value: Variant) -> Error:
	if field not in ["shake_enabled", "reduced_flashes", "color_access", "text_speed", "crt_filter", "fullscreen"]:
		return ERR_INVALID_PARAMETER
	var previous: Variant = get(field)
	if field in ["color_access", "text_speed"]:
		set(field, clampi(int(value), 0, 1 if field == "color_access" else 2))
	else:
		set(field, bool(value))
	var error := save_all()
	if error != OK:
		set(field, previous)
	elif field == "fullscreen" and DisplayServer.get_name() != "headless":
		DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_FULLSCREEN if fullscreen else DisplayServer.WINDOW_MODE_MAXIMIZED)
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
	var error := save_all()
	if error != OK:
		keys = previous
	return error
