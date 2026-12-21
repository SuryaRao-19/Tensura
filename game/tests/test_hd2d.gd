extends GutTest


func test_shaders_and_textures_compile_cleanly() -> void:
	for path: String in [
		"res://shaders/water_hd2d.gdshader",
		"res://shaders/magic_ring.gdshader",
		"res://shaders/transition.gdshader",
		"res://shaders/slash_arc.gdshader"
	]:
		var shader := load(path) as Shader
		assert_not_null(shader, path)
	var floor_tex := Hd2dTextures.stone_floor()
	assert_not_null(floor_tex.albedo)
	assert_not_null(floor_tex.normal)
	var wall_tex := Hd2dTextures.cliff_wall()
	assert_not_null(wall_tex.albedo)
	assert_not_null(wall_tex.normal)
	var slime := Hd2dTextures.slime_sprite()
	assert_not_null(slime)
	assert_eq(slime.get_width(), 32)
	assert_eq(slime.get_height(), 28)


func test_screen_transition_autoload_safety() -> void:
	assert_false(ScreenTransition.transitioning)
	assert_false(ScreenTransition.rect.visible)
	assert_eq(ScreenTransition.rect.mouse_filter, Control.MOUSE_FILTER_IGNORE)
	assert_eq(ScreenTransition.transition_to(&"nonexistent_route"), ERR_DOES_NOT_EXIST)


func test_hd2d_sanctuary_scene_structure_and_actions() -> void:
	var scene := preload("res://hd2d/hd2d_cave.tscn").instantiate()
	add_child_autofree(scene)
	assert_not_null(scene.cam)
	assert_not_null(scene.env_node.environment)
	assert_eq(scene.env_node.environment.tonemap_mode, Environment.TONE_MAPPER_ACES)
	assert_true(scene.env_node.environment.glow_enabled)
	assert_true(scene.env_node.environment.fog_enabled)
	assert_eq(scene.lanterns.size(), 4)
	assert_eq(scene.crystals.size(), 6)
	assert_eq(scene.wisps.size(), 3)
	assert_false(scene.human_form)
	assert_eq(Hd2dSprite.cast_ids().size(), 7)
	scene.toggle_form()
	assert_true(scene.human_form)
	scene.perform_slash(Color("67e8f9"), 3.0)
	assert_eq(scene.slashes.size(), 1)
	scene.toggle_form()
	assert_false(scene.human_form)
	# Switch through all 3 connected 2.5D realms and verify boss combat.
	scene.load_realm("tempest")
	assert_eq(scene.realm, "tempest")
	assert_eq(scene.npcs.size(), 2)
	assert_true(scene.companion.visible)
	scene.load_realm("ember_ring")
	assert_eq(scene.realm, "ember_ring")
	assert_not_null(scene.boss_node)
	var before_hp: int = scene.boss_hp
	scene.hero.position = scene.boss_node.position + Vector3(-1.5, 0, 0)
	scene.perform_slash(Color("38bdf8"), 3.2, 22, 0.0)
	assert_eq(scene.boss_hp, before_hp - 44)
	await get_tree().process_frame


func test_anime_portraits_load_for_dialogue_cast() -> void:
	for speaker: String in [
		"Rimuru", "Rimuru (Slime)", "Great Sage", "Veldora",
		"Shizu", "Ranga", "Gobta", "Rigurd", "Shuna", "Benimaru",
		"Shion", "Souei", "Ifrit"
	]:
		var tex := AnimePortraits.resolve(speaker)
		assert_not_null(tex, "Missing portrait for " + speaker)
		assert_eq(tex.get_width(), 512, speaker)
		assert_ne(AnimePortraits.role(speaker), "", "Missing role for " + speaker)


func test_layered_audio_synthesis_produces_clean_loops() -> void:
	for id: String in AudioService.THEMES:
		var wav := AudioService.synthesize_loop(AudioService.THEMES[id])
		assert_eq(wav.mix_rate, AudioService.RATE, id)
		assert_eq(wav.loop_mode, AudioStreamWAV.LOOP_FORWARD, id)
		assert_gt(wav.data.size(), 16000, id)
