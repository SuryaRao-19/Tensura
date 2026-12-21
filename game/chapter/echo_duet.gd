class_name EchoDuet
extends Control
## Four short phrases. Pitch, shape and arrow carry the same information.

signal answered(success: bool)
const NOTES := [293.66,369.99,440.0,587.33]
const GLYPHS := ["←","↓","↑","→"]
const ACTIONS := ["ui_left","ui_down","ui_up","ui_right"]
const PHRASES := [[0,0,2],[3,1,2,1],[1,2,3,2,0],[0,0,2,3,1,0]]
const INK := Color("09172bfa")
const AQUA := Color("82f4d7")
const GOLD := Color("ffda88")
var phrase: Array
var tones := []
var channel := AudioStreamPlayer.new()
var cursor := 0
var played := 0
var wait := 0.0
var active := -1
var notice := ""
var pad := false


func _ready() -> void:
	hide()
	add_child(channel)
	channel.bus = "UI"
	channel.volume_db = -12
	for hz: float in NOTES:
		tones.append(CombatCues.synthesize([hz,hz,0.49,0.0]))


func start(index: int, controller: bool) -> void:
	pad = controller
	phrase = PHRASES[index]
	show()
	_replay()


func _replay() -> void:
	cursor = 0
	played = 0
	wait = 0.12
	active = -1
	notice = "Listen, then answer with the arrows."
	queue_redraw()


func _play(n: int) -> void:
	active = n
	channel.stream = tones[n]
	channel.play()
	wait = 0.52
	queue_redraw()


func _process(delta: float) -> void:
	if not visible or wait<=0:
		return
	wait -= delta
	if wait>0:
		return
	if played<phrase.size():
		_play(phrase[played])
		played += 1
	else:
		active = -1
		notice = "Your turn. Take as long as you need."
		queue_redraw()


func handle(event: InputEvent) -> void:
	if event.is_action_pressed("ui_cancel"):
		hide()
		channel.stop()
		answered.emit(false)
		return
	if event.is_action_pressed("ui_accept"):
		_replay()
		return
	if played<phrase.size():
		return
	for n in ACTIONS.size():
		if event.is_action_pressed(ACTIONS[n]):
			_play(n)
			if n==phrase[cursor]:
				cursor += 1
				notice = "The stone answers."
				if cursor==phrase.size():
					hide()
					answered.emit(true)
			else:
				cursor = 0
				notice = "A ripple fades. Start with the first note."
			return


func _draw() -> void:
	if not visible:
		return
	draw_rect(Rect2i(0,0,480,270),Color("071328a8"))
	draw_rect(Rect2i(34,36,412,198),INK)
	draw_rect(Rect2i(34,36,412,2),AQUA)
	_label(61,"FOUR NOTES FOR A FRIEND",GOLD,13)
	_label(83,notice,Color.WHITE,11)
	var left := 240-phrase.size()*25
	for i in phrase.size():
		var n: int = phrase[i]
		var x := left+i*50
		var y := 124-n*6
		var highlight := (played==phrase.size() and i==cursor) or (played<phrase.size() and i==played-1)
		var ink := AQUA if i<cursor else GOLD if highlight else Color("86a5c5")
		draw_rect(Rect2i(x+3,y,44,42),Color("28435d") if active==n else Color("162c44"))
		draw_rect(Rect2i(x+3,y+40,44,2),ink)
		draw_string(ThemeDB.fallback_font,Vector2(x+3,y+29),GLYPHS[n],HORIZONTAL_ALIGNMENT_CENTER,44,23,ink)
	_label(193,"D-pad   Play     A   Replay     B   Leave" if pad else "Arrows   Play     Enter   Replay     Esc   Leave",AQUA,10)
	_label(215,"Optional     /     Each stone remembers a different tune",Color("a4bdd1"),9)


func _label(y: int, message: String, ink: Color, size: int) -> void:
	draw_string(ThemeDB.fallback_font,Vector2(0,y),message,HORIZONTAL_ALIGNMENT_CENTER,480,size,ink)
