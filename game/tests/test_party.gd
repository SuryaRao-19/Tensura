extends GutTest

const RUN := preload("res://party/party_run.tscn")


func _field(index := 0) -> Node:
	var game := RUN.instantiate()
	game.profile_path = "user://test_party_%d.json"%Time.get_ticks_usec()
	add_child_autofree(game)
	game.set_physics_process(false)
	game.party.invite(index)
	game.panel._close()
	return game


func _key(code: Key) -> InputEventKey:
	var event := InputEventKey.new()
	event.physical_keycode = code
	event.keycode = code
	event.pressed = true
	return event


func test_stories_never_inherit_practice_unlocks() -> void:
	var model := PartyBook.new(true)
	for i in 8:
		assert_false(model.invite(i))
	assert_false(model.equip(1,1))
	assert_false(model.edit("mask",1))
	assert_false(model.human_ready())
	model.chapter = "c2"
	assert_false(model.invite(0))
	model.flags.wolf_named = true
	assert_true(model.invite(0))
	assert_false(model.invite(1))
	model.flags.gobta_joined = true
	assert_true(model.invite(1))
	model.flags.ogres_named = true
	assert_false(model.invite(2))
	model.chapter = "c5"
	for i in range(2,7):
		assert_true(model.invite(i))
	model.flags.credits_seen = true
	assert_false(model.invite(7))
	model.chapter = "epilogue"
	assert_false(model.invite(7))
	model.flags.successor_verified = true
	assert_true(model.invite(7))
	assert_false(model.invite(8))


func test_old_chapter_and_bounded_style_round_trip() -> void:
	var old := ChapterRecord.capture(SkillBook.new(),"cave_entry",{"awake":true},{},22)
	assert_true(ChapterRecord.valid(JSON.parse_string(JSON.stringify(old))))
	var model := PartyBook.new(true)
	assert_true(model.edit("coat",5))
	assert_true(model.edit("aura",3))
	assert_false(model.edit("title",2))
	var data := ChapterRecord.capture(SkillBook.new(),"cave_entry",{"awake":true},{},22,model.style_snapshot())
	assert_true(ChapterRecord.valid(JSON.parse_string(JSON.stringify(data))))
	for forged in [{"coat":5,"aura":3,"title":0,"mask":1},{"coat":5,"aura":3,"title":2},
		{"coat":0.5,"aura":3,"title":0},null,"practice"]:
		data.equipment.style = forged
		assert_false(ChapterRecord.valid(JSON.parse_string(JSON.stringify(data))))


func test_equipment_never_depends_on_dyes() -> void:
	var b := PartyBook.new()
	assert_true(b.equip(0,2))
	assert_true(b.equip(1,1))
	assert_true(b.equip(2,1))
	assert_false(b.equip(3,1))
	assert_true(b.equip(3,2))
	assert_eq(b.stats(true),Vector3i(7,3,1))
	assert_eq(b.stats(false),Vector3i.ZERO)
	for key: String in PartyBook.STYLE:
		assert_true(b.edit(key,1))
		assert_eq(b.stats(true),Vector3i(7,3,1))
	b.flags.shizu_complete = false
	assert_false(b.equip(0,3))
	assert_eq(b.stats(true),Vector3i.ZERO)


func test_bond_objectives_and_rewards_are_unique() -> void:
	var g := _field()
	var b: PartyBook = g.party
	assert_false(b.edit("coat",8))
	assert_true(b.credit("cave_entry","link"))
	assert_false(b.credit("cave_entry","link"))
	assert_true(b.edit("coat",8))
	assert_true(b.edit("title",2))
	assert_false(b.edit("aura",4))
	assert_false(b.edit("coat",9))
	for foe in g.battle.foes:
		foe.hp = 0
	g._reward()
	g._reward()
	assert_eq(b.score(0),2)
	assert_true(b.edit("aura",4))
	g.panel.tab = 1
	g.panel.change(1)
	g.panel.change(1)
	g.panel.change(1)
	assert_eq(b.talked(0),2)
	assert_true(b.edit("coat",9))
	b.invite(1)
	g._reward()
	assert_eq(b.score(1),0)


func test_three_presets_and_corrupt_backup_handling() -> void:
	var g := _field()
	var b: PartyBook = g.party
	for i in 3:
		b.invite(i)
		b.charms[i] = i
		b.equip(0,i)
		b.edit("coat",i)
		b.order = i
		assert_true(b.preset(i,true))
	assert_true(b.save(g.profile_path))
	var copy := PartyBook.read(g.profile_path)
	for i in 3:
		assert_true(copy.preset(i,false))
		assert_eq(copy.selected,i)
		assert_eq(copy.order,i)
		assert_eq(copy.gear[0],i)
		assert_eq(copy.look.coat,i)
		assert_eq(copy.charms[i],i)
	assert_not_null(PartyBook.read(g.profile_path+".bak"))
	var bad := FileAccess.open(g.profile_path,FileAccess.WRITE)
	bad.store_string("{}")
	bad.close()
	assert_false(b.save(g.profile_path))
	assert_eq(FileAccess.get_file_as_string(g.profile_path),"{}")


func test_invalid_kit_and_forged_marks_are_rejected() -> void:
	var b := PartyBook.new()
	b.invite(1)
	b.preset(0,true)
	var prior := b.kit()
	b.sets[0].gear = [1,2,3,3]
	assert_false(b.preset(0,false))
	assert_eq(b.kit(),prior)
	assert_null(PartyBook.decode(b.snapshot()))
	b.preset(0,true)
	for invalid in ["gobta/cave_entry/win","ranga/cave_pool/link","gobta/pit/clear"]:
		var data := b.snapshot()
		data.marks[invalid] = true
		assert_null(PartyBook.decode(data))
	var data := b.snapshot()
	data.current.member = "geld_successor"
	assert_null(PartyBook.decode(data))
	data = b.snapshot()
	data.talks["gobta"] = 2
	assert_null(PartyBook.decode(data))


func test_linked_support_has_one_clock_and_no_player_hitstop() -> void:
	var g := _field()
	var battle: Encounter = g.battle
	var ally := battle.partner
	var foe := battle.foes[0]
	foe.position = g.player.position+Vector2(26,0)
	var attack := Strike.new(1,&"hero",Vector2.RIGHT,Vector3(0,0.1,0),1,35)
	attack.advance(0)
	assert_true(battle.resolve_hit(foe,attack))
	assert_gt(ally.window,1.5)
	battle.hero.hitstop = 0
	var before := foe.hp
	assert_true(ally.support().begins_with("Linked"))
	assert_lt(foe.hp,before)
	assert_eq(battle.hero.hitstop,0.0)
	assert_eq(g.party.score(0),1)
	g.party.invite(6)
	ally.choose()
	assert_eq(ally.support(),"Support recharging")
	g._enter("serpent_pit")
	assert_eq(g.party.cooldown,PartyBook.COOLDOWN)
	g.battle.partner.step(8)
	assert_eq(g.battle.partner.support(),"Lotus Ward")
	assert_eq(g.battle.skills.barrier,14)
	await get_tree().process_frame


func test_hold_follow_recovery_and_nonblocking_actor() -> void:
	var g := _field()
	var ally: Partner = g.battle.partner
	assert_false(is_instance_of(ally,CollisionObject2D))
	ally.position = Vector2(208,272)
	g.party.order = 2
	ally.step(0.1)
	assert_eq(ally.position,Vector2(208,272))
	g.party.order = 0
	ally.step(0.1)
	assert_lt(ally.position.x,208.0)
	ally.position = Vector2(544,272)
	ally.step(0.1)
	assert_true(ally.safe(ally.position))
	assert_lt(ally.position.distance_to(g.player.position),80.0)


func test_rescue_hazard_recovery_and_charm() -> void:
	var g := _field()
	var ally: Partner = g.battle.partner
	g.party.charms[0] = 2
	g.battle.hazards.append({"pos":ally.position,"source":g.battle.foes[0],"v":Vector2.ZERO,"life":1.0,"amount":10})
	g.battle._hazards(0.01)
	assert_eq(ally.hp,53)
	assert_eq(g.battle.hero.hp,100)
	ally.invulnerable = 0
	ally.hurt(99)
	ally.step(2.1)
	assert_eq(ally.hp,0)
	g.party.charms[0] = 3
	assert_eq(ally.support(),"Rescued")
	assert_eq(ally.hp,40)
	ally.invulnerable = 0
	ally.hurt(99)
	g.battle.hazards.clear()
	ally.step(2.1)
	assert_eq(ally.hp,60)


func test_mount_form_menu_and_story_isolation() -> void:
	var previous := GameState.state.duplicate(true)
	var g := _field()
	g._ride()
	assert_true(g.party.mounted)
	assert_eq(g.player.collider.shape.radius,10.0)
	assert_false(g.battle.partner.visible)
	g._input(_key(KEY_C))
	assert_eq(g.book.form,"slime")
	g._ride()
	assert_eq(g.player.collider.shape.radius,6.0)
	g._input(_key(KEY_C))
	assert_eq(g.book.form,"human")
	assert_eq(g.player.collider.shape.radius,10.0)
	g._ride()
	assert_false(g.party.mounted)
	g._input(_key(KEY_P))
	assert_true(g.panel.visible)
	g.party.cooldown = 4.0
	g._physics_process(0.1)
	assert_eq(g.party.cooldown,4.0)
	g.panel._close()
	g.battle.foes[0].aggro = true
	g._input(_key(KEY_P))
	assert_false(g.panel.visible)
	assert_eq(GameState.state,previous)


func test_cast_uses_named_turns_and_unique_support() -> void:
	var g := _field()
	var atlas: StudyCatalog = g.player.costume.atlas
	var foe: CaveEnemy = g.battle.foes[0]
	foe.position = g.player.position+Vector2(26,0)
	for i in 8:
		var row: Dictionary = atlas.data.studies[PartyBook.STUDIES[i]]
		assert_eq(row.actor,PartyBook.CAST[i])
		if i in range(2,7):
			assert_eq(row.stage,"named")
		if i==7:
			continue
		g.party.invite(i)
		g.battle.partner.choose()
		g.party.cooldown = 0
		foe.hp = 300
		assert_eq(g.battle.partner.support(),PartyBook.MOVES[i])
		assert_lt(foe.hp,300)
		if i==4:
			assert_gt(foe.bound,2.0)


func test_ensemble_changes_and_reset_leave_stats_and_presets_alone() -> void:
	var g := _field()
	var b: PartyBook = g.party
	b.equip(1,2)
	b.preset(0,true)
	assert_false(b.outfit(9))
	assert_false(b.errand_done(0))
	b.credit("cave_entry","clear")
	assert_true(b.errand_done(0))
	assert_false(b.errand_done(1))
	b.credit("cave_entry","link")
	b.talks["ranga"] = 2
	for i in 10:
		assert_true(b.outfit(i))
		assert_eq(b.look.coat,i)
		assert_eq(b.stats(true),Vector3i(0,0,2))
		assert_not_null(PartyBook.decode(b.snapshot()))
	assert_eq(b.sets[0].look,PartyBook.STYLE)
	g.panel.tab = 2
	g.panel.cursor = 8
	g.panel.change(1)
	assert_eq(b.look,PartyBook.STYLE)
	assert_false(PartyBook.new(true).outfit(1))


func test_profile_modes_and_pad_controls() -> void:
	var b := SkillInput.new()
	var pad := InputEventJoypadButton.new()
	pad.pressed = true
	pad.button_index = JOY_BUTTON_DPAD_RIGHT
	assert_eq(b.read(pad),"party")
	pad.button_index = JOY_BUTTON_DPAD_LEFT
	assert_eq(b.read(pad),"call")
	var g := _field()
	g._input(_key(KEY_H))
	assert_eq(g.party.order,1)
	g._input(_key(KEY_H))
	assert_eq(g.party.order,2)
	g._input(_key(KEY_H))
	assert_eq(g.party.order,0)
	var hp: int = g.battle.hero.hp
	for skill: String in g.book.active:
		assert_true(g.book.can_use(skill))
	g._input(_key(KEY_C))
	g.party.equip(1,1)
	g.battle._receive(g.battle.foes[0],10,Vector2.ZERO)
	assert_eq(g.battle.hero.hp,hp-7)
