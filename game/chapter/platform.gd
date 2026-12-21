class_name StationPlatform
extends Node2D
## A side-on walk across the station concourse before the one-way crossing.

signal inspect(topic: String)
const STOPS := {"umbrella":86, "ticket":192, "dinner":292, "crossing":420}
const PROMPTS := {"umbrella":"Speak to the night clerk","ticket":"Look at the timetable",
	"dinner":"Call back","crossing":"Meet them at the crossing"}
var memories: Dictionary
var clock := 0.0
var x := 54.0
var facing := 1
var step := 0.0
var pad := false


func _ready() -> void:
	CaveExplorer.bind_inputs()
	for id in ["Entry","Counter","Timetable","Phone","Exit"]:
		var marker := Marker2D.new()
		marker.name = id
		marker.position = Vector2([54,86,192,292,420][get_child_count()],210)
		add_child(marker)


func topic() -> String:
	for id: String in STOPS:
		if absf(x-STOPS[id])<=32 and not memories.has(id):
			return id
	return ""


func _physics_process(delta: float) -> void:
	if not visible:
		return
	var axis := Input.get_axis("walk_left","walk_right")
	if is_zero_approx(axis):
		axis = Input.get_axis("ui_left","ui_right")
	if not is_zero_approx(axis):
		facing = int(signf(axis))
		step += delta*11
	x = clampf(x+axis*delta*(122 if Input.is_action_pressed("run") else 76),48,432)
	if not Settings.reduced_motion:
		clock += delta
	queue_redraw()


func handle(event: InputEvent) -> void:
	pad = event is InputEventJoypadButton or event is InputEventJoypadMotion
	if event.is_action_pressed("ui_accept") and topic()!="":
		inspect.emit(topic())
	elif event.is_action_pressed("ui_cancel"):
		inspect.emit("menu")


func _box(left:int,y:int,w:int,h:int,ink:String) -> void:
	draw_rect(Rect2i(left,y,w,h),Color(ink))


func _draw() -> void:
	_box(0,0,480,26,"091429")
	draw_string(ThemeDB.fallback_font,Vector2(18,17),"SECOND LIFE      /      WALK EAST TO THE CROSSING",0,-1,10,Color("ffcf87"))
	_box(0,128,480,143,"141c38")
	for i in 48:
		_box(i*10,133,6,2,"f5bc80")
		_box(i*10,168,3,8,"574972")
	for i in 8:
		_box(14+i*65,140,4,35,"354069")
	_box(0,140,480,4,"53658b")
	_box(0,174,480,4,"6172a3")
	for row in 9:
		for col in 32:
			_box(col*16,179+row*8,15,7,"263259" if (col+row*17)%5 else "30395f")
	for i in 50:
		var left := (i*197)%480
		_box(left,181+i*23%45,3+int(clock*3+i)%10,1,"55749a")
	for i in 3:
		var p := [84,192,292][i] as int
		_box(p-24,134,48,49,"101730")
		_box(p-19,138,38,26,["f5ac78","90d5da","78b8cc"][i])
		_box(p-24,131,48,4,"c85564")
		_box(p-20,166,40,3,"935970")
		for j in 5:
			_box(p-15,141+j*4,13+(j*7)%17,2,"72495b" if i==0 else "444770")
		_box(p-8,184,16,2,"8c6b83")
		_box(p-5,189,10,1,"8c6b83")
	for i in 6:
		_box(390+i*15,181,9,46,"8792af")
	_box(434,112,4,70,"0a152b")
	_box(421,104,22,38,"10152e")
	draw_circle(Vector2(432,114),6,Color("5f394a"))
	draw_circle(Vector2(432,131),6,Color("83f4bf"))
	for key: String in STOPS:
		if memories.has(key):
			continue
		var mark: int = STOPS[key]
		for j in 6:
			_box(mark-5+j,100+j+roundi(2*sin(clock*3)),11-2*j,1,"ffde92")
	# A backlit commuter, seen only in silhouette.
	var at := roundi(x)
	_box(at-12,209,24,3,"0d1631")
	var swing := roundi(sin(step)*3)
	for signum in [-1,1]:
		_box(at+signum*3-2,199,4,6,"101326")
		_box(at+signum*(3+swing)-2,204,5,6,"0b1227")
	_box(at-7,182,14,19,"12172c")
	_box(at-7,182,2,16,"475284")
	_box(at-5,172,10,11,"15162c")
	_box(at-4,171,8,1,"a0777f")
	_box(at+facing*5,175,1,5,"eeae8e")
	_box(at+facing*7-3,190,7,7,"734657")
	_box(at+facing*7-3,189,7,2,"ffdaac")
	_box(0,230,480,40,"091429")
	var help := "Left stick   Walk      A   Inspect      B   Menu" if pad else "A / D   Walk      Enter   Inspect      Esc   Menu"
	var nearby := topic()
	if nearby!="":
		help = ("A     " if pad else "Enter     ")+PROMPTS[nearby]+"      •      "+("Stick to walk" if pad else "A / D to walk")
	draw_string(ThemeDB.fallback_font,Vector2(0,254),help,HORIZONTAL_ALIGNMENT_CENTER,480,11,Color("a2f4dd"))
