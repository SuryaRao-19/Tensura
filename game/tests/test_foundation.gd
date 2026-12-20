extends GutTest

var saves: Node
var fixture: Dictionary


func before_each() -> void:
	saves = load("res://services/save_service.gd").new()
	saves.directory = "user://m01_tests/%s_%s" % [Time.get_ticks_usec(), saves.get_instance_id()]
	add_child_autofree(saves)
	GameState.state = GameState.initial()
	GameState.checkpoint_safe = true
	fixture = JSON.parse_string(FileAccess.get_file_as_string(Registry.CATALOG))


func after_each() -> void:
	GameState.checkpoint_safe = false
	GameState.state = GameState.initial()


func test_registry_shape_and_immutable_fields() -> void:
	assert_eq(Registry.count("maps"), 24)
	assert_eq(Registry.count("characters"), 21)
	assert_eq(Registry.count("skills"), 30)
	assert_true(Registry.lookup("maps", "cave_entry").field("layers").is_read_only())
	assert_eq(GameState.state.skills, [])
	assert_eq(GameState.state.forms, [])


func test_duplicate_ids_are_atomic() -> void:
	fixture.skills.append(fixture.skills[0])
	assert_string_contains(Registry.load_catalog(fixture), "Duplicate")
	assert_eq(Registry.count("skills"), 30)


func test_dangling_portal_and_skill_rejected() -> void:
	fixture.world.edges[0].b = "unknown"
	assert_eq(Registry.load_catalog(fixture), "Dangling portal")
	fixture.world.edges[0].b = "cave_entry"
	fixture.skills[0].unlock_chapter = "missing"
	assert_string_contains(Registry.load_catalog(fixture), "Invalid skill")


func test_invalid_entry_rejected() -> void:
	fixture.chapters[0].entry_map = "orc_arena"
	assert_string_contains(Registry.load_catalog(fixture), "Invalid chapter entry")


func test_local_command_and_route_boundary() -> void:
	var command := ActionCommand.new(&"player", &"aim", Vector2(1, 1), 15)
	assert_almost_eq(command.direction.length(), 1.0, 0.0001)
	assert_eq(command.tick, 15)
	assert_eq(SceneRouter.go(&"unknown"), ERR_DOES_NOT_EXIST)


func test_safe_five_slots_only() -> void:
	assert_eq(saves.store(0), ERR_INVALID_PARAMETER)
	assert_eq(saves.store(6), ERR_INVALID_PARAMETER)
	for slot in range(1, 6):
		GameState.state.playtime = slot
		assert_eq(saves.store(slot), OK)
	assert_eq(saves.load_slot(2), OK)
	assert_eq(int(GameState.state.playtime), 2)
	assert_eq(saves.store(2), ERR_BUSY)


func _write(file: String, content: String) -> void:
	var stream := FileAccess.open(file, FileAccess.WRITE)
	stream.store_string(content)
	stream.close()


func test_torn_write_and_explicit_recovery() -> void:
	assert_eq(saves.store(1), OK)
	GameState.state.player.hp = 15
	assert_eq(saves.store(1), OK)
	_write(saves.path(1) + ".tmp", "{")
	assert_eq(saves.load_slot(1), OK)
	assert_eq(int(GameState.state.player.hp), 15)
	_write(saves.path(1), "{}")
	assert_eq(saves.load_slot(1), ERR_FILE_CORRUPT)
	assert_eq(int(GameState.state.player.hp), 15)
	assert_eq(saves.load_slot(1, true), OK)
	assert_eq(int(GameState.state.player.hp), 100)


func test_newer_save_preserved() -> void:
	assert_eq(saves.store(3), OK)
	var future := GameState.snapshot(3)
	future.schema_version = 99
	_write(saves.path(3), JSON.stringify(future))
	assert_eq(saves.load_slot(3), ERR_FILE_CORRUPT)
	assert_eq(saves.store(3), ERR_FILE_CORRUPT)
	assert_eq(FileAccess.get_file_as_string(saves.path(3)), JSON.stringify(future))


func test_v1_migration() -> void:
	assert_eq(saves.store(1), OK)
	var old := GameState.snapshot(1)
	old.schema_version = 1
	old.erase("playtime")
	_write(saves.path(1), JSON.stringify(old))
	assert_eq(saves.load_slot(1), OK)
	assert_eq(int(GameState.state.schema_version), GameState.SCHEMA)
	assert_eq(int(GameState.state.playtime), 0)


func test_invalid_checkpoint_does_not_replace_primary() -> void:
	assert_eq(saves.store(4), OK)
	GameState.state.map_id = "not_a_map"
	assert_eq(saves.store(4), ERR_INVALID_DATA)
	GameState.state.map_id = "modern_world"
	GameState.state.playtime = 0.5
	assert_eq(saves.store(4), ERR_INVALID_DATA)
	GameState.state.playtime = 0
	GameState.state.forms = ["human"]
	assert_eq(saves.store(4), ERR_INVALID_DATA)
	assert_eq(saves.load_slot(4), OK)
	assert_eq(GameState.state.forms, [])


func test_dialogue_branches() -> void:
	var adapter := DialogueAdapter.new()
	var resource: DialogueResource = load("res://tests/branch.dialogue")
	var opening := await adapter.opening(resource, "start")
	assert_eq(opening.responses.size(), 2)
	assert_null(await adapter.choose(resource, opening, -1))
	var read := await adapter.choose(resource, opening, 0)
	var leave := await adapter.choose(resource, opening, 1)
	assert_eq(read.text, "Record opened.")
	assert_eq(leave.text, "Record sealed.")


func test_wrong_slot_and_invalid_json_do_not_change_state() -> void:
	assert_eq(saves.store(1), OK)
	_write(saves.path(1), JSON.stringify(GameState.snapshot(2)))
	assert_eq(saves.load_slot(1), ERR_FILE_CORRUPT)
	_write(saves.path(1), "{")
	assert_eq(saves.load_slot(1), ERR_FILE_CORRUPT)
	assert_eq(saves.slot_status(1), "Unreadable")
	assert_eq(GameState.state, GameState.initial())


func test_unknown_ids_and_invalid_schema_types() -> void:
	assert_eq(saves.store(2), OK)
	for field: String in ["schema_version", "chapter_id", "spawn_id"]:
		var bad := GameState.snapshot(2)
		bad[field] = "unknown"
		_write(saves.path(2), JSON.stringify(bad))
		assert_eq(saves.load_slot(2), ERR_FILE_CORRUPT)
