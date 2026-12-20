extends GutTest

const SURVEY := preload("res://world/exploration.tscn")
var survey: Node2D


func before_each() -> void:
	survey = SURVEY.instantiate()
	add_child_autofree(survey)
	survey.set_physics_process(false)
	await get_tree().physics_frame


func test_real_walk_and_run_speeds() -> void:
	var actor: CaveExplorer = survey.player
	for run in [false, true]:
		for aim: Vector2 in [Vector2.RIGHT, Vector2(1, 1)]:
			actor.position = Vector2(140, 256)
			var start := actor.position
			var ticks := 10
			for i in ticks:
				await get_tree().physics_frame
				actor.advance(ActionCommand.new(&"player", &"run" if run else &"walk", aim, i), 1.0/60)
			var distance := start.distance_to(actor.position)
			assert_almost_eq(distance * 60 / ticks, 130.0 if run else 90.0, 0.1)
			assert_true(actor.facing in [Vector2.RIGHT, Vector2.DOWN])


func test_input_dead_zone_and_normalized_aim() -> void:
	Input.action_press("walk_left", 0.15)
	assert_eq(CaveExplorer.read_command().direction, Vector2.ZERO)
	Input.action_press("walk_left")
	Input.action_press("walk_up")
	Input.action_press("run")
	var command := CaveExplorer.read_command()
	Input.action_release("walk_up")
	Input.action_release("walk_left")
	Input.action_release("run")
	assert_eq(command.action_id, &"run")
	assert_almost_eq(command.direction.length(), 1.0, 0.0001)
	assert_true(command.direction.x < 0 and command.direction.y < 0)


func test_solid_water_and_clear_bridge() -> void:
	var actor: CaveExplorer = survey.player
	actor.position = Vector2(304, 240)
	for tick in 16:
		await get_tree().physics_frame
		actor.advance(ActionCommand.new(&"player", &"run", Vector2.RIGHT, tick), 1.0/60)
	assert_between(actor.position.x, 313.0, 314.1)
	actor.position = Vector2(304, 272)
	for tick in 16:
		await get_tree().physics_frame
		actor.advance(ActionCommand.new(&"player", &"run", Vector2.RIGHT, tick), 1.0/60)
	assert_gt(actor.position.x, 335.0)


func test_graph_direction_and_gates() -> void:
	assert_false(Registry.can_travel("modern_world", "cave_entry", ["prologue"]))
	assert_true(Registry.can_travel("modern_world", "cave_entry", ["prologue", "c1"]))
	assert_false(Registry.can_travel("cave_entry", "modern_world", ["prologue", "c1"]))
	assert_false(Registry.can_travel("goblin_village", "council", ["c2"]))
	assert_false(Registry.can_travel("council", "developer_room", ["epilogue"]))
	assert_true(Registry.can_travel("council", "developer_room", ["epilogue"], true))
	assert_false(Registry.can_travel("cave_entry", "veldora_chamber", ["c1"]))


func test_all_markers_reachable_and_safe() -> void:
	for id: String in survey.ROOMS:
		survey._enter(id)
		await get_tree().physics_frame
		var map: CaveMap = survey.room
		var definition := Registry.lookup("maps", id)
		assert_eq(map.size.x, int(definition.field("width_tiles")) * 16)
		assert_eq(map.size.y, int(definition.field("height_tiles")) * 16)
		for mark: String in ["E", "+", "*", ">"]:
			assert_true(map.points.has(mark))
		var start := Vector2i(map.points["E"] / 16)
		for mark: String in map.points:
			var path := map.grid.get_id_path(start, Vector2i(map.points[mark] / 16))
			assert_gt(path.size(), 0, id + " " + mark)
			assert_lt(path.size() * 16 / CaveExplorer.WALK, 90.0)
			var pose := Transform2D(0, map.points[mark])
			assert_false(survey.player.test_move(pose, Vector2.ZERO), id + " " + mark)
		for source: String in [map.west, map.east]:
			var spawn := map.spawn_from(source)
			assert_eq(map.nearest(spawn), "")
			assert_false(survey.player.test_move(Transform2D(0, spawn), Vector2.ZERO))
		if id != "veldora_chamber":
			var blocked := AStarGrid2D.new()
			blocked.region = map.grid.region
			blocked.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_NEVER
			blocked.update()
			for y in blocked.region.size.y:
				for x in blocked.region.size.x:
					blocked.set_point_solid(Vector2i(x,y), not map.walkable(Vector2i(x,y), false))
			assert_true(blocked.get_id_path(start, Vector2i(map.points["*"] / 16)).is_empty(), id)


func test_transitions_discoveries_and_return() -> void:
	var state := GameState.state.duplicate(true)
	for id: String in survey.ROOMS:
		assert_eq(survey.room.map_id, id)
		survey.player.position = survey.room.points["*"]
		survey.interact()
		survey.interact()
		if id == "cave_pool":
			survey.player.position = survey.room.points["+"]
			survey.interact()
		survey.player.position = survey.room.points[">"]
		survey.interact()
		await wait_until(func(): return not survey.changing, 2.0)
	assert_eq(survey.found.size(), 4)
	assert_eq(survey.room.map_id, "veldora_chamber")
	assert_string_contains(survey.hud.hint, "sealed")
	for id: String in ["cave_depths", "cave_pool", "cave_entry"]:
		survey.player.position = survey.room.points["<"]
		survey.interact()
		await wait_until(func(): return not survey.changing, 2.0)
		assert_eq(survey.room.map_id, id)
		assert_eq(survey.room.nearest(survey.player.position), "")
	await survey._transfer(survey.anchor, true)
	assert_eq(survey.room.map_id, "cave_pool")
	assert_eq(survey.player.position, survey.room.points["+"])
	assert_eq(GameState.state, state)


func test_camera_and_pause_boundary() -> void:
	for p in [Vector2(0,0), Vector2(401.3,214.7), Vector2(767,511)]:
		survey.player.position = p
		survey._follow(0.1, true)
		assert_eq(survey.camera.position, p.clamp(Vector2(240,135),Vector2(528,377)).round())
	var event := InputEventAction.new()
	event.action = "map"
	event.pressed = true
	survey._input(event)
	assert_eq(survey.hud.selection, 0)
	var before: Vector2 = survey.player.position
	Input.action_press("walk_right")
	survey._physics_process(1.0/60)
	Input.action_release("walk_right")
	assert_eq(survey.player.position, before)


func test_narrow_passage_assist_under_physics() -> void:
	var actor: CaveExplorer = survey.player
	actor.position = Vector2(176, 180)
	for tick in 38:
		await get_tree().physics_frame
		var aim: Vector2 = survey.room.guide_slime(actor.position, Vector2.UP)
		actor.advance(ActionCommand.new(&"player", &"run", aim, tick), 1.0/60)
	assert_lt(actor.position.y, 121.0)
	assert_between(actor.position.x, 182.0, 186.0)
