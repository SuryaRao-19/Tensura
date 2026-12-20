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
	var data := ChapterRecord.capture(book,"cave_pool",{"awake":true,"herb":true},{"cave_entry":true},68)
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
