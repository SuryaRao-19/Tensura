extends Node3D
## Tempest Origins — Next-Gen Cel-Shaded 3D Action RPG (0.15.0)
## Powered by Blender 5.3.1 rigged skeletal .glb characters (with NLA animations),
## custom anime sky dome, wind-swaying MultiMesh grass, painted cel-shading textures,
## 3 sprawling open-horizon 3D realms, living Tempest NPCs, and animated boss combat.

@export var diorama_only := false
@export var initial_realm := "sanctuary"
@export var initial_human := false

const REALMS := ["sanctuary", "tempest", "ember_ring"]
const MODEL_PATHS := {
	"cedar_tree": "res://assets/models3d/cedar_tree.glb",
	"anime_tree": "res://assets/models3d/anime_tree.glb",
	"rune_arch": "res://assets/models3d/rune_arch.glb",
	"crystal_cluster": "res://assets/models3d/crystal_cluster.glb",
	"brazier": "res://assets/models3d/brazier.glb",
	"tempest_gate": "res://assets/models3d/tempest_gate.glb",
	"tempest_house": "res://assets/models3d/tempest_house.glb",
	"tempest_shrine_hall": "res://assets/models3d/tempest_shrine_hall.glb",
	"lantern_post": "res://assets/models3d/lantern_post.glb",
	"stone_bridge": "res://assets/models3d/stone_bridge.glb",
	"mountain_ridge": "res://assets/models3d/mountain_ridge.glb",
	"magma_pillar": "res://assets/models3d/magma_pillar.glb",
	"bush_flower": "res://assets/models3d/bush_flower.glb",
	"boulder": "res://assets/models3d/boulder.glb",
	"rimuru_human": "res://assets/models3d/rimuru_human_3d.glb",
	"rimuru_slime": "res://assets/models3d/rimuru_slime_3d.glb",
	"ifrit": "res://assets/models3d/ifrit_3d.glb",
	"direwolf": "res://assets/models3d/direwolf_3d.glb",
	"shuna": "res://assets/models3d/shuna_3d.glb",
	"benimaru": "res://assets/models3d/benimaru_3d.glb",
	"gobta": "res://assets/models3d/gobta_3d.glb",
}
const REALM_TITLES := {
	"sanctuary": ["STORM DRAGON SANCTUARY", "SEALED CAVERN  ·  GREAT FOREST OF JURA"],
	"tempest": ["TEMPEST SQUARE", "FEDERATION HUB  ·  GOLDEN HOUR"],
	"ember_ring": ["THE EMBER RING", "CALDERA BOSS  ·  IFRIT, LORD OF FLAME"]
}
const NPC_LINES := {
	"Shuna": ["Kijin Shrine Maiden", "Welcome back, Lord Rimuru! The Great Hall banners are hung and tea is warm by the square."],
	"Benimaru": ["Kijin Commander", "Perimeter is secure across Jura. Press 3 or step through the east gate whenever you wish to face Ifrit."],
	"Gobta": ["Wolf Rider Captain", "Whoa, cool new 3D look, boss! Try C to swap forms and Shift to dash—I totally won't trip this time!"],
}

var _toon_shader: Shader
var _outline_shader: Shader
var _slime_shader: Shader
var _sky_shader: Shader
var _grass_shader: Shader
var _lava_shader: Shader
var _model_cache: Dictionary = {}
var _tex_cache: Dictionary = {}

var realm := "sanctuary"
var lighting_mode := 0 # 0 golden hour, 1 crisp day, 2 twilight
var cam := Camera3D.new()
var env_node := WorldEnvironment.new()
var sky_mat: ShaderMaterial
var sun := DirectionalLight3D.new()
var fill_light := DirectionalLight3D.new()
var stage_root := Node3D.new()
var hero := Node3D.new()
var slime_rig: Node3D
var human_rig: Node3D
var ranga_rig: Node3D
var boss_rig: Node3D
var magic_ring: MeshInstance3D
var portals: Array[Dictionary] = []
var npcs: Array[Dictionary] = []
var slashes: Array[Dictionary] = []
var projectiles: Array[Dictionary] = []
var telegraphs: Array[Dictionary] = []
var pops: Array[Dictionary] = []
var lanterns: Array[OmniLight3D] = []
var burst := CPUParticles3D.new()
var ambient_motes := CPUParticles3D.new()
var hud_layer := CanvasLayer.new()
var hud := Control.new()
var banner_tex: GradientTexture2D

var human_form := false
var cam_yaw := 0.0
var cam_pitch := 0.30
var cam_dist := 7.6
var orbiting := false
var elapsed := 0.0
var vel := Vector3.ZERO
var height_y := 0.0
var vel_y := 0.0
var hero_yaw := 0.0
var hero_anim_state := ""
var ranga_anim_state := ""
var swing_time := 0.0
var dash_cd := 0.0
var hitstop := 0.0
var shake := 0.0
var combo := 0
var hero_hp := 100
var hero_mp := 100.0
var hero_stamina := 100.0
var hero_invuln := 0.0
var boss_hp := 0
var boss_max := 280
var boss_phase := 1
var boss_timer := 2.0
var boss_defeated := false
var intro_time := 2.8
var msg_text := ""
var active_dialog := ""
var active_role := ""
var dialog_timer := 0.0


func _ready() -> void:
	_toon_shader = preload("res://shaders/toon_cel.gdshader")
	_outline_shader = preload("res://shaders/ink_outline.gdshader")
	_slime_shader = preload("res://shaders/slime_3d.gdshader")
	_sky_shader = preload("res://shaders/anime_sky.gdshader")
	_grass_shader = preload("res://shaders/anime_grass.gdshader")
	_lava_shader = preload("res://shaders/lava_flow.gdshader")
	_build_rig()
	load_realm(initial_realm)
	if initial_human and not human_form:
		toggle_form()
	if diorama_only:
		intro_time = 0.0
	if not diorama_only:
		_build_hud()


func _load_tex(path: String) -> Texture2D:
	if not _tex_cache.has(path):
		_tex_cache[path] = load(path)
	return _tex_cache[path]


func _spawn_model(key: String, parent: Node3D, add_outline := true, outline_thick := 0.016, default_anim := "") -> Node3D:
	if not _model_cache.has(key):
		_model_cache[key] = load(MODEL_PATHS[key])
	var packed: PackedScene = _model_cache[key]
	var inst := packed.instantiate() as Node3D
	parent.add_child(inst)
	_apply_cel(inst, add_outline, outline_thick)
	if default_anim != "":
		_setup_anim_loops(inst)
		_play_anim(inst, default_anim, 0.0)
	return inst


func _setup_anim_loops(root: Node) -> void:
	var ap := root.find_child("AnimationPlayer", true, false) as AnimationPlayer
	if not ap:
		return
	for anim_name in ap.get_animation_list():
		if anim_name in ["Idle", "Run", "Wave"]:
			var a := ap.get_animation(anim_name)
			if a:
				a.loop_mode = Animation.LOOP_LINEAR


func _play_anim(root: Node, anim_name: String, blend := 0.14) -> void:
	if not is_instance_valid(root):
		return
	var ap := root.find_child("AnimationPlayer", true, false) as AnimationPlayer
	if ap and ap.has_animation(anim_name):
		if ap.current_animation != anim_name or not ap.is_playing():
			ap.play(anim_name, blend)


func _apply_cel(node: Node, add_outline: bool, outline_thick: float) -> void:
	if node is MeshInstance3D:
		var mi := node as MeshInstance3D
		if mi.mesh:
			var outline_mat := ShaderMaterial.new()
			outline_mat.shader = _outline_shader
			outline_mat.set_shader_parameter("thickness", outline_thick)
			for s in mi.mesh.get_surface_count():
				var base := mi.get_active_material(s)
				var cel := ShaderMaterial.new()
				cel.shader = _toon_shader
				var col := Color.WHITE
				var em := Color.BLACK
				var em_str := 0.0
				var tex: Texture2D = null
				var is_face := false
				if base is StandardMaterial3D:
					var std := base as StandardMaterial3D
					col = std.albedo_color
					if std.albedo_texture:
						tex = std.albedo_texture
						cel.set_shader_parameter("use_texture", true)
						cel.set_shader_parameter("albedo_tex", tex)
						col = Color.WHITE
					if std.resource_name.contains("Face") or mi.name == "Head":
						is_face = true
					if std.emission_enabled:
						em = std.emission
						em_str = clampf(std.emission_energy_multiplier * 0.34, 0.0, 0.92)
				cel.set_shader_parameter("albedo_color", col)
				cel.set_shader_parameter("emission_color", em)
				cel.set_shader_parameter("emission_strength", em_str)
				if is_face:
					cel.set_shader_parameter("shadow_tint", Color(0.68, 0.56, 0.62))
					cel.set_shader_parameter("rim_amount", 0.06)
				# Skip heavy ink outlines on faces, glowing emissives, and distant peaks.
				if add_outline and em_str < 0.75 and not is_face:
					cel.next_pass = outline_mat
				mi.set_surface_override_material(s, cel)
	for child in node.get_children():
		_apply_cel(child, add_outline, outline_thick)


func _build_rig() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	sky_mat = ShaderMaterial.new()
	sky_mat.shader = _sky_shader
	sky.sky_material = sky_mat
	sky.radiance_size = Sky.RADIANCE_SIZE_128
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.24, 0.26, 0.42)
	env.ambient_light_energy = 0.34
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = 0.88
	env.glow_enabled = true
	env.glow_intensity = 0.26
	env.glow_strength = 0.65
	env.glow_bloom = 0.02
	env.glow_hdr_threshold = 1.48
	env.glow_blend_mode = Environment.GLOW_BLEND_MODE_ADDITIVE
	env.fog_enabled = true
	env.fog_mode = Environment.FOG_MODE_EXPONENTIAL
	env.fog_density = 0.010
	env_node.environment = env
	add_child(env_node)

	sun.rotation_degrees = Vector3(-34, -38, 0)
	sun.shadow_enabled = true
	sun.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS
	sun.directional_shadow_max_distance = 55.0
	sun.shadow_blur = 1.5
	add_child(sun)

	# Subtle cool anime bounce fill light.
	fill_light.rotation_degrees = Vector3(-24, 145, 0)
	fill_light.light_energy = 0.14
	fill_light.light_color = Color("86a4ee")
	fill_light.shadow_enabled = false
	add_child(fill_light)

	cam.fov = 46.0
	cam.near = 0.1
	cam.far = 220.0
	add_child(cam)
	cam.make_current()

	add_child(stage_root)
	add_child(hero)

	# Rigged glossy 3D Rimuru Slime with custom wobble Fresnel shader!
	slime_rig = _spawn_model("rimuru_slime", hero, false, 0.0, "Idle")
	for m in slime_rig.find_children("*", "MeshInstance3D", true, false):
		var mi := m as MeshInstance3D
		if mi.mesh and mi.get_surface_override_material_count() > 0:
			var base := mi.get_active_material(0)
			if base is StandardMaterial3D and base.resource_name.contains("SlimeEye"):
				var em := StandardMaterial3D.new()
				em.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
				em.albedo_color = Color("08142c")
				mi.set_surface_override_material(0, em)
			elif mi.mesh.get_aabb().size.x > 0.4:
				var sm := ShaderMaterial.new()
				sm.shader = _slime_shader
				mi.set_surface_override_material(0, sm)

	# Rigged & animated Blender 5.3.1 Human Rimuru!
	human_rig = _spawn_model("rimuru_human", hero, true, 0.011, "Idle")
	human_rig.visible = false

	# Soft hero rim aura light.
	var hlight := OmniLight3D.new()
	hlight.light_color = Color("80e8ff")
	hlight.light_energy = 0.55
	hlight.omni_range = 4.6
	hlight.position = Vector3(0, 1.0, 0.5)
	hero.add_child(hlight)

	# Rigged & animated Ranga Star Wolf companion!
	ranga_rig = _spawn_model("direwolf", self, true, 0.013, "Idle")
	ranga_rig.visible = false

	# Ambient drifting particles (fireflies / magic wisps / ash embers).
	ambient_motes.amount = 65
	ambient_motes.lifetime = 4.5
	ambient_motes.emission_shape = CPUParticles3D.EMISSION_SHAPE_BOX
	ambient_motes.emission_box_extents = Vector3(18.0, 5.5, 16.0)
	ambient_motes.position = Vector3(0, 3.0, 0)
	ambient_motes.direction = Vector3(0.2, 0.8, 0.1)
	ambient_motes.spread = 80.0
	ambient_motes.gravity = Vector3(0, 0.12, 0)
	ambient_motes.initial_velocity_min = 0.15
	ambient_motes.initial_velocity_max = 0.55
	var aq := QuadMesh.new()
	aq.size = Vector2(0.18, 0.18)
	ambient_motes.mesh = aq
	var am := StandardMaterial3D.new()
	am.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	am.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	am.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	am.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	am.albedo_texture = Hd2dTextures.soft_dot(Color("ffe8a3"))
	ambient_motes.material_override = am
	add_child(ambient_motes)

	# Combat / dash burst particles.
	burst.one_shot = true
	burst.emitting = false
	burst.amount = 32
	burst.lifetime = 0.52
	burst.explosiveness = 0.96
	burst.direction = Vector3(0, 1, 0)
	burst.spread = 115.0
	burst.initial_velocity_min = 2.4
	burst.initial_velocity_max = 5.4
	burst.gravity = Vector3(0, -6.5, 0)
	var bq := QuadMesh.new()
	bq.size = Vector2(0.22, 0.22)
	burst.mesh = bq
	var bm := StandardMaterial3D.new()
	bm.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	bm.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	bm.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	bm.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	bm.albedo_texture = Hd2dTextures.soft_dot(Color("7cf4ff"))
	burst.material_override = bm
	add_child(burst)


func _clear_stage() -> void:
	for c in stage_root.get_children():
		stage_root.remove_child(c)
		c.queue_free()
	for s: Dictionary in slashes:
		s.node.queue_free()
	slashes.clear()
	for p: Dictionary in projectiles:
		p.node.queue_free()
	projectiles.clear()
	for t: Dictionary in telegraphs:
		t.node.queue_free()
	telegraphs.clear()
	portals.clear()
	npcs.clear()
	lanterns.clear()
	pops.clear()
	magic_ring = null
	boss_rig = null
	msg_text = ""
	active_dialog = ""


func _add_textured_plane(size: Vector2, pos: Vector3, tex_path: String, uv_scale: float, tint := Color.WHITE, rough := 0.78) -> MeshInstance3D:
	var m := MeshInstance3D.new()
	var pm := PlaneMesh.new()
	pm.size = size
	m.mesh = pm
	m.position = pos
	var mat := StandardMaterial3D.new()
	mat.albedo_texture = _load_tex(tex_path)
	mat.albedo_color = tint
	mat.roughness = rough
	mat.uv1_scale = Vector3(uv_scale, uv_scale, 1.0)
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	m.material_override = mat
	stage_root.add_child(m)
	return m


func _add_grass_field(center: Vector3, inner_r: float, outer_r: float, count: int, base_col: Color, tip_col: Color) -> void:
	var mm := MultiMesh.new()
	mm.transform_format = MultiMesh.TRANSFORM_3D
	mm.instance_count = count
	var blade := QuadMesh.new()
	blade.size = Vector2(0.46, 0.56)
	var gm := ShaderMaterial.new()
	gm.shader = _grass_shader
	gm.set_shader_parameter("base_color", base_col)
	gm.set_shader_parameter("tip_color", tip_col)
	blade.material = gm
	mm.mesh = blade
	var rng := RandomNumberGenerator.new()
	rng.seed = 4242
	for i in count:
		var ang := rng.randf_range(0.0, TAU)
		var r := sqrt(rng.randf_range(inner_r * inner_r, outer_r * outer_r))
		var gx := center.x + cos(ang) * r
		var gz := center.z + sin(ang) * r
		var sc := rng.randf_range(0.75, 1.45)
		var basis := Basis.from_euler(Vector3(0, rng.randf_range(0.0, TAU), 0)).scaled(Vector3(sc, sc, sc))
		mm.set_instance_transform(i, Transform3D(basis, Vector3(gx, 0.24 * sc, gz)))
	var mmi := MultiMeshInstance3D.new()
	mmi.multimesh = mm
	mmi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	stage_root.add_child(mmi)


func _add_mountain_ring(radius: float, count: int, y_off: float, tint_scale := 1.0) -> void:
	for i in count:
		var ang := i * TAU / count + 0.15
		var pk := _spawn_model("mountain_ridge", stage_root, false)
		pk.position = Vector3(cos(ang) * radius, y_off, sin(ang) * radius)
		pk.rotation.y = -ang + PI * 0.5
		pk.scale = Vector3(1.8 + fmod(i * 0.37, 0.9), (1.35 + fmod(i * 0.43, 0.85)) * tint_scale, 1.6)


func _add_water(pos: Vector3, size: Vector2, deep: Color, shallow: Color, glow: Color, spd := 1.1) -> void:
	var water := MeshInstance3D.new()
	var pm := PlaneMesh.new()
	pm.size = size
	pm.subdivide_width = 48
	pm.subdivide_depth = 36
	water.mesh = pm
	water.position = pos
	var wm := ShaderMaterial.new()
	wm.shader = preload("res://shaders/water_hd2d.gdshader")
	wm.set_shader_parameter("deep_color", deep)
	wm.set_shader_parameter("shallow_color", shallow)
	wm.set_shader_parameter("glow_color", glow)
	wm.set_shader_parameter("wave_speed", spd)
	water.material_override = wm
	stage_root.add_child(water)


func _add_portal(pos: Vector3, dest: String, spawn_x: float, label: String, col: Color) -> void:
	var ring := MeshInstance3D.new()
	var q := QuadMesh.new()
	q.size = Vector2(2.4, 2.4)
	ring.mesh = q
	ring.position = pos + Vector3(0, 1.25, 0)
	var rm := ShaderMaterial.new()
	rm.shader = preload("res://shaders/magic_ring.gdshader")
	rm.set_shader_parameter("core_color", col)
	rm.set_shader_parameter("rim_color", Color.WHITE)
	rm.set_shader_parameter("speed", 3.0)
	ring.material_override = rm
	stage_root.add_child(ring)
	var pl := OmniLight3D.new()
	pl.position = pos + Vector3(0, 1.4, 0.4)
	pl.light_color = col
	pl.light_energy = 2.6
	pl.omni_range = 5.4
	stage_root.add_child(pl)
	portals.append({"pos": pos, "dest": dest, "spawn_x": spawn_x, "label": label, "node": ring})


func _add_npc(key: String, npc_name: String, pos: Vector3, yaw: float, anim := "Idle") -> void:
	var rig := _spawn_model(key, stage_root, true, 0.011, anim)
	rig.position = pos
	rig.rotation.y = yaw
	npcs.append({"name": npc_name, "pos": pos, "node": rig})


func _apply_tempest_lighting() -> void:
	var env := env_node.environment
	match lighting_mode:
		0: # Golden Hour Sunset (signature Tensura warmth!)
			sky_mat.set_shader_parameter("zenith_color", Color(0.16, 0.22, 0.56))
			sky_mat.set_shader_parameter("mid_color", Color(0.62, 0.36, 0.58))
			sky_mat.set_shader_parameter("horizon_color", Color(1.0, 0.66, 0.40))
			sky_mat.set_shader_parameter("cloud_lit", Color(1.0, 0.90, 0.72))
			sky_mat.set_shader_parameter("cloud_shadow", Color(0.46, 0.32, 0.54))
			sky_mat.set_shader_parameter("cloud_amount", 0.54)
			sky_mat.set_shader_parameter("star_amount", 0.25)
			sky_mat.set_shader_parameter("sun_dir", Vector3(-0.48, 0.20, -0.85))
			sun.light_color = Color("ffbe78")
			sun.light_energy = 0.86
			sun.rotation_degrees = Vector3(-22, -32, 0)
			env.ambient_light_color = Color(0.28, 0.20, 0.36)
			env.ambient_light_energy = 0.36
			env.fog_light_color = Color("8c546a")
			env.fog_density = 0.0085
		1: # Crisp Anime Daylight
			sky_mat.set_shader_parameter("zenith_color", Color(0.12, 0.44, 0.92))
			sky_mat.set_shader_parameter("mid_color", Color(0.36, 0.68, 0.98))
			sky_mat.set_shader_parameter("horizon_color", Color(0.76, 0.90, 1.0))
			sky_mat.set_shader_parameter("cloud_lit", Color(1.0, 0.99, 0.98))
			sky_mat.set_shader_parameter("cloud_shadow", Color(0.62, 0.74, 0.92))
			sky_mat.set_shader_parameter("cloud_amount", 0.52)
			sky_mat.set_shader_parameter("star_amount", 0.0)
			sky_mat.set_shader_parameter("sun_dir", Vector3(-0.35, 0.62, -0.70))
			sun.light_color = Color("fff0d2")
			sun.light_energy = 0.92
			sun.rotation_degrees = Vector3(-42, -26, 0)
			env.ambient_light_color = Color(0.26, 0.34, 0.48)
			env.ambient_light_energy = 0.38
			env.fog_light_color = Color("9ec8ec")
			env.fog_density = 0.0065
		_: # Starlit Twilight
			sky_mat.set_shader_parameter("zenith_color", Color(0.04, 0.06, 0.22))
			sky_mat.set_shader_parameter("mid_color", Color(0.14, 0.14, 0.42))
			sky_mat.set_shader_parameter("horizon_color", Color(0.38, 0.28, 0.66))
			sky_mat.set_shader_parameter("cloud_lit", Color(0.56, 0.48, 0.88))
			sky_mat.set_shader_parameter("cloud_shadow", Color(0.14, 0.12, 0.30))
			sky_mat.set_shader_parameter("cloud_amount", 0.42)
			sky_mat.set_shader_parameter("star_amount", 1.0)
			sky_mat.set_shader_parameter("sun_dir", Vector3(0.45, 0.35, -0.82))
			sun.light_color = Color("9db4ff")
			sun.light_energy = 0.72
			sun.rotation_degrees = Vector3(-34, 34, 0)
			env.ambient_light_color = Color(0.16, 0.16, 0.34)
			env.ambient_light_energy = 0.32
			env.fog_light_color = Color("221c44")
			env.fog_density = 0.011


func load_realm(target: String, spawn_x := 0.0) -> void:
	if target not in REALMS:
		return
	realm = target
	_clear_stage()
	intro_time = 2.8
	hero.position = Vector3(spawn_x, 0.0, 2.2)
	ranga_rig.visible = (target == "tempest")
	ranga_rig.position = hero.position + Vector3(-1.8, 0.0, 0.6)
	ranga_rig.rotation.y = 0.3
	var env := env_node.environment
	var motes_mat: StandardMaterial3D = ambient_motes.material_override

	if target == "sanctuary":
		# Vast mystical Storm Dragon subterranean crystal lake & sealing temple!
		sky_mat.set_shader_parameter("zenith_color", Color(0.03, 0.06, 0.18))
		sky_mat.set_shader_parameter("mid_color", Color(0.06, 0.14, 0.34))
		sky_mat.set_shader_parameter("horizon_color", Color(0.10, 0.34, 0.56))
		sky_mat.set_shader_parameter("cloud_amount", 0.25)
		sky_mat.set_shader_parameter("star_amount", 0.95)
		sky_mat.set_shader_parameter("sun_dir", Vector3(0.0, 0.42, -0.90))
		sun.light_color = Color("8cc2f8")
		sun.light_energy = 0.72
		sun.rotation_degrees = Vector3(-38, -24, 0)
		env.ambient_light_color = Color(0.14, 0.20, 0.38)
		env.ambient_light_energy = 0.34
		env.fog_light_color = Color("0a1a38")
		env.fog_density = 0.013
		motes_mat.albedo_texture = Hd2dTextures.soft_dot(Color("7cf4ff"))

		# Expansive shimmering subterranean lake to the misty horizon.
		_add_water(Vector3(0, -0.35, -2.0), Vector2(160.0, 160.0), Color(0.02, 0.12, 0.28, 0.95), Color(0.08, 0.52, 0.72, 0.88), Color(0.45, 0.94, 1.0, 1.0), 0.9)
		# Ornate circular sanctuary stone island + pathway.
		var dais := MeshInstance3D.new()
		var cm := CylinderMesh.new()
		cm.top_radius = 9.2
		cm.bottom_radius = 10.6
		cm.height = 0.85
		cm.radial_segments = 32
		dais.mesh = cm
		dais.position = Vector3(0, -0.42, 0)
		var dmat := StandardMaterial3D.new()
		dmat.albedo_texture = _load_tex("res://assets/textures3d/sanctuary_slate.png")
		dmat.uv1_scale = Vector3(4.0, 4.0, 1.0)
		dmat.roughness = 0.65
		dais.material_override = dmat
		stage_root.add_child(dais)

		var arch := _spawn_model("rune_arch", stage_root, true, 0.018)
		arch.position = Vector3(0, 0, -5.8)
		arch.scale = Vector3.ONE * 1.45
		magic_ring = MeshInstance3D.new()
		var mq := QuadMesh.new()
		mq.size = Vector2(5.6, 5.6)
		magic_ring.mesh = mq
		magic_ring.rotation_degrees = Vector3(-90, 0, 0)
		magic_ring.position = Vector3(0, 0.05, 0.6)
		var mm := ShaderMaterial.new()
		mm.shader = preload("res://shaders/magic_ring.gdshader")
		magic_ring.material_override = mm
		stage_root.add_child(magic_ring)

		# Ring of giant glowing sealing crystal clusters & lantern braziers.
		for i in 8:
			var ang := i * TAU / 8.0 + 0.35
			var dist := 8.2 if i % 2 == 0 else 15.5
			var cr := _spawn_model("crystal_cluster", stage_root, true, 0.014)
			cr.position = Vector3(cos(ang) * dist, -0.2, sin(ang) * dist)
			cr.scale = Vector3.ONE * (1.25 if dist < 10.0 else 2.2)
			cr.rotation.y = ang
			if i % 2 == 0:
				var cl := OmniLight3D.new()
				cl.position = cr.position + Vector3(0, 2.2, 0)
				cl.light_color = Color("7b61ff")
				cl.light_energy = 2.0
				cl.omni_range = 8.0
				stage_root.add_child(cl)
		for bpos: Vector3 in [Vector3(-4.2, 0, 3.0), Vector3(4.2, 0, 3.0), Vector3(-4.2, 0, -3.5), Vector3(4.2, 0, -3.5)]:
			var br := _spawn_model("brazier", stage_root, true, 0.015)
			br.position = bpos
			var bl := OmniLight3D.new()
			bl.position = bpos + Vector3(0, 1.65, 0)
			bl.light_color = Color("ffbc6c")
			bl.light_energy = 2.4
			bl.omni_range = 8.5
			stage_root.add_child(bl)
			lanterns.append(bl)
		_add_mountain_ring(76.0, 14, -2.5, 0.72)
		if not diorama_only:
			_add_portal(Vector3(6.8, 0, 0.6), "tempest", -5.0, "Tempest Square (Press 2)", Color("a78bfa"))
			AudioService.play_theme("cave")

	elif target == "tempest":
		# Breathtaking sprawling Great Forest of Jura & Tempest Village Square!
		_apply_tempest_lighting()
		motes_mat.albedo_texture = Hd2dTextures.soft_dot(Color("ffe699"))

		# Vast lush emerald meadow extending to distant mountain peaks!
		_add_textured_plane(Vector2(180.0, 180.0), Vector3(0, -0.02, 0), "res://assets/textures3d/anime_grass.png", 36.0, Color.WHITE, 0.88)
		# Winding mossy cobblestone plaza courtyard!
		var plaza := MeshInstance3D.new()
		var pm := CylinderMesh.new()
		pm.top_radius = 10.6
		pm.bottom_radius = 10.8
		pm.height = 0.08
		pm.radial_segments = 32
		plaza.mesh = pm
		plaza.position = Vector3(0, 0.01, 0.8)
		var pmat := StandardMaterial3D.new()
		pmat.albedo_texture = _load_tex("res://assets/textures3d/anime_cobble.png")
		pmat.uv1_scale = Vector3(6.0, 6.0, 1.0)
		pmat.roughness = 0.84
		plaza.material_override = pmat
		stage_root.add_child(plaza)

		# Sparkling river slicing east-west beyond the Torii + arched wooden footbridge!
		_add_water(Vector3(0, 0.03, -9.2), Vector2(180.0, 5.2), Color(0.06, 0.28, 0.56, 0.9), Color(0.18, 0.64, 0.86, 0.85), Color(0.95, 0.92, 0.78, 1.0), 1.0)
		var bridge := _spawn_model("stone_bridge", stage_root, true, 0.014)
		bridge.position = Vector3(0, -0.02, -9.2)
		bridge.rotation.y = PI * 0.5

		# Grand Tempest Great Hall pavilion & iconic vermilion Torii gate!
		var hall := _spawn_model("tempest_shrine_hall", stage_root, true, 0.016)
		hall.position = Vector3(0, 0, -16.2)
		hall.scale = Vector3.ONE * 1.15
		var gate := _spawn_model("tempest_gate", stage_root, true, 0.016)
		gate.position = Vector3(0, 0, -4.8)
		gate.scale = Vector3.ONE * 1.2

		# Cozy Japanese-fantasy Tempest timber village houses framing the square!
		for hspec: Array in [
			[Vector3(-12.5, 0, -3.5), 0.78, 1.0],
			[Vector3(12.5, 0, -3.5), -0.78, 1.0],
			[Vector3(-13.8, 0, 5.2), 1.38, 0.95],
			[Vector3(13.8, 0, 5.2), -1.38, 0.95],
			[Vector3(-10.5, 0, -14.8), 0.42, 1.05],
			[Vector3(10.8, 0, -14.8), -0.42, 1.05],
		]:
			var house := _spawn_model("tempest_house", stage_root, true, 0.015)
			house.position = hspec[0]
			house.rotation.y = float(hspec[1])
			house.scale = Vector3.ONE * float(hspec[2])

		# Glowing wooden streetlamps along the plaza rim!
		for lpos: Array in [
			[Vector3(-4.2, 0, -3.2), 0.0],
			[Vector3(4.2, 0, -3.2), PI],
			[Vector3(-6.4, 0, 4.4), 0.4],
			[Vector3(6.4, 0, 4.4), PI - 0.4],
		]:
			var lp := _spawn_model("lantern_post", stage_root, true, 0.012)
			lp.position = lpos[0]
			lp.rotation.y = float(lpos[1])
			var ll := OmniLight3D.new()
			ll.position = lpos[0] + Vector3(0, 2.75, 0)
			ll.light_color = Color("ffcb6b")
			ll.light_energy = 2.6
			ll.omni_range = 8.5
			stage_root.add_child(ll)
			lanterns.append(ll)

		# Lush clustered Jura Forest canopy ringing the village!
		for tspec: Array in [
			[-8.8, -9.8, 1.3], [-15.8, -11.2, 1.5], [8.8, -9.8, 1.25], [16.2, -10.8, 1.55],
			[-18.2, -1.5, 1.6], [18.2, -1.5, 1.65], [-17.5, 8.8, 1.4], [17.8, 9.0, 1.45],
			[-7.5, -21.5, 1.7], [0.0, -24.2, 1.9], [7.8, -21.5, 1.75], [-18.5, -18.5, 1.8],
			[18.8, -18.2, 1.85], [-9.5, 12.2, 1.25], [9.5, 12.2, 1.25],
		]:
			var tr := _spawn_model("anime_tree", stage_root, true, 0.014)
			tr.position = Vector3(float(tspec[0]), 0, float(tspec[1]))
			tr.scale = Vector3.ONE * float(tspec[2])
			tr.rotation.y = float(tspec[0]) * 0.6

		# Hipokute blossom shrubs & mossy boulders.
		for bpos: Vector3 in [
			Vector3(-5.8, 0, -2.0), Vector3(5.8, 0, -2.0),
			Vector3(-8.4, 0, 2.6), Vector3(8.4, 0, 2.6),
			Vector3(-3.6, 0, -6.2), Vector3(3.6, 0, -6.2),
		]:
			var bs := _spawn_model("bush_flower", stage_root, true, 0.012)
			bs.position = bpos
			bs.scale = Vector3.ONE * 1.15

		# 360 wind-swaying anime grass tufts around the plaza meadow!
		_add_grass_field(Vector3(0, 0, 0.8), 10.6, 26.0, 360, Color(0.14, 0.44, 0.20), Color(0.58, 0.88, 0.34))
		# Distant stylized mountain range encircling the whole horizon!
		_add_mountain_ring(78.0, 16, -2.0, 0.74)

		# Living animated anime NPC cast in Tempest Square!
		_add_npc("shuna", "Shuna", Vector3(-2.7, 0.04, -1.8), 0.35, "Wave")
		_add_npc("benimaru", "Benimaru", Vector3(2.8, 0.04, -1.8), -0.35, "Idle")
		_add_npc("gobta", "Gobta", Vector3(-5.2, 0.04, 1.8), 1.0, "Wave")

		if not diorama_only:
			_add_portal(Vector3(-8.2, 0, 0.6), "sanctuary", 4.6, "Sanctuary (Press 1)", Color("38e8ff"))
			_add_portal(Vector3(8.2, 0, 0.6), "ember_ring", -4.4, "Ember Ring Boss (Press 3)", Color("ff6b35"))
			AudioService.play_theme("village")

	else:
		# Dramatic Crimson Volcanic Caldera — Ifrit Boss Arena!
		sky_mat.set_shader_parameter("zenith_color", Color(0.10, 0.02, 0.06))
		sky_mat.set_shader_parameter("mid_color", Color(0.36, 0.07, 0.08))
		sky_mat.set_shader_parameter("horizon_color", Color(0.95, 0.34, 0.08))
		sky_mat.set_shader_parameter("cloud_lit", Color(1.0, 0.48, 0.16))
		sky_mat.set_shader_parameter("cloud_shadow", Color(0.22, 0.04, 0.06))
		sky_mat.set_shader_parameter("cloud_amount", 0.58)
		sky_mat.set_shader_parameter("star_amount", 0.15)
		sky_mat.set_shader_parameter("sun_dir", Vector3(0.1, 0.18, -0.98))
		sun.light_color = Color("ff7a3e")
		sun.light_energy = 0.86
		env.ambient_light_color = Color(0.26, 0.08, 0.10)
		env.ambient_light_energy = 0.32
		env.fog_light_color = Color("3a0f0a")
		env.fog_density = 0.014
		motes_mat.albedo_texture = Hd2dTextures.soft_dot(Color("ff7a28"))

		# Flowing molten caldera sea stretching to the horizon!
		var lava := MeshInstance3D.new()
		var lm := PlaneMesh.new()
		lm.size = Vector2(180.0, 180.0)
		lava.mesh = lm
		lava.position = Vector3(0, -0.45, 0)
		var lmat := ShaderMaterial.new()
		lmat.shader = _lava_shader
		lava.material_override = lmat
		stage_root.add_child(lava)

		# Carved volcanic basalt battle arena platform!
		var ring := MeshInstance3D.new()
		var cm := CylinderMesh.new()
		cm.top_radius = 9.0
		cm.bottom_radius = 10.5
		cm.height = 1.2
		cm.radial_segments = 28
		ring.mesh = cm
		ring.position = Vector3(0, -0.6, 0)
		var rmat := StandardMaterial3D.new()
		rmat.albedo_texture = _load_tex("res://assets/textures3d/magma_basalt.png")
		rmat.uv1_scale = Vector3(4.0, 4.0, 1.0)
		rmat.roughness = 0.85
		ring.material_override = rmat
		stage_root.add_child(ring)

		# Towering jagged volcanic magma spires!
		for i in 10:
			var ang := i * TAU / 10.0 + 0.2
			var rad := 13.5 if i % 2 == 0 else 22.0
			var mp := _spawn_model("magma_pillar", stage_root, true, 0.016)
			mp.position = Vector3(cos(ang) * rad, -0.5, sin(ang) * rad)
			mp.scale = Vector3.ONE * (1.2 if rad < 16.0 else 2.2)
			mp.rotation.y = ang
		for bpos: Vector3 in [Vector3(-5.8, 0, -4.0), Vector3(5.8, 0, -4.0), Vector3(-5.8, 0, 4.0), Vector3(5.8, 0, 4.0)]:
			var br := _spawn_model("brazier", stage_root, true, 0.018)
			br.position = bpos
			var bl := OmniLight3D.new()
			bl.position = bpos + Vector3(0, 1.8, 0)
			bl.light_color = Color("ff6c2c")
			bl.light_energy = 3.2
			bl.omni_range = 9.5
			stage_root.add_child(bl)
			lanterns.append(bl)
		_add_mountain_ring(76.0, 16, -2.5, 0.80)

		boss_rig = _spawn_model("ifrit", stage_root, true, 0.016, "Idle")
		boss_rig.position = Vector3(2.8, 0.0, -1.2)
		boss_rig.scale = Vector3.ONE * 1.15
		boss_hp = boss_max
		boss_phase = 1
		boss_timer = 1.9
		boss_defeated = false
		_add_portal(Vector3(-7.4, 0, 0.6), "tempest", 4.6, "Tempest Square (Press 2)", Color("ffd166"))
		AudioService.play_theme("boss")

	_update_camera(0.0, true)


func _build_hud() -> void:
	var g := Gradient.new()
	g.colors = PackedColorArray([Color(0.043, 0.051, 0.063, 0.0), Color(0.043, 0.051, 0.063, 0.88), Color(0.043, 0.051, 0.063, 0.0)])
	g.offsets = PackedFloat32Array([0.0, 0.5, 1.0])
	banner_tex = GradientTexture2D.new()
	banner_tex.gradient = g
	banner_tex.fill_from = Vector2(0, 0.5)
	banner_tex.fill_to = Vector2(1, 0.5)
	hud_layer.layer = 10
	hud.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	hud.mouse_filter = Control.MOUSE_FILTER_IGNORE
	hud.draw.connect(_draw_hud)
	hud_layer.add_child(hud)
	add_child(hud_layer)


func toggle_form() -> void:
	human_form = not human_form
	slime_rig.visible = not human_form
	human_rig.visible = human_form
	hero_anim_state = ""
	_play_anim(human_rig if human_form else slime_rig, "Idle", 0.0)
	_burst(hero.position + Vector3(0, 0.9, 0), Color("c084fc") if human_form else Color("38e8ff"))
	if AudioServer.get_driver_name() != "Dummy":
		AudioService.play_sage_tone()


func _burst(pos: Vector3, col: Color) -> void:
	burst.global_position = pos
	var bm: StandardMaterial3D = burst.material_override
	bm.albedo_color = col
	burst.restart()
	burst.emitting = true


func _spawn_telegraph(pos: Vector3, radius: float, delay := 1.0) -> void:
	var ring := MeshInstance3D.new()
	var mq := QuadMesh.new()
	mq.size = Vector2(radius * 2.0, radius * 2.0)
	ring.mesh = mq
	ring.rotation_degrees = Vector3(-90, 0, 0)
	ring.position = Vector3(pos.x, 0.06, pos.z)
	var rm := ShaderMaterial.new()
	rm.shader = preload("res://shaders/magic_ring.gdshader")
	rm.set_shader_parameter("core_color", Color("ff4422"))
	rm.set_shader_parameter("rim_color", Color("ffd166"))
	rm.set_shader_parameter("speed", 5.5)
	ring.material_override = rm
	stage_root.add_child(ring)
	telegraphs.append({"node": ring, "pos": pos, "radius": radius, "life": delay})


func perform_slash(tint := Color("67e8f9"), radius := 2.8, dmg := 16, mp_cost := 0.0) -> void:
	if mp_cost > hero_mp:
		return
	hero_mp -= mp_cost
	combo = (combo + 1) % 3
	swing_time = 0.38
	if human_form:
		_play_anim(human_rig, "Cast" if mp_cost >= 18.0 else ("Attack2" if combo == 1 else "Attack1"), 0.06)
	var s := MeshInstance3D.new()
	var q := QuadMesh.new()
	q.size = Vector2(radius * 1.5, radius * 1.5)
	s.mesh = q
	var mat := ShaderMaterial.new()
	mat.shader = preload("res://shaders/slash_arc.gdshader")
	mat.set_shader_parameter("tint_color", tint)
	mat.set_shader_parameter("progress", 0.08)
	s.material_override = mat
	s.position = hero.position + Vector3(sin(hero_yaw) * 0.9, 0.95, cos(hero_yaw) * 0.9)
	s.rotation = Vector3(-1.05, hero_yaw, combo * 0.65 - 0.32)
	add_child(s)
	slashes.append({"node": s, "life": 0.30, "max_life": 0.30})
	_burst(s.position, tint)
	shake = 0.16
	if AudioServer.get_driver_name() != "Dummy":
		AudioService.play_ui_confirm()
	if is_instance_valid(boss_rig) and not boss_defeated:
		if Vector2(boss_rig.position.x - hero.position.x, boss_rig.position.z - hero.position.z).length() <= radius + 1.8:
			var final_dmg := dmg * 2 if tint == Color("38bdf8") else dmg
			boss_hp = maxi(0, boss_hp - final_dmg)
			hitstop = 0.045
			shake = 0.30
			pops.append({"pos": boss_rig.position + Vector3(0, 3.6, 0), "text": ("WEAK! " if final_dmg > dmg else "") + str(final_dmg), "col": Color("ffe082") if final_dmg > dmg else tint, "life": 0.85})
			_burst(boss_rig.position + Vector3(0, 1.8, 0), tint)
			if boss_hp <= boss_max / 2 and boss_phase == 1:
				boss_phase = 2
				_play_anim(boss_rig, "Cast", 0.1)
				pops.append({"pos": boss_rig.position + Vector3(0, 4.4, 0), "text": "PHASE 2 · INFERNO!", "col": Color("ff7840"), "life": 1.2})
			if boss_hp == 0:
				boss_defeated = true
				boss_rig.visible = false
				msg_text = "Ifrit subdued! Return west or press 2 for Tempest Square."


func _process(delta: float) -> void:
	elapsed += delta
	intro_time = maxf(0.0, intro_time - delta)
	dialog_timer = maxf(0.0, dialog_timer - delta)
	if dialog_timer <= 0.0:
		active_dialog = ""
	if is_instance_valid(magic_ring):
		magic_ring.rotation.z += delta * 0.42
	for p: Dictionary in portals:
		p.node.rotation.z += delta * 1.15
	for i in lanterns.size():
		lanterns[i].light_energy = 1.45 + sin(elapsed * 4.8 + i * 1.7) * 0.18
	if diorama_only:
		_update_camera(delta, false)
		return
	if hitstop > 0.0:
		hitstop -= delta
		return
	shake = maxf(0.0, shake - delta * 2.4)
	swing_time = maxf(0.0, swing_time - delta)
	dash_cd = maxf(0.0, dash_cd - delta)
	hero_invuln = maxf(0.0, hero_invuln - delta)
	hero_mp = minf(100.0, hero_mp + delta * 10.0)
	hero_stamina = minf(100.0, hero_stamina + delta * 28.0)
	_step_hero(delta)
	_step_ranga(delta)
	_step_boss(delta)
	_step_fx(delta)
	_update_camera(delta, false)
	hud.queue_redraw()


func _step_hero(delta: float) -> void:
	var raw := Vector2.ZERO
	if Input.is_key_pressed(KEY_A) or Input.is_key_pressed(KEY_LEFT):
		raw.x -= 1.0
	if Input.is_key_pressed(KEY_D) or Input.is_key_pressed(KEY_RIGHT):
		raw.x += 1.0
	if Input.is_key_pressed(KEY_W) or Input.is_key_pressed(KEY_UP):
		raw.y -= 1.0
	if Input.is_key_pressed(KEY_S) or Input.is_key_pressed(KEY_DOWN):
		raw.y += 1.0
	var sprinting := Input.is_key_pressed(KEY_SHIFT) and hero_stamina > 8.0
	if sprinting and raw.length_squared() > 0.01:
		hero_stamina = maxf(0.0, hero_stamina - delta * 22.0)
	if raw.length_squared() > 0.01:
		raw = raw.normalized()
		var fwd := Vector3(-sin(cam_yaw), 0, -cos(cam_yaw))
		var right := Vector3(cos(cam_yaw), 0, -sin(cam_yaw))
		var world_dir := (right * raw.x - fwd * raw.y).normalized()
		hero_yaw = lerp_angle(hero_yaw, atan2(world_dir.x, world_dir.z), 1.0 - exp(-12.0 * delta))
		vel = vel.lerp(world_dir * (8.2 if sprinting else 5.0), 1.0 - exp(-12.0 * delta))
	else:
		vel = vel.lerp(Vector3.ZERO, 1.0 - exp(-14.0 * delta))

	hero.position += vel * delta
	var limit := 9.2 if realm == "tempest" else 7.6
	hero.position.x = clampf(hero.position.x, -limit, limit)
	hero.position.z = clampf(hero.position.z, -4.4 if realm == "tempest" else -limit + 1.0, limit - 0.5)
	if height_y > 0.0 or vel_y > 0.0:
		vel_y -= 19.0 * delta
		height_y += vel_y * delta
		if height_y <= 0.0:
			height_y = 0.0
			vel_y = 0.0
			_burst(hero.position + Vector3(0, 0.1, 0), Color("8b5cf6"))
	hero.position.y = height_y
	hero.rotation.y = hero_yaw

	# Drive real Blender skeletal animations!
	if human_form and swing_time <= 0.0:
		var next_anim := "Jump" if height_y > 0.12 else ("Run" if vel.length() > 0.65 else "Idle")
		if next_anim != hero_anim_state:
			hero_anim_state = next_anim
			_play_anim(human_rig, next_anim, 0.14)


func _step_ranga(delta: float) -> void:
	if not ranga_rig.visible:
		return
	var target := hero.position + Vector3(-1.8 * cos(hero_yaw) - 0.8 * sin(hero_yaw), 0, 1.8 * sin(hero_yaw) - 0.8 * cos(hero_yaw))
	var dist := ranga_rig.position.distance_to(target)
	if dist > 0.65:
		var dir := target - ranga_rig.position
		ranga_rig.position = ranga_rig.position.lerp(target, 1.0 - exp(-4.8 * delta))
		ranga_rig.rotation.y = lerp_angle(ranga_rig.rotation.y, atan2(dir.x, dir.z), 1.0 - exp(-8.0 * delta))
		if ranga_anim_state != "Run":
			ranga_anim_state = "Run"
			_play_anim(ranga_rig, "Run", 0.14)
	elif ranga_anim_state != "Idle":
		ranga_anim_state = "Idle"
		_play_anim(ranga_rig, "Idle", 0.18)


func _step_boss(delta: float) -> void:
	if not is_instance_valid(boss_rig) or boss_defeated:
		return
	var to_hero := hero.position - boss_rig.position
	boss_rig.rotation.y = atan2(to_hero.x, to_hero.z)
	boss_timer -= delta
	if boss_timer <= 0.0:
		boss_timer = 1.55 if boss_phase == 2 else 2.25
		_play_anim(boss_rig, "Cast", 0.1)
		_spawn_telegraph(hero.position, 2.2 if boss_phase == 2 else 1.6, 1.05)
		var dir := Vector3(to_hero.x, 0, to_hero.z).normalized()
		var shots := 5 if boss_phase == 2 else 3
		for i in shots:
			var ang := (i - (shots - 1) * 0.5) * 0.34
			var orb := MeshInstance3D.new()
			var sm := SphereMesh.new()
			sm.radius = 0.28
			sm.height = 0.56
			orb.mesh = sm
			var om := StandardMaterial3D.new()
			om.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			om.albedo_color = Color("ff7828")
			orb.material_override = om
			orb.position = boss_rig.position + Vector3(0, 1.5, 0)
			stage_root.add_child(orb)
			projectiles.append({"node": orb, "vel": dir.rotated(Vector3.UP, ang) * (6.0 if boss_phase == 2 else 4.4), "life": 2.6})


func _step_fx(delta: float) -> void:
	for s: Dictionary in slashes.duplicate():
		s.life -= delta
		var mat: ShaderMaterial = s.node.material_override
		mat.set_shader_parameter("progress", clampf(1.0 - s.life / s.max_life, 0.0, 1.0))
		if s.life <= 0.0:
			s.node.queue_free()
			slashes.erase(s)
	for t: Dictionary in telegraphs.duplicate():
		t.life -= delta
		t.node.rotation.z += delta * 2.5
		if t.life <= 0.0:
			_burst(t.pos + Vector3(0, 0.5, 0), Color("ff6c2c"))
			if Vector2(hero.position.x - t.pos.x, hero.position.z - t.pos.z).length() < t.radius and hero_invuln <= 0.0 and height_y < 0.7:
				hero_hp = maxi(1, hero_hp - 14)
				hero_invuln = 0.8
				shake = 0.34
				pops.append({"pos": hero.position + Vector3(0, 1.8, 0), "text": "-14", "col": Color("ff6b6b"), "life": 0.75})
			t.node.queue_free()
			telegraphs.erase(t)
	for p: Dictionary in projectiles.duplicate():
		p.life -= delta
		p.node.position += p.vel * delta
		if p.node.position.distance_to(hero.position + Vector3(0, 0.9, 0)) < 0.82 and hero_invuln <= 0.0 and height_y < 0.75:
			hero_hp = maxi(1, hero_hp - 12)
			hero_invuln = 0.75
			shake = 0.32
			pops.append({"pos": hero.position + Vector3(0, 1.8, 0), "text": "-12", "col": Color("ff6b6b"), "life": 0.75})
			p.life = 0.0
		if p.life <= 0.0:
			p.node.queue_free()
			projectiles.erase(p)
	for d: Dictionary in pops.duplicate():
		d.life -= delta
		d.pos += Vector3(0, delta * 1.15, 0)
		if d.life <= 0.0:
			pops.erase(d)


func _update_camera(delta: float, snap: bool) -> void:
	var focus: Vector3
	var yaw: float
	var dist: float
	var pitch: float
	if diorama_only:
		focus = Vector3(-1.4, 1.8, -1.6)
		yaw = sin(elapsed * 0.16) * 0.28 + 0.18
		dist = 10.6
		pitch = 0.18
	else:
		focus = hero.position + Vector3(0.0, 1.35 if human_form else 0.75, 0.0)
		yaw = cam_yaw
		dist = cam_dist
		pitch = cam_pitch
	var offset := Vector3(sin(yaw) * cos(pitch), sin(pitch), cos(yaw) * cos(pitch)) * dist
	var target_pos := focus + offset
	if shake > 0.0 and Settings.shake_enabled and not Settings.reduced_motion:
		target_pos += Vector3(sin(elapsed * 95.0) * shake * 0.28, cos(elapsed * 81.0) * shake * 0.18, 0)
	cam.position = target_pos if snap else cam.position.lerp(target_pos, 1.0 - exp(-7.5 * delta))
	cam.look_at(focus, Vector3.UP)


func _interact_nearest() -> void:
	for n: Dictionary in npcs:
		if hero.position.distance_to(n.pos) < 3.0:
			var info: Array = NPC_LINES[n.name]
			active_role = n.name + "  ·  " + info[0]
			active_dialog = info[1]
			dialog_timer = 5.5
			if AudioServer.get_driver_name() != "Dummy":
				AudioService.play_sage_tone()
			return
	for p: Dictionary in portals:
		if hero.position.distance_to(p.pos) < 2.6:
			load_realm(p.dest, p.spawn_x)
			return


func _input(event: InputEvent) -> void:
	if diorama_only:
		return
	if event is InputEventMouseButton:
		if event.button_index == MOUSE_BUTTON_RIGHT:
			orbiting = event.pressed
		elif event.pressed and event.button_index == MOUSE_BUTTON_WHEEL_UP:
			cam_dist = maxf(3.2, cam_dist - 0.7)
		elif event.pressed and event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			cam_dist = minf(16.0, cam_dist + 0.7)
		elif event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
			perform_slash(Color("67e8f9"), 2.8, 16, 0.0)
	elif event is InputEventMouseMotion and orbiting:
		cam_yaw -= event.relative.x * 0.006
		cam_pitch = clampf(cam_pitch + event.relative.y * 0.005, 0.08, 0.85)
	elif event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_ESCAPE: ScreenTransition.transition_to(&"title", 1)
			KEY_1: load_realm("sanctuary", 0.0)
			KEY_2: load_realm("tempest", 0.0)
			KEY_3: load_realm("ember_ring", -4.0)
			KEY_T:
				lighting_mode = (lighting_mode + 1) % 3
				if realm == "tempest":
					_apply_tempest_lighting()
			KEY_F, KEY_ENTER: _interact_nearest()
			KEY_SPACE:
				if height_y <= 0.01:
					vel_y = 7.4
					hero_invuln = maxf(hero_invuln, 0.38)
			KEY_SHIFT:
				if dash_cd <= 0.0 and hero_stamina >= 18.0:
					dash_cd = 0.45
					hero_stamina -= 18.0
					hero_invuln = 0.28
					vel += Vector3(sin(hero_yaw), 0, cos(hero_yaw)) * 13.0
					_burst(hero.position + Vector3(0, 0.7, 0), Color("7cf4ff"))
			KEY_J: perform_slash(Color("67e8f9"), 2.8, 16, 0.0)
			KEY_Q: perform_slash(Color("38bdf8"), 3.6, 24, 18.0)
			KEY_E: perform_slash(Color("a855f7"), 3.8, 30, 26.0)
			KEY_R: perform_slash(Color("fbbf24"), 4.6, 40, 40.0)
			KEY_C: toggle_form()


func _draw_hud() -> void:
	var f := ThemeDB.fallback_font
	# Sleek translucent obsidian status card (top-left).
	hud.draw_rect(Rect2(10, 10, 146, 42), Color("0b0d10cc"))
	hud.draw_rect(Rect2(10, 10, 2, 42), Color("8b5cf6"))
	hud.draw_rect(Rect2(10, 10, 146, 42), Color("30363d"), false, 1.0)
	hud.draw_string(f, Vector2(17, 20), realm.to_upper().replace("_", " "), HORIZONTAL_ALIGNMENT_LEFT, -1, 6, Color("c084fc"))
	hud.draw_string(f, Vector2(17, 30), "Rimuru  ·  " + ("Human Form" if human_form else "Slime Form"), HORIZONTAL_ALIGNMENT_LEFT, -1, 7, Color("f0f6fc"))
	hud.draw_rect(Rect2(17, 34, 130, 3.5), Color("28182a"))
	hud.draw_rect(Rect2(17, 34, 130.0 * hero_hp / 100.0, 3.5), Color("f43f5e"))
	hud.draw_rect(Rect2(17, 39.5, 130, 3), Color("1a1e38"))
	hud.draw_rect(Rect2(17, 39.5, 130.0 * hero_mp / 100.0, 3), Color("8b5cf6"))
	hud.draw_rect(Rect2(17, 44.5, 130, 2), Color("1e2c24"))
	hud.draw_rect(Rect2(17, 44.5, 130.0 * hero_stamina / 100.0, 2), Color("34d399"))

	# Boss bar (top-center-right).
	if is_instance_valid(boss_rig) and not boss_defeated:
		hud.draw_rect(Rect2(168, 10, 214, 24), Color("0b0d10cc"))
		hud.draw_rect(Rect2(168, 10, 214, 24), Color("ff6b35"), false, 1.0)
		hud.draw_string(f, Vector2(176, 20), "IFRIT, LORD OF FLAME  ·  PHASE %d  [WEAK: Q]" % boss_phase, HORIZONTAL_ALIGNMENT_LEFT, -1, 6, Color("ffd166"))
		hud.draw_rect(Rect2(176, 24, 198, 4.5), Color("38161a"))
		hud.draw_rect(Rect2(176, 24, 198.0 * boss_hp / boss_max, 4.5), Color("ff5c26"))

	# 3D floating damage numbers.
	var vp_sz := get_viewport().get_visible_rect().size
	for d: Dictionary in pops:
		if not cam.is_position_behind(d.pos):
			var sp := cam.unproject_position(d.pos)
			var sx := sp.x * (480.0 / maxf(1.0, vp_sz.x))
			var sy := sp.y * (270.0 / maxf(1.0, vp_sz.y))
			hud.draw_string_outline(f, Vector2(sx, sy), d.text, HORIZONTAL_ALIGNMENT_LEFT, -1, 9, 2, Color("0b0d10"))
			hud.draw_string(f, Vector2(sx, sy), d.text, HORIZONTAL_ALIGNMENT_LEFT, -1, 9, d.col)

	# NPC name tags floating gently above characters in Tempest Square.
	for n: Dictionary in npcs:
		var wp: Vector3 = n.pos + Vector3(0, 2.25 if n.name != "Gobta" else 1.8, 0)
		if not cam.is_position_behind(wp) and hero.position.distance_to(n.pos) < 16.0:
			var sp := cam.unproject_position(wp)
			var sx := sp.x * (480.0 / maxf(1.0, vp_sz.x))
			var sy := sp.y * (270.0 / maxf(1.0, vp_sz.y))
			var nw := f.get_string_size(n.name, HORIZONTAL_ALIGNMENT_LEFT, -1, 6).x
			hud.draw_rect(Rect2(sx - nw * 0.5 - 4, sy - 7, nw + 8, 10), Color("0b0d10b0"))
			hud.draw_string(f, Vector2(sx - nw * 0.5, sy), n.name, HORIZONTAL_ALIGNMENT_LEFT, -1, 6, Color("ffd992"))

	# Skill hotbar pills (bottom-right compact).
	var skills := [["J", "Slash", Color("67e8f9")], ["Q", "Water", Color("38bdf8")], ["E", "Bolt", Color("a855f7")], ["R", "Surge", Color("fbbf24")], ["C", "Form", Color("c084fc")]]
	for i in skills.size():
		var bx := 312.0 + i * 32.0
		hud.draw_rect(Rect2(bx, 224, 29, 20), Color("0b0d10cc"))
		hud.draw_rect(Rect2(bx, 224, 29, 20), skills[i][2], false, 0.8)
		hud.draw_string(f, Vector2(bx + 11, 234), skills[i][0], HORIZONTAL_ALIGNMENT_LEFT, -1, 7, skills[i][2])
		hud.draw_string(f, Vector2(bx + 5, 241), skills[i][1], HORIZONTAL_ALIGNMENT_LEFT, -1, 5, Color("dce6f5"))

	# Context prompt.
	var prompt := ""
	for n: Dictionary in npcs:
		if hero.position.distance_to(n.pos) < 3.0:
			prompt = "F  ·  Talk to " + n.name
	if prompt == "":
		for p: Dictionary in portals:
			if hero.position.distance_to(p.pos) < 2.6:
				prompt = "Enter  →  " + p.label
	if prompt != "" and active_dialog == "":
		var pw := ceili(f.get_string_size(prompt, HORIZONTAL_ALIGNMENT_LEFT, -1, 7).x) + 16
		hud.draw_rect(Rect2((480 - pw) / 2, 200, pw, 16), Color("0b0d10e4"))
		hud.draw_rect(Rect2((480 - pw) / 2, 200, pw, 16), Color("8b5cf6"), false, 1.0)
		hud.draw_string(f, Vector2((480 - pw) / 2 + 8, 211), prompt, HORIZONTAL_ALIGNMENT_LEFT, -1, 7, Color("ffd992"))

	# Active NPC anime dialogue box.
	if active_dialog != "":
		hud.draw_rect(Rect2(60, 184, 360, 34), Color("0b0d10ea"))
		hud.draw_rect(Rect2(60, 184, 3, 34), Color("8b5cf6"))
		hud.draw_rect(Rect2(60, 184, 360, 34), Color("30363d"), false, 1.0)
		hud.draw_string(f, Vector2(70, 196), active_role, HORIZONTAL_ALIGNMENT_LEFT, -1, 6, Color("ffd992"))
		hud.draw_string(f, Vector2(70, 209), active_dialog, HORIZONTAL_ALIGNMENT_LEFT, -1, 6, Color("eef6ff"))

	# Compact bottom control bar.
	var tip := "WASD Move  Shift Dash  Space Jump  RMB Orbit  1/2/3 Realms  T Sky  F Talk  Esc Title"
	var w := ceili(f.get_string_size(tip, HORIZONTAL_ALIGNMENT_LEFT, -1, 5).x) + 12
	hud.draw_rect(Rect2(10, 249, w, 13), Color("0b0d10c0"))
	hud.draw_rect(Rect2(10, 249, w, 13), Color("30363d"), false, 0.8)
	hud.draw_string(f, Vector2(16, 258), tip, HORIZONTAL_ALIGNMENT_LEFT, -1, 5, Color("c8d6e8"))

	if msg_text != "":
		hud.draw_rect(Rect2(90, 182, 300, 20), Color("0b0d10ea"))
		hud.draw_rect(Rect2(90, 182, 300, 20), Color("ffd166"), false, 1.0)
		hud.draw_string(f, Vector2(102, 195), msg_text, HORIZONTAL_ALIGNMENT_LEFT, -1, 7, Color("ffd166"))

	if intro_time > 0.0:
		var pair: Array = REALM_TITLES[realm]
		var a := clampf(minf(intro_time * 1.4, (2.8 - intro_time) * 3.0), 0.0, 1.0)
		if banner_tex:
			hud.draw_texture_rect(banner_tex, Rect2(0, 58, 480, 34), false, Color(1, 1, 1, a))
		hud.draw_line(Vector2(100, 58), Vector2(380, 58), Color(0.545, 0.361, 0.965, a * 0.9), 1.0)
		hud.draw_line(Vector2(100, 92), Vector2(380, 92), Color(0.545, 0.361, 0.965, a * 0.9), 1.0)
		var t1: String = pair[0]
		var t2: String = pair[1]
		hud.draw_string(f, Vector2((480.0 - f.get_string_size(t1, HORIZONTAL_ALIGNMENT_LEFT, -1, 11).x) * 0.5, 74), t1, HORIZONTAL_ALIGNMENT_LEFT, -1, 11, Color(1.0, 0.92, 0.72, a))
		hud.draw_string(f, Vector2((480.0 - f.get_string_size(t2, HORIZONTAL_ALIGNMENT_LEFT, -1, 6).x) * 0.5, 86), t2, HORIZONTAL_ALIGNMENT_LEFT, -1, 6, Color(0.75, 0.58, 1.0, a))
