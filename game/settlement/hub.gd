extends Node2D
## The campaign injects its current settlement before the village enters the tree.
const P := preload("res://settlement/village_plan.gd")
const SITES := {
	"farm":Vector2(256,224),"training":Vector2(432,224),"research":Vector2(592,224),"storage":Vector2(768,224),
	"stable":Vector2(256,384),"residence":Vector2(432,384),"market":Vector2(592,384),"smithy":Vector2(768,384),
	"workshop":Vector2(256,544),"council":Vector2(432,544),"tavern":Vector2(592,544),"infirmary":Vector2(768,544)}
const POSTS := {"entry":Vector2(512,436),"Return":Vector2(512,712),"Checkpoint":Vector2(512,380),
	"grove":Vector2(144,264),"spring":Vector2(432,608),"ridge":Vector2(864,264),"marsh":Vector2(864,584),
	"Discovery":Vector2(672,588)}
const PEOPLE := {"Ranga":[Vector2(236,410),4,1],"Rigurd":[Vector2(474,404),6,0],"Kaijin":[Vector2(730,408),20,2],
	"Shuna":[Vector2(632,562),11,4],"Hakurou":[Vector2(464,246),17,4]}
const GOLD := Color("ffde95")
const TEAL := Color("91f9db")
const WHITE := Color("f5eff0")
const NAVY := Color("0a192dec")
var save := VillageSave.new()
var ledger := VillageLedger.new()
var art := VillageArt.new()
var cast := StudyCatalog.new()
var player := CaveExplorer.new()
var camera := Camera2D.new()
var actors := Node2D.new()
var above := Node2D.new()
var hud := Control.new()
var cues := CombatCues.new()
var grid := AStarGrid2D.new()
var homes := {}
var people := {}
var pad := false
var tip := ""
var ttl := 0.0
var nearby := ""
var tracked := ""
var request_key := ""
var roads_key := ""
var v: Village:
	get: return save.current


func _ready() -> void:
	CaveExplorer.bind_inputs()
	BattleInput.bind()
	save.load_profile()
	_ground()
	actors.name = "Residents"
	actors.y_sort_enabled = true
	add_child(actors)
	for id: String in SITES:
		var sprite := Sprite2D.new()
		sprite.name = id
		sprite.position = SITES[id]
		sprite.offset = Vector2(0,-32)
		actors.add_child(sprite)
		homes[id] = sprite
	for id: String in PEOPLE:
		var person := Node2D.new()
		person.name = id
		person.position = PEOPLE[id][0]
		person.draw.connect(_person.bind(person,id))
		actors.add_child(person)
		people[id] = person
	actors.add_child(player)
	player.position = POSTS.entry
	add_child(camera)
	add_child(cues)
	above.name = "Above"
	add_child(above)
	above.draw.connect(_details)
	var layer := CanvasLayer.new()
	add_child(layer)
	layer.add_child(hud)
	hud.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	hud.draw.connect(_draw_hud)
	layer.add_child(ledger)
	ledger.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	ledger.save = save
	ledger.hide()
	ledger.changed.connect(_changed)
	ledger.leave.connect(_leave)
	ledger.track.connect(func(site: String): tracked = site)
	_refresh()
	_follow()
	if save.damaged:
		ledger.open(0)


func _ground() -> void:
	var floor_layer := TileMapLayer.new()
	floor_layer.name = "Ground"
	var atlas := TileSetAtlasSource.new()
	atlas.texture = art.terrain()
	atlas.texture_region_size = Vector2i(16,16)
	var tiles := TileSet.new()
	tiles.tile_size = Vector2i(16,16)
	tiles.add_source(atlas,0)
	floor_layer.tile_set = tiles
	add_child(floor_layer)
	grid.region = Rect2i(0,0,64,48)
	grid.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_NEVER
	grid.update()
	for y in 48:
		for x in 64:
			atlas.create_tile(Vector2i(x,y))
			floor_layer.set_cell(Vector2i(x,y),0,Vector2i(x,y))
	for rect: Rect2i in [Rect2i(0,0,1024,112),Rect2i(0,0,96,768),Rect2i(928,0,96,768),
			Rect2i(0,624,496,144),Rect2i(528,624,496,144),Rect2i(496,736,32,32)]:
		_block(rect)
	for y in [316,476,626]:
		for x in [212,320,666,766]:
			_block(Rect2i(x-12,y-24,48,32))
	for id: String in POSTS:
		var marker := Marker2D.new()
		marker.name = id
		marker.position = POSTS[id]
		add_child(marker)
	# The physical rectangles also supply the navigation mask.
	for pos: Vector2 in SITES.values():
		_block(Rect2i(Vector2i(pos)-Vector2i(48,48),Vector2i(96,48)))
	var nav := NavigationRegion2D.new()
	var poly := NavigationPolygon.new()
	var points := PackedVector2Array()
	for y in 49:
		for x in 65:
			points.append(Vector2(x*16,y*16))
	poly.vertices = points
	for y in 48:
		for x in 64:
			if not grid.is_point_solid(Vector2i(x,y)):
				var n := 65*y+x
				poly.add_polygon(PackedInt32Array([n,n+1,n+66,n+65]))
	nav.navigation_polygon = poly
	add_child(nav)


func _block(rect: Rect2i) -> void:
	var body := StaticBody2D.new()
	var shape := CollisionShape2D.new()
	shape.shape = RectangleShape2D.new()
	shape.shape.size = rect.size
	shape.position = rect.get_center()
	body.add_child(shape)
	add_child(body)
	for y in range(rect.position.y/16,ceili(rect.end.y/16.0)):
		for x in range(rect.position.x/16,ceili(rect.end.x/16.0)):
			grid.set_point_solid(Vector2i(x,y))


func _person(person: Node2D,id: String) -> void:
	var index: int = 7 if id=="Rigurd" and v.step>0 else PEOPLE[id][1]
	var src := cast.view(cast.data.studies[index],0)
	var dest := Rect2(-src.size.x/2,-src.size.y,src.size.x,src.size.y)
	person.draw_set_transform(Vector2(2,0),0,Vector2(1,0.38))
	person.draw_circle(Vector2.ZERO,12,Color("18323280"))
	person.draw_set_transform(Vector2.ZERO)
	person.draw_texture_rect_region(cast.TURNS,dest,src)
	person.draw_texture_rect_region(cast.GEAR,dest,src)


func _refresh() -> void:
	for id: String in homes:
		homes[id].texture = art.building(id,P.SITES.keys().find(id),v.buildings.has(id),v.step==7,Goods.effect(v.outfit[3]))
	for id: String in people:
		people[id].visible = v.step>=PEOPLE[id][2] and (id!="Ranga" or v.buildings.has("stable"))
		people[id].queue_redraw()
	above.queue_redraw()
	hud.queue_redraw()


func _details() -> void:
	for id: String in POSTS:
		if id=="entry" or (id=="Checkpoint" and save is Chronicle):
			continue
		var at: Vector2 = POSTS[id]
		var tint := TEAL if id=="Checkpoint" else GOLD
		above.draw_rect(Rect2(at-Vector2(2,14),Vector2(4,14)),Color("543c37"))
		above.draw_rect(Rect2(at-Vector2(9,21),Vector2(18,12)),Color("543138"))
		above.draw_rect(Rect2(at-Vector2(7,19),Vector2(14,8)),tint)
		above.draw_rect(Rect2(at-Vector2(4,16),Vector2(8,2)),Color("774034"))
	if v.step==7:
		for y in [304,464]:
			for x in range(0,321,4):
				var at := Vector2(352+x,y+roundi(13*absf(sin(x*PI/160))))
				above.draw_rect(Rect2(at,Vector2(5,2)),Color("5c3940"))
				if x%32==0 and x!=160:
					above.draw_rect(Rect2(at-Vector2(4,0),Vector2(9,14)),Color("883834"))
					above.draw_rect(Rect2(at-Vector2(3,-2),Vector2(7,9)),Color("ff8755"))
					above.draw_rect(Rect2(at-Vector2(1,-2),Vector2(3,9)),GOLD)


func _changed(verb: String,id: String) -> void:
	cues.play("mend" if verb in ["build","event"] else "parry")
	if verb in ["build","event","equip","remove","recover"]:
		_refresh()
	if verb=="build":
		EventBus.quest_updated.emit(&"settlement" if save is Chronicle else &"village_practice",StringName(id))


func _leave() -> void:
	SceneRouter.go(&"title")


func _follow() -> void:
	camera.position = player.position.clamp(Vector2(240,135),Vector2(784,633)).round()
	nearby = ""
	var best := 39.0
	for table: Dictionary in [SITES,POSTS,PEOPLE]:
		for id: String in table:
			if id=="entry" or (people.has(id) and not people[id].visible):
				continue
			var at: Vector2 = PEOPLE[id][0] if people.has(id) else table[id]
			var dist := player.position.distance_to(at)
			if dist<best:
				best = dist
				nearby = id
	ledger.location = nearby
	if tracked!="" and nearby==tracked:
		tracked = ""
	if v.step==7:
		above.modulate.a = 0.35 if absf(player.position.y-318)<29 or absf(player.position.y-478)<29 else 1.0
	hud.queue_redraw()


func _physics_process(delta: float) -> void:
	if ledger.visible:
		return
	ttl = maxf(0,ttl-delta)
	player.advance(CaveExplorer.read_command(),delta)
	_follow()


func at_square() -> bool:
	return nearby in ["","Checkpoint"] and player.position.distance_to(POSTS.entry)<78


func _interact() -> void:
	if nearby=="Return":
		ledger.open(7,"",pad)
	elif nearby in P.AREAS:
		ledger.open(1,nearby,pad)
	elif SITES.has(nearby) and v.buildings.has(nearby):
		ledger.pad = pad
		ledger.visit(nearby)
	elif nearby=="Discovery" or PEOPLE.has(nearby):
		var lines := {"Ranga":"The pups learned to follow the bell. Now they want to carry it.",
			"Rigurd":"Two families want a roof before the rains." if not v.families else "I need a longer table for supper.",
			"Kaijin":"Two measures of ore and a little charcoal. Mind the sparks.",
			"Shuna":"I saved the silk scraps. We can hang them between the eaves.",
			"Hakurou":"A good guard learns when to put the sword away.",
			"Discovery":"Two sets of prints in the clay. A wolf walked a child home."}
		tip = nearby+"    /    "+lines[nearby]
		ttl = 4
	else:
		ledger.open(0,nearby,pad)


func _input(event: InputEvent) -> void:
	if ledger.visible:
		get_viewport().set_input_as_handled()
		ledger.handle(event)
		return
	if not event.is_pressed() or event.is_echo():
		return
	pad = event is InputEventJoypadButton
	if event.is_action_pressed("interact"):
		_interact()
	elif event.is_action_pressed("map") or (pad and event.button_index==JOY_BUTTON_START):
		ledger.open(0,"",pad)
	elif event.is_action_pressed("ui_cancel") or (pad and event.button_index==JOY_BUTTON_B):
		ledger.open(7,"",pad)
	elif (event is InputEventKey and event.physical_keycode==KEY_Q) or (pad and event.button_index==JOY_BUTTON_Y):
		tip = save.run("use",v.outfit[4]) if v.outfit[4]!="" else "Choose a quick item in the bag"
		if tip=="":
			tip = "Health    %d / 100"%v.health
			cues.play("mend")
		ttl = 2
	elif event is InputEventMouseButton and event.button_index==MOUSE_BUTTON_LEFT:
		_interact()


func _text(x: int,y: int,value: String,ink := WHITE,size := 10) -> void:
	hud.draw_string(ThemeDB.fallback_font,Vector2(x,y),value,HORIZONTAL_ALIGNMENT_LEFT,-1,size,ink)


func _draw_hud() -> void:
	hud.draw_rect(Rect2(9,8,149,39),NAVY)
	hud.draw_rect(Rect2(9,8,2,39),GOLD)
	_text(18,22,"TEMPEST" if v.step==7 else "GOBLIN VILLAGE",GOLD,10)
	_text(18,38,"Stage %d    /    %s"%[v.stage(),P.STAGES[v.stage()]],TEAL,9)
	hud.draw_rect(Rect2(291,8,180,39),NAVY)
	_text(302,22,"%d people     %d coins     %d HP"%[v.population(),v.coins,v.health],WHITE,9)
	var goal := "Festival   /   Visit the council"
	if v.step<7:
		goal = "Build   /   "+P.SITES[v.next_site()][0] if v.need_build() else "Preview   /   "+P.MILESTONES[v.step]
	if save is Chronicle:
		goal = "Square    /    "+Road.STOPS[save.stop][2]
	_text(302,38,goal,GOLD,9)
	var hint := "Back   Ledger      Y   Quick item      B   Profile" if pad else "M   Ledger      Q   Quick item      Esc   Profile"
	if request_key:
		hint = "Back  Ledger   LT + L3  Requests" if pad else "M  Ledger    "+request_key+"  Requests"
		if roads_key:
			hint += "   LT + Start  Roads" if pad else "    "+roads_key+"  Roads"
	if nearby!="":
		var target: String = P.SITES[nearby][0] if SITES.has(nearby) else nearby.capitalize()
		hint = ("A" if pad else "Enter")+"    "+target+"      /      "+hint
	if save is Chronicle and at_square():
		hint = ("A" if pad else "Enter")+"    Continue    /    "+("R3" if pad else SkillInput.new().label("gear"))+"  Shrine    /    "+hint
	if tracked!="":
		var destination: Vector2 = SITES[tracked]+Vector2(0,16)
		var delta := destination-player.position
		var center := (destination-camera.position+Vector2(240,135)).clamp(Vector2(18,60),Vector2(462,221))
		var direction := delta.normalized()
		hud.draw_circle(center,10,NAVY)
		hud.draw_colored_polygon(PackedVector2Array([center+direction*7,center+direction.rotated(2.4)*7,center+direction.rotated(-2.4)*7]),GOLD)
		hint = "%s    /    %d tiles"%( [P.SITES[tracked][0],ceili(delta.length()/16)] )
	if ttl>0:
		hint = tip
	var width := ceili(ThemeDB.fallback_font.get_string_size(hint,HORIZONTAL_ALIGNMENT_LEFT,-1,9).x)+20
	hud.draw_rect(Rect2(240-width/2,242,width,19),NAVY)
	_text(250-width/2,255,hint,WHITE,9)
