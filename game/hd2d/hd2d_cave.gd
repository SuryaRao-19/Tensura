extends Node3D
## Connected 3-Realm True 2.5D HD-2D Action RPG:
##   0: Storm Dragon Sanctuary (cave, glowing water, arcane altar, animated wisps)
##   1: Tempest Square at Dusk (forest, river bridge, lanterns, Shuna, Goblin, Ranga companion)
##   2: Ember Ring (volcanic magma arena, animated Ifrit boss with 2 phases & telegraphs)

@export var diorama_only := false
@export var initial_realm := "sanctuary"
@export var initial_human := false

const REALMS := ["sanctuary", "tempest", "ember_ring"]
const REALM_TITLES := {
	"sanctuary": ["STORM DRAGON SANCTUARY", "ACT I   ·   CAVE OF AWAKENING"],
	"tempest": ["TEMPEST SQUARE", "ACT II   ·   FOREST AT DUSK"],
	"ember_ring": ["THE EMBER RING", "BOSS   ·   IFRIT, LORD OF FLAME"]
}

var realm := "sanctuary"
var cam := Camera3D.new()
var env_node := WorldEnvironment.new()
var stage_root := Node3D.new()
var hero := Node3D.new()
var hero_sprite := Hd2dSprite.new()
var hero_light := OmniLight3D.new()
var companion := Hd2dSprite.new()
var magic_ring: MeshInstance3D
var lanterns: Array[OmniLight3D] = []
var crystals: Array[MeshInstance3D] = []
var wisps: Array[Dictionary] = []
var npcs: Array[Dictionary] = []
var portals: Array[Dictionary] = []
var slashes: Array[Dictionary] = []
var ghosts: Array[Dictionary] = []
var projectiles: Array[Dictionary] = []
var damage_pops: Array[Dictionary] = []
var boss_node: Hd2dSprite
var boss_hp := 0
var boss_max := 220
var boss_phase := 1
var boss_timer := 0.0
var boss_defeated := false

var floor_tex: Dictionary
var wall_tex: Dictionary
var human_form := false
var cam_mode := 0
var elapsed := 0.0
var vel := Vector3.ZERO
var height_y := 0.0
var vel_y := 0.0
var facing_x := 1.0
var ghost_timer := 0.0
var hitstop := 0.0
var shake := 0.0
var combo := 0
var hero_hp := 100
var hero_mp := 100.0
var hero_invuln := 0.0
var intro_time := 3.4
var dialog_text := ""
var dialog_speaker := ""
var hud_layer := CanvasLayer.new()
var hud_ctrl := Control.new()
var portrait_rect := TextureRect.new()
var sky_mat: ShaderMaterial
var lighting_mode := 0
var _env_cache: Dictionary = {}
var _tex_cache: Dictionary = {}
var burst_particles := CPUParticles3D.new()
var banner_tex: GradientTexture2D
var sun_light: DirectionalLight3D


func _ready() -> void:
	floor_tex = Hd2dTextures.stone_floor()
	wall_tex = Hd2dTextures.cliff_wall()
	_build_core_rig()
	load_realm(initial_realm)
	if initial_human and not human_form:
		toggle_form()
	if diorama_only:
		intro_time = 0.0
	if not diorama_only:
		_build_hud()


func _spawn_env(name: String, pos: Vector3, scale_v := Vector3.ONE, yaw := 0.0) -> Node3D:
	var path := "res://assets/models3d/%s.glb" % name
	if not _env_cache.has(path):
		_env_cache[path] = load(path)
	var inst := (_env_cache[path] as PackedScene).instantiate() as Node3D
	inst.position = pos
	inst.scale = scale_v
	inst.rotation.y = yaw
	stage_root.add_child(inst)
	return inst


func _load_tex(path: String) -> Texture2D:
	if not _tex_cache.has(path):
		_tex_cache[path] = load(path)
	return _tex_cache[path]


func _add_grass_ring(inner_r: float, outer_r: float, count: int) -> void:
	var mm := MultiMesh.new()
	mm.transform_format = MultiMesh.TRANSFORM_3D
	mm.instance_count = count
	var blade := QuadMesh.new()
	blade.size = Vector2(0.46, 0.56)
	var gm := ShaderMaterial.new()
	gm.shader = preload("res://shaders/anime_grass.gdshader")
	blade.material = gm
	mm.mesh = blade
	var rng := RandomNumberGenerator.new()
	rng.seed = 2026
	for i in count:
		var ang := rng.randf_range(0.0, TAU)
		var r := sqrt(rng.randf_range(inner_r * inner_r, outer_r * outer_r))
		var sc := rng.randf_range(0.75, 1.4)
		var b := Basis.from_euler(Vector3(0, rng.randf_range(0.0, TAU), 0)).scaled(Vector3(sc, sc, sc))
		mm.set_instance_transform(i, Transform3D(b, Vector3(cos(ang) * r, 0.24 * sc, sin(ang) * r + 0.5)))
	var mmi := MultiMeshInstance3D.new()
	mmi.multimesh = mm
	mmi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	stage_root.add_child(mmi)


func _add_mountains(radius: float, count: int, y_off: float, y_scale := 0.72) -> void:
	for i in count:
		var ang := i * TAU / count + 0.15
		_spawn_env("mountain_ridge", Vector3(cos(ang) * radius, y_off, sin(ang) * radius),
			Vector3(1.8 + fmod(i * 0.37, 0.8), (1.2 + fmod(i * 0.41, 0.7)) * y_scale, 1.6), -ang + PI * 0.5)


func _apply_tempest_sky() -> void:
	var env := env_node.environment
	match lighting_mode:
		0:
			sky_mat.set_shader_parameter("zenith_color", Color(0.16, 0.22, 0.56))
			sky_mat.set_shader_parameter("mid_color", Color(0.62, 0.36, 0.58))
			sky_mat.set_shader_parameter("horizon_color", Color(1.0, 0.66, 0.40))
			sky_mat.set_shader_parameter("cloud_lit", Color(1.0, 0.90, 0.72))
			sky_mat.set_shader_parameter("cloud_shadow", Color(0.46, 0.32, 0.54))
			sky_mat.set_shader_parameter("cloud_amount", 0.54)
			sky_mat.set_shader_parameter("star_amount", 0.25)
			sky_mat.set_shader_parameter("sun_dir", Vector3(-0.48, 0.20, -0.85))
			sun_light.light_color = Color("ffd096")
			sun_light.light_energy = 1.05
			sun_light.rotation_degrees = Vector3(-24, -32, 0)
			env.ambient_light_color = Color("46324d")
			env.ambient_light_energy = 0.45
			env.fog_light_color = Color("8c566c")
			env.fog_density = 0.011
		1:
			sky_mat.set_shader_parameter("zenith_color", Color(0.12, 0.44, 0.92))
			sky_mat.set_shader_parameter("mid_color", Color(0.36, 0.68, 0.98))
			sky_mat.set_shader_parameter("horizon_color", Color(0.78, 0.92, 1.0))
			sky_mat.set_shader_parameter("cloud_amount", 0.52)
			sky_mat.set_shader_parameter("star_amount", 0.0)
			sun_light.light_color = Color("fff4dc")
			sun_light.light_energy = 1.15
			sun_light.rotation_degrees = Vector3(-42, -26, 0)
			env.ambient_light_color = Color("465872")
			env.ambient_light_energy = 0.48
			env.fog_light_color = Color("9ec8ec")
			env.fog_density = 0.008
		_:
			sky_mat.set_shader_parameter("zenith_color", Color(0.04, 0.06, 0.22))
			sky_mat.set_shader_parameter("mid_color", Color(0.14, 0.14, 0.42))
			sky_mat.set_shader_parameter("horizon_color", Color(0.38, 0.28, 0.66))
			sky_mat.set_shader_parameter("cloud_amount", 0.40)
			sky_mat.set_shader_parameter("star_amount", 1.0)
			sun_light.light_color = Color("b0c8ff")
			sun_light.light_energy = 0.85
			sun_light.rotation_degrees = Vector3(-34, 34, 0)
			env.ambient_light_color = Color("28244a")
			env.ambient_light_energy = 0.42
			env.fog_light_color = Color("221c44")
			env.fog_density = 0.013


func _build_core_rig() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	sky_mat = ShaderMaterial.new()
	sky_mat.shader = preload("res://shaders/anime_sky.gdshader")
	sky.sky_material = sky_mat
	sky.radiance_size = Sky.RADIANCE_SIZE_128
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("2a365c")
	env.ambient_light_energy = 0.42
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = 0.96
	env.glow_enabled = true
	env.glow_intensity = 0.42
	env.glow_strength = 0.78
	env.glow_bloom = 0.06
	env.glow_hdr_threshold = 1.25
	env.glow_blend_mode = Environment.GLOW_BLEND_MODE_ADDITIVE
	env.fog_enabled = true
	env.fog_mode = Environment.FOG_MODE_EXPONENTIAL
	env.fog_density = 0.016
	env_node.environment = env
	add_child(env_node)

	sun_light = DirectionalLight3D.new()
	sun_light.rotation_degrees = Vector3(-52, -32, 0)
	sun_light.shadow_enabled = true
	add_child(sun_light)

	cam.fov = 38.0
	cam.near = 0.1
	cam.far = 90.0
	add_child(cam)
	cam.make_current()

	add_child(stage_root)

	hero.position = Vector3(0.0, 0.26, -0.15)
	add_child(hero)
	hero_sprite.setup("rimuru_slime", 0.036)
	hero_sprite.position = Vector3(0.0, 0.62, 0.0)
	hero.add_child(hero_sprite)

	hero_light.light_color = Color("5fe3ff")
	hero_light.light_energy = 1.75
	hero_light.omni_range = 4.6
	hero_light.position = Vector3(0.0, 0.85, 0.4)
	hero.add_child(hero_light)

	companion.setup("direwolf", 0.034)
	companion.visible = false
	add_child(companion)

	burst_particles.one_shot = true
	burst_particles.emitting = false
	burst_particles.amount = 28
	burst_particles.lifetime = 0.52
	burst_particles.explosiveness = 0.95
	burst_particles.direction = Vector3(0, 1, 0)
	burst_particles.spread = 115.0
	burst_particles.initial_velocity_min = 2.0
	burst_particles.initial_velocity_max = 4.8
	burst_particles.gravity = Vector3(0, -5.0, 0)
	var bquad := QuadMesh.new()
	bquad.size = Vector2(0.22, 0.22)
	burst_particles.mesh = bquad
	var bmat := StandardMaterial3D.new()
	bmat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	bmat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	bmat.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	bmat.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	bmat.albedo_texture = Hd2dTextures.soft_dot(Color("7cf4ff"))
	burst_particles.material_override = bmat
	add_child(burst_particles)


func _stone_mat(tex: Dictionary, uv_scale: Vector3, tint := Color.WHITE) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = tint
	mat.albedo_texture = tex.albedo
	mat.normal_enabled = true
	mat.normal_texture = tex.normal
	mat.normal_scale = 1.35
	mat.roughness = 0.72
	mat.metallic = 0.08
	mat.uv1_scale = uv_scale
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
	return mat


func _clear_stage() -> void:
	for child in stage_root.get_children():
		stage_root.remove_child(child)
		child.queue_free()
	for s: Dictionary in slashes:
		s.node.queue_free()
	slashes.clear()
	for p: Dictionary in projectiles:
		p.node.queue_free()
	projectiles.clear()
	for g: Dictionary in ghosts:
		g.node.queue_free()
	ghosts.clear()
	lanterns.clear()
	crystals.clear()
	wisps.clear()
	npcs.clear()
	portals.clear()
	damage_pops.clear()
	boss_node = null
	dialog_text = ""


func load_realm(target: String, spawn_x := 0.0) -> void:
	if target not in REALMS:
		return
	realm = target
	_clear_stage()
	intro_time = 3.2
	hero.position = Vector3(spawn_x, 0.26 if target == "sanctuary" else 0.04, -0.15 if target == "sanctuary" else 0.2)
	companion.visible = (target == "tempest" and not diorama_only)
	companion.position = hero.position + Vector3(-1.3, 0.9, 0.4)

	var env := env_node.environment
	if target == "sanctuary":
		sky_mat.set_shader_parameter("zenith_color", Color(0.03, 0.06, 0.18))
		sky_mat.set_shader_parameter("mid_color", Color(0.06, 0.14, 0.34))
		sky_mat.set_shader_parameter("horizon_color", Color(0.10, 0.34, 0.56))
		sky_mat.set_shader_parameter("cloud_amount", 0.28)
		sky_mat.set_shader_parameter("star_amount", 0.95)
		env.ambient_light_color = Color("2a365c")
		env.ambient_light_energy = 0.42
		env.fog_light_color = Color("0c2040")
		env.fog_density = 0.016
		sun_light.light_color = Color("8cc2ff")
		sun_light.light_energy = 0.95
		_build_sanctuary_stage()
		if not diorama_only:
			AudioService.play_theme("cave")
	elif target == "tempest":
		_apply_tempest_sky()
		_build_tempest_stage()
		if not diorama_only:
			AudioService.play_theme("village")
	else:
		sky_mat.set_shader_parameter("zenith_color", Color(0.10, 0.02, 0.06))
		sky_mat.set_shader_parameter("mid_color", Color(0.36, 0.07, 0.08))
		sky_mat.set_shader_parameter("horizon_color", Color(0.95, 0.34, 0.08))
		sky_mat.set_shader_parameter("cloud_lit", Color(1.0, 0.48, 0.16))
		sky_mat.set_shader_parameter("cloud_shadow", Color(0.22, 0.04, 0.06))
		sky_mat.set_shader_parameter("cloud_amount", 0.56)
		sky_mat.set_shader_parameter("star_amount", 0.15)
		env.ambient_light_color = Color("4a1c1c")
		env.ambient_light_energy = 0.40
		env.fog_light_color = Color("3a0f0a")
		env.fog_density = 0.016
		sun_light.light_color = Color("ff7a3e")
		sun_light.light_energy = 0.98
		_build_ember_stage()
		if not diorama_only:
			AudioService.play_theme("boss")
	_update_camera(0.0, true)


func _add_water(deep: Color, shallow: Color, glow: Color, speed := 1.25) -> void:
	var water := MeshInstance3D.new()
	var plane := PlaneMesh.new()
	plane.size = Vector2(36.0, 26.0)
	plane.subdivide_width = 48
	plane.subdivide_depth = 36
	water.mesh = plane
	water.position = Vector3(0.0, -0.58, -1.5)
	var wmat := ShaderMaterial.new()
	wmat.shader = preload("res://shaders/water_hd2d.gdshader")
	wmat.set_shader_parameter("deep_color", deep)
	wmat.set_shader_parameter("shallow_color", shallow)
	wmat.set_shader_parameter("glow_color", glow)
	wmat.set_shader_parameter("wave_speed", speed)
	water.material_override = wmat
	stage_root.add_child(water)


func _add_motes(col: Color, amount := 64) -> void:
	var motes := CPUParticles3D.new()
	motes.amount = amount
	motes.lifetime = 5.2
	motes.emission_shape = CPUParticles3D.EMISSION_SHAPE_BOX
	motes.emission_box_extents = Vector3(8.5, 3.0, 5.5)
	motes.position = Vector3(0.0, 2.2, -1.2)
	motes.direction = Vector3(0.15, 1.0, 0.0)
	motes.spread = 35.0
	motes.gravity = Vector3.ZERO
	motes.initial_velocity_min = 0.2
	motes.initial_velocity_max = 0.65
	var quad := QuadMesh.new()
	quad.size = Vector2(0.15, 0.15)
	motes.mesh = quad
	var pmat := StandardMaterial3D.new()
	pmat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	pmat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	pmat.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	pmat.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	pmat.albedo_texture = Hd2dTextures.soft_dot(col)
	motes.material_override = pmat
	stage_root.add_child(motes)


func _add_portal(pos: Vector3, dest: String, dest_x: float, label: String, col: Color) -> void:
	var ring := MeshInstance3D.new()
	var quad := QuadMesh.new()
	quad.size = Vector2(2.1, 2.1)
	ring.mesh = quad
	ring.position = pos + Vector3(0, 1.05, 0)
	var rmat := ShaderMaterial.new()
	rmat.shader = preload("res://shaders/magic_ring.gdshader")
	rmat.set_shader_parameter("core_color", col)
	rmat.set_shader_parameter("rim_color", Color.WHITE)
	rmat.set_shader_parameter("speed", 3.2)
	ring.material_override = rmat
	stage_root.add_child(ring)
	var pl := OmniLight3D.new()
	pl.position = pos + Vector3(0, 1.1, 0.3)
	pl.light_color = col
	pl.light_energy = 2.4
	pl.omni_range = 4.2
	stage_root.add_child(pl)
	portals.append({"pos": pos, "dest": dest, "spawn_x": dest_x, "label": label, "node": ring})


func _build_pillar(pos: Vector3, flame_col: Color, stone_tint := Color("b8c4e0")) -> void:
	var pillar := MeshInstance3D.new()
	var pm := BoxMesh.new()
	pm.size = Vector3(0.85, 4.2, 0.85)
	pillar.mesh = pm
	pillar.position = pos + Vector3(0, 2.1, 0)
	pillar.material_override = _stone_mat(wall_tex, Vector3(1.0, 2.2, 1.0), stone_tint)
	stage_root.add_child(pillar)

	var lamp := MeshInstance3D.new()
	var lm := SphereMesh.new()
	lm.radius = 0.20
	lm.height = 0.40
	lamp.mesh = lm
	lamp.position = pos + Vector3(0, 3.1, 0.62)
	var lmat := StandardMaterial3D.new()
	lmat.albedo_color = flame_col.lightened(0.4)
	lmat.emission_enabled = true
	lmat.emission = flame_col
	lmat.emission_energy_multiplier = 3.8
	lamp.material_override = lmat
	stage_root.add_child(lamp)

	var light := OmniLight3D.new()
	light.position = lamp.position
	light.light_color = flame_col.lightened(0.2)
	light.light_energy = 2.9
	light.omni_range = 8.8
	light.shadow_enabled = true
	stage_root.add_child(light)
	lanterns.append(light)


func _build_sanctuary_stage() -> void:
	var deck := MeshInstance3D.new()
	var dm := BoxMesh.new()
	dm.size = Vector3(13.0, 1.2, 8.2)
	deck.mesh = dm
	deck.position = Vector3(0.0, -0.6, 0.0)
	deck.material_override = _stone_mat(floor_tex, Vector3(6.5, 4.0, 1.0))
	stage_root.add_child(deck)

	var altar := MeshInstance3D.new()
	var am := CylinderMesh.new()
	am.top_radius = 2.15
	am.bottom_radius = 2.45
	am.height = 0.24
	altar.mesh = am
	altar.position = Vector3(0.0, 0.12, -0.3)
	altar.material_override = _stone_mat(floor_tex, Vector3(3.0, 3.0, 1.0), Color("c9d3f2"))
	stage_root.add_child(altar)

	magic_ring = MeshInstance3D.new()
	var rm := QuadMesh.new()
	rm.size = Vector2(4.1, 4.1)
	magic_ring.mesh = rm
	magic_ring.rotation_degrees = Vector3(-90, 0, 0)
	magic_ring.position = Vector3(0.0, 0.26, -0.3)
	var rmat := ShaderMaterial.new()
	rmat.shader = preload("res://shaders/magic_ring.gdshader")
	magic_ring.material_override = rmat
	stage_root.add_child(magic_ring)

	for i in 7:
		var wall := MeshInstance3D.new()
		var box := BoxMesh.new()
		box.size = Vector3(4.6, 7.5 + (i % 2) * 1.8, 2.2)
		wall.mesh = box
		wall.position = Vector3(-13.5 + i * 4.5, 2.4, -7.8 - (i % 2) * 0.9)
		wall.material_override = _stone_mat(wall_tex, Vector3(2.2, 3.5, 1.0))
		stage_root.add_child(wall)

	for pos: Vector3 in [Vector3(-4.8, 0, -2.9), Vector3(4.8, 0, -2.9), Vector3(-5.2, 0, 2.4), Vector3(5.2, 0, 2.4)]:
		_build_pillar(pos, Color("ffab4a"))

	var spots := [
		[Vector3(-3.3, 0.15, -3.5), Color("7c3aed"), Color("c4b5fd")],
		[Vector3(3.4, 0.15, -3.4), Color("06b6d4"), Color("a5f3fc")],
		[Vector3(-6.0, -0.1, -0.8), Color("0891b2"), Color("67e8f9")],
		[Vector3(6.0, -0.1, -0.4), Color("6d28d9"), Color("ddd6fe")],
		[Vector3(-2.1, 0.1, -5.2), Color("14b8a6"), Color("99f6e4")],
		[Vector3(2.2, 0.1, -5.3), Color("8b5cf6"), Color("e9d5ff")]
	]
	for s: Array in spots:
		var group := MeshInstance3D.new()
		group.position = s[0]
		var col: Color = s[1]
		var em: Color = s[2]
		var cmat := StandardMaterial3D.new()
		cmat.albedo_color = col
		cmat.emission_enabled = true
		cmat.emission = em
		cmat.emission_energy_multiplier = 1.45
		cmat.roughness = 0.18
		cmat.metallic = 0.55
		for k in 3:
			var spire := MeshInstance3D.new()
			var cm := CylinderMesh.new()
			cm.top_radius = 0.04
			cm.bottom_radius = 0.24 - k * 0.05
			cm.height = 1.9 - k * 0.48
			cm.radial_segments = 6
			spire.mesh = cm
			spire.position = Vector3((k - 1) * 0.30, (1.9 - k * 0.48) * 0.46, (k % 2) * 0.18)
			spire.rotation_degrees = Vector3((k - 1) * 11.0, k * 37.0, (1 - k) * 16.0)
			spire.material_override = cmat
			group.add_child(spire)
		stage_root.add_child(group)
		crystals.append(group)
		var cl := OmniLight3D.new()
		cl.position = s[0] + Vector3(0, 1.1, 0.4)
		cl.light_color = col
		cl.light_energy = 2.0
		cl.omni_range = 6.5
		stage_root.add_child(cl)

	_add_water(Color(0.03, 0.14, 0.28, 0.90), Color(0.11, 0.56, 0.72, 0.80), Color(0.55, 0.95, 1.0, 1.0))
	_spawn_env("rune_arch", Vector3(0.0, 0.0, -5.6), Vector3.ONE * 1.35)
	_add_mountains(72.0, 14, -2.5, 0.74)
	_add_motes(Color("c4b5fd"), 72)

	if not diorama_only:
		for i in 3:
			var sp := Hd2dSprite.new()
			sp.setup("ember_wisp", 0.042)
			var home: Vector3 = [Vector3(-3.2, 0.95, 0.4), Vector3(3.1, 0.95, -0.6), Vector3(0.0, 0.95, -2.3)][i]
			sp.position = home
			stage_root.add_child(sp)
			wisps.append({"node": sp, "home": home, "hp": 3, "respawn": 0.0, "flash": 0.0, "phase": i * 2.1})
		_add_portal(Vector3(5.3, 0.0, 0.2), "tempest", -4.3, "Tempest Square", Color("a78bfa"))


func _build_tree(pos: Vector3, scale_f := 1.0) -> void:
	var trunk := MeshInstance3D.new()
	var tm := CylinderMesh.new()
	tm.top_radius = 0.22 * scale_f
	tm.bottom_radius = 0.30 * scale_f
	tm.height = 1.9 * scale_f
	trunk.mesh = tm
	trunk.position = pos + Vector3(0, 0.95 * scale_f, 0)
	var tmat := StandardMaterial3D.new()
	tmat.albedo_color = Color("4a2e25")
	tmat.roughness = 0.9
	trunk.material_override = tmat
	stage_root.add_child(trunk)
	for tier in 3:
		var cone := MeshInstance3D.new()
		var cm := CylinderMesh.new()
		cm.top_radius = 0.06
		cm.bottom_radius = (1.45 - tier * 0.34) * scale_f
		cm.height = (1.5 - tier * 0.12) * scale_f
		cm.radial_segments = 7
		cone.mesh = cm
		cone.position = pos + Vector3(0, (2.15 + tier * 0.85) * scale_f, 0)
		var lmat := StandardMaterial3D.new()
		lmat.albedo_color = Color("1f4d3b").lerp(Color("3b7a57"), tier * 0.35)
		lmat.roughness = 0.85
		cone.material_override = lmat
		stage_root.add_child(cone)


func _build_tempest_stage() -> void:
	# Sprawling lush anime meadow extending to distant mountains!
	var meadow := MeshInstance3D.new()
	var pm := PlaneMesh.new()
	pm.size = Vector2(180.0, 180.0)
	meadow.mesh = pm
	meadow.position = Vector3(0.0, -0.02, 0.0)
	var mmat := StandardMaterial3D.new()
	mmat.albedo_texture = _load_tex("res://assets/textures3d/anime_grass.png")
	mmat.uv1_scale = Vector3(36.0, 36.0, 1.0)
	mmat.roughness = 0.88
	mmat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	meadow.material_override = mmat
	stage_root.add_child(meadow)

	# Mossy cobblestone plaza courtyard!
	var plaza := MeshInstance3D.new()
	var cm := CylinderMesh.new()
	cm.top_radius = 9.2
	cm.bottom_radius = 9.5
	cm.height = 0.08
	cm.radial_segments = 32
	plaza.mesh = cm
	plaza.position = Vector3(0.0, 0.01, 0.4)
	var pmat := StandardMaterial3D.new()
	pmat.albedo_texture = _load_tex("res://assets/textures3d/anime_cobble.png")
	pmat.uv1_scale = Vector3(5.5, 5.5, 1.0)
	pmat.roughness = 0.82
	pmat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	plaza.material_override = pmat
	stage_root.add_child(plaza)

	# Sparkling river + arched wooden footbridge + Great Hall + Torii Gate!
	var river := MeshInstance3D.new()
	var rvm := PlaneMesh.new()
	rvm.size = Vector2(180.0, 5.2)
	river.mesh = rvm
	river.position = Vector3(0.0, 0.04, -8.8)
	var wmat := ShaderMaterial.new()
	wmat.shader = preload("res://shaders/water_hd2d.gdshader")
	wmat.set_shader_parameter("deep_color", Color(0.06, 0.28, 0.56, 0.92))
	wmat.set_shader_parameter("shallow_color", Color(0.18, 0.64, 0.86, 0.86))
	wmat.set_shader_parameter("glow_color", Color(0.95, 0.92, 0.78, 1.0))
	river.material_override = wmat
	stage_root.add_child(river)

	_spawn_env("stone_bridge", Vector3(0.0, -0.02, -8.8), Vector3.ONE, PI * 0.5)
	_spawn_env("tempest_shrine_hall", Vector3(0.0, 0.0, -15.6), Vector3.ONE * 1.15)
	_spawn_env("tempest_gate", Vector3(0.0, 0.0, -4.4), Vector3.ONE * 1.15)

	# Cozy Japanese-fantasy cottages framing the village square!
	for hs: Array in [
		[Vector3(-11.8, 0, -3.2), 0.78], [Vector3(11.8, 0, -3.2), -0.78],
		[Vector3(-13.2, 0, 5.0), 1.38], [Vector3(13.2, 0, 5.0), -1.38],
	]:
		_spawn_env("tempest_house", hs[0], Vector3.ONE, float(hs[1]))

	# Warm glowing wooden streetlamps!
	for lp: Array in [
		[Vector3(-4.0, 0, -2.6), 0.0], [Vector3(4.0, 0, -2.6), PI],
	]:
		_spawn_env("lantern_post", lp[0], Vector3.ONE, float(lp[1]))
		var ll := OmniLight3D.new()
		ll.position = lp[0] + Vector3(0, 2.75, 0)
		ll.light_color = Color("ffd166")
		ll.light_energy = 2.0
		ll.omni_range = 8.5
		stage_root.add_child(ll)
		lanterns.append(ll)

	# Lush clustered Jura Forest canopy!
	for ts: Array in [
		[-8.2, -9.2, 1.3], [-15.2, -10.8, 1.5], [8.2, -9.2, 1.25], [15.5, -10.4, 1.55],
		[-17.2, -1.2, 1.55], [17.4, -1.2, 1.6], [-7.2, -20.8, 1.7], [7.4, -20.8, 1.75],
	]:
		_spawn_env("anime_tree", Vector3(float(ts[0]), 0.0, float(ts[1])), Vector3.ONE * float(ts[2]), float(ts[0]) * 0.6)

	for bpos: Vector3 in [Vector3(-5.5, 0, -1.8), Vector3(5.5, 0, -1.8)]:
		_spawn_env("bush_flower", bpos, Vector3.ONE * 1.15)

	_add_grass_ring(9.2, 24.0, 340)
	_add_mountains(76.0, 16, -2.0, 0.72)
	_add_motes(Color("ffd98a"), 64)

	var shuna := Hd2dSprite.new()
	shuna.setup("shuna", 0.039)
	shuna.position = Vector3(-1.85, 1.25, -1.1)
	shuna.play("wave")
	stage_root.add_child(shuna)
	npcs.append({"node": shuna, "name": "Shuna", "line": "Tempest is peaceful at golden hour! The Great Hall tea is warm, and the east gate leads to Ifrit."})

	var scout := Hd2dSprite.new()
	scout.setup("goblin_scout", 0.038)
	scout.position = Vector3(2.05, 1.22, -1.0)
	stage_root.add_child(scout)
	npcs.append({"node": scout, "name": "Gobta", "line": "Whoa, Rimuru-sama! Look at those painted portraits and the new village! Water Blade (Q) crushes Ifrit!"})

	_add_portal(Vector3(-6.2, 0.0, 0.4), "sanctuary", 4.1, "Sanctuary", Color("38e8ff"))
	_add_portal(Vector3(6.2, 0.0, 0.4), "ember_ring", -4.2, "Ember Ring (Boss)", Color("ff6b35"))


func _build_ember_stage() -> void:
	var arena := MeshInstance3D.new()
	var am := CylinderMesh.new()
	am.top_radius = 6.2
	am.bottom_radius = 6.6
	am.height = 1.2
	am.radial_segments = 24
	arena.mesh = am
	arena.position = Vector3(0.0, -0.6, 0.0)
	arena.material_override = _stone_mat(floor_tex, Vector3(5.0, 5.0, 1.0), Color("6e4a4e"))
	stage_root.add_child(arena)

	for pos: Vector3 in [Vector3(-4.2, 0, -2.9), Vector3(4.2, 0, -2.9), Vector3(-4.2, 0, 2.7), Vector3(4.2, 0, 2.7)]:
		_build_pillar(pos, Color("ff5c26"), Color("5a3b42"))

	var lava := MeshInstance3D.new()
	var lm := PlaneMesh.new()
	lm.size = Vector2(180.0, 180.0)
	lava.mesh = lm
	lava.position = Vector3(0.0, -0.52, 0.0)
	var lmat := ShaderMaterial.new()
	lmat.shader = preload("res://shaders/lava_flow.gdshader")
	lava.material_override = lmat
	stage_root.add_child(lava)
	for i in 10:
		var ang := i * TAU / 10.0 + 0.2
		var rad := 12.8 if i % 2 == 0 else 21.0
		_spawn_env("magma_pillar", Vector3(cos(ang) * rad, -0.5, sin(ang) * rad), Vector3.ONE * (1.2 if rad < 15.0 else 2.1), ang)
	_add_mountains(74.0, 14, -2.5, 0.78)
	_add_motes(Color("ff9248"), 76)

	boss_node = Hd2dSprite.new()
	boss_node.setup("ifrit", 0.042)
	boss_node.position = Vector3(1.6, 1.62, -0.6)
	stage_root.add_child(boss_node)
	boss_hp = boss_max
	boss_phase = 1
	boss_timer = 1.8
	boss_defeated = false

	_add_portal(Vector3(-5.2, 0.0, 0.2), "tempest", 4.1, "Tempest Square", Color("ffd166"))


func _build_hud() -> void:
	var bgrad := Gradient.new()
	bgrad.colors = PackedColorArray([Color(0.043, 0.051, 0.063, 0.0), Color(0.043, 0.051, 0.063, 0.85), Color(0.043, 0.051, 0.063, 0.0)])
	bgrad.offsets = PackedFloat32Array([0.0, 0.5, 1.0])
	banner_tex = GradientTexture2D.new()
	banner_tex.gradient = bgrad
	banner_tex.fill_from = Vector2(0, 0.5)
	banner_tex.fill_to = Vector2(1, 0.5)
	hud_layer.layer = 10
	hud_ctrl.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	hud_ctrl.mouse_filter = Control.MOUSE_FILTER_IGNORE
	hud_ctrl.draw.connect(_draw_hud)
	hud_layer.add_child(hud_ctrl)
	portrait_rect.position = Vector2(34, 178)
	portrait_rect.size = Vector2(56, 56)
	portrait_rect.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	portrait_rect.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	portrait_rect.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	portrait_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	portrait_rect.hide()
	hud_layer.add_child(portrait_rect)
	add_child(hud_layer)


func _process(delta: float) -> void:
	elapsed += delta
	intro_time = maxf(0.0, intro_time - delta)
	if is_instance_valid(magic_ring) and realm == "sanctuary":
		magic_ring.rotation.z += delta * 0.42
	for p: Dictionary in portals:
		var node: MeshInstance3D = p.node
		node.rotation.z += delta * 1.1
	for i in lanterns.size():
		lanterns[i].light_energy = 2.8 + sin(elapsed * 5.3 + i * 1.9) * 0.28 + sin(elapsed * 11.7 + i) * 0.1
	for i in crystals.size():
		crystals[i].position.y = 0.10 + sin(elapsed * 1.4 + i * 1.3) * 0.03

	if diorama_only:
		_update_camera(delta, false)
		return
	if hitstop > 0.0:
		hitstop -= delta
		return

	shake = maxf(0.0, shake - delta * 2.5)
	hero_invuln = maxf(0.0, hero_invuln - delta)
	hero_mp = minf(100.0, hero_mp + delta * 9.0)
	_step_hero(delta)
	_step_companion(delta)
	_step_wisps(delta)
	_step_boss(delta)
	_step_projectiles(delta)
	_step_fx(delta)
	_update_camera(delta, false)
	hud_ctrl.queue_redraw()


func _step_hero(delta: float) -> void:
	var dir := Vector3.ZERO
	if Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT):
		dir.x -= 1.0
	if Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT):
		dir.x += 1.0
	if Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP):
		dir.z -= 1.0
	if Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN):
		dir.z += 1.0
	var sprinting := Input.is_key_pressed(KEY_SHIFT)
	var moving := dir.length_squared() > 0.01
	if moving:
		dir = dir.normalized()
		if absf(dir.x) > 0.05:
			facing_x = signf(dir.x)
		vel = vel.lerp(dir * (6.8 if sprinting else 4.3), 1.0 - exp(-12.0 * delta))
		if hero_sprite.one_shot_left <= 0.0:
			hero_sprite.play("walk" if human_form else "hop")
		ghost_timer -= delta
		if sprinting and ghost_timer <= 0.0:
			ghost_timer = 0.075
			_spawn_ghost()
	else:
		vel = vel.lerp(Vector3.ZERO, 1.0 - exp(-14.0 * delta))
		if hero_sprite.one_shot_left <= 0.0:
			hero_sprite.play("idle")

	hero.position += vel * delta
	hero.position.x = clampf(hero.position.x, -5.8, 5.8)
	hero.position.z = clampf(hero.position.z, -3.2, 3.2)

	if height_y > 0.0 or vel_y > 0.0:
		vel_y -= 18.0 * delta
		height_y += vel_y * delta
		if height_y <= 0.0:
			height_y = 0.0
			vel_y = 0.0
			_burst(hero.position + Vector3(0, 0.1, 0), Color("8b5cf6"))
	var on_altar := realm == "sanctuary" and Vector2(hero.position.x, hero.position.z + 0.3).length() < 2.25
	hero.position.y = (0.26 if on_altar else 0.02) + height_y
	hero_sprite.position.y = (1.12 if human_form else 0.62)
	hero_sprite.flip_h = facing_x < 0.0
	hero_sprite.modulate = Color("ff8a8a") if hero_invuln > 0.4 else Color.WHITE
	hero_light.light_color = Color("b794f6") if human_form else Color("5fe3ff")


func _step_companion(delta: float) -> void:
	if not companion.visible:
		return
	var target := hero.position + Vector3(-facing_x * 1.35, 0.96, 0.55)
	var dist := companion.position.distance_to(target)
	if dist > 0.35:
		companion.position = companion.position.lerp(target, 1.0 - exp(-5.0 * delta))
		companion.flip_h = target.x < companion.position.x
		companion.play("run")
	else:
		companion.play("idle")


func _step_wisps(delta: float) -> void:
	for w: Dictionary in wisps:
		var node: Hd2dSprite = w.node
		if w.hp <= 0:
			w.respawn -= delta
			node.visible = false
			if w.respawn <= 0.0:
				w.hp = 3
				node.position = w.home
				node.visible = true
				_burst(node.position, Color("a78bfa"))
			continue
		w.flash = maxf(0.0, w.flash - delta)
		var base: Vector3 = w.home
		node.position.x = base.x + sin(elapsed * 1.4 + w.phase) * 0.7
		node.position.y = base.y + sin(elapsed * 2.6 + w.phase) * 0.20
		node.position.z = base.z + cos(elapsed * 1.1 + w.phase) * 0.55
		node.modulate = Color(2.0, 1.6, 2.2) if w.flash > 0.0 else Color.WHITE


func _step_boss(delta: float) -> void:
	if not is_instance_valid(boss_node) or boss_defeated:
		return
	boss_node.position.y = 1.62 + sin(elapsed * 2.2) * 0.14
	boss_node.flip_h = hero.position.x < boss_node.position.x
	boss_timer -= delta
	if boss_timer <= 0.0:
		boss_timer = 1.45 if boss_phase == 2 else 2.25
		boss_node.play_once("cast", "idle")
		var shots := 5 if boss_phase == 2 else 3
		var base_dir := (hero.position - boss_node.position)
		base_dir.y = 0.0
		base_dir = base_dir.normalized() if base_dir.length_squared() > 0.01 else Vector3.LEFT
		for i in shots:
			var spread := (i - (shots - 1) * 0.5) * 0.34
			var dir := base_dir.rotated(Vector3.UP, spread)
			var orb := MeshInstance3D.new()
			var sm := SphereMesh.new()
			sm.radius = 0.26
			sm.height = 0.52
			orb.mesh = sm
			var mat := StandardMaterial3D.new()
			mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			mat.albedo_color = Color("ff7b29")
			orb.material_override = mat
			orb.position = Vector3(boss_node.position.x, 0.7, boss_node.position.z)
			stage_root.add_child(orb)
			projectiles.append({"node": orb, "vel": dir * (5.2 if boss_phase == 2 else 4.0), "life": 2.4})


func _step_projectiles(delta: float) -> void:
	for p: Dictionary in projectiles.duplicate():
		p.life -= delta
		var orb: MeshInstance3D = p.node
		orb.position += p.vel * delta
		if orb.position.distance_to(Vector3(hero.position.x, 0.7, hero.position.z)) < 0.72 and hero_invuln <= 0.0 and height_y < 0.7:
			hero_hp = maxi(1, hero_hp - 12)
			hero_invuln = 0.75
			shake = 0.32
			_pop(hero.position + Vector3(0, 1.2, 0), "-12", Color("ff6b6b"))
			p.life = 0.0
		if p.life <= 0.0:
			orb.queue_free()
			projectiles.erase(p)


func _step_fx(delta: float) -> void:
	for s: Dictionary in slashes.duplicate():
		s.life -= delta
		var mesh: MeshInstance3D = s.node
		var prog := clampf(1.0 - s.life / s.max_life, 0.0, 1.0)
		var mat: ShaderMaterial = mesh.material_override
		mat.set_shader_parameter("progress", prog)
		mesh.scale = Vector3.ONE * (0.95 + prog * 0.45)
		if s.life <= 0.0:
			mesh.queue_free()
			slashes.erase(s)
	for g: Dictionary in ghosts.duplicate():
		g.life -= delta
		var sp: Sprite3D = g.node
		sp.modulate.a = maxf(0.0, g.life / 0.28) * 0.55
		if g.life <= 0.0:
			sp.queue_free()
			ghosts.erase(g)
	for d: Dictionary in damage_pops.duplicate():
		d.life -= delta
		d.pos += Vector3(0, delta * 1.1, 0)
		if d.life <= 0.0:
			damage_pops.erase(d)


func _pop(pos: Vector3, text: String, col: Color) -> void:
	damage_pops.append({"pos": pos, "text": text, "col": col, "life": 0.75})


func _spawn_ghost() -> void:
	var g := Sprite3D.new()
	g.texture = hero_sprite.texture
	g.region_enabled = true
	g.region_rect = hero_sprite.region_rect
	g.pixel_size = hero_sprite.pixel_size
	g.billboard = BaseMaterial3D.BILLBOARD_FIXED_Y
	g.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
	g.flip_h = hero_sprite.flip_h
	g.modulate = Color("8b5cf6")
	g.global_position = hero_sprite.global_position
	add_child(g)
	ghosts.append({"node": g, "life": 0.28})


func _burst(pos: Vector3, col: Color) -> void:
	burst_particles.global_position = pos
	var mat: StandardMaterial3D = burst_particles.material_override
	mat.albedo_color = col
	burst_particles.restart()
	burst_particles.emitting = true


func perform_slash(tint := Color("67e8f9"), radius := 2.4, dmg := 14, mp_cost := 0.0) -> void:
	if mp_cost > hero_mp:
		return
	hero_mp -= mp_cost
	combo = (combo + 1) % 3
	hero_sprite.play_once("attack" if mp_cost == 0.0 or not human_form else "cast", "idle")
	var s := MeshInstance3D.new()
	var quad := QuadMesh.new()
	quad.size = Vector2(radius * 1.45, radius * 1.45)
	s.mesh = quad
	var mat := ShaderMaterial.new()
	mat.shader = preload("res://shaders/slash_arc.gdshader")
	mat.set_shader_parameter("tint_color", tint)
	mat.set_shader_parameter("progress", 0.08)
	s.material_override = mat
	s.position = hero.position + Vector3(facing_x * 0.45, 0.58, 0.25)
	s.rotation_degrees = Vector3(-58, 0, combo * 42.0 - 20.0)
	add_child(s)
	slashes.append({"node": s, "life": 0.30, "max_life": 0.30})
	_burst(s.position, tint)
	shake = 0.20
	if AudioServer.get_driver_name() != "Dummy":
		AudioService.play_ui_confirm()

	for w: Dictionary in wisps:
		if w.hp <= 0:
			continue
		var node: Hd2dSprite = w.node
		if node.position.distance_to(hero.position) <= radius + 0.8:
			w.hp -= 1
			w.flash = 0.14
			hitstop = 0.04
			_pop(node.position + Vector3(0, 0.8, 0), str(dmg), tint.lightened(0.4))
			_burst(node.position, tint)
			if w.hp <= 0:
				w.respawn = 3.2
				shake = 0.32

	if is_instance_valid(boss_node) and not boss_defeated:
		if Vector2(boss_node.position.x - hero.position.x, boss_node.position.z - hero.position.z).length() <= radius + 1.4:
			var final_dmg := dmg * 2 if tint == Color("38bdf8") else dmg
			boss_hp = maxi(0, boss_hp - final_dmg)
			hitstop = 0.045
			shake = 0.34
			_pop(boss_node.position + Vector3(0, 1.3, 0), ("WEAK! " if final_dmg > dmg else "") + str(final_dmg), Color("ffe082") if final_dmg > dmg else tint)
			_burst(boss_node.position, tint)
			if boss_hp <= boss_max / 2 and boss_phase == 1:
				boss_phase = 2
				_pop(boss_node.position + Vector3(0, 2.0, 0), "PHASE 2!", Color("ff7840"))
			if boss_hp == 0:
				boss_defeated = true
				boss_node.visible = false
				hero_hp = 100
				_burst(boss_node.position, Color("ffd166"))
				dialog_speaker = "Great Sage"
				dialog_text = "Ifrit subdued! Return west to Tempest Square anytime."


func toggle_form() -> void:
	human_form = not human_form
	hero_sprite.setup("rimuru_human" if human_form else "rimuru_slime", 0.038 if human_form else 0.036)
	hero_sprite.position.y = 1.18 if human_form else 0.62
	_burst(hero.position + Vector3(0, 0.6, 0), Color("c084fc") if human_form else Color("38e8ff"))
	if AudioServer.get_driver_name() != "Dummy":
		AudioService.play_sage_tone()


func _interact() -> void:
	for p: Dictionary in portals:
		if hero.position.distance_to(p.pos) < 1.9:
			load_realm(p.dest, p.spawn_x)
			return
	for npc: Dictionary in npcs:
		if hero.position.distance_to(npc.node.position) < 2.2:
			dialog_speaker = npc.name
			dialog_text = npc.line
			return
	dialog_text = ""


func _input(event: InputEvent) -> void:
	if diorama_only:
		return
	if event is InputEventKey and event.pressed and not event.echo:
		if dialog_text != "" and event.physical_keycode in [KEY_ENTER, KEY_ESCAPE]:
			dialog_text = ""
			return
		match event.physical_keycode:
			KEY_ESCAPE:
				ScreenTransition.transition_to(&"title", 1)
			KEY_ENTER:
				_interact()
			KEY_SPACE:
				if height_y <= 0.01:
					vel_y = 6.8
					hero_invuln = maxf(hero_invuln, 0.35)
					_spawn_ghost()
			KEY_J:
				perform_slash(Color("67e8f9"), 2.4, 14, 0.0)
			KEY_Q:
				perform_slash(Color("38bdf8"), 3.2, 22, 18.0)
			KEY_E:
				perform_slash(Color("a855f7"), 3.5, 28, 26.0)
			KEY_R:
				perform_slash(Color("fbbf24"), 4.2, 36, 40.0)
			KEY_C:
				toggle_form()
			KEY_T:
				lighting_mode = (lighting_mode + 1) % 3
				if realm == "tempest":
					_apply_tempest_sky()
			KEY_V:
				cam_mode = (cam_mode + 1) % 3
	elif event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		perform_slash(Color("67e8f9"), 2.4, 14, 0.0)


func _update_camera(delta: float, snap: bool) -> void:
	var target_pos: Vector3
	var look_at_pt: Vector3
	if diorama_only:
		target_pos = Vector3(-1.35 + sin(elapsed * 0.20) * 1.4, 2.75 + sin(elapsed * 0.35) * 0.14, 7.6)
		look_at_pt = Vector3(-1.05, 1.55, -2.0)
	elif cam_mode == 1:
		target_pos = hero.position + Vector3(0.0, 3.0, 6.0)
		look_at_pt = hero.position + Vector3(0.0, 0.7, 0.0)
	elif cam_mode == 2:
		target_pos = Vector3(sin(elapsed * 0.35) * 4.5, 6.0, 10.6)
		look_at_pt = Vector3(0.0, 0.4, -0.4)
	else:
		target_pos = Vector3(hero.position.x * 0.48, 4.8, 9.1 + hero.position.z * 0.32)
		look_at_pt = hero.position * 0.55 + Vector3(0.0, 0.5, -0.4)
	if shake > 0.0 and Settings.shake_enabled and not Settings.reduced_motion:
		target_pos += Vector3(sin(elapsed * 95.0) * shake * 0.35, cos(elapsed * 81.0) * shake * 0.22, 0.0)
	cam.position = target_pos if snap else cam.position.lerp(target_pos, 1.0 - exp(-6.0 * delta))
	cam.look_at(look_at_pt, Vector3.UP)


func _draw_hud() -> void:
	var f := ThemeDB.fallback_font
	# Top-left obsidian hero card.
	hud_ctrl.draw_rect(Rect2(10, 10, 152, 42), Color("0b0d10e4"))
	hud_ctrl.draw_rect(Rect2(10, 10, 2, 42), Color("8b5cf6"))
	hud_ctrl.draw_rect(Rect2(10, 10, 152, 42), Color("30363d"), false, 1.0)
	hud_ctrl.draw_string(f, Vector2(18, 22), realm.to_upper().replace("_", " "), HORIZONTAL_ALIGNMENT_LEFT, -1, 7, Color("c084fc"))
	hud_ctrl.draw_string(f, Vector2(18, 33), "Rimuru · " + ("Human" if human_form else "Slime"), HORIZONTAL_ALIGNMENT_LEFT, -1, 8, Color("eef6ff"))
	hud_ctrl.draw_rect(Rect2(18, 37, 134, 4), Color("2a1a2e"))
	hud_ctrl.draw_rect(Rect2(18, 37, 134.0 * hero_hp / 100.0, 4), Color("f43f5e"))
	hud_ctrl.draw_rect(Rect2(18, 43, 134, 3), Color("1a1e38"))
	hud_ctrl.draw_rect(Rect2(18, 43, 134.0 * hero_mp / 100.0, 3), Color("8b5cf6"))

	# Boss bar during Ifrit battle.
	if is_instance_valid(boss_node) and not boss_defeated:
		hud_ctrl.draw_rect(Rect2(174, 10, 200, 26), Color("0b0d10e4"))
		hud_ctrl.draw_rect(Rect2(174, 10, 200, 26), Color("ff6b35"), false, 1.0)
		hud_ctrl.draw_string(f, Vector2(182, 21), "IFRIT · PHASE %d" % boss_phase, HORIZONTAL_ALIGNMENT_LEFT, -1, 7, Color("ffd166"))
		hud_ctrl.draw_rect(Rect2(182, 26, 184, 5), Color("38161a"))
		hud_ctrl.draw_rect(Rect2(182, 26, 184.0 * boss_hp / boss_max, 5), Color("ff5c26"))

	# Projected floating damage numbers.
	for d: Dictionary in damage_pops:
		if not cam.is_position_behind(d.pos):
			var sp := cam.unproject_position(d.pos)
			var vp_size := get_viewport().get_visible_rect().size
			var sx := sp.x * (480.0 / maxf(1.0, vp_size.x))
			var sy := sp.y * (270.0 / maxf(1.0, vp_size.y))
			hud_ctrl.draw_string_outline(f, Vector2(sx, sy), d.text, HORIZONTAL_ALIGNMENT_LEFT, -1, 10, 3, Color("0b0d10"))
			hud_ctrl.draw_string(f, Vector2(sx, sy), d.text, HORIZONTAL_ALIGNMENT_LEFT, -1, 10, d.col)

	# Nearby interact prompt.
	var prompt := ""
	for p: Dictionary in portals:
		if hero.position.distance_to(p.pos) < 1.9:
			prompt = "Enter  →  " + p.label
	for npc: Dictionary in npcs:
		if hero.position.distance_to(npc.node.position) < 2.2:
			prompt = "Enter  →  Talk to " + npc.name
	if prompt != "" and dialog_text == "":
		var pw := ceili(f.get_string_size(prompt, HORIZONTAL_ALIGNMENT_LEFT, -1, 8).x) + 18
		hud_ctrl.draw_rect(Rect2((480 - pw) / 2, 218, pw, 18), Color("0b0d10e8"))
		hud_ctrl.draw_rect(Rect2((480 - pw) / 2, 218, pw, 18), Color("8b5cf6"), false, 1.0)
		hud_ctrl.draw_string(f, Vector2((480 - pw) / 2 + 9, 230), prompt, HORIZONTAL_ALIGNMENT_LEFT, -1, 8, Color("ffd992"))

	# Dialogue overlay card with high-resolution anime character bust portrait!
	if dialog_text != "":
		var ptex := AnimePortraits.resolve(dialog_speaker)
		hud_ctrl.draw_rect(Rect2(26, 172, 428, 68), Color("0b0d10f4"))
		hud_ctrl.draw_rect(Rect2(26, 172, 3, 68), Color("8b5cf6"))
		hud_ctrl.draw_rect(Rect2(26, 172, 428, 68), Color("30363d"), false, 1.0)
		var tx := 38.0
		if ptex != null:
			hud_ctrl.draw_rect(Rect2(32, 176, 60, 60), Color("171b22"))
			hud_ctrl.draw_rect(Rect2(32, 176, 60, 60), Color("8b5cf6"), false, 1.2)
			portrait_rect.texture = ptex
			portrait_rect.show()
			tx = 100.0
		else:
			portrait_rect.hide()
		hud_ctrl.draw_string(f, Vector2(tx, 190), dialog_speaker, HORIZONTAL_ALIGNMENT_LEFT, -1, 10, Color("ffd992"))
		hud_ctrl.draw_multiline_string(f, Vector2(tx, 206), dialog_text, HORIZONTAL_ALIGNMENT_LEFT, 444.0 - tx, 8, 3, Color("f0f6fc"))
	else:
		portrait_rect.hide()

	var tip := "WASD Move  Shift Dash  Space Jump  J Slash  Q/E/R Magic  C Form  V Cam  Enter Use  Esc Title"
	var w := ceili(f.get_string_size(tip, HORIZONTAL_ALIGNMENT_LEFT, -1, 6).x) + 14
	var x := (480 - w) / 2
	hud_ctrl.draw_rect(Rect2(x, 248, w, 15), Color("0b0d10d8"))
	hud_ctrl.draw_rect(Rect2(x, 248, w, 15), Color("30363d"), false, 1.0)
	hud_ctrl.draw_string(f, Vector2(x + 7, 258), tip, HORIZONTAL_ALIGNMENT_LEFT, -1, 6, Color("d7e5f5"))

	if intro_time > 0.0:
		var title_pair: Array = REALM_TITLES[realm]
		var a := clampf(minf(intro_time * 1.4, (3.2 - intro_time) * 3.0), 0.0, 1.0)
		if banner_tex:
			hud_ctrl.draw_texture_rect(banner_tex, Rect2(0, 56, 480, 38), false, Color(1, 1, 1, a))
		hud_ctrl.draw_line(Vector2(90, 56), Vector2(390, 56), Color(0.545, 0.361, 0.965, a * 0.9), 1.0)
		hud_ctrl.draw_line(Vector2(90, 94), Vector2(390, 94), Color(0.545, 0.361, 0.965, a * 0.9), 1.0)
		var t1: String = title_pair[0]
		var t2: String = title_pair[1]
		var w1 := f.get_string_size(t1, HORIZONTAL_ALIGNMENT_LEFT, -1, 12).x
		var w2 := f.get_string_size(t2, HORIZONTAL_ALIGNMENT_LEFT, -1, 7).x
		hud_ctrl.draw_string(f, Vector2((480.0 - w1) * 0.5, 74), t1, HORIZONTAL_ALIGNMENT_LEFT, -1, 12, Color(1.0, 0.92, 0.72, a))
		hud_ctrl.draw_string(f, Vector2((480.0 - w2) * 0.5, 87), t2, HORIZONTAL_ALIGNMENT_LEFT, -1, 7, Color(0.75, 0.58, 1.0, a))
