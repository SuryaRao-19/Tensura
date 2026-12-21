extends GutTest


func test_3d_shaders_and_blender_glb_models_load() -> void:
	for path: String in [
		"res://shaders/toon_cel.gdshader",
		"res://shaders/slime_3d.gdshader",
		"res://shaders/ink_outline.gdshader"
	]:
		var s := load(path) as Shader
		assert_not_null(s, path)
	var models := ["cedar_tree", "rune_arch", "crystal_cluster", "brazier",
		"tempest_gate", "boulder", "rimuru_human_3d", "ifrit_3d", "direwolf_3d"]
	for name: String in models:
		var path := "res://assets/models3d/%s.glb" % name
		assert_true(ResourceLoader.exists(path), path)
		var scene := load(path) as PackedScene
		assert_not_null(scene, path)


func test_world3d_realms_forms_and_boss_weakness() -> void:
	var w := preload("res://rpg3d/world3d.tscn").instantiate()
	add_child_autofree(w)
	assert_eq(w.realm, "sanctuary")
	assert_false(w.human_form)
	w.toggle_form()
	assert_true(w.human_form)
	w.load_realm("tempest")
	assert_eq(w.realm, "tempest")
	assert_true(w.ranga_rig.visible)
	w.load_realm("ember_ring")
	assert_eq(w.realm, "ember_ring")
	assert_not_null(w.boss_rig)
	var before_hp: int = w.boss_hp
	w.hero.position = w.boss_rig.position + Vector3(-1.5, 0, 0)
	w.perform_slash(Color("38bdf8"), 3.4, 24, 0.0)
	assert_eq(w.boss_hp, before_hp - 48)
	await get_tree().process_frame
