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
