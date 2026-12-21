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


func _fight() -> Encounter:
	var world := preload("res://world/exploration.tscn").instantiate()
	add_child_autofree(world)
	world.set_physics_process(false)
	var fight: Encounter = world.battle
	fight.flow = CombatFlow.new(fight,P.initial())
	return fight


func test_stamina_parry_counter_and_exhaustion() -> void:
	var f := _fight()
	var h := f.hero
	h.step(0.016,true)
	f._receive(f.foes[0],18,f.foes[0].position)
	assert_gt(h.hitstop,0.0)
	var frozen := f.foes[0].timer
	f.step(ActionCommand.new(&"player",&"move",Vector2.ZERO,2),0.016,false)
	assert_eq(f.foes[0].timer,frozen)
	assert_eq(f.foes[0].mode,CaveEnemy.Mode.STAGGER)
	h.queue(ActionCommand.new(&"player",&"light",Vector2.RIGHT,1))
	h.step(0.016,false)
	assert_true(h.strike.predator)
	h.strike.advance(0.11)
	f.skills.book.mp = 0
	assert_true(f.resolve_hit(f.foes[0],h.strike))
	assert_eq(f.skills.book.mp,18.0)
	assert_lt(h.stamina,100.0)
	h.strike = null
	h.stamina = 1.0
	f.command(&"dodge",Vector2.RIGHT)
	h.step(0.016,false)
	assert_false(h.evading())
	h.stamina = 80.0
	h.step(0.016,false)
	assert_true(h.evading())


func test_predator_grants_once_for_kill_and_live_absorption() -> void:
	var f := _fight()
	var foe := f.foes[0]
	f.hero.hp = 40
	f.skills.book.mp = 0
	f.player.position = foe.position
	foe.hp = 1
	f.skills.consume()
	f.flow.kill(foe)
	assert_eq([f.flow.p.xp,f.flow.p.coins,f.flow.p.cargo.herb],[25,48,1])
	assert_eq([f.hero.hp,f.skills.book.mp],[50,7.0])
	f.flow.p.cargo.herb = 99
	assert_true(f.resolve_hit(f.foes[1],f.skills._strike("water_blade",200,false)))
	assert_eq([f.flow.p.xp,f.flow.p.coins,f.flow.p.cargo.herb],[50,59,99])


func test_fifth_slot_and_elemental_reactions() -> void:
	var f := _fight()
	var b := f.skills.book
	b.journey = true
	for id in ["lightning_arc","fire_bolt","sticky_thread","acid_shot"]:
		b._learn(id,false)
	assert_eq(b.bar()[4],"acid_shot")
	var foe := f.foes[0]
	foe.hp = 500
	foe.position = f.player.position+Vector2(12,0)
	assert_eq(f.skills.cast(4,Vector2.RIGHT),"Acid Shot")
	assert_gt(foe.acid,0.0)
	f.resolve_hit(foe,f.skills._strike("body_slam",2,false))
	assert_eq(foe.shred,5.0)
	foe.soaked = 2
	f.resolve_hit(foe,f.skills._strike("lightning_arc",3,false))
	assert_eq(foe.timer,1.2)
	foe.bound = 2
	f.resolve_hit(foe,f.skills._strike("fire_bolt",3,false))
	assert_eq(foe.scorch,3)
	assert_true(b.equip(4,"water_blade"))
	assert_eq(b.active[0],"acid_shot")

func _menu(f: Encounter, save: Callable, site := "cave_entry") -> RestShrine:
	var menu := RestShrine.new()
	menu.install(self)
	menu.open(f.flow.p,f.skills.book,f,null,site,["cave_entry","cave_pool"],save,
		func(id: String): return id=="cave_pool")
	return menu


func test_shrine_commit_refill_respawn_and_travel() -> void:
	var f := _fight()
	var p := f.flow.p
	P.gain_xp(p,75)
	p.potion_charges = 0
	f.hero.hp = 10
	f.skills.book.mp = 0
	f.hero.stamina = 1
	f.foes[0].hp = 0
	f.foes[1].miniboss = true
	f.foes[1].hp = 0
	var menu := _menu(f,func(resting: bool):
		if resting:
			f.rest()
		return true)
	menu.choose("Rest and save")
	assert_eq([f.hero.hp,f.skills.book.mp,f.hero.stamina,p.potion_charges],[100,40.0,100.0,3])
	assert_eq(f.foes[0].hp,f.foes[0].maximum)
	assert_eq(f.foes[1].hp,0)
	menu._select(1)
	menu.choose("vitality")
	assert_eq(f.hero.max_hp(),112)
	menu._select(2)
	menu.choose("predator")
	assert_eq(p.gluttony_rank,2)
	menu._select(3)
	assert_eq(menu.rows,[])
	p.shrines_discovered.append("cave_pool")
	menu._select(3)
	assert_eq(menu.rows,["cave_pool"])
	menu.choose("cave_pool")
	assert_false(menu.visible)
	menu.free()


func test_shop_pages_equipment_and_restore_on_failed_save() -> void:
	var f := _fight()
	var p := f.flow.p
	p.coins = 900
	var failed := _menu(f,func(_resting: bool): return false)
	var before := p.duplicate(true)
	failed._select(7)
	failed.choose("iron_shield")
	assert_eq(p,before)
	assert_string_contains(failed.message,"rolled back")
	failed.free()
	var menu := _menu(f,func(_resting: bool): return true)
	for i in range(6,10):
		menu._select(i)
		assert_not_null(menu.portrait)
		assert_gt(menu.rows.size(),3)
		await get_tree().process_frame
	menu._select(8)
	menu.choose("mana_crest")
	menu._select(4)
	menu.choose("accessory")
	menu.choose("mana_crest")
	assert_eq(f.skills.book.max_mp,65)
	assert_false(p.cargo.has("mana_crest"))
	menu._select(6)
	menu.choose("mana_elixir")
	menu._select(5)
	menu.choose("mana_elixir")
	assert_eq(f.skills.book.mp,65.0)
	assert_eq(f.flow.spirit_time,20.0)
	menu.free()


func test_unified_campaign_stage_and_title_routes() -> void:
	var title := preload("res://ui/title.tscn").instantiate()
	add_child_autofree(title)
	for button: Button in title.items:
		assert_false("Play " in button.text or "Practice" in button.text)
	title.items[1].pressed.emit()
	# Title swaps pages with queue_free. Allow the frame to retire the old controls.
	await get_tree().process_frame
	assert_eq(title.page,"guide")
	var room := preload("res://world/maps/jura_path.tscn").instantiate()
	add_child_autofree(room)
	var player := CaveExplorer.new()
	room.actors.add_child(player)
	var original: Dictionary = room.points.duplicate()
	var stage := CampaignStage.mount(room,player,room.actors,room.points.E,"jura")
	assert_true(room.actors.y_sort_enabled)
	assert_true(player.campaign_art)
	assert_eq(room.points,original)
	assert_eq(stage.pins[0].position,room.points.E)
	assert_gt(stage.pins.size(),1)
	var axis := Vector3.UP.rotated(Vector3.RIGHT,-CampaignStage.TILT)
	for point: Vector2 in room.points.values():
		var pos := CampaignStage.project(point)
		assert_almost_eq(pos.x*CampaignStage.SCALE,point.x,0.001)
		assert_almost_eq(-pos.dot(axis)*CampaignStage.SCALE,point.y,0.001)
	assert_ne(RoadArt.bend(180),RoadArt.bend(230))
	assert_eq(AnimePortraits.resolve("Ifrit",28),AnimePortraits.resolve("Ifrit"))
	assert_null(AnimePortraits.resolve("Geld",26))
	assert_not_null(AnimePortraits.resolve("Treyni"))
	assert_not_null(AnimePortraits.resolve("Kaijin"))


func test_combo_counter_decals_cap_and_new_sfx_cues() -> void:
	for cue: String in ["absorb", "levelup", "coin", "synergy", "guard"]:
		assert_true(CombatCues.CUES.has(cue), cue)
		var wav := CombatCues.synthesize(CombatCues.CUES[cue])
		assert_gt(wav.data.size(), 1000, cue)
	var f := _fight()
	var foe := f.foes[0]
	for i in 22:
		f.flow.decal("scorch", foe.position, 4.0)
	assert_eq(f.flow.decals.size(), CombatFlow.MAX_DECALS)
	var before_mp: float = f.skills.book.mp
	f.skills.book.mp = 0.0
	f.flow.landed(foe, Strike.new(1, &"hero", Vector2.RIGHT, Vector3(0.1, 0.1, 0.1), 5, 30))
	f.flow.landed(foe, Strike.new(2, &"hero", Vector2.RIGHT, Vector3(0.1, 0.1, 0.1), 5, 30))
	assert_eq(f.flow.combo_hits, 2)
	assert_gt(f.skills.book.mp, 0.0)
	f.flow.tick(3.0, false)
	assert_eq(f.flow.combo_hits, 0)
	f.skills.book.mp = before_mp


func test_shrine_codex_lists_13_portraits_and_shows_bond_quote() -> void:
	var f := _fight()
	var menu := RestShrine.new()
	var p := PlayerProgression.initial()
	menu.open(p, f.skills.book, f, null, "cave_entry", ["cave_entry"], func(_r: bool) -> bool: return true, func(_id: String) -> bool: return true)
	menu._select(11)
	assert_eq(menu.rows.size(), 13)
	menu.choose("shion")
	assert_string_contains(menu.message, "shields")
	assert_not_null(menu.portrait)
	assert_eq(AnimePortraits.role("Rigurd"), "Goblin King")
	menu.free()
