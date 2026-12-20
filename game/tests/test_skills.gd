extends GutTest

const DT := 1.0/60
var book: SkillBook


func before_each() -> void:
	book = SkillBook.new()


func _world(trial := false) -> Node2D:
	var scene := preload("res://world/exploration.tscn").instantiate()
	scene.trial = trial
	add_child_autofree(scene)
	scene.set_physics_process(false)
	book = scene.book
	return scene


func _enemy(kind := "beetle", id := "cave_entry_beetle_0") -> CaveEnemy:
	var enemy := CaveEnemy.new(kind,StringName(id),Vector2.ZERO,1)
	add_child_autofree(enemy)
	return enemy


func _press(scene: Node2D, key: Key) -> void:
	var event := InputEventKey.new()
	event.physical_keycode = key
	event.keycode = key
	event.pressed = true
	scene._input(event)


func test_absorb_checks_health_then_commits_a_single_reward() -> void:
	var foe := _enemy()
	foe.hp = 12
	assert_false(book.eligible(foe))
	foe.hp = 11
	watch_signals(EventBus)
	assert_string_contains(book.absorb(foe),"Body Slam")
	assert_eq(foe.hp,0)
	assert_true(foe.absorbed)
	assert_eq(book.active[1],"body_slam")
	assert_false(book.eligible(foe))
	var respawn := _enemy()
	respawn.hp = 0
	assert_eq(book.absorb(respawn),"No eligible target")
	assert_eq(book.materials,{"shell":1})
	assert_eq(book.points,4)
	assert_signal_emit_count(EventBus,"skill_unlocked",1)
	assert_signal_emit_count(EventBus,"enemy_defeated",1)


func test_full_inventory_and_stack_leave_target_intact() -> void:
	var foe := _enemy()
	foe.hp = 3
	for i in 40:
		book.materials[str(i)] = 1
	assert_eq(book.absorb(foe),"Inventory full")
	book.materials = {"shell":99}
	assert_eq(book.absorb(foe),"Inventory full")
	assert_eq(foe.hp,3)
	assert_true(book.claimed.is_empty())
	assert_eq(book.known,["water_blade"])


func test_predator_rejects_prologue_cutscene_human_boss_and_trial() -> void:
	var foe := _enemy()
	foe.hp = 0
	book.chapter = "prologue"
	assert_false(book.eligible(foe))
	book.chapter = "c1"
	book.locked_scene = true
	assert_false(book.eligible(foe))
	book.locked_scene = false
	book.form = "human"
	assert_false(book.eligible(foe))
	book.form = "slime"
	var boss := _enemy("serpent","pit")
	boss.hp = 1
	assert_false(book.eligible(boss))
	assert_false(SkillBook.new(true).eligible(foe))


func test_predator_requires_input_range_and_sight() -> void:
	var scene := _world()
	var runner: SkillRunner = scene.battle.skills
	var foe: CaveEnemy = scene.battle.foes[0]
	foe.hp = 0
	assert_null(runner.prey())
	scene.player.position = Vector2(305,240)
	foe.position = Vector2(345,240)
	assert_null(runner.prey())
	scene.player.position = Vector2(305,272)
	foe.position = Vector2(345,272)
	assert_eq(runner.prey(),foe)
	assert_true(book.claimed.is_empty())
	var original := GameState.state.duplicate(true)
	_press(scene,KEY_G)
	assert_true(foe.absorbed)
	assert_eq(GameState.state,original)


func test_sage_pauses_damage_and_cooldowns_and_restores_input() -> void:
	var scene := _world()
	var battle: Encounter = scene.battle
	battle.command(&"light",Vector2.RIGHT)
	book.cooldowns.water_blade = 0.6
	_press(scene,KEY_T)
	assert_true(scene.sage.visible)
	assert_null(battle.hero.pending)
	var clock := battle.foes[0].clock
	_press(scene,KEY_J)
	scene._physics_process(0.5)
	assert_eq(book.cooldowns.water_blade,0.6)
	assert_eq(battle.foes[0].clock,clock)
	assert_null(battle.hero.pending)
	var scan := Sage.scan(battle.foes[0],book)
	assert_string_contains(scan[0],"Amber beetle")
	assert_string_contains(scan[2],"Body Slam")
	assert_string_contains(Sage.objective(battle,{}),"gold")
	_press(scene,KEY_T)
	scene._physics_process(0.5)
	assert_false(scene.sage.visible)
	assert_almost_eq(book.cooldowns.water_blade,0.1,0.001)


func test_synthesis_confirmation_rollback_and_replay() -> void:
	var id := "tempest_cutter"
	assert_false(book.preview(id).is_empty())
	book = SkillBook.new(true)
	var original := book.materials.duplicate()
	assert_eq(book.synthesize(id,false),"Confirm synthesis")
	assert_eq(book.materials,original)
	book.materials.wind = 0
	assert_eq(book.synthesize(id,true),"Missing wind")
	assert_eq(book.materials.water,1)
	book.materials.wind = 2
	assert_eq(book.synthesize(id,true,func(_id): return false),"Could not record recipe")
	assert_eq(book.materials,original)
	assert_false(id in book.known)
	assert_string_contains(book.synthesize(id,true),"Learned")
	assert_eq(book.synthesize(id,true),"Already learned")
	assert_eq(book.materials.wind,1)
	assert_eq(book.materials.water,0)


func test_research_record_validates_and_restores_without_duplicate_events() -> void:
	var saves := preload("res://services/save_service.gd").new()
	add_child_autofree(saves)
	saves.directory = "user://m04_tests/%s_%s" % [Time.get_ticks_usec(),saves.get_instance_id()]
	book = SkillBook.new(true)
	watch_signals(EventBus)
	for id: String in SkillBook.RECIPES:
		assert_string_contains(book.synthesize(id,true,saves.record_recipe),"Learned")
	assert_false(saves.record_recipe("venom_web"))
	var restored := SkillBook.new(true)
	restored.restore_recipes(saves.read_research().recipes)
	assert_eq(restored.materials,book.materials)
	assert_eq(restored.known,book.known)
	assert_signal_emit_count(EventBus,"skill_unlocked",5)
	var file: String = saves.directory.path_join("training.json")
	assert_eq(saves.read_research(file+".bak").recipes.size(),4)
	for bad in ['{"version":2,"recipes":[]}', '{"version":1,"recipes":["unknown"]}', '{']:
		var out := FileAccess.open(file,FileAccess.WRITE)
		out.store_string(bad)
		out.close()
		assert_false(saves.record_recipe("tempest_cutter"))
		assert_eq(FileAccess.get_file_as_string(file),bad)


func test_six_branches_enforce_five_ordered_ranks_and_refund() -> void:
	for branch in SkillBook.BRANCHES.size():
		book = SkillBook.new(true)
		assert_false(book.invest(branch,1))
		for rank in 5:
			assert_true(book.invest(branch,rank))
			assert_false(book.invest(branch,rank))
		assert_eq(book.spent(),9)
		assert_eq(book.bonus(branch),5)
		assert_false(book.invest(branch,5))
		assert_false(book.respec(false))
		assert_true(book.respec(true))
		assert_eq(book.points,15)
		assert_true(book.passives.is_empty())
		assert_eq(book.spent(),0)


func test_passive_capacity_and_invalid_preset() -> void:
	book = SkillBook.new(true)
	assert_eq(book.capacity(),2)
	for i in 3:
		assert_true(book.invest(i,0))
	assert_false(book.toggle(2))
	assert_true(book.invest(0,1))
	assert_true(book.invest(0,2))
	assert_eq(book.capacity(),3)
	assert_true(book.toggle(2))
	assert_true(book.invest(0,3))
	assert_true(book.invest(0,4))
	assert_eq(book.capacity(),4)
	assert_true(book.preset(0,true))
	book.respec(true)
	assert_false(book.preset(0,false))
	assert_eq(book.capacity(),2)
	assert_true(book.passives.is_empty())


func test_loadout_swap_presets_and_timers_survive_room_change() -> void:
	var scene := _world()
	var foe: CaveEnemy = scene.battle.foes[0]
	foe.hp = 0
	book.absorb(foe)
	book.cooldowns.water_blade = 0.75
	assert_true(book.preset(1,true))
	assert_true(book.equip(1,"water_blade"))
	assert_eq(book.active,["body_slam","water_blade","",""])
	assert_false(book.equip(2,"fire_bolt"))
	assert_false(book.equip(4,"water_blade"))
	assert_true(book.preset(1,false))
	scene._enter("cave_pool")
	await get_tree().physics_frame
	assert_eq(scene.battle.skills.book,book)
	assert_eq(book.active[0],"water_blade")
	assert_eq(book.cooldowns.water_blade,0.75)
	assert_eq(book.claimed.size(),1)


func test_form_timeline_and_real_clearance_preserve_stats() -> void:
	var scene := _world()
	var runner: SkillRunner = scene.battle.skills
	var hero := runner.battle.hero
	await get_tree().physics_frame
	book.known.append("sword_slash")
	assert_false(book.can_use("sword_slash"))
	assert_false(book.change_form("wolf",true,hero))
	assert_false(book.change_form("winged",true,hero))
	assert_false(book.change_form("human",true,hero))
	book.chapter = "c4"
	book.shizu_complete = true
	book.locked_scene = true
	assert_false(book.change_form("human",true,hero))
	book.locked_scene = false
	hero.hp = 37
	hero.cooldown = 0.4
	book.cooldowns.water_blade = 0.6
	scene.player.position = Vector2(184,144)
	assert_eq(runner.switch_form(),"More space required")
	assert_eq(book.form,"slime")
	scene.player.position = Vector2(140,272)
	assert_eq(runner.switch_form(),"Human")
	assert_true(book.can_use("sword_slash"))
	assert_eq(scene.player.collider.shape.radius,10.0)
	assert_eq(runner.switch_form(),"Slime")
	assert_eq(hero.hp,37)
	assert_eq(hero.cooldown,0.4)
	assert_eq(book.cooldowns.water_blade,0.6)


func test_mastery_cap_and_level_scaling() -> void:
	assert_eq(SkillBook.stats(1),Vector2i(100,40))
	assert_eq(SkillBook.stats(22),Vector2i(252,97))
	for i in 20:
		book.train("water_blade","cave_entry")
	assert_eq(book.mastery.water_blade,3)
	for i in 30:
		book.train("water_blade",str(i))
	assert_eq(book.mastery.water_blade,12)


func test_misses_and_low_mana_give_no_mastery() -> void:
	var scene := _world()
	var runner: SkillRunner = scene.battle.skills
	assert_eq(runner.cast(0,Vector2.LEFT),"Water Blade")
	assert_eq(book.mp,36.0)
	assert_true(book.mastery.is_empty())
	runner.tick(0.2)
	assert_eq(runner.cast(0,Vector2.RIGHT),"Recharging")
	book.mp = 0
	book.tick(2.0,true)
	assert_eq(book.mp,0.0)
	assert_eq(runner.cast(0,Vector2.RIGHT),"Low MP")
	assert_false(book.cooldowns.has("water_blade"))
	book.tick(1.0,false)
	assert_eq(book.mp,1.0)


func test_all_fifteen_practice_effects_and_cooldowns() -> void:
	var scene := _world(true)
	var runner: SkillRunner = scene.battle.skills
	book.restore_recipes(SkillBook.RECIPES.keys())
	assert_eq(book.known.size(),15)
	await get_tree().physics_frame
	for id: String in book.known.duplicate():
		book.charge_sources.clear()
		var boss := runner.battle.boss
		boss.hp = boss.maximum
		boss.aggro = true
		runner.battle.hero.hp = 50
		scene.player.position = boss.position-Vector2(39,0)
		book.mp = 40
		runner.recovery = 0
		assert_true(book.equip(0,id))
		assert_eq(runner.cast(0,Vector2.RIGHT),SkillBook.title(id))
		assert_true(book.cooldowns.has(id),id)
		assert_between(book.mp,28.0,36.0)
		assert_eq(book.mastery.get(id,0),1,id)
		if id in SkillRunner.GUARDS:
			assert_true(runner.barrier > 0 or runner.battle.hero.hp > 50)
		else:
			assert_lt(boss.hp,boss.maximum,id)


func test_element_combo_and_barrier_cap() -> void:
	var scene := _world(true)
	var runner: SkillRunner = scene.battle.skills
	var boss := runner.battle.boss
	scene.player.position = boss.position-Vector2(80,0)
	runner.cast(0,Vector2.RIGHT)
	assert_gt(boss.soaked,0.0)
	runner.tick(0.2)
	book.equip(1,"lightning_arc")
	var before := boss.hp
	runner.cast(1,Vector2.RIGHT)
	assert_eq(before-boss.hp,Strike.damage(25,0,1,8,1,1.6))
	assert_eq(boss.soaked,0.0)
	runner.tick(0.2)
	book.equip(2,"barrier")
	runner.cast(2,Vector2.RIGHT)
	assert_eq(runner.mitigate(10),0)
	assert_eq(runner.mitigate(15),6)
	assert_eq(runner.barrier,0)


func test_trial_finisher_requires_three_unique_hits_and_spends_charge() -> void:
	assert_false(book.charge("water_blade"))
	assert_false(book.can_use("tempest_burst"))
	var scene := _world(true)
	var runner: SkillRunner = scene.battle.skills
	var boss := runner.battle.boss
	scene.player.position = boss.position - Vector2(32,0)
	for i in 3:
		var result := runner.cast(i,Vector2.RIGHT)
		if i == 2:
			assert_string_contains(result,"Tempest Burst ready")
		else:
			assert_eq(result,SkillBook.title(book.active[i]))
		runner.tick(0.2)
		assert_eq(book.charge_sources.size(),i+1)
		assert_false(book.charge(book.active[i]))
	assert_true(book.equip(3,"tempest_burst"))
	var before := boss.hp
	assert_eq(runner.cast(3,Vector2.RIGHT),"Tempest Burst")
	assert_lt(boss.hp,before)
	assert_true(book.charge_sources.is_empty())
	runner.tick(0.2)
	assert_eq(runner.cast(3,Vector2.RIGHT),"Land three different skills")


func test_skill_balance_is_validated_without_partial_replacement() -> void:
	var source: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(Registry.CATALOG))
	for value in [-1,13,"bad",null]:
		source.skills[0].mp = value
		assert_string_contains(Registry.load_catalog(source),"Invalid skill")
		assert_eq(Registry.lookup("skills","water_blade").field("mp"),4.0)


func test_mapped_buttons_preserve_sage_navigation() -> void:
	var scene := _world()
	var event := InputEventJoypadButton.new()
	event.pressed = true
	event.button_index = JOY_BUTTON_LEFT_STICK
	scene._input(event)
	assert_true(scene.sage.visible)
	event.button_index = JOY_BUTTON_DPAD_RIGHT
	scene._input(event)
	assert_eq(scene.sage.tab,1)
	event.button_index = JOY_BUTTON_A
	scene._input(event)
	assert_eq(scene.sage.slot,0)
	event.button_index = JOY_BUTTON_B
	scene._input(event)
	assert_eq(scene.sage.slot,-1)
	scene._input(event)
	assert_false(scene.sage.visible)


func test_passive_effects_and_no_repeated_venom_stacking() -> void:
	var scene := _world(true)
	var runner: SkillRunner = scene.battle.skills
	var boss := runner.battle.boss
	scene.player.position = boss.position-Vector2(32,0)
	book.invest(4,0)
	assert_eq(runner.mitigate(20),19)
	book.mp = 26
	book.invest(3,0)
	book.tick(1,false)
	assert_almost_eq(book.mp,27.2,0.0001)
	book.equip(0,"poison_breath")
	runner.cast(0,Vector2.RIGHT)
	assert_eq(boss.venom_hits,3)
	var hp := boss.hp
	for i in 120:
		runner.tick(DT)
	assert_eq(boss.venom_hits,0)
	assert_eq(hp-boss.hp,12)
