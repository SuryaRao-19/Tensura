class_name StoryPanel
extends Control
## Presentation only. A choice and a skipped speech both return control to the chapter.

signal finished(key: String, answer: int)
signal advanced(key: String, line: int)
const GOLD := Color("ffcf87")
const MINT := Color("80ecd5")
const WHITE := Color("eff8ff")
const NIGHT := Color("091429f8")
var key := ""
var heading := ""
var lines := []
var choices := []
var cursor := 0
var line := 0
var skipping := false
var pad := false
var catalog := StudyCatalog.new()
var chime := AudioStreamPlayer.new()


func _ready() -> void:
	hide()
	texture_filter = TEXTURE_FILTER_NEAREST
	add_child(chime)
	chime.bus = "UI"
	chime.volume_db = -20
	chime.stream = CombatCues.synthesize([763,988,0.12,0.0])


func tell(id: String, title: String, pages: Array, options := []) -> void:
	key = id
	heading = title
	lines = pages
	choices = options
	line = 0
	cursor = 0
	skipping = false
	show()
	queue_redraw()
	advanced.emit(key,line)


func selecting() -> bool:
	return line == lines.size()-1 and not choices.is_empty()


func _end() -> void:
	hide()
	finished.emit(key,cursor)


func handle(event: InputEvent) -> void:
	if event is InputEventJoypadButton:
		pad = true
	elif event is InputEventKey:
		pad = false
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
		chime.play()
		if selecting():
			_end()
		elif skipping and not choices.is_empty():
			skipping = false
			line = lines.size()-1
			advanced.emit(key,line)
		elif skipping or line+1 == lines.size():
			_end()
		else:
			line += 1
			advanced.emit(key,line)
	elif selecting():
		var step := int(event.is_action_pressed("ui_down"))-int(event.is_action_pressed("ui_up"))
		cursor = posmod(cursor+step,choices.size())
	queue_redraw()


func label(x: int,y: int,value: String,ink: Color,size := 10) -> void:
	draw_string(ThemeDB.fallback_font,Vector2(x,y),value,HORIZONTAL_ALIGNMENT_LEFT,-1,size,ink)


func _draw() -> void:
	if not visible or lines.is_empty():
		return
	var page: Array = lines[line]
	var face := page.size()>2
	draw_rect(Rect2i(0,0,480,25),NIGHT)
	label(18,16,heading,GOLD,9)
	label(418,16,"%02d  /  %02d" % [line+1,lines.size()],MINT,9)
	if selecting():
		for i in choices.size():
			var y := 150-(choices.size()-i)*23
			draw_rect(Rect2i(200,y,264,21),Color("22506a") if cursor==i else NIGHT)
			label(210,y+15,("›    " if cursor==i else "     ")+choices[i],GOLD if cursor==i else WHITE,11)
	draw_rect(Rect2i(0,154,480,116),NIGHT)
	draw_rect(Rect2i(0,154,480,1),Color("398785"))
	var x := 130 if face else 22
	if face:
		var row: Dictionary = catalog.data.studies[page[2]]
		draw_circle(Vector2(63,207),52,Color("183454"))
		draw_texture_rect_region(catalog.HEADS,Rect2(0,130,128,128),catalog.portrait(row,page[3]))
	label(x,174,page[0],MINT,12)
	draw_multiline_string(ThemeDB.fallback_font,Vector2(x,193),page[1],HORIZONTAL_ALIGNMENT_LEFT,458-x,12,4,WHITE)
	var prompt := "A   Next       B   Skip" if pad else "Enter   Next       Esc   Skip"
	if selecting():
		prompt = "D-pad   Select      A   Choose" if pad else "↑ ↓   Select      Enter   Choose"
	if skipping:
		prompt = "A   Skip scene     B   Cancel" if pad else "Enter   Skip scene     Esc   Cancel"
	label(272,259,prompt,GOLD if skipping else MINT,9)
