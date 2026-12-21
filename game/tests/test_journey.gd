extends GutTest
var old_state: Dictionary
var old_folder: String
var old_slot: int
var c: Chronicle


func before_each() -> void:
	old_state = GameState.state
	old_folder = SaveService.directory
	old_slot = SaveService.active_slot
	SaveService.directory = "user://road_test/%d"%Time.get_ticks_usec()
	var book := SkillBook.new()
	book.claimed = {"cave_entry_beetle_0":"shell","cave_pool_spider_1":"thread"}
	book.materials = {"shell":1,"thread":1}
	book._learn("body_slam",false)
	book._learn("sticky_thread",false)
	var flags := {"awake":true,"herb":true,"rubble":true,"current":true,"keeper":true,
		"silk":true,"pact":true,"exit":true}
	var cave := ChapterRecord.capture(book,"veldora_chamber",flags,{},75)
	assert_eq(SaveService.checkpoint(1,cave),OK)
	c = Chronicle.new()
	c.start(cave,1)


func after_each() -> void:
	GameState.state = old_state
	SaveService.directory = old_folder
	SaveService.active_slot = old_slot


func _to(stop: String) -> void:
	for i in Road.ORDER.size():
		if c.stop==stop:
			return
		while not c.can_depart():
			if c.current.build(c.current.next_site())!="":
				fail_test(c.stop)
				return
		assert_true(c.advance(0),c.stop)
	fail_test(stop)


func test_every_stop_round_trip_and_free_roam() -> void:
	for id: String in Road.ORDER:
		_to(id)
		assert_eq(c.party.human_ready(),c.history.has("farewell"))
		assert_eq(c.party.eligible(0),c.history.has("pack"))
		assert_eq(c.party.eligible(2),c.history.has("names"))
		assert_false(c.party.eligible(7))
		assert_eq(c.book.can_use("sword_slash"),c.history.has("farewell"))
		if not c.can_depart():
			assert_false(c.advance(0))
		if not c.checkpoint():
			fail_test("Cannot save "+id)
			return
		assert_eq(SaveService.resume_slot(1),OK)
		c = Chronicle.restore(GameState.state,1)
		assert_not_null(c,id)
		assert_eq(c.stop,id)
		assert_eq(int(c.personal().veldora),1)
		assert_eq(DirAccess.copy_absolute(SaveService.path(1),SaveService.directory+"/"+id+".json"),OK)
	assert_eq(c.current.buildings.size(),12)
	assert_eq(c.current.step,7)
	assert_false(c.advance(0))
	for map: String in Road.maps():
		c.visit = map
		assert_true(c.checkpoint(),map)


func test_no_early_grants_or_practice_imports() -> void:
	assert_false(c.party.invite(0))
	assert_false(c.advance(1))
	assert_ne(c.run("event","wolf_named"),"")
	assert_false(c.party.equip(0,1))
	for key in ["form","visit","stop","credits_seen"]:
		var data: Dictionary = JSON.parse_string(JSON.stringify(c.record()))
		data.flags[key] = {"form":"human","visit":"council","stop":"feast","credits_seen":true}[key]
		assert_null(Chronicle.restore(data,1))
	_to("farewell")
	assert_false(c.book.known.has("sword_slash"))
	assert_true(c.book.known.has("fire_bolt"))
	assert_true(c.advance(0))
	assert_eq(c.form,"human")
	var record: Dictionary = JSON.parse_string(JSON.stringify(c.record()))
	record.quests.history.erase("flames")
	assert_null(Chronicle.restore(record,1))
	record = JSON.parse_string(JSON.stringify(c.record()))
	record.equipment.party.recruited.append("geld")
	assert_null(Chronicle.restore(record,1))


func test_route_content_and_objectives_reachable() -> void:
	for id: String in Road.ORDER:
		assert_true(Voices.OPEN.has(id) and Voices.CLOSE.has(id),id)
		var map: String = Road.STOPS[id][1]
		if map=="goblin_village":
			continue
		var trail: Trail = load(Registry.lookup("maps",map).field("scene")).instantiate()
		add_child(trail)
		var targets := [trail.points[">"]]
		for n in 3:
			targets.append(trail.aside_point(n))
		var count: int = Road.TASKS.get(id,[]).size()
		assert_eq(count,Road.CLUES.get(id,[]).size())
		for n in count:
			targets.append(trail.task_point(n,count))
		for point: Vector2 in targets:
			assert_false(trail.grid.get_id_path(Vector2i(trail.points.E/16),Vector2i(point/16)).is_empty(),"%s %s"%[id,point])
		trail.free()
	assert_eq(Road.maps().size(),17)
	assert_eq(Voices.ASIDES.size(),7)


func _press(key: Key) -> InputEventKey:
	var event := InputEventKey.new()
	event.keycode = key
	event.physical_keycode = key
	event.pressed = true
	return event


func _finish(panel: StoryPanel) -> void:
	if not panel.selecting():
		panel.handle(_press(KEY_ESCAPE))
		panel.handle(_press(KEY_ENTER))
	if panel.selecting() and panel.key=="close":
		panel.handle(_press(KEY_DOWN))
		panel.handle(_press(KEY_ENTER))


func _scene() -> Node2D:
	var game := preload("res://journey/journey.tscn").instantiate()
	game.embedded = true
	add_child(game)
	game.set_physics_process(false)
	if game.dialogue.visible:
		_finish(game.dialogue)
	return game


func _strike(battle: Encounter,target: CaveEnemy,power := 90) -> void:
	var swing := Strike.new(1,&"hero",Vector2.RIGHT,Strike.LIGHT[0],power,60,true)
	swing.advance(0.11)
	battle.resolve_hit(target,swing)


func _fight(game: Node2D) -> void:
	var battle: Encounter = game.battle
	for tick in 45:
		if game._clear():
			break
		for enemy in battle.foes.duplicate():
			if enemy.hp<=0:
				continue
			if enemy.mode==CaveEnemy.Mode.TRANSITION:
				enemy.timer = 0.0
				enemy.advance(0.01,game.player.position,game.room,true)
				enemy.advance(0.01,game.player.position,game.room,true)
			_strike(battle,enemy)
			assert_false(battle.won)
		game._next_wave()
	assert_true(game._clear(),game.c.stop)
	for f in battle.foes:
		if f.boss:
			assert_eq(f.phase,3)
			if f.role in ["ifrit","general"]:
				assert_gte(battle.foes.size(),3)


func test_play_campaign_skip_choices_predator_and_credits() -> void:
	assert_true(c.checkpoint())
	for id: String in Road.ORDER:
		assert_eq(SaveService.resume_slot(1),OK)
		var game := _scene()
		assert_eq(game.c.stop,id)
		if id=="freedom":
			assert_true(GameState.state.flags.credits_seen)
			assert_eq(game.c.memories.size(),21)
			game._input(_press(KEY_ENTER))
			assert_eq(game.dialogue.key,"travel")
			game.dialogue.handle(_press(KEY_ENTER))
			assert_eq(GameState.state.map_id,"jura_path")
			game.free()
			return
		if game.host:
			game._input(_press(KEY_ENTER))
			if game.dialogue.key=="build":
				game.dialogue.handle(_press(KEY_ENTER))
		else:
			if id in game.CONTACTS:
				for n in 3:
					game.player.position = game.room.aside_point(n)
					game.interact()
					assert_eq(game.dialogue.key,"memory",id)
					_finish(game.dialogue)
			if id=="trial":
				assert_true(game.battle.foes.is_empty())
			game.player.position = game.room.points[">"]
			if not game._clear() or not game.tasks.is_empty():
				game.interact()
				assert_false(game.dialogue.visible)
			_fight(game)
			for n in game.tasks.size():
				game.player.position = game.room.task_point(n,game.tasks.size())
				game.interact()
				assert_eq(game.dialogue.key,"task",id)
				_finish(game.dialogue)
			_fight(game)
			game._focus()
			game.player.position = game.room.points[">"]
			game.interact()
			if id in ["flames","hunger"]:
				assert_false(game.dialogue.visible)
				game.player.position = game.remains
				game._input(_press(KEY_G))
		assert_eq(game.dialogue.key,"close",id)
		for i in 6:
			if not game.dialogue.visible:
				break
			_finish(game.dialogue)
		assert_true(game.changing,id)
		game.free()
		if not GameState.state.quests.history.has(id):
			fail_test("failed to advance "+id)
			return
		assert_eq(GameState.state.quests.history[id],int(Road.CHOICES.has(id)))


func test_five_defeats_reload_exact_checkpoint() -> void:
	for id in ["pack","flames","ashes","general","hunger"]:
		_to(id)
		assert_true(c.checkpoint())
		var game := _scene()
		var before: Dictionary = GameState.state.duplicate(true)
		game._physics_process(0.016)
		game.battle.hero.hp = 0
		game._input(_press(KEY_ENTER))
		assert_true(game.changing)
		game.free()
		assert_eq(GameState.state,before)
		var retry := _scene()
		assert_eq(retry.battle.hero.hp,100)
		assert_eq(retry.done,0)
		assert_eq(retry.c.stop,id)
		retry.free()


func test_form_mastery_and_save_failure() -> void:
	_to("names")
	c.book.form = "slime"
	c.book.train("water_blade",c.place())
	c.party.invite(1)
	c.party.credit(c.place(),"link")
	assert_true(c.checkpoint())
	assert_eq(SaveService.resume_slot(1),OK)
	c = Chronicle.restore(GameState.state,1)
	assert_eq(c.form,"slime")
	assert_eq(c.book.mastery.water_blade,1)
	assert_eq(c.party.score(1),1)
	assert_true(c.advance(1))
	c.slot = 6
	assert_ne(c.run("build","training"),"")
	assert_false(c.current.buildings.has("training"))
	assert_eq(GameState.state.flags.stop,"names")


func test_wave_counters_and_flame_lanes() -> void:
	_to("flames")
	assert_true(c.checkpoint())
	var game := _scene()
	_fight(game)
	assert_null(game.battle.boss)
	game.done = game.tasks.size()
	game._next_wave()
	var flame: Adversary = game.battle.boss
	assert_eq(flame.web_angles().size(),3)
	var before := flame.hp
	var water := Strike.new(1,&"hero",Vector2.RIGHT,Strike.LIGHT[0],10,60)
	water.skill_id = "water_blade"
	water.advance(.11)
	assert_true(game.battle.resolve_hit(flame,water))
	assert_gt(before-flame.hp,10)
	flame._attack(Vector2.RIGHT)
	assert_gte(flame.strike.timing.x,0.7)
	flame.strike.advance(0.79)
	game._physics_process(0.02)
	assert_eq(game.battle.hazards.size(),3)
	assert_true(game.battle.hazards.all(func(item): return item.bolt))
	game.free()


func test_duel_protection_shield_and_hunger() -> void:
	_to("ashes")
	assert_true(c.checkpoint())
	var game := _scene()
	game.done = 2
	game._next_wave()
	var leader: Adversary = game.battle.boss
	leader.phase = 3
	leader.hp = 4
	_strike(game.battle,leader)
	assert_eq(leader.hp,1)
	_strike(game.battle,game.battle.foes[0],300)
	_strike(game.battle,leader)
	assert_eq(leader.hp,0)
	game.free()
	_to("general")
	assert_true(c.checkpoint())
	game = _scene()
	leader = game.battle.boss
	_strike(game.battle,leader,10)
	assert_gt(leader.shield,3.0)
	game.free()
	_to("hunger")
	assert_true(c.checkpoint())
	game = _scene()
	leader = game.battle.boss
	leader.aggro = true
	leader.hp -= 50
	var before := leader.hp
	leader.pulse = 0
	leader.advance(.01,game.player.position,game.room,true)
	assert_eq(leader.hp,before)
	game.player.position = leader.position+Vector2(36,0)
	leader.pulse = 0
	leader.advance(.01,game.player.position,game.room,true)
	assert_eq(leader.hp,before+10)
	assert_lt(game.battle.hero.hp,100)
	game.free()


func test_pause_diary_and_quick_item_rollback() -> void:
	_to("march")
	assert_true(c.checkpoint())
	var game := _scene()
	game.battle.hero.hp = 35
	game._input(_press(KEY_I))
	assert_eq(game.dialogue.key,"diary")
	assert_gte(game.dialogue.lines.size(),6)
	var time: float = game.c.elapsed
	game._physics_process(1.0)
	assert_eq(game.c.elapsed,time)
	_finish(game.dialogue)
	game._input(_press(KEY_B))
	assert_gt(game.battle.hero.hp,35)
	assert_eq(game.c.current.bag.salve,1)
	assert_eq(GameState.state.inventory.salve,2)
	game.free()

func test_village_shrine_and_chief_checkpoint() -> void:
	_to("pack")
	c.rpg.chief = "pack"
	assert_true(c.checkpoint())
	var game := _scene()
	assert_eq(game.chief,"")
	assert_null(game.battle.boss)
	game.free()
	assert_true(c.advance(0))
	assert_true(c.checkpoint())
	game = _scene()
	game._open_shrine()
	assert_true(game.shrine.visible)
	game.shrine.choose("Rest and save")
	assert_true("goblin_village" in GameState.state.rpg.shrines_discovered)
	game.shrine._select(7)
	game.shrine.choose("iron_shield")
	assert_eq(game.c.current.bag.get("iron_shield"),1)
	assert_eq(game.c.current.coins,game.c.rpg.coins)
	game.shrine.close()
	assert_true(game.host.is_physics_processing())
	game.free()
