extends Control

const LETTERS := {
	"T": [31, 31, 4, 4, 4, 4, 4],
	"E": [31, 16, 16, 30, 16, 16, 31],
	"N": [17, 25, 25, 21, 19, 19, 17],
	"S": [15, 16, 16, 14, 1, 1, 30],
	"U": [17, 17, 17, 17, 17, 17, 14],
	"R": [30, 17, 17, 30, 20, 18, 17],
	"A": [14, 17, 17, 31, 17, 17, 17],
}
const WHITE := Color("f0f6fc")
const GOLD := Color("ffd992")
const TEAL := Color("a78bfa")
const OBSIDIAN := Color("0b0d10e0")
const CARD := Color("171b22ec")
const BORDER := Color("30363d")
const VIOLET := Color("8b5cf6")
var chosen := 1
var listening := ""
var feedback: Label
var page := ""
var items: Array[Button] = []
var panel := Control.new()
var licenses_view: TextEdit
var diorama_holder: Control
var scrim_tex: GradientTexture2D


func _ready() -> void:
	if DisplayServer.get_name() != "headless":
		var grad := Gradient.new()
		grad.colors = PackedColorArray([Color(0.043, 0.051, 0.063, 0.88), Color(0.043, 0.051, 0.063, 0.62), Color(0.043, 0.051, 0.063, 0.0)])
		grad.offsets = PackedFloat32Array([0.0, 0.48, 1.0])
		scrim_tex = GradientTexture2D.new()
		scrim_tex.gradient = grad
		scrim_tex.fill_from = Vector2(0, 0.5)
		scrim_tex.fill_to = Vector2(1, 0.5)
		diorama_holder = Control.new()
		diorama_holder.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
		diorama_holder.mouse_filter = Control.MOUSE_FILTER_IGNORE
		diorama_holder.z_index = -2
		var vp := SubViewport.new()
		vp.size = Vector2i(1920, 1080)
		vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS
		vp.transparent_bg = false
		vp.own_world_3d = true
		var hd2d: Node3D = preload("res://hd2d/hd2d_cave.tscn").instantiate()
		hd2d.diorama_only = true
		hd2d.initial_realm = "tempest"
		hd2d.initial_human = true
		vp.add_child(hd2d)
		diorama_holder.add_child(vp)
		var tex_rect := TextureRect.new()
		tex_rect.texture = vp.get_texture()
		tex_rect.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
		tex_rect.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
		tex_rect.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
		tex_rect.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
		tex_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
		diorama_holder.add_child(tex_rect)
		add_child(diorama_holder)
		move_child(diorama_holder, 0)
		var vista := get_node_or_null("Vista")
		if vista:
			vista.hide()
		var motes := get_node_or_null("Motes")
		if motes:
			motes.hide()
	add_child(panel)
	panel.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_show_page("home")
	AudioService.play_theme("title")


func _label(text: String, x: int, y: int, size: int, color := WHITE) -> Label:
	var label := Label.new()
	label.text = text
	label.position = Vector2(x, y)
	label.add_theme_font_size_override("font_size", size)
	label.add_theme_color_override("font_color", color)
	panel.add_child(label)
	return label


func _button(text: String, y: int, action: Callable) -> Button:
	var button := Button.new()
	button.text = text
	button.position = Vector2(31, y)
	button.alignment = HORIZONTAL_ALIGNMENT_LEFT
	button.add_theme_font_size_override("font_size", 11)
	for state: String in ["normal", "pressed", "hover", "focus", "hover_pressed"]:
		var style := StyleBoxFlat.new()
		style.bg_color = Color("1f2433ee") if state != "normal" else Color("0b0d107a")
		style.border_width_left = 3 if state != "normal" else 2
		style.border_width_right = 1 if state != "normal" else 0
		style.border_width_top = 1 if state != "normal" else 0
		style.border_width_bottom = 1 if state != "normal" else 0
		style.border_color = VIOLET if state != "normal" else BORDER
		style.corner_radius_top_right = 3
		style.corner_radius_bottom_right = 3
		style.set_content_margin_all(0)
		style.content_margin_left = 11
		button.add_theme_stylebox_override(state, style)
		button.add_theme_color_override("font_" + state + "_color", GOLD if state != "normal" else WHITE)
	button.mouse_entered.connect(button.grab_focus)
	button.pressed.connect(action)
	panel.add_child(button)
	button.size = Vector2(161, 20)
	items.append(button)
	return button


func _show_page(next: String, selected := 0) -> void:
	page = next
	for child in panel.get_children():
		panel.remove_child(child)
		child.queue_free()
	items.clear()
	licenses_view = null
	_label("L U C I D F O R G E   S T U D I O S", 31, 21, 8, TEAL)
	_label("M13   /   HD-2D ANIME  ·  0.16.0", 31, 254, 8, Color("b4a7d6"))
	match page:
		"home":
			_label("T E M P E S T   O R I G I N S", 32, 74, 11, GOLD)
			var recent := SaveService.latest()
			_button("Continue    /    0%d" % recent if recent else "New game", 91,
				_start.bind(recent) if recent else _show_page.bind("slots"))
			_button("Practice", 111, _show_page.bind("practice"))
			_button("Save slots", 131, _show_page.bind("slots"))
			_button("Settings", 151, _show_page.bind("settings"))
			_button("Credits", 171, _show_page.bind("credits"))
			_button("Character art", 191, SceneRouter.go.bind(&"art"))
			_button("Exit", 211, _show_page.bind("exit"))
			_button("Play HD-2D (2.5D)", 231, ScreenTransition.transition_to.bind(&"hd2d", 1))
		"practice":
			_label("Practice & Modes", 30, 38, 15)
			_button("Play Full 3D (Option B)", 64, ScreenTransition.transition_to.bind(&"rpg3d", 0))
			_button("Play 2.5D (HD-2D)", 86, ScreenTransition.transition_to.bind(&"hd2d", 1))
			_button("Companions", 108, ScreenTransition.transition_to.bind(&"party", 2))
			_button("Explore the cave", 130, ScreenTransition.transition_to.bind(&"cave", 0))
			_button("Serpent trial", 152, ScreenTransition.transition_to.bind(&"trial", 1))
			_button("Settlement", 174, ScreenTransition.transition_to.bind(&"village", 2))
			_button("Boss rush", 196, ScreenTransition.transition_to.bind(&"endgame", 0))
			_button("Back", 218, _back)
			_label("Separate from story saves",31,240,8,TEAL)
		"slots":
			_label("Story slots", 30, 48, 18)
			for slot in range(1, 6):
				var status := SaveService.slot_status(slot)
				_button("0%d    %s" % [slot,"New game" if status=="Empty" else status],
					78+(slot-1)*23,_start.bind(slot))
			_button("Back",198,_back)
			feedback = _label("Empty slots start a new story",31,230,9,GOLD)
		"restore":
			_label("Recover slot 0%d?" % chosen,30,51,16)
			_label("Use the previous checkpoint.",31,87,10,TEAL)
			_button("Cancel",115,_back)
			_button("Restore backup",139,_start.bind(chosen,true))
			feedback = _label("",31,205,10,GOLD)
		"settings":
			_label("Settings", 30, 42, 18)
			_label("Master volume", 31, 72, 10, TEAL)
			_button("−              %d%%              +" % Settings.volume, 89, _volume.bind(10))
			_button("Audio mixer", 113, _show_page.bind("audio"))
			_button("Difficulty    " + Settings.LEVELS[Settings.difficulty], 137, _difficulty)
			_button("Combat keys", 161, _show_page.bind("keys"))
			_button("Access & display", 185, _show_page.bind("access"))
			_button("Back", 209, _back)
			_label("← / →", 141, 72, 10)
		"audio":
			_label("Audio mixer", 30, 45, 16)
			_button("Music      %d%%" % Settings.music_volume, 82, _bus_step.bind("music_volume", 10, 0))
			_button("SFX        %d%%" % Settings.sfx_volume, 106, _bus_step.bind("sfx_volume", 10, 1))
			_button("UI         %d%%" % Settings.ui_volume, 130, _bus_step.bind("ui_volume", 10, 2))
			_button("Back", 166, _back)
			_label("← / → adjusts channel", 31, 205, 9, GOLD)
		"access":
			_label("Access & display", 30, 38, 16)
			_button("Motion      " + ("Reduced" if Settings.reduced_motion else "Full"),
				68, _access_motion)
			_button("Shake       " + ("On" if Settings.shake_enabled else "Off"),
				89, _display_toggle.bind("shake_enabled", not Settings.shake_enabled, 1))
			_button("Flashes     " + ("Reduced" if Settings.reduced_flashes else "Normal"),
				110, _display_toggle.bind("reduced_flashes", not Settings.reduced_flashes, 2))
			_button("Contrast    " + Settings.CONTRAST_MODES[Settings.color_access],
				131, _display_toggle.bind("color_access", 1 - Settings.color_access, 3))
			_button("Text speed  " + Settings.TEXT_SPEEDS[Settings.text_speed],
				152, _display_toggle.bind("text_speed", (Settings.text_speed + 1) % 3, 4))
			_button("CRT filter  " + ("On" if Settings.crt_filter else "Off"),
				173, _display_toggle.bind("crt_filter", not Settings.crt_filter, 5))
			_button("Fullscreen  " + ("On" if Settings.fullscreen else "Off"),
				194, _display_toggle.bind("fullscreen", not Settings.fullscreen, 6))
			_button("Back", 215, _back)
		"keys":
			_label("Combat keys", 30, 45, 16)
			var index := 0
			for action: String in Settings.DEFAULT_KEYS:
				_button(action.capitalize() + "     " + Settings.key_label(action),
					73 + index * 21, _listen.bind(action))
				index += 1
			_button("Reset keys", 178, _save_keys.bind(Settings.DEFAULT_KEYS, 5))
			_button("Back", 199, _back)
			feedback = _label("Select an action to rebind", 31, 231, 9, GOLD)
		"credits":
			_label("Credits", 30, 51, 18)
			_label("Created by Surya Rao", 31, 88, 12, GOLD)
			_label("LucidForge Studios", 31, 107, 11)
			_label("Unofficial fan project\nOriginal work by Fuse", 31, 132, 10, TEAL)
			_button("Licenses", 174, _show_page.bind("licenses"))
			_button("Back", 198, _back)
		"licenses":
			var notices := TextEdit.new()
			licenses_view = notices
			var backdrop := StyleBoxFlat.new()
			backdrop.bg_color = Color("10213b")
			backdrop.set_content_margin_all(6)
			notices.add_theme_stylebox_override("read_only", backdrop)
			notices.add_theme_color_override("font_readonly_color", WHITE)
			notices.position = Vector2(30, 42)
			notices.size = Vector2(420, 160)
			notices.add_theme_font_size_override("font_size", 11)
			notices.wrap_mode = TextEdit.LINE_WRAPPING_BOUNDARY
			notices.editable = false
			var content := FileAccess.get_file_as_string("res://assets/notices.txt")
			for component: Dictionary in Engine.get_copyright_info():
				content += "\n" + component.name + "\n"
				for part: Dictionary in component.parts:
					content += "\n".join(part.copyright) + "\n" + part.license + "\n"
			var licenses := Engine.get_license_info()
			for key: String in licenses:
				content += "\n" + key + "\n" + licenses[key] + "\n"
			notices.text = content
			panel.add_child(notices)
			_button("Back", 210, _back)
		"exit":
			_label("Leave Tempest?", 30, 64, 17)
			_button("Stay", 118, _back)
			_button("Exit to desktop", 143, get_tree().quit)
	for index in items.size():
		items[index].focus_neighbor_top = items[index - 1].get_path()
		items[index].focus_neighbor_bottom = items[(index + 1) % items.size()].get_path()
	items[selected].grab_focus()
	queue_redraw()


func _start(slot: int, recover := false) -> void:
	chosen = slot
	var status := SaveService.slot_status(slot)
	if status == "Backup available" and not recover:
		_show_page("restore")
		return
	var error := SaveService.begin(slot) if status=="Empty" else SaveService.resume_slot(slot,recover)
	if error != OK:
		_show_page("slots",slot-1)
		feedback.text = "Save unavailable. File preserved."
		return
	ScreenTransition.transition_to(&"opening" if GameState.state.chapter_id=="prologue" else &"chapter" if GameState.state.chapter_id=="c1" else &"journey", 0)


func _apply(level: int, reduced: bool, selected: int) -> void:
	if Settings.apply(level, reduced) != OK:
		_label("Could not save settings", 31, 222, 10, GOLD)
		return
	_show_page("settings", selected)


func _difficulty() -> void:
	Settings.difficulty = (Settings.difficulty + 1) % Settings.LEVELS.size()
	_apply(Settings.volume, Settings.reduced_motion, 2)


func _volume(step: int) -> void:
	_apply(clampi(Settings.volume + step, 0, 100), Settings.reduced_motion, 0)


func _bus_step(bus_key: String, delta: int, selected: int) -> void:
	var next := clampi(int(Settings.get(bus_key)) + delta, 0, 100)
	if Settings.set_bus_volume(bus_key, next) != OK:
		_label("Could not save audio", 31, 222, 10, GOLD)
		return
	_show_page("audio", selected)


func _access_motion() -> void:
	if Settings.apply(Settings.volume, not Settings.reduced_motion) != OK:
		_label("Could not save display", 31, 236, 10, GOLD)
		return
	_show_page("access", 0)


func _display_toggle(field: String, value: Variant, selected: int) -> void:
	if Settings.toggle_display(field, value) != OK:
		_label("Could not save display", 31, 236, 10, GOLD)
		return
	_show_page("access", selected)


func _listen(action: String) -> void:
	listening = action
	feedback.text = "Press a letter, digit, Space or Tab. Esc cancels."


func _save_keys(keys: Dictionary, index: int) -> void:
	listening = ""
	var result := Settings.save_keys(keys)
	_show_page("keys", index)
	if result != OK:
		feedback.text = "Reserved or duplicate key" if result == ERR_INVALID_PARAMETER else "Could not save keys"


func _back() -> void:
	if page == "restore":
		_show_page("slots",chosen-1)
	elif page == "audio":
		_show_page("settings", 1)
	elif page == "keys":
		_show_page("settings", 3)
	elif page == "access":
		_show_page("settings", 4)
	elif page == "licenses":
		_show_page("credits")
	elif page == "home":
		_show_page("exit")
	else:
		_show_page("home", ["story", "practice", "slots", "settings", "credits", "art", "exit"].find(page))


func _input(event: InputEvent) -> void:
	if not listening.is_empty():
		get_viewport().set_input_as_handled()
		if event.is_action_pressed("ui_cancel"):
			listening = ""
			feedback.text = "Cancelled"
		elif event is InputEventKey and event.pressed and not event.echo:
			var mapping := Settings.keys.duplicate()
			mapping[listening] = event.physical_keycode
			_save_keys(mapping, Settings.DEFAULT_KEYS.keys().find(listening))
		return
	if event.is_action_pressed("ui_cancel"):
		get_viewport().set_input_as_handled()
		_back()
	elif page == "licenses" and (event.is_action_pressed("ui_up", true) or event.is_action_pressed("ui_down", true)):
		get_viewport().set_input_as_handled()
		licenses_view.scroll_vertical += 3 if event.is_action_pressed("ui_down", true) else -3
	elif page == "settings" and event is InputEventMouseButton and event.button_index == MOUSE_BUTTON_LEFT:
		if event.pressed and items[0].get_global_rect().has_point(event.position):
			get_viewport().set_input_as_handled()
			_volume(-10 if event.position.x < 111 else 10)
	elif page == "settings" and items[0].has_focus():
		if event.is_action_pressed("ui_left") or event.is_action_pressed("ui_right"):
			get_viewport().set_input_as_handled()
			_volume(-10 if event.is_action_pressed("ui_left") else 10)
	elif page == "audio":
		if event.is_action_pressed("ui_left") or event.is_action_pressed("ui_right"):
			var bus_keys := ["music_volume", "sfx_volume", "ui_volume"]
			for idx in 3:
				if items[idx].has_focus():
					get_viewport().set_input_as_handled()
					_bus_step(bus_keys[idx], -10 if event.is_action_pressed("ui_left") else 10, idx)
					break


func _draw() -> void:
	# Smooth silky obsidian left gradient fade over live 3D HD-2D diorama (zero banding).
	if diorama_holder and scrim_tex:
		draw_texture_rect(scrim_tex, Rect2(0, 0, 290, 270), false)
	if page != "home":
		return
	for index in 7:
		var glyph: Array = LETTERS["TENSURA"[index]]
		for row in 7:
			var ink := WHITE.lerp(TEAL, pow(row / 6.0, 1.8))
			for column in 5:
				if glyph[row] & (16 >> column):
					var x := 31 + (index * 6 + column) * 5
					var y := 45 + row * 5
					draw_rect(Rect2i(x, y + 2, 5, 5), Color("3c2378"))
					draw_rect(Rect2i(x, y, 5, 5), ink)
