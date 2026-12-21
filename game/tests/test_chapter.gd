extends GutTest

var previous: Dictionary
var folder: String
var slot: int


func before_each() -> void:
	previous = GameState.state
	folder = SaveService.directory
	slot = SaveService.active_slot
	SaveService.directory = "user://chapter_test/%d" % Time.get_ticks_usec()
	assert_eq(SaveService.begin(1),OK)


func after_each() -> void:
	GameState.state = previous
	SaveService.directory = folder
	SaveService.active_slot = slot


func test_new_continue_and_backup() -> void:
	assert_eq(SaveService.begin(1),ERR_ALREADY_EXISTS)
	var data := ChapterRecord.capture(SkillBook.new(),"cave_entry",{"awake":true},{},22)
	assert_eq(SaveService.checkpoint(1,data),OK)
	assert_eq(SaveService.latest(),1)
	assert_eq(SaveService.slot_status(1),"Entrance")
	assert_eq(SaveService.resume_slot(1),OK)
	assert_eq(int(GameState.state.playtime),22)
	var out := FileAccess.open(SaveService.path(1),FileAccess.WRITE)
	out.store_string("{")
	out.close()
	assert_eq(SaveService.slot_status(1),"Backup available")
	assert_eq(SaveService.resume_slot(1,true),OK)
	assert_eq(SaveService.slot_status(1),"Prologue")


func test_durable_build_and_claims() -> void:
	var book := SkillBook.new()
	var foe := CaveEnemy.new("beetle",&"cave_entry_beetle_0",Vector2.ZERO,1)
	add_child_autofree(foe)
	foe.hp = 0
	book.absorb(foe)
	book.invest(0,0)
	book.preset(0,true)
	book.equip(2,"body_slam")
	book.train("water_blade","cave_entry")
	var data := ChapterRecord.capture(book,"cave_pool",{"awake":true,"herb":true,"rubble":true},{"cave_entry":true},68)
	assert_eq(SaveService.checkpoint(1,data),OK)
	assert_eq(SaveService.resume_slot(1),OK)
	if GameState.state.chapter_id != "c1":
		return
	var loaded := ChapterRecord.restore(GameState.state)
	assert_eq(loaded.points,3)
	assert_eq(loaded.mastery.water_blade,1)
	assert_eq(loaded.active[2],"body_slam")
	assert_true(loaded.preset(0,false))
	assert_eq(loaded.active[1],"body_slam")
	foe.absorbed = false
	assert_false(loaded.eligible(foe))


func test_reject_skipped_pact_and_invalid_builds() -> void:
	var data := ChapterRecord.capture(SkillBook.new(),"cave_entry",{"awake":true},{},0)
	for patch in [{"map_id":"veldora_chamber"},{"forms":["human"]},{"skills":["regeneration"]},
			{"flags":{"awake":true,"exit":true}},{"inventory":{"shell":12}},{"equipment":{"slots":7}}]:
		var bad := data.duplicate(true)
		bad.merge(patch,true)
		assert_eq(SaveService.checkpoint(1,bad),ERR_INVALID_DATA)
	assert_eq(SaveService.slot_status(1),"Prologue")


func _press(key: Key) -> InputEventKey:
	var event := InputEventKey.new()
	event.pressed = true
	event.keycode = key
	event.physical_keycode = key
	return event


func _skip(panel: StoryPanel) -> void:
	panel.handle(_press(KEY_ESCAPE))
	panel.handle(_press(KEY_ENTER))


func _chapter(map := "cave_entry") -> Node2D:
	var flags := {"awake":true}
	var book := SkillBook.new()
	if map!="cave_entry":
		flags.merge({"herb":true,"rubble":true})
		book.claimed.cave_entry_beetle_0 = "shell"
		book.materials.shell = 1
		book._learn("body_slam",false)
	if map in ["cave_depths","veldora_chamber"]:
		flags.current = true
		book.claimed.cave_pool_spider_1 = "thread"
		book.materials.thread = 1
		book._learn("sticky_thread",false)
	if map=="veldora_chamber":
		flags.merge({"keeper":true,"silk":true})
	assert_eq(SaveService.checkpoint(1,ChapterRecord.capture(book,map,flags,{},70)),OK)
	var game := preload("res://chapter/campaign.tscn").instantiate()
	add_child_autofree(game)
	game.set_physics_process(false)
	return game


func test_station_before_combat_and_optional_contacts() -> void:
	var intro := preload("res://world/maps/modern_world.tscn").instantiate()
	add_child_autofree(intro)
	_skip(intro.panel)
	assert_true(intro.platform.visible)
	assert_false(intro.has_method("_cast"))
	for id in ["umbrella","ticket","dinner"]:
		intro.platform.x = intro.platform.STOPS[id]
		intro._input(_press(KEY_ENTER))
		assert_true(intro.memories.has(id))
		_skip(intro.panel)
		assert_eq(intro.platform.topic(),"")
	intro.platform.x = 420
	intro._input(_press(KEY_ENTER))
	_skip(intro.panel)
	assert_eq(intro.panel.key,"awake")
	assert_eq(GameState.state.forms,[])
	assert_eq(GameState.state.skills,[])


func test_skip_stops_at_choices_and_no_background_combat() -> void:
	var game := _chapter()
	var start: Vector2 = game.battle.foes[0].position
	game._input(_press(KEY_J))
	game._physics_process(1.0)
	assert_null(game.battle.hero.pending)
	assert_eq(game.battle.foes[0].position,start)
	_skip(game.panel)
	assert_false(game.panel.visible)
	game._tell("sample",[["Guide","A"],["Guide","B"]],["First","Last"])
	_skip(game.panel)
	assert_true(game.panel.selecting())
	assert_true(game.panel.visible)
	game.panel.handle(_press(KEY_DOWN))
	assert_eq(game.panel.cursor,1)


func test_required_cast_uses_actual_slot_mp_and_position() -> void:
	var game := _chapter("cave_pool")
	game.book.equip(3,"water_blade")
	game._cast(3)
	assert_false(game.flags.has("current"))
	game.player.position = ChapterLandmarks.CURRENT
	game._cast(3)
	assert_false(game.flags.has("current"))
	game.battle.skills.recovery = 0
	game.book.cooldowns.clear()
	game.book.mp = 0
	game._cast(3)
	assert_false(game.flags.has("current"))
	game.book.mp = 40
	game._cast(3)
	assert_true(game.flags.has("current"))
	assert_eq(game.book.mp,36.0)
	assert_eq(ChapterRecord.requirement("cave_pool",game.flags,game.book.known),"spider")


func test_cave_gate_retry_and_safe_return() -> void:
	var game := _chapter()
	_skip(game.panel)
	game.player.position = game.room.points[">"]
	game.hud.focus_marker = game.player.position
	game.interact()
	assert_false(game.changing)
	game.player.position = ChapterLandmarks.HERB
	game.interact()
	_skip(game.panel)
	var beetle: CaveEnemy = game.battle.foes[0]
	beetle.hp = 1
	game.player.position = beetle.position
	game.battle.skills.consume()
	game.battle.skills.recovery = 0
	game.player.position = ChapterLandmarks.RUBBLE
	game._cast(1)
	assert_true(game.flags.has("rubble"))
	game.player.position = game.room.points["+"]
	game.interact()
	assert_true(GameState.state.flags.has("rest"))
	game.book.invest(0,0)
	game.battle.hero.receive(140,Vector2.LEFT)
	assert_eq(game.battle.hero.hp,0)
	await game._transfer(game.anchor,true)
	assert_eq(game.player.position,game.room.points["+"])
	assert_eq(game.book.ranks[0],0)
	assert_eq(game.battle.hero.hp,100)
	assert_true(game.battle.foes[0].absorbed)
	assert_eq(game.book.materials.shell,1)
	game.player.position = game.room.points[">"]
	game.interact()
	while game.changing:
		await get_tree().process_frame
	assert_eq(game.room.map_id,"cave_pool")
	assert_eq(SaveService.slot_status(1),"Mirror Pool")


func test_keeper_web_phases_and_silk_gate() -> void:
	var game := _chapter("cave_depths")
	var keeper: CaveEnemy = game.battle.foes[1]
	assert_true(keeper.miniboss)
	for phase in [1,2,3]:
		assert_eq(keeper.phase,phase)
		assert_eq(keeper.web_angles().size(),phase)
		var strike := Strike.new(phase,&"hero",Vector2.RIGHT,Vector3(0,0.1,0),int(keeper.maximum*0.46),30)
		strike.advance(0.01)
		game.battle.hazards.append({"v":Vector2.ZERO,"pos":keeper.position,"life":1.0})
		assert_true(game.battle.resolve_hit(keeper,strike))
		if phase<3:
			assert_eq(keeper.mode,CaveEnemy.Mode.TRANSITION)
			assert_true(game.battle.hazards.is_empty())
			keeper.advance(1.1,game.player.position,game.room,true)
	game._physics_process(0.016)
	assert_true(game.flags.has("keeper"))
	assert_eq(ChapterRecord.requirement("cave_depths",game.flags,game.book.known),"silk")
	game.player.position = ChapterLandmarks.SILK
	game._cast(2)
	assert_true(game.flags.has("silk"))
	assert_eq(ChapterRecord.requirement("cave_depths",game.flags,game.book.known),"")


func test_optional_serpent_can_be_abandoned_or_won_once() -> void:
	var game := _chapter("cave_pool")
	game.player.position = ChapterLandmarks.PIT
	game.interact()
	game.panel.handle(_press(KEY_ENTER))
	assert_false(game.changing)
	game.interact()
	game.panel.handle(_press(KEY_DOWN))
	game.panel.handle(_press(KEY_ENTER))
	while game.changing:
		await get_tree().process_frame
	assert_eq(game.room.map_id,"serpent_pit")
	assert_false(game.book.training)
	assert_eq(GameState.state.map_id,"cave_pool")
	await game._transfer(game.anchor,true)
	assert_eq(game.room.map_id,"cave_pool")
	assert_false(game.flags.has("serpent"))
	game._enter("serpent_pit")
	game.battle.won = true
	game._physics_process(0.016)
	_skip(game.panel)
	assert_eq(game.room.map_id,"cave_pool")
	assert_eq(GameState.state.inventory.get("serpent_scale"),1)
	game.player.position = ChapterLandmarks.PIT
	game.interact()
	assert_false(game.panel.visible)
	assert_eq(SaveService.read_research().recipes,[])
	await get_tree().process_frame


func test_pact_exit_recap_without_optional_rewards() -> void:
	var game := _chapter("veldora_chamber")
	assert_true(game.battle.foes.is_empty())
	game.player.position = game.room.points[">"]
	game.interact()
	assert_false(game.panel.visible)
	game.player.position = ChapterLandmarks.SEAL
	game.interact()
	_skip(game.panel)
	assert_true(game.panel.selecting())
	game.panel.handle(_press(KEY_DOWN))
	game.panel.handle(_press(KEY_DOWN))
	game.panel.handle(_press(KEY_ENTER))
	_skip(game.panel)
	assert_eq(game.panel.key,"name")
	game.panel.handle(_press(KEY_ENTER))
	assert_false(game.flags.has("pact"))
	_skip(game.panel)
	assert_true(GameState.state.flags.has("pact"))
	assert_eq(GameState.state.relationships.veldora,1)
	_skip(game.panel)
	game.player.position = game.room.points[">"]
	game.interact()
	game.panel.handle(_press(KEY_ENTER))
	assert_eq(game.panel.key,"recap")
	assert_eq(SaveService.slot_status(1),"Chapter clear")
	assert_eq(SaveService.resume_slot(1),OK)
	assert_true(GameState.state.flags.has("exit"))
	assert_eq(GameState.state.quests.echoes,{})
	assert_false(GameState.state.flags.has("serpent"))
	assert_eq(GameState.state.forms,["slime"])
	var resumed := preload("res://chapter/campaign.tscn").instantiate()
	add_child_autofree(resumed)
	assert_eq(resumed.panel.key,"recap")
	assert_eq(resumed.room.map_id,"veldora_chamber")


func test_echo_pearl_is_idempotent_and_rest_is_safe() -> void:
	var game := _chapter("veldora_chamber")
	for map in ["cave_entry","cave_pool","cave_depths","veldora_chamber"]:
		game._enter(map)
		if game.panel.visible:
			_skip(game.panel)
		game.player.position = game.room.points["*"]
		game.interact()
		assert_true(game.duet.visible)
		for i in game.duet.phrase.size():
			game.duet._process(0.6)
		for n in game.duet.phrase:
			game._input(_press([KEY_LEFT,KEY_DOWN,KEY_UP,KEY_RIGHT][n]))
		assert_false(game.duet.visible)
		_skip(game.panel)
	game.interact()
	_skip(game.panel)
	game.player.position = game.room.points["+"]
	game.interact()
	assert_eq(game.found.size(),4)
	assert_eq(GameState.state.inventory.get("echo_pearl"),1)
	assert_eq(SaveService.resume_slot(1),OK)
	assert_eq(int(GameState.state.inventory.get("echo_pearl",0)),1)
	await get_tree().process_frame


func test_duet_never_grants_on_cancel_or_wrong_note() -> void:
	var game := _chapter("cave_pool")
	game.player.position = game.room.points["*"]
	game.interact()
	for i in game.duet.phrase.size():
		game.duet._process(0.6)
	game._input(_press(KEY_RIGHT))
	assert_eq(game.duet.cursor,1)
	game._input(_press(KEY_RIGHT))
	assert_eq(game.duet.cursor,0)
	game._input(_press(KEY_ESCAPE))
	assert_true(game.hud.visible)
	assert_true(game.found.is_empty())
	assert_false(game.duet.visible)


func test_chapter_targets_and_patrol_spawns_are_reachable() -> void:
	var game := _chapter("veldora_chamber")
	var targets := {"cave_entry":[ChapterLandmarks.HERB,ChapterLandmarks.RUBBLE],
		"cave_pool":[ChapterLandmarks.CURRENT,ChapterLandmarks.PIT],
		"cave_depths":[ChapterLandmarks.SILK],"veldora_chamber":[ChapterLandmarks.SEAL]}
	for id: String in targets:
		game._enter(id)
		if game.panel.visible:
			_skip(game.panel)
		var room: CaveMap = game.room
		var entry := Vector2i(room.points["E"]/16)
		var points: Array = targets[id]+[room.points["+"],room.points["*"],room.points[">"]]
		for foe: CaveEnemy in game.battle.foes:
			points.append(foe.position)
			assert_true(ChapterRecord.CLAIMS.has(String(foe.uid)),String(foe.uid))
		for p: Vector2 in points:
			assert_false(room.grid.get_id_path(entry,Vector2i(p/16)).is_empty(),id+" "+str(p))
	await get_tree().process_frame


func test_relationship_and_pact_reload_do_not_repeat_dialogue() -> void:
	var game := _chapter("veldora_chamber")
	game.player.position = ChapterLandmarks.SEAL
	game.interact()
	_skip(game.panel)
	for id in ["prison","lonely","friend"]:
		game.panel.handle(_press(KEY_ENTER))
		assert_eq(game.panel.key,id)
		_skip(game.panel)
	game.panel.handle(_press(KEY_DOWN))
	game.panel.handle(_press(KEY_ENTER))
	_skip(game.panel)
	assert_false(game.flags.has("family"))
	assert_eq(GameState.state.relationships.veldora,3)
	assert_eq(SaveService.resume_slot(1),OK)
	var resume := preload("res://chapter/campaign.tscn").instantiate()
	add_child_autofree(resume)
	resume.player.position = ChapterLandmarks.SEAL
	resume.interact()
	assert_false(resume.panel.visible)
	assert_eq(int(GameState.state.relationships.veldora),3)
	assert_eq(resume.hud.objective,"East to the forest")


func test_style_survives_actual_checkpoint_without_practice_grants() -> void:
	var game := _chapter("cave_pool")
	game._input(_press(KEY_P))
	assert_true(game.wardrobe.visible)
	assert_false(game.fashion.invite(0))
	game.wardrobe.change(1)
	game._input(_press(KEY_ESCAPE))
	assert_false(game.wardrobe.visible)
	assert_true(game._save(true))
	assert_eq(SaveService.resume_slot(1),OK)
	var resume := preload("res://chapter/campaign.tscn").instantiate()
	add_child_autofree(resume)
	assert_eq(resume.fashion.look.coat,1)
	assert_eq(resume.fashion.selected,-1)
	assert_eq(resume.book.form,"slime")
	assert_false(resume.book.shizu_complete)
	assert_eq(resume.fashion.stats(true),Vector3i.ZERO)
	assert_null(resume.battle.partner)
