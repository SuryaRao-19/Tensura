class_name StoryPanel
extends Control
## Presentation only. Supports text speed, history backlog (Tab), and skip confirmation.

signal finished(key: String, answer: int)
signal advanced(key: String, line: int)
const GOLD := Color("ffd992")
const MINT := Color("a78bfa")
const WHITE := Color("f0f6fc")
const NIGHT := Color("0b0d10f2")
const SPEEDS := [0.0, 95.0, 45.0]
const MAX_HISTORY := 24
var key := ""
var heading := ""
var lines := []
var choices := []
var cursor := 0
var line := 0
var skipping := false
var pad := false
var history_open := false
var history_scroll := 0
var history: Array[Array] = []
var revealed := 100000.0
var catalog := StudyCatalog.new()
var chime := AudioStreamPlayer.new()
var portrait_rect := TextureRect.new()


func _ready() -> void:
	hide()
	texture_filter = TEXTURE_FILTER_NEAREST
	portrait_rect.position = Vector2(12, 162)
	portrait_rect.size = Vector2(96, 96)
	portrait_rect.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	portrait_rect.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	portrait_rect.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	portrait_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	portrait_rect.hide()
	add_child(portrait_rect)
	add_child(chime)
	chime.bus = "UI"
	chime.volume_db = -20
	chime.stream = CombatCues.synthesize([763,988,0.12,0.0])


func _record_line() -> void:
	if line < 0 or line >= lines.size():
		return
	var page: Array = lines[line]
	var speaker: String = page[0]
	var body: String = page[1]
	history.append([speaker, body])
	if history.size() > MAX_HISTORY:
		history.remove_at(0)
	if speaker == "Great Sage":
		AudioService.play_sage_tone()


func _reset_reveal() -> void:
	var cps: float = SPEEDS[clampi(Settings.text_speed, 0, SPEEDS.size() - 1)]
	if cps <= 0.0 or line < 0 or line >= lines.size():
		revealed = 100000.0
	else:
		revealed = 0.0


func _typing() -> bool:
	if line < 0 or line >= lines.size():
		return false
	return revealed < float(lines[line][1].length())


func _process(delta: float) -> void:
	if not visible or history_open or not _typing():
		return
	var cps: float = SPEEDS[clampi(Settings.text_speed, 0, SPEEDS.size() - 1)]
	if cps > 0.0:
		revealed += cps * delta
		queue_redraw()


func tell(id: String, title: String, pages: Array, options := []) -> void:
	key = id
	heading = title
	lines = pages
	choices = options
	line = 0
	cursor = 0
	skipping = false
	history_open = false
	history_scroll = 0
	_reset_reveal()
	_record_line()
	show()
	queue_redraw()
	advanced.emit(key,line)


func selecting() -> bool:
	return line == lines.size()-1 and not choices.is_empty() and not _typing()


func _end() -> void:
	history_open = false
	hide()
	finished.emit(key,cursor)


func handle(event: InputEvent) -> void:
	if event is InputEventJoypadButton:
		pad = true
	elif event is InputEventKey:
		pad = false
	if event is InputEventKey and event.pressed and not event.echo and event.physical_keycode == KEY_TAB:
		history_open = not history_open
		history_scroll = maxi(0, history.size() - 4)
		queue_redraw()
		return
	if history_open:
		if event.is_action_pressed("ui_cancel") or event.is_action_pressed("ui_accept"):
			history_open = false
		elif event.is_action_pressed("ui_up"):
			history_scroll = maxi(0, history_scroll - 1)
		elif event.is_action_pressed("ui_down"):
			history_scroll = mini(maxi(0, history.size() - 4), history_scroll + 1)
		queue_redraw()
		return
	var accept := event.is_action_pressed("ui_accept")
	var back := event.is_action_pressed("ui_cancel")
	if event is InputEventMouseButton and event.pressed:
		if event.button_index == MOUSE_BUTTON_LEFT:
			if selecting():
				var i := floori((event.position.y-(150-choices.size()*23))/23.0)
				if i<0 or i>=choices.size() or event.position.x<200:
					return
				cursor = i
			accept = true
		back = event.button_index == MOUSE_BUTTON_RIGHT
	if back:
		if selecting():
			cursor = choices.size()-1
		else:
			skipping = not skipping
	elif accept:
		if _typing() and not skipping:
			revealed = float(lines[line][1].length())
			queue_redraw()
			return
		chime.play()
		if selecting():
			_end()
		elif skipping and not choices.is_empty():
			skipping = false
			line = lines.size()-1
			revealed = 100000.0
			_record_line()
			advanced.emit(key,line)
		elif skipping or line+1 == lines.size():
			_end()
		else:
			line += 1
			_reset_reveal()
			_record_line()
			advanced.emit(key,line)
	elif selecting():
		var step := int(event.is_action_pressed("ui_down"))-int(event.is_action_pressed("ui_up"))
		cursor = posmod(cursor+step,choices.size())
	queue_redraw()


func label(x: int,y: int,value: String,ink: Color,size := 10) -> void:
	draw_string(ThemeDB.fallback_font,Vector2(x,y),value,HORIZONTAL_ALIGNMENT_LEFT,-1,size,ink)


func _draw() -> void:
	if not visible or lines.is_empty():
		portrait_rect.hide()
		return
	if history_open:
		portrait_rect.hide()
		draw_rect(Rect2i(0,0,480,270),Color("050b18fa"))
		label(22,24,"DIALOGUE HISTORY",GOLD,13)
		label(356,24,"Tab / Esc  Close",MINT,9)
		var visible_rows := history.slice(history_scroll, history_scroll + 4)
		for i in visible_rows.size():
			var row: Array = visible_rows[i]
			var y := 48 + i * 52
			draw_rect(Rect2i(18,y-10,444,46),Color("0d1c34"))
			label(26,y+3,row[0],MINT,10)
			draw_multiline_string(ThemeDB.fallback_font,Vector2(26,y+18),row[1],HORIZONTAL_ALIGNMENT_LEFT,428,10,2,WHITE)
		return
	var page: Array = lines[line]
	var face := page.size()>2
	var high_contrast := Settings.color_access == 1
	var bg := Color("000000fa") if high_contrast else NIGHT
	draw_rect(Rect2i(0,0,480,25),Color("000000fa") if high_contrast else Color("0b0d10fc"))
	draw_rect(Rect2i(0,25,480,1),Color.WHITE if high_contrast else Color("8b5cf6aa"))
	label(18,16,heading,Color("ffe66d") if high_contrast else GOLD,9)
	label(418,16,"%02d  /  %02d" % [line+1,lines.size()],Color.WHITE if high_contrast else MINT,9)
	if selecting():
		for i in choices.size():
			var y := 150-(choices.size()-i)*23
			draw_rect(Rect2i(200,y,264,21),Color("1f5d84") if cursor==i else bg)
			if high_contrast and cursor==i:
				draw_rect(Rect2i(200,y,264,21),Color("ffe66d"),false,1.0)
			label(210,y+15,("›    " if cursor==i else "     ")+choices[i],Color("ffe66d") if cursor==i else WHITE,11)
	draw_rect(Rect2i(0,154,480,116),bg)
	draw_rect(Rect2i(0,154,480,2 if high_contrast else 1),Color.WHITE if high_contrast else Color("8b5cf6"))
	var study_id := int(page[2]) if face else -1
	var anime_tex := AnimePortraits.resolve(String(page[0]), study_id)
	var role_text := AnimePortraits.role(String(page[0]), study_id)
	var has_pic := anime_tex != null or face
	var x := 120 if has_pic else 22
	if anime_tex != null:
		draw_rect(Rect2i(10,160,100,100),Color("171b22"))
		draw_rect(Rect2i(10,160,100,100),Color("8b5cf6"),false,1.5)
		portrait_rect.texture = anime_tex
		portrait_rect.show()
	elif face:
		portrait_rect.hide()
		var row: Dictionary = catalog.data.studies[page[2]]
		draw_circle(Vector2(63,207),55,Color("8b5cf638"))
		draw_circle(Vector2(63,207),52,Color("171b22"))
		draw_arc(Vector2(63,207),53,0,TAU,40,Color("8b5cf6cc"),1.5)
		draw_texture_rect_region(catalog.HEADS,Rect2(0,130,128,128),catalog.portrait(row,page[3]))
	else:
		portrait_rect.hide()
	var speaker_line := String(page[0])
	label(x,174,speaker_line,Color("99ffea") if high_contrast else GOLD,12)
	if role_text != "":
		var sw := ThemeDB.fallback_font.get_string_size(speaker_line,HORIZONTAL_ALIGNMENT_LEFT,-1,12).x
		label(x+int(sw)+10,173,"·   "+role_text,Color("99ffea") if high_contrast else MINT,8)
	var body: String = page[1]
	var shown_text := body if not _typing() else body.left(int(revealed))
	draw_multiline_string(ThemeDB.fallback_font,Vector2(x,193),shown_text,HORIZONTAL_ALIGNMENT_LEFT,458-x,12,4,WHITE)
	var pulse := "" if _typing() or Settings.reduced_motion else (" ▸" if (Time.get_ticks_msec() / 420) % 2 == 0 else "")
	var prompt := ("A   Next       B   Skip" if pad else "Enter Next   Esc Skip   Tab Log") + pulse
	if selecting():
		prompt = "D-pad   Select      A   Choose" if pad else "↑ ↓ Select   Enter Choose   Tab Log"
	if skipping:
		prompt = "A   Skip scene     B   Cancel" if pad else "Enter   Skip scene     Esc   Cancel"
	label(248,259,prompt,Color("ffe66d") if skipping or high_contrast else MINT,9)
