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
const WHITE := Color("e7faf5")
const GOLD := Color("ffd992")
const TEAL := Color("75dad8")
var chosen := 1
var listening := ""
var feedback: Label
var page := ""
var items: Array[Button] = []
var panel := Control.new()
var licenses_view: TextEdit


func _ready() -> void:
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
		style.bg_color = Color("18435a") if state != "normal" else Color.TRANSPARENT
		style.border_width_left = 2
		style.border_color = GOLD if state != "normal" else Color("21435a")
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
	_label("M12   /   PROTOTYPE", 31, 254, 8, Color("9bbacb"))
	match page:
		"home":
			_label("T E M P E S T   O R I G I N S", 32, 84, 11, GOLD)
			var recent := SaveService.latest()
			_button("Continue    /    0%d" % recent if recent else "New game", 101,
				_start.bind(recent) if recent else _show_page.bind("slots"))
			_button("Practice", 122, _show_page.bind("practice"))
			_button("Save slots", 143, _show_page.bind("slots"))
			_button("Settings", 164, _show_page.bind("settings"))
			_button("Credits", 185, _show_page.bind("credits"))
			_button("Character art", 206, SceneRouter.go.bind(&"art"))
			_button("Exit", 227, _show_page.bind("exit"))
		"practice":
			_label("Practice", 30, 51, 18)
			_button("Companions", 91, SceneRouter.go.bind(&"party"))
			_button("Explore the cave", 115, SceneRouter.go.bind(&"cave"))
			_button("Serpent trial", 139, SceneRouter.go.bind(&"trial"))
			_button("Settlement", 163, SceneRouter.go.bind(&"village"))
			_button("Boss rush", 187, SceneRouter.go.bind(&"endgame"))
			_button("Back", 211, _back)
			_label("Separate from story saves",31,236,10,TEAL)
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
	SceneRouter.go(&"opening" if GameState.state.chapter_id=="prologue" else &"chapter" if GameState.state.chapter_id=="c1" else &"journey")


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
	if page != "home":
		return
	for index in 7:
		var glyph: Array = LETTERS["TENSURA"[index]]
		for row in 7:
			var ink := WHITE.lerp(TEAL, pow(row / 6.0, 2))
			for column in 5:
				if glyph[row] & (16 >> column):
					var x := 31 + (index * 6 + column) * 5
					var y := 45 + row * 5
					draw_rect(Rect2i(x, y + 2, 5, 5), Color("286084"))
					draw_rect(Rect2i(x, y, 5, 5), ink)
