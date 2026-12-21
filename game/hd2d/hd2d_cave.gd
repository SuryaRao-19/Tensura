extends Node3D
## True HD-2D Storm Dragon Sanctuary: real 3D lighting, shadows, GLSL water, bloom, fog,
## particles, tilt-shift camera, animated Rimuru billboard, dash afterimages & spell VFX.

@export var diorama_only := false

var cam := Camera3D.new()
var env_node := WorldEnvironment.new()
var hero := Node3D.new()
var hero_sprite := Sprite3D.new()
var hero_light := OmniLight3D.new()
var magic_ring := MeshInstance3D.new()
var lanterns: Array[OmniLight3D] = []
var crystals: Array[MeshInstance3D] = []
var wisps: Array[Dictionary] = []
var slashes: Array[Dictionary] = []
var ghosts: Array[Dictionary] = []

var floor_tex: Dictionary
var wall_tex: Dictionary
var slime_tex: ImageTexture
var human_tex: ImageTexture
var human_form := false
var cam_mode := 0
var elapsed := 0.0
var vel := Vector3.ZERO
var height_y := 0.0
var vel_y := 0.0
var facing_x := 1.0
var dash_cd := 0.0
var ghost_timer := 0.0
var hitstop := 0.0
var shake := 0.0
var combo := 0
var intro_time := 3.6
var hud_layer := CanvasLayer.new()
var hud_ctrl := Control.new()
var burst_particles := CPUParticles3D.new()
var banner_tex: GradientTexture2D


func _ready() -> void:
	floor_tex = Hd2dTextures.stone_floor()
	wall_tex = Hd2dTextures.cliff_wall()
	slime_tex = Hd2dTextures.slime_sprite()
	_load_human_texture()
	_build_environment()
	_build_sanctuary()
	_build_water()
	_build_hero()
	_build_particles()
	if not diorama_only:
		_build_wisps()
		_build_hud()
		AudioService.play_theme("cave")
	_update_camera(0.0, true)


func _load_human_texture() -> void:
	var atlas := StudyCatalog.new()
	var img := atlas.TURNS.get_image()
	var rect: Rect2i = atlas.view(atlas.data.studies[1], 0)
	if img and rect.size.x > 0:
		human_tex = ImageTexture.create_from_image(img.get_region(rect))
	else:
		human_tex = slime_tex


func _build_environment() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_COLOR
	env.background_color = Color("070a14")
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("2a365c")
	env.ambient_light_energy = 0.9
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = 1.15
	env.glow_enabled = true
	env.glow_intensity = 0.95
	env.glow_strength = 1.05
	env.glow_bloom = 0.28
	env.glow_blend_mode = Environment.GLOW_BLEND_MODE_ADDITIVE
	env.fog_enabled = true
	env.fog_light_color = Color("101830")
	env.fog_density = 0.042
	env.fog_sky_affect = 0.5
	env_node.environment = env
	add_child(env_node)

	var moon := DirectionalLight3D.new()
	moon.light_color = Color("86b3ff")
	moon.light_energy = 1.2
	moon.rotation_degrees = Vector3(-52, -32, 0)
	moon.shadow_enabled = true
	add_child(moon)

	cam.fov = 38.0
	cam.near = 0.1
	cam.far = 90.0
	add_child(cam)
	cam.make_current()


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


func _build_sanctuary() -> void:
	# Main elevated flagstone platform.
	var deck := MeshInstance3D.new()
	var deck_mesh := BoxMesh.new()
	deck_mesh.size = Vector3(13.0, 1.2, 8.2)
	deck.mesh = deck_mesh
	deck.position = Vector3(0.0, -0.6, 0.0)
	deck.material_override = _stone_mat(floor_tex, Vector3(6.5, 4.0, 1.0))
	add_child(deck)

	# Central raised circular altar.
	var altar := MeshInstance3D.new()
	var altar_mesh := CylinderMesh.new()
	altar_mesh.top_radius = 2.15
	altar_mesh.bottom_radius = 2.45
	altar_mesh.height = 0.24
	altar.mesh = altar_mesh
	altar.position = Vector3(0.0, 0.12, -0.3)
	altar.material_override = _stone_mat(floor_tex, Vector3(3.0, 3.0, 1.0), Color("c9d3f2"))
	add_child(altar)

	# Glowing rotating arcane rune circle on altar.
	var ring_mesh := QuadMesh.new()
	ring_mesh.size = Vector2(4.1, 4.1)
	magic_ring.mesh = ring_mesh
	magic_ring.rotation_degrees = Vector3(-90, 0, 0)
	magic_ring.position = Vector3(0.0, 0.26, -0.3)
	var ring_mat := ShaderMaterial.new()
	ring_mat.shader = preload("res://shaders/magic_ring.gdshader")
	magic_ring.material_override = ring_mat
	add_child(magic_ring)

	# Dramatic background cliff wall.
	for i in 7:
		var wall := MeshInstance3D.new()
		var box := BoxMesh.new()
		box.size = Vector3(4.6, 7.5 + (i % 2) * 1.8, 2.2)
		wall.mesh = box
		wall.position = Vector3(-13.5 + i * 4.5, 2.4, -7.8 - (i % 2) * 0.9)
		wall.material_override = _stone_mat(wall_tex, Vector3(2.2, 3.5, 1.0))
		add_child(wall)

	# Four carved stone pillars with flickering amber lanterns casting shadows.
	for pos: Vector3 in [Vector3(-4.8, 0, -2.9), Vector3(4.8, 0, -2.9), Vector3(-5.2, 0, 2.4), Vector3(5.2, 0, 2.4)]:
		var pillar := MeshInstance3D.new()
		var pm := BoxMesh.new()
		pm.size = Vector3(0.85, 4.2, 0.85)
		pillar.mesh = pm
		pillar.position = pos + Vector3(0, 2.1, 0)
		pillar.material_override = _stone_mat(wall_tex, Vector3(1.0, 2.2, 1.0), Color("b8c4e0"))
		add_child(pillar)

		var lamp := MeshInstance3D.new()
		var lm := SphereMesh.new()
		lm.radius = 0.20
		lm.height = 0.40
		lamp.mesh = lm
		lamp.position = pos + Vector3(0, 3.1, 0.62)
		var lmat := StandardMaterial3D.new()
		lmat.albedo_color = Color("ffd27a")
		lmat.emission_enabled = true
		lmat.emission = Color("ffab4a")
		lmat.emission_energy_multiplier = 4.5
		lamp.material_override = lmat
		add_child(lamp)

		var light := OmniLight3D.new()
		light.position = lamp.position
		light.light_color = Color("ffbe6e")
		light.light_energy = 2.9
		light.omni_range = 8.5
		light.shadow_enabled = true
		add_child(light)
		lanterns.append(light)

	# Bioluminescent faceted hexagonal crystal spire clusters (jewel tones, crisp bloom).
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
		add_child(group)
		crystals.append(group)

		var clight := OmniLight3D.new()
		clight.position = s[0] + Vector3(0, 1.1, 0.4)
		clight.light_color = col
		clight.light_energy = 2.0
		clight.omni_range = 6.5
		add_child(clight)


func _build_water() -> void:
	var water := MeshInstance3D.new()
	var plane := PlaneMesh.new()
	plane.size = Vector2(36.0, 26.0)
	plane.subdivide_width = 48
	plane.subdivide_depth = 36
	water.mesh = plane
	water.position = Vector3(0.0, -0.58, -1.5)
	var wmat := ShaderMaterial.new()
	wmat.shader = preload("res://shaders/water_hd2d.gdshader")
	water.material_override = wmat
	add_child(water)


func _build_hero() -> void:
	hero.position = Vector3(0.0, 0.26, -0.15)
	add_child(hero)
	hero_sprite.texture = slime_tex
	hero_sprite.pixel_size = 0.040
	hero_sprite.billboard = BaseMaterial3D.BILLBOARD_FIXED_Y
	hero_sprite.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
	hero_sprite.shaded = false
	hero_sprite.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
	hero_sprite.position = Vector3(0.0, 0.56, 0.0)
	hero.add_child(hero_sprite)

	hero_light.light_color = Color("5fe3ff")
	hero_light.light_energy = 1.65
	hero_light.omni_range = 4.5
	hero_light.position = Vector3(0.0, 0.85, 0.4)
	hero.add_child(hero_light)


func _build_particles() -> void:
	var motes := CPUParticles3D.new()
	motes.amount = 64
	motes.lifetime = 5.5
	motes.emission_shape = CPUParticles3D.EMISSION_SHAPE_BOX
	motes.emission_box_extents = Vector3(8.5, 3.0, 5.5)
	motes.position = Vector3(0.0, 2.2, -1.2)
	motes.direction = Vector3(0.15, 1.0, 0.0)
	motes.spread = 35.0
	motes.gravity = Vector3.ZERO
	motes.initial_velocity_min = 0.18
	motes.initial_velocity_max = 0.55
	var quad := QuadMesh.new()
	quad.size = Vector2(0.14, 0.14)
	motes.mesh = quad
	var pmat := StandardMaterial3D.new()
	pmat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	pmat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	pmat.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	pmat.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	pmat.albedo_texture = Hd2dTextures.soft_dot(Color("c9b6ff"))
	pmat.albedo_color = Color(0.85, 0.78, 1.0, 0.75)
	motes.material_override = pmat
	add_child(motes)

	burst_particles.one_shot = true
	burst_particles.emitting = false
	burst_particles.amount = 28
	burst_particles.lifetime = 0.55
	burst_particles.explosiveness = 0.95
	burst_particles.direction = Vector3(0, 1, 0)
	burst_particles.spread = 110.0
	burst_particles.initial_velocity_min = 2.0
	burst_particles.initial_velocity_max = 4.6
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


func _build_wisps() -> void:
	var starts := [Vector3(-3.2, 0.75, 0.4), Vector3(3.1, 0.75, -0.6), Vector3(0.0, 0.75, -2.1)]
	for i in starts.size():
		var w := MeshInstance3D.new()
		var sm := SphereMesh.new()
		sm.radius = 0.28
		sm.height = 0.56
		w.mesh = sm
		var wmat := StandardMaterial3D.new()
		var col := Color("c084fc") if i % 2 == 0 else Color("5eead4")
		wmat.albedo_color = col
		wmat.emission_enabled = true
		wmat.emission = col
		wmat.emission_energy_multiplier = 3.5
		w.material_override = wmat
		w.position = starts[i]
		add_child(w)
		wisps.append({"node": w, "home": starts[i], "hp": 3, "respawn": 0.0, "flash": 0.0, "phase": i * 2.1})


func _build_hud() -> void:
	var bgrad := Gradient.new()
	bgrad.colors = PackedColorArray([Color(0.043, 0.051, 0.063, 0.0), Color(0.043, 0.051, 0.063, 0.82), Color(0.043, 0.051, 0.063, 0.0)])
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
	add_child(hud_layer)


func _process(delta: float) -> void:
	elapsed += delta
	intro_time = maxf(0.0, intro_time - delta)
	magic_ring.rotation.z += delta * 0.42
	for i in lanterns.size():
		lanterns[i].light_energy = 2.8 + sin(elapsed * 5.3 + i * 1.9) * 0.28 + sin(elapsed * 11.7 + i) * 0.1
	for i in crystals.size():
		crystals[i].position.y = 0.10 + sin(elapsed * 1.4 + i * 1.3) * 0.03

	if diorama_only:
		# Subtle breathing idle for title screen diorama.
		var bob := sin(elapsed * 2.6) * 0.06
		hero_sprite.scale = Vector3(1.0 - bob * 0.8, 1.0 + bob, 1.0)
		_update_camera(delta, false)
		return

	if hitstop > 0.0:
		hitstop -= delta
		return

	shake = maxf(0.0, shake - delta * 2.5)
	dash_cd = maxf(0.0, dash_cd - delta)
	_step_hero(delta)
	_step_wisps(delta)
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
	if dir.length_squared() > 0.01:
		dir = dir.normalized()
		if absf(dir.x) > 0.05:
			facing_x = signf(dir.x)
		var spd := 6.6 if sprinting else 4.2
		vel = vel.lerp(dir * spd, 1.0 - exp(-12.0 * delta))
		ghost_timer -= delta
		if sprinting and ghost_timer <= 0.0:
			ghost_timer = 0.075
			_spawn_ghost()
	else:
		vel = vel.lerp(Vector3.ZERO, 1.0 - exp(-14.0 * delta))

	hero.position += vel * delta
	hero.position.x = clampf(hero.position.x, -5.6, 5.6)
	hero.position.z = clampf(hero.position.z, -3.3, 3.3)

	# Gravity / hop bounce.
	if height_y > 0.0 or vel_y > 0.0:
		vel_y -= 18.0 * delta
		height_y += vel_y * delta
		if height_y <= 0.0:
			height_y = 0.0
			vel_y = 0.0
			_burst(hero.position + Vector3(0, 0.1, 0), Color("8b5cf6"))
	var move_mag := clampf(vel.length() / 5.0, 0.0, 1.0)
	var bob := absf(sin(elapsed * 12.0)) * 0.14 * move_mag + sin(elapsed * 2.8) * 0.04
	var on_altar := Vector2(hero.position.x, hero.position.z + 0.3).length() < 2.25
	hero.position.y = (0.26 if on_altar else 0.02) + height_y
	hero_sprite.position.y = (0.78 if human_form else 0.56) + bob
	hero_sprite.scale = Vector3(facing_x * (1.0 - bob * 0.5), 1.0 + bob * 0.85, 1.0)
	hero_sprite.rotation.z = -vel.x * 0.035
	hero_light.light_color = Color("b794f6") if human_form else Color("5fe3ff")


func _step_wisps(delta: float) -> void:
	for w: Dictionary in wisps:
		var node: MeshInstance3D = w.node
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
		node.position.y = base.y + sin(elapsed * 2.6 + w.phase) * 0.22
		node.position.z = base.z + cos(elapsed * 1.1 + w.phase) * 0.55
		node.scale = Vector3.ONE * (1.35 if w.flash > 0.0 else 1.0)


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


func _spawn_ghost() -> void:
	var g := Sprite3D.new()
	g.texture = hero_sprite.texture
	g.pixel_size = hero_sprite.pixel_size
	g.billboard = BaseMaterial3D.BILLBOARD_FIXED_Y
	g.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
	g.modulate = Color("8b5cf6")
	g.global_position = hero_sprite.global_position
	g.scale = hero_sprite.scale
	add_child(g)
	ghosts.append({"node": g, "life": 0.28})


func _burst(pos: Vector3, col: Color) -> void:
	burst_particles.global_position = pos
	var mat: StandardMaterial3D = burst_particles.material_override
	mat.albedo_color = col
	burst_particles.restart()
	burst_particles.emitting = true


func perform_slash(tint := Color("67e8f9"), radius := 2.4) -> void:
	combo = (combo + 1) % 3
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
	shake = 0.22
	if AudioServer.get_driver_name() != "Dummy":
		AudioService.play_ui_confirm()
	for w: Dictionary in wisps:
		if w.hp <= 0:
			continue
		var node: MeshInstance3D = w.node
		if node.position.distance_to(hero.position) <= radius + 0.6:
			w.hp -= 1
			w.flash = 0.14
			hitstop = 0.04
			_burst(node.position, tint)
			if w.hp <= 0:
				w.respawn = 3.2
				shake = 0.35


func toggle_form() -> void:
	human_form = not human_form
	hero_sprite.texture = human_tex if human_form else slime_tex
	hero_sprite.pixel_size = 0.042 if human_form else 0.036
	_burst(hero.position + Vector3(0, 0.6, 0), Color("c084fc") if human_form else Color("38e8ff"))
	if AudioServer.get_driver_name() != "Dummy":
		AudioService.play_sage_tone()


func _input(event: InputEvent) -> void:
	if diorama_only:
		return
	if event is InputEventKey and event.pressed and not event.echo:
		match event.physical_keycode:
			KEY_ESCAPE:
				ScreenTransition.transition_to(&"title", 1)
			KEY_SPACE:
				if height_y <= 0.01:
					vel_y = 6.8
					_spawn_ghost()
			KEY_J:
				perform_slash(Color("67e8f9"))
			KEY_Q:
				perform_slash(Color("38bdf8"), 3.2)
			KEY_E:
				perform_slash(Color("a855f7"), 3.5)
			KEY_R:
				perform_slash(Color("fbbf24"), 4.2)
			KEY_C:
				toggle_form()
			KEY_V:
				cam_mode = (cam_mode + 1) % 3
	elif event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		perform_slash(Color("67e8f9"))


func _update_camera(delta: float, snap: bool) -> void:
	var target_pos: Vector3
	var look_at_pt: Vector3
	if diorama_only:
		target_pos = Vector3(-1.35 + sin(elapsed * 0.22) * 1.9, 4.1 + sin(elapsed * 0.35) * 0.22, 8.9)
		look_at_pt = Vector3(-1.05, 0.72, -0.45)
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
	# Top-left obsidian status card.
	hud_ctrl.draw_rect(Rect2(10, 10, 148, 34), Color("0b0d10dc"))
	hud_ctrl.draw_rect(Rect2(10, 10, 2, 34), Color("8b5cf6"))
	hud_ctrl.draw_rect(Rect2(10, 10, 148, 34), Color("30363d"), false, 1.0)
	hud_ctrl.draw_string(f, Vector2(19, 23), "HD-2D SANCTUARY", HORIZONTAL_ALIGNMENT_LEFT, -1, 7, Color("c084fc"))
	hud_ctrl.draw_string(f, Vector2(19, 36), "Rimuru  ·  " + ("Human" if human_form else "Slime"), HORIZONTAL_ALIGNMENT_LEFT, -1, 9, Color("eef6ff"))

	# Bottom control strip.
	var tip := "WASD Move   Shift Dash   Space Jump   J / Q / E / R Slash & Magic   C Form   V Camera   Esc Title"
	var w := ceili(f.get_string_size(tip, HORIZONTAL_ALIGNMENT_LEFT, -1, 7).x) + 18
	var x := (480 - w) / 2
	hud_ctrl.draw_rect(Rect2(x, 246, w, 16), Color("0b0d10d8"))
	hud_ctrl.draw_rect(Rect2(x, 246, w, 16), Color("30363d"), false, 1.0)
	hud_ctrl.draw_string(f, Vector2(x + 9, 257), tip, HORIZONTAL_ALIGNMENT_LEFT, -1, 7, Color("d7e5f5"))

	# Sweeping JRPG intro banner positioned above the central altar so Rimuru stays unobstructed.
	if intro_time > 0.0:
		var a := clampf(minf(intro_time * 1.4, (3.6 - intro_time) * 3.0), 0.0, 1.0)
		if banner_tex:
			hud_ctrl.draw_texture_rect(banner_tex, Rect2(0, 46, 480, 42), false, Color(1, 1, 1, a))
		hud_ctrl.draw_line(Vector2(76, 46), Vector2(404, 46), Color(0.545, 0.361, 0.965, a * 0.9), 1.0)
		hud_ctrl.draw_line(Vector2(76, 88), Vector2(404, 88), Color(0.545, 0.361, 0.965, a * 0.9), 1.0)
		hud_ctrl.draw_string(f, Vector2(118, 66), "STORM DRAGON SANCTUARY", HORIZONTAL_ALIGNMENT_LEFT, -1, 14, Color(1.0, 0.92, 0.72, a))
		hud_ctrl.draw_string(f, Vector2(188, 80), "HD-2D   SHOWCASE", HORIZONTAL_ALIGNMENT_LEFT, -1, 7, Color(0.75, 0.58, 1.0, a))
