extends GutTest


func test_launch_settings_and_credits() -> void:
	var title := preload("res://ui/title.tscn").instantiate()
	add_child_autofree(title)
	assert_eq(title.page, "home")
	assert_false(title.items[0].get_rect().intersects(title.items[1].get_rect()))
	title.items[0].pressed.emit()
	assert_eq(title.page, "slots")
	title._back()
	title.items[1].pressed.emit()
	assert_eq(title.page, "settings")
	title._back()
	title.items[2].pressed.emit()
	title.items[0].pressed.emit()
	assert_string_contains(title.licenses_view.text, "Dialogue Manager")
	assert_string_contains(title.licenses_view.text, "Godot Engine")
	title._back()
	assert_eq(title.page, "credits")
	title._back()
	title._back()
	assert_eq(title.page, "exit")
	await get_tree().process_frame


func test_audio_buses() -> void:
	for bus in ["Music", "SFX", "UI"]:
		assert_gt(AudioServer.get_bus_index(bus), 0)


func test_settings_persistence_and_mute() -> void:
	var settings := preload("res://services/settings.gd").new()
	settings.path = "user://m01_test_settings.cfg"
	add_child_autofree(settings)
	assert_eq(settings.apply(-1, true), OK)
	assert_true(AudioServer.is_bus_mute(0))
	var reloaded := preload("res://services/settings.gd").new()
	reloaded.path = settings.path
	add_child_autofree(reloaded)
	assert_eq(reloaded.volume, 0)
	assert_true(reloaded.reduced_motion)
	assert_eq(settings.apply(150, false), OK)
	assert_eq(settings.volume, 100)
	EventBus.volume_changed.emit(Settings.volume)
