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
