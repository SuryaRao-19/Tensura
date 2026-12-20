extends Node

var path := "user://settings.cfg"
var volume := 80
var reduced_motion := false


func _ready() -> void:
	var config := ConfigFile.new()
	if config.load(path) == OK:
		var level: Variant = config.get_value("audio", "volume", 80)
		if level is int:
			volume = clampi(level, 0, 100)
		var reduce: Variant = config.get_value("display", "reduced_motion", false)
		if reduce is bool:
			reduced_motion = reduce


func apply(level: int, reduce: bool) -> Error:
	var config := ConfigFile.new()
	config.set_value("audio", "volume", clampi(level, 0, 100))
	config.set_value("display", "reduced_motion", reduce)
	var error := config.save(path)
	if error == OK:
		volume = clampi(level, 0, 100)
		reduced_motion = reduce
		EventBus.volume_changed.emit(volume)
	return error
