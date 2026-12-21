extends GutTest

const DT := 1.0/60
var hero: HeroCombat


func before_each() -> void:
	hero = HeroCombat.new()


func _action(id: StringName) -> ActionCommand:
	return ActionCommand.new(&"player", id, Vector2.RIGHT, 1)


func _active(power := 12) -> Strike:
	var strike := Strike.new(1, &"hero", Vector2.RIGHT, Strike.LIGHT[0], power, 37)
	strike.advance(0.1)
	return strike


func _pool(foe: CaveEnemy) -> Dictionary:
	# A redraw can occur before the asynchronous room transfer clears hazards.
	return {"source": foe, "pos": foe.position, "v": Vector2.ZERO, "life": 2.3, "amount": 7}


func _scene(trial := true) -> Node2D:
	var scene := preload("res://world/exploration.tscn").instantiate()
	scene.trial = trial
	add_child_autofree(scene)
	scene.set_physics_process(false)
	return scene


func test_direction_and_one_claim_per_target() -> void:
	var strike := _active()
	assert_true(strike.overlaps(Vector2(36,0), 6))
	assert_false(strike.overlaps(Vector2(-20,0), 6))
	assert_false(strike.overlaps(Vector2(44,0), 6))
	assert_false(strike.claim(&"friend", &"hero"))
	assert_true(strike.claim(&"a", &"cave"))
	assert_false(strike.claim(&"a", &"cave"))
	assert_true(strike.claim(&"b", &"cave"))
	strike.advance(0.08)
	assert_false(strike.claim(&"c", &"cave"))


func test_three_hit_chain_and_buffer() -> void:
	hero.queue(_action(&"light"))
	hero.step(DT, false)
	for i in 3:
		var frames: Vector3 = Strike.LIGHT[i]
		assert_eq(hero.strike.timing, frames)
		hero.step(frames.x, false)
		assert_eq(hero.strike.phase, Strike.Phase.ACTIVE)
		hero.step(frames.y + frames.z - 0.09, false)
		hero.queue(_action(&"light"))
		hero.step(0.05, false)
		assert_not_null(hero.pending)
		hero.step(0.04, false)
		assert_eq(hero.strike.timing, Strike.LIGHT[(i+1)%3])


func test_expired_buffer_and_recovery_cancel() -> void:
	hero.queue(_action(&"light"))
	hero.step(DT, false)
	hero.queue(_action(&"heavy"))
	hero.step(0.15, false)
	assert_null(hero.pending)
	hero.queue(_action(&"dodge"))
	hero.step(0.02, false)
	assert_eq(hero.dash_left, 0.0)
	hero.step(0.01, false)
	assert_null(hero.strike)
	assert_eq(hero.dash_left, HeroCombat.DODGE)


func test_dodge_boundaries_and_cooldown() -> void:
	hero.queue(_action(&"dodge"))
	hero.step(DT, false)
	hero.step(0.119, false)
	assert_eq(hero.receive(12, Vector2.LEFT), "Perfect dodge")
	hero.step(0.001, false)
	assert_eq(hero.receive(12, Vector2.LEFT), "-12")
	assert_eq(hero.hp, 88)
	hero.step(0.50, false)
	hero.queue(_action(&"dodge"))
	hero.step(0.029, false)
	assert_eq(hero.dash_left, 0.0)
	hero.step(0.001, false)
	assert_eq(hero.dash_left, HeroCombat.DODGE)


func test_30_and_60_physics_dashes_agree() -> void:
	for rate: int in [30,60]:
		hero = HeroCombat.new()
		hero.queue(_action(&"dodge"))
		var dt := 1.0/rate
		var displacement := Vector2.ZERO
		for i in rate:
			hero.step(dt, false)
			displacement += hero.motion(Vector2.ZERO, dt)*dt
		assert_almost_eq(displacement.x, 39.6, 0.001)
		assert_eq(hero.cooldown, 0.0)


func test_heavy_release_parry_counter_block_and_guard_break() -> void:
	hero.step(DT, true)
	assert_eq(hero.receive(12, Vector2.LEFT), "Parry")
	hero.queue(_action(&"heavy"))
	hero.step(DT, false)
	hero.step(0.49, false)
	hero.held = false
	hero.step(0.01, false)
	assert_true(hero.strike.critical)
	assert_eq(hero.strike.power, 38)
	hero.step(0.7, true)
	hero.step(0.12, true)
	assert_eq(hero.receive(20, Vector2.LEFT), "Block")
	assert_eq(hero.hp, 96)
	hero.step(0.5, true)
	assert_eq(hero.receive(20, Vector2.LEFT, true), "Guard break")
	assert_gt(hero.guard_cooldown, 0.0)


func test_damage_and_status_expiry() -> void:
	assert_eq(Strike.damage(10, 0, 1, 100), 5)
	assert_eq(Strike.damage(10, 10, 1, 100, 8, 1.5), 30)
	assert_eq(Strike.damage(4, 0, 0, 0, 0), 1)
	hero.receive(10, Vector2.LEFT, false, "poison")
	assert_eq(hero.receive(10, Vector2.LEFT, false, "poison"), "")
	for i in 120:
		hero.step(DT, false)
	assert_eq(hero.hp, 84)
	assert_eq(hero.poisoned, 0.0)
	hero.receive(8, Vector2.LEFT, false, "web")
	assert_almost_eq(hero.motion(Vector2.RIGHT, DT).length(), hero.push.length(), 0.001)
	hero.step(0.2, false)
	assert_almost_eq(hero.motion(Vector2.RIGHT, DT).length(), 0.55, 0.001)
	hero.step(1.3, false)
	assert_eq(hero.slow, 0.0)


func test_guard_tap_spam_rearm_and_poison_no_parry() -> void:
	for rate: int in [30, 60]:
		var dt := 1.0 / rate
		hero = HeroCombat.new()
		hero.stats = PlayerProgression.compute_stats(PlayerProgression.initial())
		var parries := 0
		for i in rate:
			hero.step(dt, true)
			if hero.receive(4, Vector2.ZERO, false, "poison") == "Parry":
				parries += 1
		assert_eq(parries, 0)
		assert_eq(hero.hp, 96)
		hero.step(dt, false)
		hero.step(dt, true)
		assert_false(hero.perfect())
		hero.step(dt, false)
		hero.step(HeroCombat.PARRY_REARM + dt, false)
		hero.step(dt, true)
		assert_true(hero.perfect())


func test_heavy_commits_stamina_until_release_at_both_rates() -> void:
	for rate: int in [30, 60]:
		var dt := 1.0 / rate
		hero = HeroCombat.new()
		hero.stats = PlayerProgression.compute_stats(PlayerProgression.initial())
		hero.queue(_action(&"heavy"))
		for i in rate * 2:
			hero.step(dt, false)
		assert_eq(hero.charge, HeroCombat.FULL_CHARGE)
		assert_eq(hero.stamina, 82.0)
		hero.held = false
		hero.step(dt, false)
		assert_not_null(hero.strike)
		assert_eq(hero.strike.power, 38)


func test_campaign_right_stick_locks_without_opening_shrine() -> void:
	var scene := preload("res://chapter/campaign.tscn").instantiate()
	add_child_autofree(scene)
	scene.set_physics_process(false)
	scene.player.position = Vector2(280,272)
	var pad := InputEventJoypadButton.new()
	pad.pressed = true
	pad.button_index = JOY_BUTTON_RIGHT_STICK
	scene._input(pad)
	assert_eq(scene.battle.locked, scene.battle.foes[0])
	assert_false(scene.shrine.visible)


func test_stick_and_gamepad_button_focus() -> void:
	assert_eq(BattleInput.stick(Vector2(0.12,0.12)), Vector2.ZERO)
	assert_eq(BattleInput.stick(Vector2(0.5,0.5)), Vector2.ONE.normalized())
	var scene := _scene()
	var button := InputEventJoypadButton.new()
	button.button_index = JOY_BUTTON_B
	button.pressed = true
	scene._input(button)
	assert_eq(scene.hud.selection, -1)
	assert_eq(scene.battle.hero.pending.action_id, &"dodge")
	scene._physics_process(DT)
	scene.hud.selection = 0
	var cooldown: float = scene.battle.hero.cooldown
	scene._physics_process(0.3)
	assert_eq(scene.battle.hero.cooldown, cooldown)
	scene._input(button)
	assert_eq(scene.hud.selection, -1)
	assert_null(scene.battle.hero.pending)


func test_boss_phase_once_clear_hazards_and_victory() -> void:
	var scene := _scene()
	var fight: Encounter = scene.battle
	var boss := fight.boss
	scene.player.position = boss.position - Vector2(28,0)
	var state := GameState.state.duplicate(true)
	for threshold: int in [70,35]:
		fight.hazards.append(_pool(boss))
		boss.hp = int(boss.maximum * threshold / 100) + 1
		fight._resolve(_active())
		assert_eq(boss.phase, 2 if threshold == 70 else 3)
		assert_eq(boss.mode, CaveEnemy.Mode.TRANSITION)
		assert_true(fight.hazards.is_empty())
		assert_eq(boss.hit(_active()), 0)
		boss.advance(1.0, scene.player.position, scene.room, true)
		assert_eq(boss.mode, CaveEnemy.Mode.CHASE)
	fight._resolve(_active(100))
	assert_true(fight.won)
	assert_eq(GameState.state, state)


func test_defeat_reload_anchor_preserves_discoveries() -> void:
	var scene := _scene(false)
	scene.player.position = scene.room.points["*"]
	scene.interact()
	scene.player.position = scene.room.points["+"]
	scene.interact()
	scene.battle.hero.receive(120, Vector2.RIGHT)
	scene.battle.hazards.append(_pool(scene.battle.foes[0]))
	scene._physics_process(DT)
	assert_eq(scene.battle.hero.hp, 0)
	await scene._transfer(scene.anchor, true)
	assert_eq(scene.battle.hero.hp, 100)
	assert_true(scene.battle.hazards.is_empty())
	assert_eq(scene.player.position, scene.room.points["+"])
	assert_eq(scene.found.size(), 1)


func test_spawns_safe_and_water_blocks_swing() -> void:
	var scene := _scene(false)
	for id: String in scene.ROOMS:
		scene._enter(id)
		await get_tree().physics_frame
		for foe: CaveEnemy in scene.battle.foes:
			assert_true(scene.room.walkable(Vector2i(foe.position/16),false), id)
			assert_gt(foe.position.distance_to(scene.player.position), 65.0)
		if id == "cave_entry":
			assert_false(scene.battle.clear_path(Vector2(304,240), Vector2(465,240)))
			assert_true(scene.battle.clear_path(Vector2(304,272), Vector2(465,272)))
		if id == "veldora_chamber":
			assert_true(scene.battle.foes.is_empty())


func test_telegraphs_and_difficulty() -> void:
	var scene := _scene()
	var previous := 0
	for level in 3:
		var foe := CaveEnemy.new("serpent", &"pit", Vector2.ZERO, level)
		add_child_autofree(foe)
		foe._attack(Vector2(100,0))
		assert_gte(foe.strike.timing.x, 0.7)
		assert_gt(foe.strike.power, previous)
		previous = foe.strike.power
		foe._attack(Vector2(10,0))
		assert_gte(foe.strike.timing.x, 0.35)
	assert_eq(scene.battle.boss.phase, 1)


func test_patrol_aggro_web_and_stagger() -> void:
	var scene := _scene(false)
	var spider: CaveEnemy = scene.battle.foes[1]
	spider.advance(DT, scene.player.position, scene.room, false)
	assert_eq(spider.mode, CaveEnemy.Mode.PATROL)
	var target := spider.position + Vector2.RIGHT * 75
	spider.advance(DT, target, scene.room, true)
	assert_eq(spider.mode, CaveEnemy.Mode.ATTACK)
	assert_eq(spider.advance(0.55, target, scene.room, true), "web")
	assert_eq(spider.advance(DT, target, scene.room, true), "")
	var strike := _active()
	strike.heavy = true
	spider.hit(strike)
	assert_eq(spider.mode, CaveEnemy.Mode.STAGGER)
	assert_gt(spider.push.length(), 0.0)


func test_serpent_lunge_has_a_safe_lane_and_leaves_poison() -> void:
	var scene := _scene()
	var battle: Encounter = scene.battle
	var serpent := battle.boss
	scene.player.position = Vector2(215,144)
	serpent._attack(scene.player.position - serpent.position)
	scene.player.position.y += 61
	var idle := ActionCommand.new(&"player", &"walk", Vector2.ZERO, 0)
	for tick in 73:
		await get_tree().physics_frame
		battle.step(idle, DT, false)
	assert_eq(battle.hero.hp, 100)
	assert_eq(battle.hazards.size(), 1)
	scene.player.position = battle.hazards[0].pos
	battle.step(idle, DT, false)
	assert_gt(battle.hero.poisoned, 0.0)


func test_hitstop_is_local_and_lock_clears_on_death() -> void:
	var scene := _scene(false)
	var battle: Encounter = scene.battle
	var beetle := battle.foes[0]
	scene.player.position = beetle.position - Vector2(31,0)
	battle.command(&"target", Vector2.ZERO)
	assert_eq(battle.locked, beetle)
	battle.command(&"light", Vector2.LEFT)
	battle.hero.step(DT, false)
	assert_eq(battle.hero.strike.direction, Vector2.RIGHT)
	battle.hero.step(0.1, false)
	battle._resolve(battle.hero.strike)
	assert_eq(battle.hero.hitstop, 0.04)
	battle.hero.step(0.04, false)
	assert_eq(battle.hero.hitstop, 0.0)
	assert_almost_eq(battle.hero.strike.elapsed, 0.14, 0.0001)
	battle._resolve(_active(100))
	battle.step(_action(&"walk"), DT, false)
	assert_null(battle.locked)


func test_elite_calls_one_hatchling_and_shard_can_only_heal_once() -> void:
	var scene := _scene(false)
	scene._enter("cave_depths")
	await get_tree().physics_frame
	var battle: Encounter = scene.battle
	battle.hero.hp = 50
	scene.player.position = battle.shards[0] - Vector2(12,0)
	battle._resolve(_active())
	battle._resolve(_active())
	assert_eq(battle.hero.hp, 65)
	assert_true(battle.shards.is_empty())
	var spider := battle.foes[1]
	spider.hp = 10
	for tick in 3:
		battle.step(_action(&"walk"), DT, false)
	assert_eq(battle.foes.size(), 3)
	assert_eq(battle.foes.back().kind, "hatchling")


func test_key_remap_rejects_conflicts_and_survives_reload() -> void:
	var prefs := preload("res://services/settings.gd").new()
	prefs.path = "user://m03_test_keys.cfg"
	add_child_autofree(prefs)
	var mapping := Settings.DEFAULT_KEYS.duplicate()
	mapping.light = KEY_D
	assert_eq(prefs.save_keys(mapping), ERR_INVALID_PARAMETER)
	mapping.light = KEY_L
	assert_eq(prefs.save_keys(mapping), ERR_INVALID_PARAMETER)
	mapping.light = KEY_U
	assert_eq(prefs.save_keys(mapping), OK)
	var reloaded := preload("res://services/settings.gd").new()
	reloaded.path = prefs.path
	add_child_autofree(reloaded)
	assert_eq(reloaded.key_label("light"), "U")
	EventBus.volume_changed.emit(Settings.volume)
