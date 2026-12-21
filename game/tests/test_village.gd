extends GutTest
const P := preload("res://settlement/village_plan.gd")
const HUB := preload("res://world/maps/goblin_village.tscn")


func _path() -> String:
	return "user://test_town_%d.json"%Time.get_ticks_usec()


func _finish(until := 7) -> Village:
	var v := Village.new()
	while v.step<until:
		assert_eq(v.event(P.EVENTS[v.step]),"")
		while v.need_build():
			var result := v.build(v.next_site())
			assert_eq(result,"")
			if result!="":
				return v
	return v


func _unchanged(v: Village,verb: String,id := "",n := 1) -> void:
	var old := v.snapshot()
	assert_ne(v.act(verb,id,n),"",verb+" should reject "+id)
	assert_eq(v.snapshot(),old)


func test_all_stages_need_no_coins_or_inventory_and_replay_safely() -> void:
	var v := Village.new()
	v.bag.clear()
	v.coins = 0
	v.outfit[4] = ""
	var stages := [0]
	for event: String in P.EVENTS:
		assert_eq(v.event(event),"")
		_unchanged(v,"event",event)
		while v.need_build():
			var site := v.next_site()
			assert_eq(v.build(site),"")
			_unchanged(v,"build",site)
			var saved := Village.decode(JSON.parse_string(JSON.stringify(v.snapshot())))
			assert_not_null(saved)
			if saved:
				assert_eq(saved.snapshot(),v.snapshot())
		if not v.stage() in stages:
			stages.append(v.stage())
		assert_eq(v.pledged(),Vector3i.ZERO)
	assert_eq(stages,[0,1,2,3,4])
	assert_eq(v.buildings.size(),12)
	assert_eq(v.coins,0)
	assert_true(v.bag.is_empty())


func test_story_requirements_and_postwar_name() -> void:
	var v := Village.new()
	_unchanged(v,"event","federation")
	_unchanged(v,"build","residence")
	v.event("wolf_named")
	_unchanged(v,"event","craftsmen_returned")
	_unchanged(v,"build","market")
	v = _finish(1)
	v.event("craftsmen_returned")
	_unchanged(v,"build","smithy")
	assert_eq(v.build("market"),"")
	assert_eq(v.build("workshop"),"")
	assert_eq(v.build("smithy"),"")
	assert_eq(v.stage(),2)
	assert_false("Shizu's mask" in v.keepsakes())
	assert_eq(v.event("shizu_complete"),"")
	assert_true("Shizu's mask" in v.keepsakes())
	_unchanged(v,"build","research")
	v = _finish(6)
	assert_eq(v.stage(),3)
	_unchanged(v,"treaty","river")
	assert_eq(v.event("federation"),"")
	assert_eq(v.stage(),4)


func test_fixed_prices_and_no_crafting_arbitrage() -> void:
	assert_eq(Goods.ITEMS.size(),62)
	assert_eq(Goods.RECIPES.size(),30)
	for id: String in Goods.ITEMS:
		assert_eq(Goods.price(id,true),floori(Goods.price(id)/2.0))
		assert_lt(Goods.price(id,true),Goods.price(id))
		if Goods.RECIPES.has(id):
			var bill := 0
			var inputs: Dictionary = Goods.RECIPES[id][1]
			for part: String in inputs:
				bill += Goods.price(part)*inputs[part]
			# This stronger inequality also covers every multi-recipe chain.
			assert_lte(Goods.price(id),bill,id)
			assert_true(P.SITES.has(Goods.RECIPES[id][0]))
	assert_eq(Goods.price("wood",true),2)


func test_resale_protected_items_and_failed_purchases() -> void:
	var v := _finish()
	var before := v.coins
	assert_eq(v.act("buy","wood",3),"")
	assert_eq(v.act("sell","wood",3),"")
	assert_eq(v.coins,before-9)
	for id: String in v.keepsakes():
		_unchanged(v,"sell",id)
		_unchanged(v,"deposit",id)
	_unchanged(v,"buy","ore",-1)
	_unchanged(v,"sell","grain",0)
	_unchanged(v,"buy","ore",99)
	_unchanged(v,"buy","ward")
	_unchanged(v,"sell","ore",3)
	v.coins = Village.CAP
	_unchanged(v,"sell","wood")


func test_full_bag_stack_caps_and_crafting_rollback() -> void:
	var v := _finish()
	v.bag.clear()
	for id: String in Goods.ITEMS:
		if id not in ["plank","fish"] and v.bag.size()<40:
			v.bag[id] = 3
	assert_eq(v.bag.size(),40)
	_unchanged(v,"craft","plank")
	_unchanged(v,"buy","fish")
	_unchanged(v,"gather","spring")
	v.bag.wood = 2
	assert_eq(v.act("craft","plank"),"")
	assert_eq(v.bag.size(),40)
	assert_false(v.bag.has("wood"))
	v.bag.ore = 99
	_unchanged(v,"buy","ore")
	v.bag.ingot = 99
	_unchanged(v,"craft","ingot")
	v.chest.ore = 99
	_unchanged(v,"deposit","ore")
	_unchanged(v,"withdraw","ore")


func test_each_recipe_crafts_once_and_never_without_inputs() -> void:
	var v := _finish()
	for id: String in Goods.RECIPES:
		v.bag.clear()
		_unchanged(v,"craft",id)
		v.bag.assign(Goods.RECIPES[id][1])
		assert_eq(v.act("craft",id),"")
		assert_eq(v.bag,{id:1})


func test_gear_upgrades_enchantments_and_drills() -> void:
	var v := _finish(2)
	v.bag = {"sword":1,"steel":1,"coal":1,"ink":1,"crystal":1}
	_unchanged(v,"equip","sword")
	_unchanged(v,"craft","rune_blade")
	var later := _finish()
	later.bag.assign(v.bag)
	assert_eq(later.act("craft","katana"),"")
	assert_eq(later.act("craft","rune_blade"),"")
	assert_eq(later.act("equip","rune_blade"),"")
	assert_eq(later.power(),20)
	var plain := _finish()
	assert_eq(plain.act("drill"),"")
	assert_eq(later.act("drill"),"")
	assert_gt(later.health,plain.health)
	assert_eq(later.act("remove","Blade"),"")
	assert_eq(later.bag.rune_blade,1)
	assert_eq(later.act("rest"),"")
	assert_eq(later.health,100)


func test_quick_items_do_not_duplicate_through_storage() -> void:
	var v := _finish()
	_unchanged(v,"use","salve")
	v.act("drill")
	var hp := v.health
	assert_eq(v.act("use","salve"),"")
	assert_eq(v.health,hp+15)
	assert_eq(v.act("deposit","salve"),"")
	assert_eq(v.outfit[4],"")
	assert_false(v.bag.has("salve"))
	assert_eq(v.act("withdraw","salve"),"")
	assert_eq(v.bag.salve,1)
	assert_eq(v.act("equip","salve"),"")
	assert_eq(v.act("use","salve"),"")
	assert_eq(v.outfit[4],"")
	assert_eq(v.health,100)


func test_recruitment_jobs_regions_and_passive_output() -> void:
	var v := Village.new()
	_unchanged(v,"family")
	_unchanged(v,"job","watch")
	_unchanged(v,"gather","marsh")
	v = _finish(1)
	var count := v.population()
	assert_eq(v.act("family"),"")
	assert_eq(v.population(),count+3)
	assert_eq(v.act("job","grower"),"")
	_unchanged(v,"job","watch")
	assert_eq(v.act("gather","grove"),"")
	assert_eq(v.bag.grain,3)
	assert_false(v.bag.has("honey"))
	assert_eq(v.act("forage","grove"),"")
	assert_eq(v.bag.honey,1)
	assert_eq(v.act("job","grower"),"")
	var defense := v.defense()
	assert_eq(v.act("job","watch"),"")
	assert_gt(v.defense(),defense)
	_unchanged(v,"gather","ridge")
	v = _finish(5)
	assert_eq(v.act("gather","marsh"),"")
	assert_eq(v.bag.scale,1)


func test_reputation_only_changes_stock_and_dialogue() -> void:
	var v := _finish()
	var initial := v.snapshot()
	assert_false("bloom" in v.stock())
	v.bag.fish = 2
	assert_eq(v.act("order","grain"),"")
	_unchanged(v,"order","grain")
	assert_eq(v.act("order","fish"),"")
	assert_true("bloom" in v.stock())
	for field in ["coins","health","trips","drills","step","families","jobs","buildings"]:
		assert_eq(v.snapshot()[field],initial[field])
	assert_eq(v.act("treaty","river"),"")
	assert_true("cord" in v.stock())
	assert_eq(v.act("treaty","forge"),"")
	assert_false("cord" in v.stock())
	assert_true("steel" in v.stock())


func test_profile_rejects_forged_state() -> void:
	var original := Village.new()
	for patch: Dictionary in [{"coins":-1},{"step":1.2},{"buildings":{"storage":3}},
		{"step":7},{"jobs":["watch"]},{"chest":{"wood":1}},{"bag":{"stone":100}},
		{"outfit":["","","","","potion"]},{"trade":"forge"},{"renown":3},{"health":0},
		{"families":1},{"bag":{"fake":3}},{"version":2},{"drills":null},{"outfit":[]},{"extra":0}]:
		var data := original.snapshot()
		data.merge(patch,true)
		assert_null(Village.decode(data),str(patch))
	var full := _finish().snapshot()
	full.buildings.erase("workshop")
	assert_null(Village.decode(full))


func test_atomic_write_and_explicit_recovery() -> void:
	var save := VillageSave.new()
	save.path = _path()
	assert_eq(save.run("event","wolf_named"),"")
	assert_eq(save.run("build","residence"),"")
	var valid := save.current.snapshot()
	var disk := FileAccess.get_file_as_string(save.path)
	assert_ne(save.run("build","market"),"")
	assert_eq(save.current.snapshot(),valid)
	assert_eq(FileAccess.get_file_as_string(save.path),disk)
	var file := FileAccess.open(save.path,FileAccess.WRITE)
	file.store_string("{}")
	file.close()
	save.load_profile()
	assert_true(save.recovery)
	assert_ne(save.run("build","farm"),"")
	assert_eq(FileAccess.get_file_as_string(save.path),"{}")
	assert_eq(save.run("recover"),"")
	assert_eq(save.current.step,1)
	assert_true(save.current.buildings.is_empty())
	assert_not_null(save.read(save.path+".bak"))
	save.path = _path()+"/missing.json"
	assert_ne(save.run("build","farm"),"")
	assert_true(save.current.buildings.is_empty())


func test_hub_paths_and_campaign_isolation() -> void:
	var previous := GameState.state.duplicate(true)
	var hub := HUB.instantiate()
	hub.save.path = _path()
	add_child_autofree(hub)
	hub.set_physics_process(false)
	assert_eq(hub.grid.region.size,Vector2i(64,48))
	var start := Vector2i(hub.player.position/16)
	for site: String in hub.SITES:
		var target := Vector2i(hub.SITES[site]/16)+Vector2i.DOWN
		assert_false(hub.grid.get_id_path(start,target).is_empty(),site)
		assert_true(hub.grid.is_point_solid(target-2*Vector2i.DOWN))
	for pos: Vector2 in hub.POSTS.values():
		assert_false(hub.grid.get_id_path(start,Vector2i(pos/16)).is_empty(),str(pos))
	assert_false(hub.people.Ranga.visible)
	assert_false(hub.people.Kaijin.visible)
	hub.ledger.open(0)
	hub.ledger.choose()
	assert_eq(hub.save.current.step,0)
	hub.ledger.choose()
	assert_eq(hub.save.current.step,1)
	hub.ledger.choose()
	hub.ledger.choose()
	assert_true(hub.people.Ranga.visible)
	assert_eq(GameState.state,previous)


func test_empty_quick_slot_stays_empty_on_disk() -> void:
	var save := VillageSave.new()
	save.path = _path()
	assert_eq(save.run("remove","Quick"),"")
	save.load_profile()
	assert_false(save.damaged)
	assert_eq(save.current.outfit[4],"")
	assert_eq(save.current.bag.salve,2)
	assert_eq(save.run("equip","salve"),"")
	assert_eq(save.run("event","wolf_named"),"")
	assert_eq(save.run("build","residence"),"")
	assert_eq(save.run("build","stable"),"")
	assert_eq(save.run("build","farm"),"")
	assert_eq(save.run("event","craftsmen_returned"),"")
	assert_eq(save.run("build","market"),"")
	assert_eq(save.run("sell","salve",2),"")
	save.load_profile()
	assert_eq(save.current.outfit[4],"")
	assert_false(save.current.bag.has("salve"))


func test_every_item_obtainable_from_work_stock_or_recipes() -> void:
	var v := _finish()
	var reachable := v.stock()
	for area: String in P.AREAS:
		reachable.append_array(v.harvest(area,true).keys())
	for id: String in P.ORDERS:
		assert_true(id in reachable or id in Goods.RECIPES)
		v.bag[id] = 2
		assert_eq(v.act("order",id),"")
	reachable.append_array(v.stock())
	for id: String in Goods.RECIPES:
		for ingredient: String in Goods.RECIPES[id][1]:
			assert_true(ingredient in reachable,ingredient)
		reachable.append(id)
	for id: String in Goods.ITEMS:
		assert_true(id in reachable,id)
	assert_eq(v.renown,4)
	_unchanged(v,"order","bread")
