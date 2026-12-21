extends GutTest


func test_side_catalog_and_gates() -> void:
	assert_eq(Registry.quest_ids().size(),20)
	for id in Registry.quest_ids():
		var q := Registry.lookup("quests",id)
		assert_true(q.field("choices").is_read_only())
		assert_not_null(Registry.lookup("maps",q.field("map")))
		assert_true(Goods.ITEMS.has(q.field("reward")))
		assert_eq(q.field("outcomes").size(),2)


func test_bad_requests_never_replace_registry() -> void:
	var original := Registry.lookup("quests","loom")
	var source: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(Registry.CATALOG))
	for mutation in [{"gate":"appeal"},{"speaker":"geld_successor"},{"choices":["Yes"]},
		{"reward":"unknown"},{"action":"skip"},{"map":"developer_room"},{"id":"bench"}]:
		var broken := source.duplicate(true)
		broken.quests[0].merge(mutation,true)
		assert_ne(Registry.load_catalog(broken),"")
		assert_same(Registry.lookup("quests","loom"),original)


func test_all_requests_both_decisions_and_no_replays() -> void:
	var history := {}
	for stop in Road.ORDER:
		if stop!="freedom":
			history[stop] = 0
	var prior := history.duplicate()
	for answer in 2:
		var requests := Requests.new()
		var bag := {}
		assert_eq(requests.available({}),[])
		for id in requests.available(history):
			var q := Registry.lookup("quests",id)
			assert_ne(requests.apply(id,"claim",history,bag),"")
			assert_eq(requests.apply(id,"accept",history,bag),"")
			assert_ne(requests.apply(id,q.field("action"),history,bag,"wrong","slime",answer),"")
			assert_eq(requests.apply(id,q.field("action"),history,bag,q.field("map"),"slime",answer),"")
			assert_eq(requests.apply(id,"claim",history,bag),"")
			var copy := bag.duplicate()
			assert_ne(requests.apply(id,"claim",history,bag),"")
			assert_eq(bag,copy)
			assert_eq(requests.rows[id].answer,answer)
		assert_eq(requests.rows.size(),20)
		assert_eq(requests.bonds().ranga,2)
		assert_eq(history,prior)


func test_capacity_retries_and_corrupt_receipts() -> void:
	var history := {"names":0}
	var requests := Requests.new()
	var bag := {"crystal":99}
	assert_eq(requests.apply("roots","accept",history,bag),"")
	assert_ne(requests.apply("roots","slip",history,bag,"secret_grove","human",1),"")
	assert_eq(requests.active_at("secret_grove"),["roots"])
	assert_eq(requests.apply("roots","slip",history,bag,"secret_grove","slime",1),"")
	assert_ne(requests.apply("roots","claim",history,bag),"")
	assert_eq(bag.crystal,99)
	bag.clear()
	for item in Goods.ITEMS:
		if item!="crystal" and bag.size()<40:
			bag[item] = 1
	assert_ne(requests.apply("roots","claim",history,bag),"")
	assert_eq(requests.stage("roots"),"completed")
	bag.erase("wood")
	assert_eq(requests.apply("roots","claim",history,bag),"")
	var places := ["secret_grove"]
	assert_null(Requests.decode(requests.rows,{},places))
	assert_null(Requests.decode(requests.rows,history,[]))
	for bad in [null,{"bad":{}},{"roots":{"state":"claimed","answer":2}},
			{"roots":{"state":"active","answer":1}},{"roots":{"state":1,"answer":1}}]:
		assert_null(Requests.decode(bad,history,places))
	var saved := Requests.decode(JSON.parse_string(JSON.stringify(requests.rows)),history,places)
	assert_not_null(saved)
	assert_ne(saved.apply("roots","claim",history,bag),"")
	assert_eq(bag.crystal,1)


var previous: Dictionary
var folder: String
var active: int


func before_each() -> void:
	previous = GameState.state
	folder = SaveService.directory
	active = SaveService.active_slot
	SaveService.directory = "user://request_test/%d"%Time.get_ticks_usec()


func after_each() -> void:
	GameState.state = previous
	SaveService.directory = folder
	SaveService.active_slot = active


func _campaign() -> Chronicle:
	var book := SkillBook.new()
	book.claimed = {"cave_entry_beetle_0":"shell","cave_pool_spider_1":"thread"}
	book.materials = {"shell":1,"thread":1}
	book._learn("body_slam",false)
	book._learn("sticky_thread",false)
	var flags := {"awake":true,"herb":true,"rubble":true,"current":true,"keeper":true,
		"silk":true,"pact":true,"exit":true}
	var c := Chronicle.new()
	c.start(ChapterRecord.capture(book,"veldora_chamber",flags,{},80),1)
	for i in 3:
		assert_true(c.advance(0))
	assert_true(c.checkpoint())
	return c


func test_m09_slots_load_and_request_claims_survive_reload() -> void:
	var c := _campaign()
	assert_false(GameState.state.quests.has("requests"))
	assert_eq(SaveService.resume_slot(1),OK)
	c = Chronicle.restore(GameState.state,1)
	assert_eq(c.request("bread","accept"),"Request unavailable")
	assert_eq(c.request("bell","accept"),"")
	assert_ne(c.request("bell","search",1),"")
	assert_eq(c.request("pawprints","accept"),"")
	while c.stop!="freedom":
		while not c.can_depart():
			assert_eq(c.current.build(c.current.next_site()),"")
		assert_true(c.advance(0))
	c.visit = "jura_path"
	assert_eq(c.request("bell","search",1),"")
	var balance := c.current.coins
	assert_eq(c.request("bell","claim"),"")
	assert_eq(c.current.coins,balance+35)
	assert_eq(c.rpg.level,2)
	assert_eq(SaveService.resume_slot(1),OK)
	c = Chronicle.restore(GameState.state,1)
	assert_eq(c.requests.stage("pawprints"),"active")
	assert_eq(c.requests.rows.bell.answer,1)
	assert_eq(c.personal()["request/gobta"],1)
	assert_eq(c.party.score(1),1)
	assert_ne(c.request("bell","claim"),"")
	assert_eq(c.current.bag.cord,1)
	var invalid := GameState.state.duplicate(true)
	invalid.quests.requests.bell.answer = 2
	assert_null(Chronicle.restore(invalid,1))


func test_failed_request_write_restores_bag_and_receipt() -> void:
	var c := _campaign()
	assert_eq(c.request("bell","accept"),"")
	c.slot = 6
	c.requests.rows.bell = {"state":"completed","answer":0}
	var growth := c.rpg.duplicate(true)
	assert_ne(c.request("bell","claim"),"")
	assert_eq(c.rpg,growth)
	assert_eq(c.requests.stage("bell"),"completed")
	assert_false(c.current.bag.has("cord"))
	assert_eq(c.party.score(1),0)
	assert_eq(GameState.state.quests.requests.bell.state,"active")
	assert_ne(c.request("pawprints","accept"),"")
	assert_eq(c.requests.stage("pawprints"),"inactive")


func _press(game: Node,key: Key) -> void:
	var event := InputEventKey.new()
	event.pressed = true
	event.physical_keycode = key
	event.keycode = key
	game._input(event)


func _open_scene() -> Node2D:
	var game := preload("res://journey/journey.tscn").instantiate()
	game.embedded = true
	add_child(game)
	game.set_physics_process(false)
	if game.dialogue.visible:
		_press(game,KEY_ESCAPE)
		_press(game,KEY_ENTER)
	return game


func _finish_story(c: Chronicle) -> void:
	for n in Road.ORDER.size():
		if c.stop=="freedom":
			return
		for j in 3:
			if c.can_depart():
				break
			assert_eq(c.current.build(c.current.next_site()),"")
		assert_true(c.advance(0))


func test_request_board_to_field_choice_and_reward() -> void:
	var c := _campaign()
	_finish_story(c)
	assert_true(c.checkpoint())
	var game := _open_scene()
	_press(game,KEY_O)
	assert_eq(game.dialogue.key,"requests")
	_press(game,KEY_ENTER)
	_press(game,KEY_ENTER)
	_press(game,KEY_ENTER)
	assert_eq(game.c.requests.stage("pawprints"),"active")
	game.free()
	assert_eq(SaveService.resume_slot(1),OK)
	c = Chronicle.restore(GameState.state,1)
	c.visit = "wolf_glade"
	assert_true(c.checkpoint())
	game = _open_scene()
	game.player.position = game.board.task.point(game.room,"pawprints")
	_press(game,KEY_ENTER)
	assert_eq(game.dialogue.key,"note")
	assert_eq(game.dialogue.lines[1][0],"Ranga")
	_press(game,KEY_ESCAPE)
	_press(game,KEY_ENTER)
	game.player.position = game.room.request_point("pawprints")
	_press(game,KEY_ENTER)
	assert_eq(game.dialogue.key,"request_choice")
	_press(game,KEY_DOWN)
	_press(game,KEY_ENTER)
	assert_eq(game.c.requests.rows.pawprints.answer,1)
	_press(game,KEY_ENTER)
	_press(game,KEY_O)
	for i in 3:
		_press(game,KEY_ENTER)
	assert_eq(game.c.requests.stage("pawprints"),"claimed")
	assert_eq(game.c.current.bag.hide,1)
	assert_eq(game.party.score(0),1)
	assert_eq(game.c.history,c.history)
	game.free()


func test_precredits_excursion_returns_without_skipping_story() -> void:
	var c := _campaign()
	assert_false(c.can_visit("orc_arena"))
	assert_false(c.can_visit("secret_grove"))
	assert_true(c.can_visit("wolf_glade"))
	assert_eq(c.request("pawprints","accept"),"")
	var game := _open_scene()
	_press(game,KEY_O)
	for i in 3:
		_press(game,KEY_ENTER)
	assert_true(game.changing)
	game.free()
	assert_eq(SaveService.resume_slot(1),OK)
	game = _open_scene()
	assert_eq(game.anchor,"wolf_glade")
	assert_true(game.battle.foes.is_empty())
	assert_false(game.c.advance(0))
	game.player.position = game.room.points[">"]
	_press(game,KEY_ENTER)
	assert_eq(game.dialogue.key,"return")
	_press(game,KEY_ENTER)
	game.free()
	assert_eq(SaveService.resume_slot(1),OK)
	var next := Chronicle.restore(GameState.state,1)
	assert_eq(next.place(),"goblin_village")
	assert_eq(next.stop,"shelter")
	assert_true(next.current.need_build())
	assert_eq(next.requests.stage("pawprints"),"active")
	assert_eq(next.history,c.history)
	next.visit = "orc_arena"
	assert_false(next.checkpoint())


func test_hidden_grove_needs_naming_discovery_and_slime() -> void:
	var c := _campaign()
	c.grove = true
	assert_false(c.checkpoint())
	c.grove = false
	_finish_story(c)
	assert_false(c.can_visit("secret_grove"))
	c.visit = "jura_path"
	assert_eq(c.request("roots","accept"),"")
	var game := _open_scene()
	game.player.position = Vector2(0,game.room.points.E.y)+Trail.GROVE_TURN
	_press(game,KEY_ENTER)
	assert_eq(game.dialogue.key,"grove")
	_press(game,KEY_ENTER)
	game.free()
	assert_eq(SaveService.resume_slot(1),OK)
	game = _open_scene()
	assert_eq(game.anchor,"secret_grove")
	assert_true(game.c.can_visit("secret_grove"))
	var point: Vector2 = game.room.request_point("roots")
	var path: Array = game.room.grid.get_id_path(Vector2i(game.room.points.E/16),Vector2i(point/16))
	assert_false(path.is_empty())
	assert_true(path.any(func(cell): return not game.room.walkable(cell,false)))
	game.player.position = point
	_press(game,KEY_C)
	_press(game,KEY_ENTER)
	_press(game,KEY_ENTER)
	assert_eq(game.c.requests.stage("roots"),"completed")
	_press(game,KEY_ENTER)
	game.player.position = game.room.points[">"]
	_press(game,KEY_ENTER)
	_press(game,KEY_ENTER)
	assert_eq(GameState.state.map_id,"jura_path")
	game.free()


func test_puzzles_and_fishing_require_correct_steps_before_choice() -> void:
	var c := _campaign()
	_finish_story(c)
	for id in ["float","chime","drum","grain","bench"]:
		var q := Registry.lookup("quests",id)
		c.visit = q.field("map")
		assert_eq(c.request(id,"accept"),"")
		var game := _open_scene()
		game.player.position = game.room.request_point(id)
		_press(game,KEY_ENTER)
		assert_eq(game.dialogue.key,"field_task")
		_press(game,KEY_ENTER)
		assert_eq(game.dialogue.key,"field_retry")
		_press(game,KEY_DOWN)
		_press(game,KEY_ENTER)
		assert_false(game.dialogue.visible)
		assert_eq(game.c.requests.stage(id),"active")
		_press(game,KEY_ENTER)
		for row in game.board.task.TESTS[id]:
			assert_eq(game.dialogue.key,"field_task")
			for n in row[2]:
				_press(game,KEY_DOWN)
			_press(game,KEY_ENTER)
		assert_eq(game.dialogue.key,"request_choice")
		_press(game,KEY_ENTER)
		assert_eq(game.c.requests.stage(id),"completed")
		c = game.c
		game.free()


func test_every_letter_and_landmark_reachable_from_spawn() -> void:
	const Sites := preload("res://quests/landmarks.gd")
	var activity := preload("res://quests/field_tasks.gd").new()
	var available := Registry.quest_ids()
	for id in Sites.SITES:
		var room: Trail = load(Registry.lookup("maps",id).field("scene")).instantiate()
		add_child(room)
		var points := [Sites.point(room)]
		if id=="jura_path":
			points.append(Vector2(0,room.points.E.y)+Trail.GROVE_TURN)
		for key in Registry.quest_ids():
			if Registry.lookup("quests",key).field("map")==id:
				available.erase(key)
				points.append(room.request_point(key))
				if key in activity.TRAILS:
					points.append(activity.point(room,key))
		for at: Vector2 in points:
			assert_false(room.grid.get_id_path(Vector2i(room.points.E/16),Vector2i(at/16)).is_empty(),id)
			for other: Vector2 in points:
				if at!=other:
					assert_gt(at.distance_to(other),26.0,id)
		room.free()
	assert_eq(available,[])


func test_landmark_is_one_claim_and_respects_road_unlocks() -> void:
	var c := _campaign()
	assert_ne(c.discover(),"")
	c.visit = "jura_path"
	assert_eq(c.discover(),"")
	assert_eq(SaveService.resume_slot(1),OK)
	c = Chronicle.restore(GameState.state,1)
	assert_ne(c.discover(),"")
	assert_eq(c.current.bag.resin,1)
	c.visit = "wolf_glade"
	c.slot = 6
	assert_ne(c.discover(),"")
	assert_eq(c.discoveries,{"jura_path":true})
	assert_false(c.current.bag.has("hide"))
	var forged := GameState.state.duplicate(true)
	forged.quests.discoveries.council = true
	assert_null(Chronicle.restore(forged,1))


func test_regional_schedule_box_prices_and_payment_rollback() -> void:
	const Sites := preload("res://quests/landmarks.gd")
	var c := _campaign()
	_finish_story(c)
	for map in Sites.STALLS:
		var stall: Array = Sites.STALLS[map]
		assert_eq(Sites.merchant(map,stall[1]*90),stall[0])
		assert_eq(Sites.merchant(map,stall[1]*90+90),"Honesty box")
		for item in stall[2]:
			assert_lt(Goods.price(item,true),Goods.price(item))
	assert_eq(Sites.weather("marsh",0),"Rain")
	assert_eq(Sites.weather("jura",60),"Rain")
	c.visit = "dwargon_market"
	assert_ne(c.buy_local("oil"),"")
	assert_eq(c.discover(),"")
	c.slot = 6
	var coins := c.current.coins
	assert_ne(c.buy_local("oil"),"")
	assert_eq(c.current.coins,coins)
	assert_false(c.current.bag.has("oil"))
	c.slot = 1
	c.elapsed = 190
	assert_true(c.checkpoint())
	var game := _open_scene()
	game.player.position = Sites.point(game.room)
	_press(game,KEY_ENTER)
	assert_eq(game.dialogue.key,"merchant")
	assert_string_contains(game.dialogue.lines[0][0],"Honesty box")
	_press(game,KEY_DOWN)
	_press(game,KEY_ENTER)
	game.free()
	assert_eq(SaveService.resume_slot(1),OK)
	c = Chronicle.restore(GameState.state,1)
	assert_eq(c.current.coins,coins-Goods.price("oil"))
	assert_eq(c.current.bag.oil,1)


func test_rare_markers_reachable_and_isolated() -> void:
	const Sites := preload("res://quests/landmarks.gd")
	var activity := preload("res://quests/field_tasks.gd").new()
	assert_eq(RareFoes.DEFS.size(),3)
	for id: String in RareFoes.DEFS:
		var map_id: String = RareFoes.DEFS[id][0]
		var room: Trail = load(Registry.lookup("maps",map_id).field("scene")).instantiate()
		add_child(room)
		var spot := RareFoes.point(room)
		assert_false(room.grid.get_id_path(Vector2i(room.points.E/16),Vector2i(spot/16)).is_empty(),id)
		var others := [room.points.E,room.points[">"],Sites.point(room)]
		if map_id=="jura_path":
			others.append(Vector2(0,room.points.E.y)+Trail.GROVE_TURN)
		for key in Registry.quest_ids():
			if Registry.lookup("quests",key).field("map")==map_id:
				others.append(room.request_point(key))
				if key in activity.TRAILS:
					others.append(activity.point(room,key))
		for other: Vector2 in others:
			assert_gt(spot.distance_to(other),26.0,id)
		room.free()


func test_rare_encounter_escape_reward_and_rollback() -> void:
	var c := _campaign()
	_finish_story(c)
	var before_history := c.history.duplicate()
	var before_step := c.current.step
	assert_false(c.record().quests.has("rares"))
	assert_ne(c.claim_rare("gilded_beetle"),"")
	c.visit = "jura_path"
	assert_true(c.checkpoint())
	var game := _open_scene()
	assert_true(game._at_rare() == false)
	game.player.position = RareFoes.point(game.room)
	_press(game,KEY_ENTER)
	assert_eq(game.dialogue.key,"rare")
	_press(game,KEY_ENTER)
	assert_eq(game.active_rare,"gilded_beetle")
	assert_eq(game.battle.foes.size(),1)
	var foe: CaveEnemy = game.battle.foes[0]
	assert_false(foe.boss)
	assert_true(foe.miniboss)
	assert_string_contains(RareFoes.guide_entry(foe.uid)[0],"noncanon")
	# Safe escape east remains available even while the rare challenger is active.
	game.player.position = game.room.points[">"]
	_press(game,KEY_ENTER)
	assert_eq(game.dialogue.key,"travel")
	_press(game,KEY_UP)
	_press(game,KEY_ENTER)
	assert_false(game.dialogue.visible)
	assert_eq(game.c.visit,"jura_path")
	# Defeating the rare foe clears back to peaceful mode and claims one-time loot.
	foe.hp = 0
	game._next_wave()
	assert_eq(game.active_rare,"")
	assert_true(game.battle.foes.is_empty())
	assert_eq(game.dialogue.key,"note")
	assert_eq(game.c.rares,{"gilded_beetle":true})
	assert_eq(game.c.current.bag.crystal,1)
	assert_eq(game.c.history,before_history)
	assert_eq(game.c.current.step,before_step)
	game.free()
	assert_eq(SaveService.resume_slot(1),OK)
	c = Chronicle.restore(GameState.state,1)
	assert_eq(c.rares,{"gilded_beetle":true})
	assert_eq(c.claim_rare("gilded_beetle"),"Already claimed")
	# Full bag refuses reward without losing eligibility.
	c.visit = "trade_road"
	c.current.bag = {"silk":99}
	assert_ne(c.claim_rare("ash_weaver"),"")
	assert_false(c.rares.has("ash_weaver"))
	# Simulated write failure rolls back both receipt and inventory.
	c.current.bag.clear()
	c.slot = 6
	assert_ne(c.claim_rare("ash_weaver"),"")
	assert_false(c.rares.has("ash_weaver"))
	assert_false(c.current.bag.has("silk"))
	# Tampered rare receipt fails restore validation.
	var forged := GameState.state.duplicate(true)
	forged.quests.rares.unknown_foe = true
	assert_null(Chronicle.restore(forged,1))
	forged = GameState.state.duplicate(true)
	forged.quests.rares.gilded_beetle = "yes"
	assert_null(Chronicle.restore(forged,1))
