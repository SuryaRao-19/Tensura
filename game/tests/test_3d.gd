extends GutTest


func test_3d_shaders_and_blender_glb_models_load() -> void:
	for path: String in [
		"res://shaders/toon_cel.gdshader",
		"res://shaders/slime_3d.gdshader",
		"res://shaders/ink_outline.gdshader",
		"res://shaders/anime_sky.gdshader",
		"res://shaders/anime_grass.gdshader",
		"res://shaders/lava_flow.gdshader",
	]:
		var s := load(path) as Shader
		assert_not_null(s, path)
	var models := [
		"cedar_tree", "anime_tree", "rune_arch", "crystal_cluster", "brazier",
		"tempest_gate", "tempest_house", "tempest_shrine_hall", "lantern_post",
		"stone_bridge", "mountain_ridge", "magma_pillar", "bush_flower", "boulder",
		"rimuru_human_3d", "rimuru_slime_3d", "ifrit_3d", "direwolf_3d",
		"shuna_3d", "benimaru_3d", "gobta_3d"
	]
	for name: String in models:
		var path := "res://assets/models3d/%s.glb" % name
		assert_true(ResourceLoader.exists(path), path)
		var scene := load(path) as PackedScene
		assert_not_null(scene, path)


func test_rigged_characters_have_skeletal_animations() -> void:
	var expected := {
		"rimuru_human_3d": ["Idle", "Run", "Jump", "Attack1", "Attack2", "Cast"],
		"rimuru_slime_3d": ["Idle"],
		"direwolf_3d": ["Idle", "Run"],
		"shuna_3d": ["Idle", "Wave"],
		"benimaru_3d": ["Idle", "Wave"],
		"gobta_3d": ["Idle", "Wave"],
		"ifrit_3d": ["Idle", "Cast"],
	}
	for name: String in expected:
		var packed := load("res://assets/models3d/%s.glb" % name) as PackedScene
		var inst := packed.instantiate()
		add_child_autofree(inst)
		var ap := inst.find_child("AnimationPlayer", true, false) as AnimationPlayer
		assert_not_null(ap, name + " missing AnimationPlayer")
		for clip: String in expected[name]:
			assert_true(ap.has_animation(clip), name + " missing clip " + clip)


func test_world3d_realms_forms_npcs_and_boss_weakness() -> void:
	var w := preload("res://rpg3d/world3d.tscn").instantiate()
	add_child_autofree(w)
	assert_eq(w.realm, "sanctuary")
	assert_false(w.human_form)
	w.toggle_form()
	assert_true(w.human_form)
	w.load_realm("tempest")
	assert_eq(w.realm, "tempest")
	assert_true(w.ranga_rig.visible)
	assert_eq(w.npcs.size(), 3)
	w.hero.position = w.npcs[0].pos + Vector3(0.0, 0.0, 1.0)
	w._interact_nearest()
	assert_ne(w.active_dialog, "")
	w.load_realm("ember_ring")
	assert_eq(w.realm, "ember_ring")
	assert_not_null(w.boss_rig)
	var before_hp: int = w.boss_hp
	w.hero.position = w.boss_rig.position + Vector3(-1.5, 0, 0)
	w.perform_slash(Color("38bdf8"), 3.4, 24, 0.0)
	assert_eq(w.boss_hp, before_hp - 48)
	await get_tree().process_frame
