extends GutTest


var old_state: Dictionary
var old_folder: String
var old_slot: int


func before_each() -> void:
	old_state = GameState.state
	old_folder = SaveService.directory
	old_slot = SaveService.active_slot
	SaveService.directory = "user://endgame_test/%d" % Time.get_ticks_usec()


func after_each() -> void:
	GameState.state = old_state
	SaveService.directory = old_folder
	SaveService.active_slot = old_slot


func _finished_campaign() -> Chronicle:
	var book := SkillBook.new()
	book.claimed = {"cave_entry_beetle_0": "shell", "cave_pool_spider_1": "thread"}
	book.materials = {"shell": 1, "thread": 1}
	book._learn("body_slam", false)
	book._learn("sticky_thread", false)
	var flags := {"awake": true, "herb": true, "rubble": true, "current": true, "keeper": true,
		"silk": true, "pact": true, "exit": true}
	var c := Chronicle.new()
	c.start(ChapterRecord.capture(book, "veldora_chamber", flags, {}, 80), 1)
	for i in Road.ORDER.size():
		if c.stop == "freedom":
			break
		while not c.can_depart():
			assert_eq(c.current.build(c.current.next_site()), "")
		assert_true(c.advance(0))
	assert_true(c.checkpoint())
	return c


func test_ratings_modifiers_and_survival_waves() -> void:
	assert_eq(EndgameBook.rate(80.0, 90, 0), "S")
	assert_eq(EndgameBook.rate(140.0, 50, 0), "B")
	assert_eq(EndgameBook.rate(200.0, 20, 0), "C")
	assert_eq(EndgameBook.rate(140.0, 50, 2), "S")
	var mods := EndgameBook.modifier_scales(["brisk", "tough"])
	assert_gt(mods.x, 1.0)
	assert_gt(mods.y, 1.2)
	var w1 := EndgameBook.survival_wave(1)
	var w3 := EndgameBook.survival_wave(3)
	assert_false(w1.is_empty())
	assert_true("miniboss_prowler" in w3)


func test_achievements_hidden_mask_and_persistence() -> void:
	var rec := EndgameBook.new()
	assert_string_contains(rec.achievement_label("secret_echo"), "Hidden")
	assert_eq(rec.record_rush(85.0, 80, 0), "S")
	assert_eq(rec.best_rush_grade, "S")
	rec.record_wave(5)
	rec.record_secret()
	assert_true(rec.unlocked.has("boss_rush_clear"))
	assert_true(rec.unlocked.has("s_rank_run"))
	assert_true(rec.unlocked.has("survival_wave_5"))
	assert_true(rec.unlocked.has("secret_echo"))
	assert_string_contains(rec.achievement_label("secret_echo"), "Astral Echo")
	var path := "user://endgame_test_%d.json" % Time.get_ticks_usec()
	assert_true(rec.save_record(path))
	var reloaded := EndgameBook.read_record(path)
	assert_not_null(reloaded)
	assert_eq(reloaded.best_rush_grade, "S")
	assert_eq(reloaded.best_wave, 5)
	assert_true(reloaded.secret_cleared)
	# Reject tampered record payloads.
	var bad := rec.snapshot()
	bad.best_rush_grade = "Z"
	assert_null(EndgameBook.decode(bad))
	bad = rec.snapshot()
	bad.unlocked.fake_ach = true
	assert_null(EndgameBook.decode(bad))


func test_developer_room_locked_before_credits_and_open_after() -> void:
	assert_false(Registry.can_travel("council", "developer_room", ["epilogue"], false))
	assert_true(Registry.can_travel("council", "developer_room", ["epilogue"], true))
	var c := _finished_campaign()
	assert_true("developer_room" in c.routes())
	assert_true(c.can_visit("developer_room"))
	c.visit = "developer_room"
	assert_true(c.checkpoint())
	# Rewind to pre-credits stop: developer_room must be rejected.
	c.stop = "feast"
	assert_false(c.can_visit("developer_room"))
	assert_false("developer_room" in c.routes())
	# Verify developer_room scene loads and is reachable.
	var room: Trail = preload("res://world/maps/developer_room.tscn").instantiate()
	add_child_autofree(room)
	assert_false(room.grid.get_id_path(Vector2i(room.points.E / 16), Vector2i(room.points[">"] / 16)).is_empty())
	# Verify completion breakdown counts story progress accurately.
	var rec := EndgameBook.new()
	rec.evaluate(c)
	c.stop = "freedom"
	rec.evaluate(c)
	var summary := EndgameBook.completion(c, rec)
	assert_eq(summary.stops, 22)
	assert_gt(summary.percent, 0)
	assert_true(rec.unlocked.has("federation_born"))


func test_exhibition_uses_postcredits_build_without_mutating_slot() -> void:
	var c := _finished_campaign()
	c.visit = "developer_room"
	PlayerProgression.gain_xp(c.rpg,200)
	assert_true(c.checkpoint())
	var saved := GameState.state.duplicate(true)
	var scene := preload("res://endgame/endgame_arena.tscn").instantiate()
	add_child_autofree(scene)
	scene.set_physics_process(false)
	assert_not_null(scene.battle.flow)
	assert_eq(scene.battle.flow.p.level,c.rpg.level)
	assert_eq(scene.book.known,c.book.known)
	assert_true(scene.room.has_node("CampaignStage"))
	PlayerProgression.gain_xp(scene.battle.flow.p,800)
	assert_eq(GameState.state,saved)
