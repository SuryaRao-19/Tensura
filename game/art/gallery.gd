extends Control
## Isolated, static proof viewer. No changes to player art or campaign flags.

const PAPER := Color("e7f7ff")
const AQUA := Color("87eed6")
const GOLD := Color("ffd588")
const DIM := Color("9cb5ce")
const INK := Color("0a1425")
const PANEL := Color("142a41")
var catalog := StudyCatalog.new()
var index := 0
var facing := 0
var expression := 0
var equipped := false
var native := false
var silhouette := false
var pad := false
var aura := false
var alternate := false
var finishes := {}


func _ready() -> void:
	var error := catalog.validate()
	if error != "":
		push_error(error)


func change(step: int) -> void:
	index = posmod(index+step,catalog.data.studies.size())
	equipped = catalog.data.studies[index].actor != "rimuru_human"
	alternate = false
	queue_redraw()


func _input(event: InputEvent) -> void:
	# Returning to the title detaches this Control during the event.
	var viewport := get_viewport()
	if event is InputEventJoypadButton:
		pad = true
	elif event is InputEventKey:
		pad = false
	var key := KEY_NONE
	var button := -1
	if event is InputEventKey and event.pressed and not event.echo:
		key = event.physical_keycode
	elif event is InputEventJoypadButton and event.pressed:
		button = event.button_index
	if event.is_action_pressed("ui_cancel") or button == JOY_BUTTON_B:
		SceneRouter.go(&"title")
	elif event.is_action_pressed("ui_left",true):
		change(-1)
	elif event.is_action_pressed("ui_right",true):
		change(1)
	elif event.is_action_pressed("ui_up"):
		facing = posmod(facing-1,4)
	elif event.is_action_pressed("ui_down"):
		facing = (facing+1)%4
	elif key == KEY_Z or button == JOY_BUTTON_X:
		native = not native
	elif key == KEY_S or button == JOY_BUTTON_Y:
		silhouette = not silhouette
	elif key == KEY_A or button == JOY_BUTTON_LEFT_SHOULDER:
		aura = not aura
	elif key == KEY_W or button == JOY_BUTTON_LEFT_STICK:
		_finish()
	elif key == KEY_G or button == JOY_BUTTON_RIGHT_SHOULDER:
		equipped = not equipped
	elif event.is_action_pressed("ui_accept") or button == JOY_BUTTON_A:
		_cycle_expression()
	elif event is InputEventMouseButton and event.pressed:
		if event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			change(1)
		elif event.button_index == MOUSE_BUTTON_WHEEL_UP:
			change(-1)
		elif event.button_index == MOUSE_BUTTON_LEFT:
			_click(event.position)
	else:
		return
	viewport.set_input_as_handled()
	if is_inside_tree():
		queue_redraw()


func _cycle_expression() -> void:
	if equipped and catalog.data.studies[index].mask:
		equipped = false
		expression = 0
	else:
		expression = (expression+1)%5


func _click(at: Vector2) -> void:
	if at.y < 39:
		change(-1 if at.x < 398 else 1)
	elif at.y >= 234:
		if at.x < 90:
			native = not native
		elif at.x < 210:
			silhouette = not silhouette
		elif at.x < 340:
			equipped = not equipped
		else:
			SceneRouter.go(&"title")
	elif Rect2(161,52,49,80).has_point(at):
		facing = int((at.y-52)/20)
	elif at.x >= 400 and at.y < 154:
		if at.y < 115:
			aura = not aura
		else:
			_finish()
	elif at.x < 158:
		_cycle_expression()
	else:
		facing = (facing+1)%4


func _weapon(row: Dictionary) -> bool:
	return row.gear in ["blade","katana","greatsword","cleaver","hammer","spear"]


func _finish() -> void:
	var row: Dictionary = catalog.data.studies[index]
	if not _weapon(row):
		return
	equipped = true
	alternate = not alternate
	if alternate and not finishes.has(index):
		# Recolour metal in an isolated review texture. Keep all coverage and anchors.
		var rect := catalog.view(row,0)
		rect.size.x *= 4
		var atlas := catalog.GEAR.get_image().get_region(rect)
		var steel := [Color("4c5169"),Color("99a4c4"),Color("d6dfec")]
		for y in atlas.get_height():
			for x in atlas.get_width():
				var step := steel.find(atlas.get_pixel(x,y))
				if step >= 0:
					atlas.set_pixel(x,y,Color(row.palette[-4+step]))
		finishes[index] = ImageTexture.create_from_image(atlas)


func _aura(center: Vector2) -> void:
	for radius in [64,69]:
		draw_arc(center,radius,0,TAU,32,Color("5cbfb6"),1)
	for i in 12:
		var p := (center+Vector2.from_angle(i*PI/6)*66).round()
		draw_colored_polygon(PackedVector2Array([p+Vector2(-2,0),p+Vector2(0,-4),
			p+Vector2(2,0),p+Vector2(0,4)]),GOLD if i%3==0 else AQUA)


func label(x: int, y: int, value: String, color := PAPER, size := 10) -> void:
	draw_string(ThemeDB.fallback_font,Vector2(x,y),value,HORIZONTAL_ALIGNMENT_LEFT,-1,size,color)


func _draw() -> void:
	var row: Dictionary = catalog.data.studies[index]
	var title: String = Registry.lookup("characters",row.actor).field("name")
	if row.id == "geld_orc_lord":
		title = "Orc Lord Geld"
	draw_rect(Rect2i(0,0,480,270),INK)
	draw_rect(Rect2i(0,0,480,2),AQUA)
	label(14,16,"CHARACTER ART     /     R%02d     /     PENDING REVIEW" % row.revision,GOLD,8)
	label(14,35,title,PAPER,15)
	label(212,34,row.stage.capitalize(),AQUA,11)
	label(355,29,"‹    %02d   /   %02d    ›" % [index+1,catalog.data.studies.size()],GOLD,12)
	draw_rect(Rect2i(12,44,136,161),PANEL)
	for i in 6:
		draw_circle(Vector2(80,112),65-i*8,Color("223e59") if i%2 == 0 else Color("264862"))
	var target := Rect2(16,48,128,128)
	draw_texture_rect_region(catalog.HEADS,target,catalog.portrait(row,expression))
	var masked: bool = equipped and row.mask
	if masked:
		draw_texture_rect_region(catalog.MASKS,target,catalog.portrait(row,0))
	draw_rect(Rect2i(12,176,136,30),PANEL)
	label(20,194,"A" if pad else "Enter",GOLD,9)
	label(57,194,"Masked" if masked else catalog.data.expressions[expression],PAPER,10)
	for i in row.palette.size():
		draw_rect(Rect2i(14+i*6,213,6,10),Color(row.palette[i]))
	draw_rect(Rect2i(155,44,313,162),Color("20374a"))
	for x in range(160,468,16):
		draw_line(Vector2(x,44),Vector2(x,206),Color("294258"))
	for y in range(45,206,16):
		draw_line(Vector2(155,y),Vector2(468,y),Color("294258"))
	var region := catalog.view(row,facing)
	var zoom := 1 if native else maxi(1,156/region.size.y)
	var anchor := Vector2i(306,205)
	var pivot := Vector2i(int(row.pivot[0]),int(row.pivot[1]))
	var dest := Rect2i(anchor-pivot*zoom,region.size*zoom)
	draw_line(Vector2(155,205),Vector2(468,205),Color("639b9c"))
	if aura and not silhouette:
		_aura(Vector2(306,124))
	var color := Color.BLACK if silhouette else Color.WHITE
	draw_texture_rect_region(catalog.TURNS,dest,region,color)
	if equipped and alternate:
		draw_texture_rect_region(finishes[index],dest,Rect2i(region.position.x,0,region.size.x,region.size.y),color)
	elif equipped:
		draw_texture_rect_region(catalog.GEAR,dest,region,color)
	for i in 4:
		var rect := Rect2i(161,52+i*20,49,17)
		draw_rect(rect,PANEL if i != facing else AQUA)
		label(rect.position.x+7,rect.position.y+12,catalog.data.facings[i],DIM if i!=facing else INK,9)
	label(409,60,"%d×" % zoom,AQUA,11)
	label(409,75,"%d×%d" % [region.size.x,region.size.y],DIM,8)
	label(409,102,"LB  Aura" if pad else "A  Aura",GOLD if aura else DIM,9)
	if _weapon(row):
		label(409,126,"L3  Finish" if pad else "W  Finish",GOLD if alternate else DIM,9)
	label(163,222,"↑ ↓   Face",PAPER,9)
	label(243,222,"← →   Stage",PAPER,9)
	var layer: String = row.gear.capitalize() if equipped and not row.gear.is_empty() else "Base"
	label(377,222,layer,GOLD,9)
	draw_rect(Rect2i(0,233,480,37),PANEL)
	if region.size.y <= 78:
		label(14,255,("X" if pad else "Z") + ("   Enlarge" if native else "   Actual size"),AQUA,9)
	label(110,255,("Y" if pad else "S") + ("   Colour" if silhouette else "   Silhouette"),PAPER,9)
	if row.gear != "":
		label(227,255,("RB" if pad else "G") + ("   Hide gear" if equipped else "   Show gear"),PAPER,9)
	label(362,255,"B   Title" if pad else "Esc   Title",GOLD,9)
