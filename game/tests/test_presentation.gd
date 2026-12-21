extends GutTest


var prev_path: String
var prev_music: int
var prev_sfx: int
var prev_ui: int
var prev_vol: int
var prev_reduce: bool
var prev_shake: bool
var prev_flash: bool
var prev_contrast: int
var prev_speed: int
var prev_crt: bool
var prev_full: bool


func before_each() -> void:
	prev_path = Settings.path
	prev_vol = Settings.volume
	prev_music = Settings.music_volume
	prev_sfx = Settings.sfx_volume
	prev_ui = Settings.ui_volume
	prev_reduce = Settings.reduced_motion
	prev_shake = Settings.shake_enabled
	prev_flash = Settings.reduced_flashes
	prev_contrast = Settings.color_access
	prev_speed = Settings.text_speed
	prev_crt = Settings.crt_filter
	prev_full = Settings.fullscreen
	Settings.path = "user://m11_test_settings_%d.cfg" % Time.get_ticks_usec()


func after_each() -> void:
	Settings.path = prev_path
	Settings.volume = prev_vol
	Settings.music_volume = prev_music
	Settings.sfx_volume = prev_sfx
	Settings.ui_volume = prev_ui
	Settings.reduced_motion = prev_reduce
	Settings.shake_enabled = prev_shake
	Settings.reduced_flashes = prev_flash
	Settings.color_access = prev_contrast
	Settings.text_speed = prev_speed
	Settings.crt_filter = prev_crt
	Settings.fullscreen = prev_full
	EventBus.volume_changed.emit(Settings.volume)
	EventBus.presentation_changed.emit()


func test_audio_buses_and_independent_sliders() -> void:
	assert_eq(Settings.set_bus_volume("invalid", 50), ERR_INVALID_PARAMETER)
	assert_eq(Settings.set_bus_volume("music_volume", 0), OK)
	assert_eq(Settings.set_bus_volume("sfx_volume", 40), OK)
	assert_eq(Settings.set_bus_volume("ui_volume", 125), OK)
	assert_eq(Settings.music_volume, 0)
	assert_eq(Settings.sfx_volume, 40)
	assert_eq(Settings.ui_volume, 100)
	assert_true(AudioServer.is_bus_mute(AudioServer.get_bus_index("Music")))
	assert_false(AudioServer.is_bus_mute(AudioServer.get_bus_index("SFX")))
	var reloaded := preload("res://services/settings.gd").new()
	reloaded.path = Settings.path
	add_child_autofree(reloaded)
	assert_eq(reloaded.music_volume, 0)
	assert_eq(reloaded.sfx_volume, 40)
	assert_eq(reloaded.ui_volume, 100)


func test_accessibility_settings_round_trip_and_old_cfg() -> void:
	# Minimal legacy config without M11 keys loads clean defaults.
	var old_cfg := ConfigFile.new()
	old_cfg.set_value("audio", "volume", 55)
	old_cfg.set_value("display", "reduced_motion", true)
	assert_eq(old_cfg.save(Settings.path), OK)
	var legacy := preload("res://services/settings.gd").new()
	legacy.path = Settings.path
	add_child_autofree(legacy)
	assert_eq(legacy.volume, 55)
	assert_true(legacy.reduced_motion)
	assert_true(legacy.shake_enabled)
	assert_false(legacy.reduced_flashes)
	assert_eq(legacy.color_access, 0)
	assert_eq(legacy.text_speed, 0)
	assert_false(legacy.crt_filter)
	assert_false(legacy.fullscreen)
	# Round-trip all M11 toggles.
	assert_eq(Settings.toggle_display("bad_key", true), ERR_INVALID_PARAMETER)
	assert_eq(Settings.toggle_display("shake_enabled", false), OK)
	assert_eq(Settings.toggle_display("reduced_flashes", true), OK)
	assert_eq(Settings.toggle_display("color_access", 1), OK)
	assert_eq(Settings.toggle_display("text_speed", 2), OK)
	assert_eq(Settings.toggle_display("crt_filter", true), OK)
	assert_eq(Settings.toggle_display("fullscreen", true), OK)
	var fresh := preload("res://services/settings.gd").new()
	fresh.path = Settings.path
	add_child_autofree(fresh)
	assert_false(fresh.shake_enabled)
	assert_true(fresh.reduced_flashes)
	assert_eq(fresh.color_access, 1)
	assert_eq(fresh.text_speed, 2)
	assert_true(fresh.crt_filter)
	assert_true(fresh.fullscreen)


func test_music_themes_crossfade_and_map_routing() -> void:
	for id: String in AudioService.THEMES:
		var wav := AudioService.synthesize_loop(AudioService.THEMES[id])
		assert_gt(wav.data.size(), 1000, id)
		assert_eq(wav.loop_mode, AudioStreamWAV.LOOP_FORWARD, id)
		assert_gt(wav.loop_end, 0, id)
	assert_eq(AudioService.theme_for_map("cave_entry"), "cave")
	assert_eq(AudioService.theme_for_map("goblin_village"), "village")
	assert_eq(AudioService.theme_for_map("dwargon_market"), "dwargon")
	assert_eq(AudioService.theme_for_map("council"), "finale")
	assert_eq(AudioService.theme_for_map("jura_path", false, true), "battle")
	assert_eq(AudioService.theme_for_map("jura_path", true, true), "boss")
	AudioService.play_theme("cave", true)
	assert_eq(AudioService.current_theme, "cave")
	var first_deck := AudioService.active_deck
	AudioService.play_theme("cave", true)
	assert_eq(AudioService.active_deck, first_deck)
	AudioService.play_theme("village", true)
	assert_eq(AudioService.current_theme, "village")
	assert_ne(AudioService.active_deck, first_deck)
	AudioService.play_sage_tone()


func test_crt_overlay_defaults_off_and_ignores_mouse() -> void:
	assert_false(Settings.crt_filter)
	DisplayOverlay.sync_visibility()
	assert_false(DisplayOverlay.overlay.visible)
	assert_eq(DisplayOverlay.overlay.mouse_filter, Control.MOUSE_FILTER_IGNORE)
	assert_eq(Settings.toggle_display("crt_filter", true), OK)
	assert_true(DisplayOverlay.overlay.visible)
	assert_eq(Settings.toggle_display("crt_filter", false), OK)
	assert_false(DisplayOverlay.overlay.visible)


func test_story_panel_typewriter_history_and_skip() -> void:
	var panel := StoryPanel.new()
	add_child_autofree(panel)
	Settings.text_speed = 2
	panel.tell("test", "Demo", [["Great Sage", "Analyzing target magicules."], ["Rimuru", "Got it."]], ["Yes", "No"])
	assert_true(panel._typing())
	assert_false(panel.selecting())
	var accept := InputEventAction.new()
	accept.action = "ui_accept"
	accept.pressed = true
	# First Enter finishes the typing line instead of advancing.
	panel.handle(accept)
	assert_false(panel._typing())
	assert_eq(panel.line, 0)
	# Second Enter advances to the next line.
	panel.handle(accept)
	assert_eq(panel.line, 1)
	assert_eq(panel.history.size(), 2)
	# Tab opens and closes the history view without losing current line.
	var tab := InputEventKey.new()
	tab.pressed = true
	tab.physical_keycode = KEY_TAB
	panel.handle(tab)
	assert_true(panel.history_open)
	panel.handle(tab)
	assert_false(panel.history_open)
	assert_eq(panel.line, 1)
	# Ring buffer caps at MAX_HISTORY.
	for i in 30:
		panel.tell("h", "Log", [["Speaker", "Line %d" % i]])
	assert_eq(panel.history.size(), StoryPanel.MAX_HISTORY)


func test_title_audio_and_access_subpages() -> void:
	var title := preload("res://ui/title.tscn").instantiate()
	add_child_autofree(title)
	title.items[3].pressed.emit()
	assert_eq(title.page, "settings")
	# Audio mixer button at index 1.
	title.items[1].pressed.emit()
	assert_eq(title.page, "audio")
	for i in title.items.size() - 1:
		assert_false(title.items[i].get_rect().intersects(title.items[i + 1].get_rect()))
	var before_music := Settings.music_volume
	title.items[0].pressed.emit()
	assert_eq(Settings.music_volume, mini(100, before_music + 10))
	title._back()
	assert_eq(title.page, "settings")
	# Access & display button at index 4.
	title.items[4].pressed.emit()
	assert_eq(title.page, "access")
	for i in title.items.size() - 1:
		assert_false(title.items[i].get_rect().intersects(title.items[i + 1].get_rect()))
	var before_crt := Settings.crt_filter
	title.items[5].pressed.emit()
	assert_ne(Settings.crt_filter, before_crt)
	title._back()
	assert_eq(title.page, "settings")
	await get_tree().process_frame
