extends Node3D
## Option B: Full Cel-Shaded 3D Action RPG powered by Blender 5.3 .glb assets,
## custom 3-band toon GLSL shader, inverted-hull ink outlines, wobbling 3D slime shader,
## 3rd-person orbitable camera, and 3 connected playable 3D realms.

@export var diorama_only := false

const REALMS := ["sanctuary", "tempest", "ember_ring"]
const MODEL_PATHS := {
	"cedar_tree": "res://assets/models3d/cedar_tree.glb",
	"rune_arch": "res://assets/models3d/rune_arch.glb",
	"crystal_cluster": "res://assets/models3d/crystal_cluster.glb",
	"brazier": "res://assets/models3d/brazier.glb",
	"tempest_gate": "res://assets/models3d/tempest_gate.glb",
	"boulder": "res://assets/models3d/boulder.glb",
	"rimuru_human": "res://assets/models3d/rimuru_human_3d.glb",
	"ifrit": "res://assets/models3d/ifrit_3d.glb",
	"direwolf": "res://assets/models3d/direwolf_3d.glb",
}
const REALM_TITLES := {
	"sanctuary": ["STORM DRAGON SANCTUARY", "FULL 3D  ·  CEL-SHADED EDITION"],
	"tempest": ["TEMPEST SQUARE", "FULL 3D  ·  FOREST AT DUSK"],
	"ember_ring": ["THE EMBER RING", "3D BOSS  ·  IFRIT, LORD OF FLAME"]
}

var _toon_shader: Shader
var _outline_shader: Shader
var _slime_shader: Shader
var _model_cache: Dictionary = {}

var realm := "sanctuary"
var cam := Camera3D.new()
var env_node := WorldEnvironment.new()
var sun := DirectionalLight3D.new()
var stage_root := Node3D.new()
var hero := Node3D.new()
var slime_rig := Node3D.new()
var human_rig: Node3D
var ranga_rig: Node3D
var boss_rig: Node3D
var magic_ring: MeshInstance3D
var portals: Array[Dictionary] = []
var slashes: Array[Dictionary] = []
var projectiles: Array[Dictionary] = []
var pops: Array[Dictionary] = []
var lanterns: Array[OmniLight3D] = []
var burst := CPUParticles3D.new()
var hud_layer := CanvasLayer.new()
var hud := Control.new()
var banner_tex: GradientTexture2D

var human_form := false
var cam_yaw := 0.0
var cam_pitch := 0.42
var cam_dist := 9.2
var orbiting := false
var elapsed := 0.0
var vel := Vector3.ZERO
var height_y := 0.0
var vel_y := 0.0
var hero_yaw := 0.0
var swing_time := 0.0
var hitstop := 0.0
var shake := 0.0
var combo := 0
var hero_hp := 100
var hero_mp := 100.0
var hero_invuln := 0.0
var boss_hp := 0
var boss_max := 240
var boss_phase := 1
var boss_timer := 1.8
var boss_defeated := false
var intro_time := 3.2
var msg_text := ""


func _ready() -> void:
	_toon_shader = preload("res://shaders/toon_cel.gdshader")
	_outline_shader = preload("res://shaders/ink_outline.gdshader")
	_slime_shader = preload("res://shaders/slime_3d.gdshader")
	_build_rig()
	load_realm("sanctuary")
	if not diorama_only:
		_build_hud()


func _spawn_model(key: String, parent: Node3D, add_outline := true, outline_thick := 0.022) -> Node3D:
	if not _model_cache.has(key):
		_model_cache[key] = load(MODEL_PATHS[key])
	var packed: PackedScene = _model_cache[key]
	var inst := packed.instantiate() as Node3D
	parent.add_child(inst)
	_apply_cel(inst, add_outline, outline_thick)
	return inst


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
				if base is StandardMaterial3D:
					var std := base as StandardMaterial3D
					col = std.albedo_color
					if std.emission_enabled:
						em = std.emission
						em_str = clampf(std.emission_energy_multiplier * 0.55, 0.0, 1.35)
				cel.set_shader_parameter("albedo_color", col)
				cel.set_shader_parameter("emission_color", em)
				cel.set_shader_parameter("emission_strength", em_str)
				if add_outline and em_str < 0.8:
					cel.next_pass = outline_mat
				mi.set_surface_override_material(s, cel)
	for child in node.get_children():
		_apply_cel(child, add_outline, outline_thick)


func _build_rig() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = 1.0
	env.glow_enabled = true
	env.glow_intensity = 0.42
	env.glow_strength = 0.85
	env.glow_bloom = 0.06
	env.glow_hdr_threshold = 1.15
	env.glow_blend_mode = Environment.GLOW_BLEND_MODE_ADDITIVE
	env.fog_enabled = true
	env.fog_mode = Environment.FOG_MODE_EXPONENTIAL
	env.fog_density = 0.028
	env_node.environment = env
	add_child(env_node)

	sun.rotation_degrees = Vector3(-48, -34, 0)
	sun.shadow_enabled = true
	add_child(sun)

	cam.fov = 44.0
	cam.near = 0.1
	cam.far = 110.0
	add_child(cam)
	cam.make_current()

	add_child(stage_root)

	# Build glossy translucent 3D Rimuru Slime (custom wobble GLSL shader + inner eyes!).
	add_child(hero)
	hero.add_child(slime_rig)
	var body := MeshInstance3D.new()
	var sm := SphereMesh.new()
	sm.radius = 0.56
	sm.height = 0.90
	body.mesh = sm
	body.scale = Vector3(1.12, 0.82, 1.12)
	body.position = Vector3(0, 0.42, 0)
	var slime_mat := ShaderMaterial.new()
	slime_mat.shader = _slime_shader
	body.material_override = slime_mat
	slime_rig.add_child(body)
	var eye_mat := StandardMaterial3D.new()
	eye_mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	eye_mat.albedo_color = Color("07152e")
	for sgn: float in [-1.0, 1.0]:
		var eye := MeshInstance3D.new()
		var em := SphereMesh.new()
		em.radius = 0.06
		em.height = 0.12
		eye.mesh = em
		eye.scale = Vector3(1.0, 1.45, 0.4)
		eye.position = Vector3(sgn * 0.16, 0.48, 0.56)
		eye.material_override = eye_mat
		slime_rig.add_child(eye)

	# Build Blender 3D Human Rimuru.
	human_rig = _spawn_model("rimuru_human", hero, true, 0.014)
	human_rig.visible = false

	# Soft hero aura light.
	var hlight := OmniLight3D.new()
	hlight.light_color = Color("67e8f9")
	hlight.light_energy = 0.45
	hlight.omni_range = 4.2
	hlight.position = Vector3(0, 0.9, 0.3)
	hero.add_child(hlight)

	# 3D Ranga companion (Tempest Square).
	ranga_rig = _spawn_model("direwolf", self, true, 0.018)
	ranga_rig.visible = false

	# Additive burst particles.
	burst.one_shot = true
	burst.emitting = false
	burst.amount = 28
	burst.lifetime = 0.5
	burst.explosiveness = 0.95
	burst.direction = Vector3(0, 1, 0)
	burst.spread = 115.0
	burst.initial_velocity_min = 2.2
	burst.initial_velocity_max = 4.8
	burst.gravity = Vector3(0, -5.5, 0)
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
	portals.clear()
	lanterns.clear()
	pops.clear()
	magic_ring = null
	boss_rig = null
	msg_text = ""


func _add_floor(size: Vector3, tint: Color) -> void:
	var floor_mesh := MeshInstance3D.new()
	var bm := BoxMesh.new()
	bm.size = size
	floor_mesh.mesh = bm
	floor_mesh.position = Vector3(0, -size.y * 0.5, 0)
	var mat := StandardMaterial3D.new()
	var tex := Hd2dTextures.stone_floor()
	mat.albedo_color = tint
	mat.albedo_texture = tex.albedo
	mat.normal_enabled = true
	mat.normal_texture = tex.normal
	mat.roughness = 0.72
	mat.uv1_scale = Vector3(size.x * 0.5, size.z * 0.5, 1.0)
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
	floor_mesh.material_override = mat
	stage_root.add_child(floor_mesh)


func _add_water(deep: Color, shallow: Color, glow: Color, spd := 1.25) -> void:
	var water := MeshInstance3D.new()
	var pm := PlaneMesh.new()
	pm.size = Vector2(44.0, 32.0)
	pm.subdivide_width = 48
	pm.subdivide_depth = 36
	water.mesh = pm
	water.position = Vector3(0, -0.56, -1.0)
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
	q.size = Vector2(2.2, 2.2)
	ring.mesh = q
	ring.position = pos + Vector3(0, 1.1, 0)
	var rm := ShaderMaterial.new()
	rm.shader = preload("res://shaders/magic_ring.gdshader")
	rm.set_shader_parameter("core_color", col)
	rm.set_shader_parameter("rim_color", Color.WHITE)
	rm.set_shader_parameter("speed", 3.0)
	ring.material_override = rm
	stage_root.add_child(ring)
	var pl := OmniLight3D.new()
	pl.position = pos + Vector3(0, 1.2, 0.3)
	pl.light_color = col
	pl.light_energy = 2.4
	pl.omni_range = 4.6
	stage_root.add_child(pl)
	portals.append({"pos": pos, "dest": dest, "spawn_x": spawn_x, "label": label, "node": ring})


func load_realm(target: String, spawn_x := 0.0) -> void:
	if target not in REALMS:
		return
	realm = target
	_clear_stage()
	intro_time = 3.2
	hero.position = Vector3(spawn_x, 0.0, 0.6)
	ranga_rig.visible = (target == "tempest" and not diorama_only)
	ranga_rig.position = hero.position + Vector3(-1.5, 0.0, 0.6)
	var env := env_node.environment

	if target == "sanctuary":
		env.background_color = Color("070a16")
		env.ambient_light_color = Color("3a4a7a")
		env.fog_light_color = Color("101936")
		env.fog_density = 0.032
		sun.light_color = Color("9ec5ff")
		sun.light_energy = 0.95
		_add_floor(Vector3(14.0, 1.1, 9.6), Color("c4d0ed"))
		_add_water(Color(0.03, 0.14, 0.28, 0.9), Color(0.11, 0.56, 0.72, 0.8), Color(0.55, 0.95, 1.0, 1.0))
		# Carved Blender rune arch framing the sanctuary.
		var arch := _spawn_model("rune_arch", stage_root, true, 0.025)
		arch.position = Vector3(0, 0, -3.6)
		arch.scale = Vector3.ONE * 1.15
		# Rotating arcane magic circle.
		magic_ring = MeshInstance3D.new()
		var mq := QuadMesh.new()
		mq.size = Vector2(4.4, 4.4)
		magic_ring.mesh = mq
		magic_ring.rotation_degrees = Vector3(-90, 0, 0)
		magic_ring.position = Vector3(0, 0.04, 0.2)
		var mm := ShaderMaterial.new()
		mm.shader = preload("res://shaders/magic_ring.gdshader")
		magic_ring.material_override = mm
		stage_root.add_child(magic_ring)
		# Faceted Blender crystal clusters & boulders & braziers.
		for spec: Array in [
			[Vector3(-4.2, 0, -3.2), 1.05, 0.4],
			[Vector3(4.2, 0, -3.1), 1.10, -0.6],
			[Vector3(-5.8, 0, 0.5), 0.90, 1.1],
			[Vector3(5.8, 0, 0.4), 0.90, -1.2],
		]:
			var cr := _spawn_model("crystal_cluster", stage_root, true, 0.018)
			cr.position = spec[0]
			cr.scale = Vector3.ONE * float(spec[1])
			cr.rotation.y = float(spec[2])
			var cl := OmniLight3D.new()
			cl.position = spec[0] + Vector3(0, 1.4, 0.4)
			cl.light_color = Color("9f7aea")
			cl.light_energy = 2.1
			cl.omni_range = 6.5
			stage_root.add_child(cl)
		for bpos: Vector3 in [Vector3(-3.6, 0, 2.5), Vector3(3.6, 0, 2.5)]:
			var br := _spawn_model("brazier", stage_root, true, 0.018)
			br.position = bpos
			var bl := OmniLight3D.new()
			bl.position = bpos + Vector3(0, 1.65, 0)
			bl.light_color = Color("ffad5c")
			bl.light_energy = 3.0
			bl.omni_range = 8.0
			bl.shadow_enabled = true
			stage_root.add_child(bl)
			lanterns.append(bl)
		for rpos: Vector3 in [Vector3(-5.6, -0.2, -3.5), Vector3(5.7, -0.2, -3.4)]:
			var rock := _spawn_model("boulder", stage_root, false)
			rock.position = rpos
			rock.scale = Vector3.ONE * 1.3
		if not diorama_only:
			_add_portal(Vector3(5.6, 0, 0.4), "tempest", -4.4, "Tempest Square", Color("a78bfa"))
			AudioService.play_theme("cave")
	elif target == "tempest":
		env.background_color = Color("2d1e3e")
		env.ambient_light_color = Color("8c6678")
		env.fog_light_color = Color("422848")
		env.fog_density = 0.020
		sun.light_color = Color("ffc285")
		sun.light_energy = 1.1
		_add_floor(Vector3(16.0, 1.1, 10.6), Color("8cb084"))
		_add_water(Color(0.08, 0.16, 0.34, 0.9), Color(0.28, 0.44, 0.65, 0.8), Color(1.0, 0.78, 0.56, 1.0), 0.95)
		var gate := _spawn_model("tempest_gate", stage_root, true, 0.02)
		gate.position = Vector3(0, 0, -2.8)
		gate.scale = Vector3.ONE * 1.05
		for x_pos: float in [-6.0, -3.8, -1.8, 1.9, 4.0, 6.2]:
			var tree := _spawn_model("cedar_tree", stage_root, true, 0.02)
			tree.position = Vector3(x_pos, 0, -4.0 - absf(sin(x_pos)) * 0.9)
			tree.scale = Vector3.ONE * (0.95 + fposmod(absf(x_pos), 0.35))
			tree.rotation.y = x_pos * 0.7
		for rpos: Vector3 in [Vector3(-5.0, -0.1, 3.2), Vector3(5.2, -0.1, 3.0)]:
			var rock := _spawn_model("boulder", stage_root, true, 0.015)
			rock.position = rpos
		for bpos: Vector3 in [Vector3(-2.6, 0, -1.6), Vector3(2.6, 0, -1.6)]:
			var br := _spawn_model("brazier", stage_root, true, 0.018)
			br.position = bpos
			var bl := OmniLight3D.new()
			bl.position = bpos + Vector3(0, 1.65, 0)
			bl.light_color = Color("ffd166")
			bl.light_energy = 2.8
			bl.omni_range = 8.5
			bl.shadow_enabled = true
			stage_root.add_child(bl)
			lanterns.append(bl)
		_add_portal(Vector3(-6.0, 0, 0.4), "sanctuary", 4.2, "Sanctuary", Color("38e8ff"))
		_add_portal(Vector3(6.0, 0, 0.4), "ember_ring", -4.2, "Ember Ring (3D Boss)", Color("ff6b35"))
		AudioService.play_theme("village")
	else:
		env.background_color = Color("1c070c")
		env.ambient_light_color = Color("6b2220")
		env.fog_light_color = Color("361015")
		env.fog_density = 0.028
		sun.light_color = Color("ff8040")
		sun.light_energy = 0.95
		var ring := MeshInstance3D.new()
		var cm := CylinderMesh.new()
		cm.top_radius = 6.8
		cm.bottom_radius = 7.2
		cm.height = 1.2
		cm.radial_segments = 24
		ring.mesh = cm
		ring.position = Vector3(0, -0.6, 0)
		var rmat := StandardMaterial3D.new()
		rmat.albedo_color = Color("5e3a42")
		rmat.roughness = 0.85
		ring.material_override = rmat
		stage_root.add_child(ring)
		_add_water(Color(0.28, 0.04, 0.02, 0.96), Color(0.88, 0.24, 0.06, 0.92), Color(1.0, 0.68, 0.18, 1.0), 1.6)
		for bpos: Vector3 in [Vector3(-4.2, 0, -2.8), Vector3(4.2, 0, -2.8), Vector3(-4.2, 0, 2.8), Vector3(4.2, 0, 2.8)]:
			var br := _spawn_model("brazier", stage_root, true, 0.02)
			br.position = bpos
			var bl := OmniLight3D.new()
			bl.position = bpos + Vector3(0, 1.7, 0)
			bl.light_color = Color("ff6c2c")
			bl.light_energy = 3.6
			bl.omni_range = 9.0
			bl.shadow_enabled = true
			stage_root.add_child(bl)
			lanterns.append(bl)
		boss_rig = _spawn_model("ifrit", stage_root, true, 0.022)
		boss_rig.position = Vector3(2.0, -0.1, -0.9)
		boss_rig.scale = Vector3.ONE * 0.88
		boss_hp = boss_max
		boss_phase = 1
		boss_timer = 1.8
		boss_defeated = false
		_add_portal(Vector3(-5.5, 0, 0.4), "tempest", 4.2, "Tempest Square", Color("ffd166"))
		AudioService.play_theme("boss")
	_update_camera(0.0, true)


func _build_hud() -> void:
	var g := Gradient.new()
	g.colors = PackedColorArray([Color(0.043, 0.051, 0.063, 0.0), Color(0.043, 0.051, 0.063, 0.85), Color(0.043, 0.051, 0.063, 0.0)])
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
	_burst(hero.position + Vector3(0, 0.8, 0), Color("c084fc") if human_form else Color("38e8ff"))
	if AudioServer.get_driver_name() != "Dummy":
		AudioService.play_sage_tone()


func _burst(pos: Vector3, col: Color) -> void:
	burst.global_position = pos
	var bm: StandardMaterial3D = burst.material_override
	bm.albedo_color = col
	burst.restart()
	burst.emitting = true


func perform_slash(tint := Color("67e8f9"), radius := 2.6, dmg := 16, mp_cost := 0.0) -> void:
	if mp_cost > hero_mp:
		return
	hero_mp -= mp_cost
	combo = (combo + 1) % 3
	swing_time = 0.28
	var s := MeshInstance3D.new()
	var q := QuadMesh.new()
	q.size = Vector2(radius * 1.45, radius * 1.45)
	s.mesh = q
	var mat := ShaderMaterial.new()
	mat.shader = preload("res://shaders/slash_arc.gdshader")
	mat.set_shader_parameter("tint_color", tint)
	mat.set_shader_parameter("progress", 0.08)
	s.material_override = mat
	s.position = hero.position + Vector3(sin(hero_yaw) * 0.7, 0.85, cos(hero_yaw) * 0.7)
	s.rotation = Vector3(-1.02, hero_yaw, combo * 0.7 - 0.35)
	add_child(s)
	slashes.append({"node": s, "life": 0.30, "max_life": 0.30})
	_burst(s.position, tint)
	shake = 0.20
	if AudioServer.get_driver_name() != "Dummy":
		AudioService.play_ui_confirm()
	if is_instance_valid(boss_rig) and not boss_defeated:
		if Vector2(boss_rig.position.x - hero.position.x, boss_rig.position.z - hero.position.z).length() <= radius + 1.5:
			var final_dmg := dmg * 2 if tint == Color("38bdf8") else dmg
			boss_hp = maxi(0, boss_hp - final_dmg)
			hitstop = 0.045
			shake = 0.34
			pops.append({"pos": boss_rig.position + Vector3(0, 2.9, 0), "text": ("WEAK! " if final_dmg > dmg else "") + str(final_dmg), "col": Color("ffe082") if final_dmg > dmg else tint, "life": 0.8})
			_burst(boss_rig.position + Vector3(0, 1.5, 0), tint)
			if boss_hp <= boss_max / 2 and boss_phase == 1:
				boss_phase = 2
				pops.append({"pos": boss_rig.position + Vector3(0, 3.6, 0), "text": "PHASE 2!", "col": Color("ff7840"), "life": 1.1})
			if boss_hp == 0:
				boss_defeated = true
				boss_rig.visible = false
				msg_text = "Ifrit subdued in 3D! Return west to Tempest Square."


func _process(delta: float) -> void:
	elapsed += delta
	intro_time = maxf(0.0, intro_time - delta)
	if is_instance_valid(magic_ring):
		magic_ring.rotation.z += delta * 0.45
	for p: Dictionary in portals:
		p.node.rotation.z += delta * 1.1
	for i in lanterns.size():
		lanterns[i].light_energy = 1.65 + sin(elapsed * 5.2 + i * 1.8) * 0.22
	if diorama_only:
		slime_rig.scale = Vector3(1.0 + sin(elapsed * 3.0) * 0.05, 1.0 - sin(elapsed * 3.0) * 0.05, 1.0)
		_update_camera(delta, false)
		return
	if hitstop > 0.0:
		hitstop -= delta
		return
	shake = maxf(0.0, shake - delta * 2.5)
	swing_time = maxf(0.0, swing_time - delta)
	hero_invuln = maxf(0.0, hero_invuln - delta)
	hero_mp = minf(100.0, hero_mp + delta * 9.5)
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
	var sprinting := Input.is_key_pressed(KEY_SHIFT)
	if raw.length_squared() > 0.01:
		raw = raw.normalized()
		var fwd := Vector3(-sin(cam_yaw), 0, -cos(cam_yaw))
		var right := Vector3(cos(cam_yaw), 0, -sin(cam_yaw))
		var world_dir := (right * raw.x - fwd * raw.y).normalized()
		hero_yaw = lerp_angle(hero_yaw, atan2(world_dir.x, world_dir.z), 1.0 - exp(-12.0 * delta))
		vel = vel.lerp(world_dir * (7.2 if sprinting else 4.6), 1.0 - exp(-12.0 * delta))
	else:
		vel = vel.lerp(Vector3.ZERO, 1.0 - exp(-14.0 * delta))

	hero.position += vel * delta
	hero.position.x = clampf(hero.position.x, -6.2, 6.2)
	hero.position.z = clampf(hero.position.z, -3.4, 3.4)
	if height_y > 0.0 or vel_y > 0.0:
		vel_y -= 18.0 * delta
		height_y += vel_y * delta
		if height_y <= 0.0:
			height_y = 0.0
			vel_y = 0.0
			_burst(hero.position + Vector3(0, 0.1, 0), Color("8b5cf6"))
	hero.position.y = height_y
	hero.rotation.y = hero_yaw
	var spd := vel.length()
	var bob := absf(sin(elapsed * 12.0)) * 0.12 * clampf(spd / 4.5, 0.0, 1.0)
	if human_form:
		human_rig.position.y = bob
		human_rig.rotation.x = 0.12 if swing_time > 0.0 else 0.0
		var sw := human_rig.find_child("Sword", true, false) as Node3D
		if sw:
			sw.rotation.y = (0.28 - swing_time) * 5.2 if swing_time > 0.0 else 0.0
	else:
		var sq := 1.0 + bob * 0.9
		slime_rig.scale = Vector3(1.0 / sq, sq, 1.0 / sq)


func _step_ranga(delta: float) -> void:
	if not ranga_rig.visible:
		return
	var target := hero.position + Vector3(-1.5 * cos(hero_yaw), 0, -1.5 * sin(hero_yaw))
	if ranga_rig.position.distance_to(target) > 0.4:
		var dir := (target - ranga_rig.position)
		ranga_rig.position = ranga_rig.position.lerp(target, 1.0 - exp(-5.0 * delta))
		ranga_rig.rotation.y = lerp_angle(ranga_rig.rotation.y, atan2(dir.x, dir.z), 1.0 - exp(-8.0 * delta))
		ranga_rig.position.y = absf(sin(elapsed * 14.0)) * 0.18


func _step_boss(delta: float) -> void:
	if not is_instance_valid(boss_rig) or boss_defeated:
		return
	boss_rig.position.y = 0.25 + sin(elapsed * 2.2) * 0.22
	var to_hero := hero.position - boss_rig.position
	boss_rig.rotation.y = atan2(to_hero.x, to_hero.z) + PI
	boss_timer -= delta
	if boss_timer <= 0.0:
		boss_timer = 1.45 if boss_phase == 2 else 2.2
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
			orb.position = boss_rig.position + Vector3(0, 1.1, 0)
			stage_root.add_child(orb)
			projectiles.append({"node": orb, "vel": dir.rotated(Vector3.UP, ang) * (5.6 if boss_phase == 2 else 4.2), "life": 2.4})


func _step_fx(delta: float) -> void:
	for s: Dictionary in slashes.duplicate():
		s.life -= delta
		var prog := clampf(1.0 - s.life / s.max_life, 0.0, 1.0)
		var mat: ShaderMaterial = s.node.material_override
		mat.set_shader_parameter("progress", prog)
		if s.life <= 0.0:
			s.node.queue_free()
			slashes.erase(s)
	for p: Dictionary in projectiles.duplicate():
		p.life -= delta
		p.node.position += p.vel * delta
		if p.node.position.distance_to(hero.position + Vector3(0, 0.7, 0)) < 0.75 and hero_invuln <= 0.0 and height_y < 0.75:
			hero_hp = maxi(1, hero_hp - 12)
			hero_invuln = 0.75
			shake = 0.32
			pops.append({"pos": hero.position + Vector3(0, 1.5, 0), "text": "-12", "col": Color("ff6b6b"), "life": 0.75})
			p.life = 0.0
		if p.life <= 0.0:
			p.node.queue_free()
			projectiles.erase(p)
	for d: Dictionary in pops.duplicate():
		d.life -= delta
		d.pos += Vector3(0, delta * 1.1, 0)
		if d.life <= 0.0:
			pops.erase(d)


func _update_camera(delta: float, snap: bool) -> void:
	var focus := Vector3(0.0, 1.0, -0.4) if diorama_only else hero.position + Vector3(0.0, 1.0, 0.0)
	var yaw := (sin(elapsed * 0.22) * 0.42 - 0.16) if diorama_only else cam_yaw
	var dist := 9.8 if diorama_only else (cam_dist + 1.4)
	var pitch := 0.36 if diorama_only else cam_pitch
	var offset := Vector3(sin(yaw) * cos(pitch), sin(pitch), cos(yaw) * cos(pitch)) * dist
	var target_pos := focus + offset
	if diorama_only:
		target_pos.x -= 1.5
		focus.x -= 1.3
	if shake > 0.0 and Settings.shake_enabled and not Settings.reduced_motion:
		target_pos += Vector3(sin(elapsed * 95.0) * shake * 0.32, cos(elapsed * 81.0) * shake * 0.20, 0)
	cam.position = target_pos if snap else cam.position.lerp(target_pos, 1.0 - exp(-7.0 * delta))
	cam.look_at(focus, Vector3.UP)


func _input(event: InputEvent) -> void:
	if diorama_only:
		return
	if event is InputEventMouseButton:
		if event.button_index == MOUSE_BUTTON_RIGHT:
			orbiting = event.pressed
		elif event.pressed and event.button_index == MOUSE_BUTTON_WHEEL_UP:
			cam_dist = maxf(4.8, cam_dist - 0.8)
		elif event.pressed and event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			cam_dist = minf(15.0, cam_dist + 0.8)
		elif event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
			perform_slash(Color("67e8f9"), 2.6, 16, 0.0)
	elif event is InputEventMouseMotion and orbiting:
		cam_yaw -= event.relative.x * 0.006
		cam_pitch = clampf(cam_pitch + event.relative.y * 0.005, 0.15, 0.95)
	elif event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_ESCAPE: ScreenTransition.transition_to(&"title", 1)
			KEY_ENTER:
				for p: Dictionary in portals:
					if hero.position.distance_to(p.pos) < 2.1:
						load_realm(p.dest, p.spawn_x)
						return
			KEY_SPACE:
				if height_y <= 0.01:
					vel_y = 7.0
					hero_invuln = maxf(hero_invuln, 0.38)
			KEY_J: perform_slash(Color("67e8f9"), 2.6, 16, 0.0)
			KEY_Q: perform_slash(Color("38bdf8"), 3.4, 24, 18.0)
			KEY_E: perform_slash(Color("a855f7"), 3.6, 30, 26.0)
			KEY_R: perform_slash(Color("fbbf24"), 4.4, 38, 40.0)
			KEY_C: toggle_form()


func _draw_hud() -> void:
	var f := ThemeDB.fallback_font
	hud.draw_rect(Rect2(10, 10, 156, 42), Color("0b0d10e4"))
	hud.draw_rect(Rect2(10, 10, 2, 42), Color("8b5cf6"))
	hud.draw_rect(Rect2(10, 10, 156, 42), Color("30363d"), false, 1.0)
	hud.draw_string(f, Vector2(18, 22), "3D · " + realm.to_upper().replace("_", " "), HORIZONTAL_ALIGNMENT_LEFT, -1, 7, Color("c084fc"))
	hud.draw_string(f, Vector2(18, 33), "Rimuru · " + ("3D Human" if human_form else "3D Slime"), HORIZONTAL_ALIGNMENT_LEFT, -1, 8, Color("eef6ff"))
	hud.draw_rect(Rect2(18, 37, 138, 4), Color("2a1a2e"))
	hud.draw_rect(Rect2(18, 37, 138.0 * hero_hp / 100.0, 4), Color("f43f5e"))
	hud.draw_rect(Rect2(18, 43, 138, 3), Color("1a1e38"))
	hud.draw_rect(Rect2(18, 43, 138.0 * hero_mp / 100.0, 3), Color("8b5cf6"))

	if is_instance_valid(boss_rig) and not boss_defeated:
		hud.draw_rect(Rect2(174, 10, 210, 26), Color("0b0d10e4"))
		hud.draw_rect(Rect2(174, 10, 210, 26), Color("ff6b35"), false, 1.0)
		hud.draw_string(f, Vector2(182, 21), "IFRIT 3D · PHASE %d" % boss_phase, HORIZONTAL_ALIGNMENT_LEFT, -1, 7, Color("ffd166"))
		hud.draw_rect(Rect2(182, 26, 194, 5), Color("38161a"))
		hud.draw_rect(Rect2(182, 26, 194.0 * boss_hp / boss_max, 5), Color("ff5c26"))

	for d: Dictionary in pops:
		if not cam.is_position_behind(d.pos):
			var sp := cam.unproject_position(d.pos)
			var vp_sz := get_viewport().get_visible_rect().size
			var sx := sp.x * (480.0 / maxf(1.0, vp_sz.x))
			var sy := sp.y * (270.0 / maxf(1.0, vp_sz.y))
			hud.draw_string_outline(f, Vector2(sx, sy), d.text, HORIZONTAL_ALIGNMENT_LEFT, -1, 10, 3, Color("0b0d10"))
			hud.draw_string(f, Vector2(sx, sy), d.text, HORIZONTAL_ALIGNMENT_LEFT, -1, 10, d.col)

	var prompt := ""
	for p: Dictionary in portals:
		if hero.position.distance_to(p.pos) < 2.1:
			prompt = "Enter  →  " + p.label
	if prompt != "":
		var pw := ceili(f.get_string_size(prompt, HORIZONTAL_ALIGNMENT_LEFT, -1, 8).x) + 18
		hud.draw_rect(Rect2((480 - pw) / 2, 218, pw, 18), Color("0b0d10e8"))
		hud.draw_rect(Rect2((480 - pw) / 2, 218, pw, 18), Color("8b5cf6"), false, 1.0)
		hud.draw_string(f, Vector2((480 - pw) / 2 + 9, 230), prompt, HORIZONTAL_ALIGNMENT_LEFT, -1, 8, Color("ffd992"))

	var tip := "WASD Move  Shift Dash  Space Jump  RMB Orbit  Wheel Zoom  J/Q/E/R Combat  C 3D Form  Enter Portal  Esc Title"
	var w := ceili(f.get_string_size(tip, HORIZONTAL_ALIGNMENT_LEFT, -1, 6).x) + 14
	hud.draw_rect(Rect2((480 - w) / 2, 248, w, 15), Color("0b0d10d8"))
	hud.draw_rect(Rect2((480 - w) / 2, 248, w, 15), Color("30363d"), false, 1.0)
	hud.draw_string(f, Vector2((480 - w) / 2 + 7, 258), tip, HORIZONTAL_ALIGNMENT_LEFT, -1, 6, Color("d7e5f5"))

	if msg_text != "":
		hud.draw_rect(Rect2(100, 192, 280, 22), Color("0b0d10ee"))
		hud.draw_rect(Rect2(100, 192, 280, 22), Color("ffd166"), false, 1.0)
		hud.draw_string(f, Vector2(114, 206), msg_text, HORIZONTAL_ALIGNMENT_LEFT, -1, 8, Color("ffd166"))

	if intro_time > 0.0:
		var pair: Array = REALM_TITLES[realm]
		var a := clampf(minf(intro_time * 1.4, (3.2 - intro_time) * 3.0), 0.0, 1.0)
		if banner_tex:
			hud.draw_texture_rect(banner_tex, Rect2(0, 56, 480, 38), false, Color(1, 1, 1, a))
		hud.draw_line(Vector2(90, 56), Vector2(390, 56), Color(0.545, 0.361, 0.965, a * 0.9), 1.0)
		hud.draw_line(Vector2(90, 94), Vector2(390, 94), Color(0.545, 0.361, 0.965, a * 0.9), 1.0)
		var t1: String = pair[0]
		var t2: String = pair[1]
		hud.draw_string(f, Vector2((480.0 - f.get_string_size(t1, HORIZONTAL_ALIGNMENT_LEFT, -1, 12).x) * 0.5, 74), t1, HORIZONTAL_ALIGNMENT_LEFT, -1, 12, Color(1.0, 0.92, 0.72, a))
		hud.draw_string(f, Vector2((480.0 - f.get_string_size(t2, HORIZONTAL_ALIGNMENT_LEFT, -1, 7).x) * 0.5, 87), t2, HORIZONTAL_ALIGNMENT_LEFT, -1, 7, Color(0.75, 0.58, 1.0, a))
