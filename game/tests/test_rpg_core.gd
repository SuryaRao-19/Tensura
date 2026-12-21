extends GutTest

const P := preload("res://rpg/player_progression.gd")


func test_curve_and_bounded_progression() -> void:
	var p := P.initial()
	assert_eq(P.xp_to_next(1),73)
	assert_eq(P.xp_to_next(5),305)
	assert_eq(P.xp_to_next(10),865)
	assert_eq(P.gain_xp(p,190),2)
	assert_eq([p.xp,p.stat_points,p.skill_points],[4,6,2])
	assert_true(P.spend(p,"predator",[]))
	assert_eq(p.gluttony_rank,2)
	assert_eq(P.gain_xp(p,999999),47)
	assert_eq([p.level,p.xp,p.stat_points,p.skill_points],[50,0,147,48])
	assert_eq(P.gain_xp(p,10),0)
	assert_eq(P.decode(p,["water_blade"],[]),p)


func test_stats_forms_and_absorption() -> void:
	var p := P.initial()
	P.gain_xp(p,200)
	for id: String in p.stats:
		assert_true(P.spend(p,id,[]))
	p.equipped.weapon = "katana"
	var before := p.duplicate(true)
	var human := P.compute_stats(p,"human")
	var slime := P.compute_stats(p)
	assert_eq([human.max_hp,human.max_mp,human.max_stamina,human.melee],[112,50,110.5,12.5])
	assert_gt(human.attack_speed,slime.attack_speed)
	assert_gt(human.crit,slime.crit)
	assert_eq(slime.magic_resist,0.2)
	assert_eq(P.restore(human,1,"normal"),Vector2i(9,7))
	assert_eq(P.restore(slime,1,"normal"),Vector2i(11,8))
	assert_eq(P.restore(slime,5,"boss"),Vector2i(78,55))
	assert_eq(p,before)
	p.equipped.accessory = "gluttony_fang"
	assert_gt(P.restore(P.compute_stats(p),1,"normal").x,11)


func test_shields_and_mana_boost() -> void:
	var p := P.initial()
	for id: String in P.SHIELDS:
		p.equipped.shield = id
		var s := P.compute_stats(p)
		assert_eq(s.block,P.SHIELDS[id][0])
		assert_almost_eq(P.compute_stats(p,"human").parry,s.parry*1.2,0.00001)
	assert_eq(P.compute_stats(p).stability,50)
	p.equipped.accessory = "mana_crest"
	var boosted := P.compute_stats(p)
	assert_eq(boosted.max_mp,65)
	assert_almost_eq(boosted.mana_boost*100,115.0,0.001)


func test_trade_and_equipment_rollback() -> void:
	var p := P.initial()
	var bag := {"herb":99,"knife":99,"sword":1}
	var before := bag.duplicate()
	for id: String in Goods.ITEMS:
		assert_eq(Goods.price(id,true),floori(Goods.price(id)/2.0))
	assert_ne(P.trade(p,bag,["herb"],"herb"),"")
	assert_ne(P.trade(p,bag,["katana"],"katana"),"")
	assert_ne(P.trade(p,bag,[],"ore",true),"")
	assert_ne(P.equip(p,bag,"weapon","sword"),"")
	assert_ne(P.equip(p,bag,"shield","sword"),"")
	assert_eq(bag,before)
	assert_eq(p,P.initial())
	assert_eq(P.trade(p,bag,["mana_tonic"],"mana_tonic"),"")
	assert_eq(P.trade(p,bag,[],"mana_tonic",true),"")
	assert_eq(p.coins,28)


func test_legacy_slot_migration_and_malformed_rpg() -> void:
	var data := ChapterRecord.capture(SkillBook.new(),"cave_entry",{"awake":true},{},1)
	data.slot = 1
	var file := "user://rpg-migration.json"
	assert_eq(SaveService._write_verified(file,data,1),OK)
	assert_eq(SaveService._decode(file,1).rpg,P.initial())
	for bad: Variant in [null,[],{"level":51},{"xp":73},{"coins":-1},{"stats":{"strength":1}},
			{"equipped":{"armor":"knife"}},{"hotbar":["water_blade","","","",5]},
			{"skill_ranks":{"predator":2}},{"last_shrine":"future"},{"stat_points":2.5}]:
		data.rpg = bad
		assert_eq(SaveService._write_verified(file,data,1),ERR_INVALID_DATA)
	DirAccess.remove_absolute(file)
