extends Node


func _ready() -> void:
	for bus: String in ["Music", "SFX", "UI"]:
		AudioServer.add_bus()
		AudioServer.set_bus_name(AudioServer.bus_count - 1, bus)
	EventBus.volume_changed.connect(_set_volume)
	_set_volume(Settings.volume)


func _set_volume(percent: int) -> void:
	AudioServer.set_bus_mute(0, percent == 0)
	AudioServer.set_bus_volume_linear(0, percent / 100.0)
