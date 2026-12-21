class_name CampaignStage
extends Sprite2D
## Orthographic relief underneath the campaign's Y-sorted cast. One world pixel
## always projects onto one collision pixel, including during camera shake.
const SCALE := 20.0
const TILT := 0.94
const FRAME := Vector2(480,270)
const SLIME := preload("res://assets/hd2d_cast/rimuru_slime.png")
const HUMAN := preload("res://assets/hd2d_cast/rimuru_human.png")
var actor: CaveExplorer
var ground: TileMapLayer
var view: SubViewport
var lens: Camera3D
var wisp: OmniLight3D
var fire: OmniLight3D
var clock := 0.0
var biome := ""
var glade := Node2D.new()
var pins: Array[Node2D] = []


static func project(at: Vector2, height := 0.0) -> Vector3:
	return Vector3(at.x/SCALE,height,at.y/(SCALE*sin(TILT)))


static func mount(room: Node2D, player: CaveExplorer, actors: Node2D, shrine: Vector2, theme: String) -> CampaignStage:
	var stage := CampaignStage.new()
	stage.name = "CampaignStage"
	stage.biome = theme
	stage.actor = player
	stage.ground = room.get_node("Ground")
	room.add_child(stage)
	room.move_child(stage,stage.ground.get_index()+1)
	room.add_child(stage.glade)
	room.move_child(stage.glade,stage.get_index()+1)
	stage.glade.draw.connect(stage._atmosphere)
	stage._dress(actors,shrine,theme)
	player.campaign_art = true
	if DisplayServer.get_name()!="headless":
		stage.build(shrine,theme)
	return stage


func _dress(actors: Node2D, shrine: Vector2, theme: String) -> void:
	var points := [shrine]
	if theme=="square":
		points.append_array([Vector2(681,408),Vector2(366,572),Vector2(531,250)])
	elif theme!="cave":
		for x in range(230,int(ground.get_used_rect().size.x*16)-90,201):
			var pos := Vector2(x,shrine.y+(-97 if x%2==0 else 104))
			if get_parent().walkable(Vector2i(pos/16),false):
				points.append(pos)
	for i in points.size():
		var prop := Node2D.new()
		prop.name = "RestBeacon" if i==0 else "Wayside%d"%i
		prop.position = points[i]
		actors.add_child(prop)
		prop.draw.connect(_prop.bind(prop,i,theme))
		pins.append(prop)


func _prop(node: Node2D, index: int, theme: String) -> void:
	var dark := Color("211933")
	var gold := Color("ffd478")
	node.draw_set_transform(Vector2(3,0),0,Vector2(1,0.36))
	node.draw_circle(Vector2.ZERO,14,Color("100d2a66"))
	node.draw_set_transform(Vector2.ZERO)
	if index==0:
		for i in 3:
			var half := 12-3*i
			node.draw_rect(Rect2i(-half,-3-i*4,half*2,5),dark)
			node.draw_rect(Rect2i(1-half,-3-i*4,half*2-2,2),Color("8093ab"))
		var offset := 0.0 if Settings.reduced_motion else roundf(2*sin(clock*2))
		node.draw_set_transform(Vector2(0,-20+offset))
		node.draw_circle(Vector2.ZERO,11,Color("64f8ef24"))
		node.draw_colored_polygon(PackedVector2Array([Vector2(0,-9),Vector2(5,0),Vector2(0,7),Vector2(-5,0)]),Color("47d9f1"))
		node.draw_line(Vector2(0,-7),Vector2(-3,0),Color.WHITE,2)
		node.draw_arc(Vector2.ZERO,12,0.3,2.8,12,gold,1)
	elif index%2:
		# Lashing and a torn pennant mark the supply route.
		node.draw_rect(Rect2i(-3,-33,5,34),dark)
		node.draw_rect(Rect2i(-2,-32,2,32),Color("b57245"))
		node.draw_rect(Rect2i(-6,-31,24,3),gold)
		var cloth := Color("a53a37") if theme in ["ash","fire"] else Color("28538d")
		node.draw_rect(Rect2i(3,-28,13,18),cloth)
		node.draw_rect(Rect2i(3,-11,5,5),cloth)
		node.draw_rect(Rect2i(12,-11,4,3),cloth)
		node.draw_rect(Rect2i(4,-27,1,15),gold)
		node.draw_arc(Vector2(10,-20),3,0,TAU,8,gold,1)
	else:
		for i in 2:
			var at := Vector2(-14+i*13,-10-i*4)
			node.draw_rect(Rect2(at,Vector2(16,12)),dark)
			node.draw_rect(Rect2(at+Vector2.ONE,Vector2(14,9)),Color("965c40"))
			for x in [3,11]:
				node.draw_rect(Rect2(at+Vector2(x,0),Vector2(2,11)),gold)
		node.draw_line(Vector2(-10,-10),Vector2(1,-21),Color("d3b375"),3)
		node.draw_circle(Vector2(1,-21),4,Color("b7eb99"))


func _lamp(at: Vector3, tint: Color, reach: float) -> OmniLight3D:
	var light := OmniLight3D.new()
	view.add_child(light)
	light.position = at
	light.light_color = tint
	light.omni_range = reach
	light.light_specular = 0.15
	return light


func build(shrine: Vector2, theme: String) -> void:
	view = SubViewport.new()
	view.size = Vector2i(FRAME)
	view.own_world_3d = true
	view.render_target_update_mode = SubViewport.UPDATE_ONCE
	view.transparent_bg = true
	add_child(view)
	var atlas: TileSetAtlasSource = ground.tile_set.get_source(0)
	var size := atlas.texture.get_size()
	var slab := MeshInstance3D.new()
	var mesh := PlaneMesh.new()
	mesh.size = Vector2(size.x/SCALE,size.y/(SCALE*sin(TILT)))
	var material := StandardMaterial3D.new()
	material.albedo_texture = atlas.texture
	material.albedo_color = Color("d1d9ed") if theme in ["jura","square","marsh"] else Color.WHITE
	material.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
	material.roughness = 1.0
	mesh.material = material
	slab.mesh = mesh
	slab.position = project(size/2)
	view.add_child(slab)
	var atmosphere := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("bbc8f2") if theme=="cave" else Color("ece0fd")
	env.ambient_light_energy = 0.57 if theme=="cave" else 0.46
	atmosphere.environment = env
	view.add_child(atmosphere)
	var sun := DirectionalLight3D.new()
	sun.rotation = Vector3(-0.96,-0.7,0)
	sun.light_color = Color("cdeaff") if theme=="cave" else Color("ffe3ac")
	sun.light_energy = 0.61 if theme=="cave" else 0.51
	sun.shadow_enabled = true
	sun.directional_shadow_mode = DirectionalLight3D.SHADOW_ORTHOGONAL
	sun.directional_shadow_max_distance = 58
	view.add_child(sun)
	lens = Camera3D.new()
	lens.projection = Camera3D.PROJECTION_ORTHOGONAL
	lens.size = FRAME.y/SCALE
	lens.rotation.x = -TILT
	view.add_child(lens)
	wisp = _lamp(Vector3.ZERO,Color("74dfff"),4.2)
	fire = _lamp(project(shrine,1.3),Color("ffb257"),5.0)
	if theme=="square":
		for point in [Vector2(318,391),Vector2(690,557),Vector2(535,203)]:
			_scenery("lantern_post",point,0.85)
			_lamp(project(point,1.5),Color("ffb768"),4.5).light_energy = 1.1
	else:
		var room: CaveMap = get_parent()
		if theme in ["jura","marsh"]:
			for x in range(64,room.size.x-32,95):
				var edge := -1 if x%2 else 1
				_scenery("bush_flower",Vector2(x,shrine.y+edge*104),0.94)
				_scenery("cedar_tree",Vector2(x+28,shrine.y+edge*146),0.86)
		elif theme=="cave":
			for spot in room.water:
				if int(spot.x+3*spot.y)%352==0:
					_scenery("crystal_cluster",spot,0.36)
		for j in range(1,room.plan.size()-1):
			for i in range(1,room.plan[j].length()-1):
				var mark := room.plan[j][i]
				if mark not in ["C","#"] or (i*17+j*23)%5!=0 or room.plan[j+1][i] in ["C","#"]:
					continue
				var model := "crystal_cluster" if theme=="cave" else "boulder"
				if theme in ["jura","marsh"]:
					model = "cedar_tree" if i%2 else "anime_tree"
				elif theme in ["fire","ash"]:
					model = "magma_pillar"
				_scenery(model,Vector2(i*32+16,j*32+14),0.6+0.08*(i%4))
	texture = view.get_texture()
	texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	scale = Vector2.ONE
	_update_view()


func _scenery(model: String, at: Vector2, factor: float) -> void:
	var resource: PackedScene = load("res://assets/models3d/"+model+".glb")
	var prop: Node3D = resource.instantiate()
	view.add_child(prop)
	prop.position = project(at)
	prop.scale = Vector3.ONE*factor
	prop.rotation.y = sin(at.x)*0.55


var _last_cam := Vector2(-99999, -99999)
var _last_actor := Vector2(-99999, -99999)
var _last_fire := -1.0


func _update_view() -> void:
	var center := get_viewport_rect().get_center()
	position = (get_canvas_transform().affine_inverse()*center).round()
	var next_fire := 1.1+0.12*sin(clock*5.3)
	if position != _last_cam or actor.position.round() != _last_actor or absf(next_fire - _last_fire) > 0.03:
		_last_cam = position
		_last_actor = actor.position.round()
		_last_fire = next_fire
		lens.position = project(position)+lens.transform.basis.z*32.0
		wisp.position = project(actor.position,1.2)
		wisp.light_energy = 0.54
		fire.light_energy = next_fire
		view.render_target_update_mode = SubViewport.UPDATE_ONCE


func _process(delta: float) -> void:
	if not Settings.reduced_motion:
		clock += delta
		pins[0].queue_redraw()
		glade.queue_redraw()
	if view:
		_update_view()


func _atmosphere() -> void:
	var area := Vector2(ground.get_used_rect().size*16)
	var grove := biome in ["jura","square","marsh"]
	if grove:
		# Cool islands of shade, broken by shafts of warm light beneath the canopy.
		for i in int(area.x/66):
			var at := Vector2(30+i*66,area.y/2+sin(i*2.24)*140)
			glade.draw_set_transform(at,-0.33,Vector2(1,0.54))
			for j in 6:
				var offset := Vector2.from_angle(j*2.4)*j*7
				glade.draw_circle(offset,42-j*3,Color("14385709"))
			glade.draw_set_transform(Vector2.ZERO)
		for i in int(area.x/185):
			var top := Vector2(134+i*185+sin(clock*0.4+i)*7,area.y/2-166)
			for j in 3:
				var start := top+Vector2(j*13,0)
				var end := start+Vector2(-129,250)
				glade.draw_colored_polygon(PackedVector2Array([start,start+Vector2(9,0),
					end+Vector2(18,0),end]),Color("fff8bc0d"))
	for i in int(area.x/9):
		var x := fposmod(i*139+sin(clock+i)*4,area.x)
		var y := fposmod(i*61-clock*(3+i%4),area.y)
		var alpha := 0.36+0.26*sin(clock+i)
		glade.draw_rect(Rect2(roundf(x),roundf(y),2,1),Color(1,0.93,0.6,alpha) if grove else Color(0.51,0.91,1,alpha))


static func draw_hero(player: CaveExplorer, combat: HeroCombat, time: float) -> void:
	var human := player.human
	var frame := Vector2(64,64) if human else Vector2(48,40)
	var row := 2 if combat and combat.strike else 1 if player.moving else 0
	var count := 6 if row==1 else 4
	var index := 0 if Settings.reduced_motion else int(time*9)%count
	var side := -1 if player.facing.x<0 else 1
	player.draw_set_transform(Vector2.ZERO,0,Vector2(1,0.35))
	player.draw_circle(Vector2(2,0),14,Color("10132a66"))
	player.draw_circle(Vector2.ZERO,10,Color("10132a66"))
	var roll := 0.0
	if combat and combat.dash_left>0 and not Settings.reduced_motion:
		roll = TAU*(1.0-combat.dash_left/HeroCombat.DODGE)
	var height := 22 if human else 8
	player.draw_set_transform(Vector2(0,-height),roll,Vector2(side,1))
	var dimensions := Vector2(48,48) if human else frame
	var offset := Vector2(-24,-24) if human else Vector2(-24,-18)
	player.draw_texture_rect_region(HUMAN if human else SLIME,Rect2(offset,dimensions),Rect2(frame*Vector2(index,row),frame))
	player.draw_set_transform(Vector2.ZERO)
	if human and combat and combat.guarding and combat.stats.get("block",0.0)>0:
		var metal := Color("c0efff") if combat.stats.stability>10 else Color("ffcf83")
		player.draw_set_transform(Vector2(11*side,-17),0,Vector2(side,1))
		player.draw_colored_polygon(PackedVector2Array([Vector2(-6,-8),Vector2(6,-8),Vector2(5,3),Vector2(0,9),Vector2(-5,3)]),metal)
		player.draw_rect(Rect2(-4,-6,8,9),Color("334358"))
		player.draw_rect(Rect2(-1,-5,2,9),metal)
		player.draw_set_transform(Vector2.ZERO)
