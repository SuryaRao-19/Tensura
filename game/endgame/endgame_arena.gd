extends "res://world/exploration.gd"
## Noncanon postgame arena for Boss Rush, Survival and Secret Echo. Isolated from story saves.

var expedition: Chronicle
var mode := "boss_rush"
var active_mods: Array = []
var record_path := EndgameBook.FILE
var endgame := EndgameBook.new()
var stage_index := 0
var elapsed := 0.0
var finished := false
var grade := ""
var art := StudyCatalog.new()


func _start_room() -> void:
	var loaded := EndgameBook.read_record(record_path)
	if loaded:
		endgame = loaded
	book.known = ["water_blade", "sticky_thread", "body_slam", "poison_breath"]
	book.active = book.known.duplicate()
	book.shizu_complete = true
	if GameState.state.map_id=="developer_room":
		expedition = Chronicle.restore(JSON.parse_string(JSON.stringify(GameState.state)),SaveService.active_slot)
		if expedition:
			book = expedition.book
			player.party = expedition.party
			player.human = book.form=="human"
			player.costume = PartyArt.new()
	anchor = "serpent_pit"
	anchor_name = "Noncanon Arena"
	_enter(anchor, true)
	if expedition:
		battle.flow = CombatFlow.new(battle,expedition.rpg,expedition.current)
		CampaignStage.mount(room,player,room.actors,room.points.E,"cave")
	hud.region = mode.replace("_", " ").to_upper()
	AudioService.play_theme("boss")
	_spawn_stage()


func _spawn_stage() -> void:
	battle.hazards.clear()
	battle.shards.clear()
	battle.locked = null
	for old_foe: CaveEnemy in battle.foes:
		old_foe.queue_free()
	battle.foes.clear()
	battle.boss = null
	battle.won = false
	var scales := EndgameBook.modifier_scales(active_mods)
	var center := Vector2(room.size.x * 0.5 + 48, room.points.E.y)
	if mode == "boss_rush":
		var role: String = EndgameBook.BOSS_RUSH[stage_index]
		var foe := Adversary.new(role, center, battle, art)
		foe.maximum = maxi(1, roundi(foe.maximum * scales.x))
		foe.damage_scale *= scales.y
		foe.hp = foe.maximum
		foe.aggro = true
		hud.objective = "Boss %d / %d   /   %s" % [stage_index + 1, EndgameBook.BOSS_RUSH.size(), Adversary.PROFILES[role][0]]
	elif mode == "survival":
		var wave_roles := EndgameBook.survival_wave(stage_index + 1)
		for i in wave_roles.size():
			var role: String = wave_roles[i]
			var spot := center + Vector2((i - 1) * 44, (40 if i % 2 == 0 else -40))
			var foe: CaveEnemy
			if role == "miniboss_prowler":
				foe = Adversary.new("prowler", spot, battle, art)
				foe.miniboss = true
			elif role in ["beetle", "spider"]:
				foe = battle.spawn(role, spot)
			else:
				foe = Adversary.new(role, spot, battle, art)
			foe.maximum = maxi(1, roundi(foe.maximum * scales.x))
			foe.damage_scale *= scales.y
			foe.hp = foe.maximum
			foe.aggro = true
		hud.objective = "Wave %d   /   %.0fs" % [stage_index + 1, elapsed]
	else:
		var echo := Adversary.new("ifrit", center, battle, art)
		echo.uid = &"secret_storm_echo"
		echo.maximum = maxi(1, roundi(340 * scales.x))
		echo.damage_scale *= scales.y
		echo.hp = echo.maximum
		echo.modulate = Color("b794f6")
		echo.aggro = true
		hud.objective = "Astral Echo (noncanon)"
	if "no_heal" not in active_mods and stage_index > 0:
		battle.shards.append(Vector2(room.size.x * 0.3, room.points.E.y))
	_message(hud.objective)


func _input(event: InputEvent) -> void:
	if expedition and finished and (event.is_action_pressed("ui_cancel") or event.is_action_pressed("interact")):
		SceneRouter.go(&"journey")
		return
	super._input(event)


func _physics_process(delta: float) -> void:
	if finished or changing or sage.visible or hud.selection >= 0:
		return
	super._physics_process(delta)
	if battle.hero.hp <= 0:
		finished = true
		_message("Defeated   /   Enter Retry   Esc Title")
		return
	elapsed += delta
	if battle.foes.all(func(f: CaveEnemy): return f.hp <= 0):
		stage_index += 1
		if mode == "boss_rush":
			if stage_index >= EndgameBook.BOSS_RUSH.size():
				finished = true
				grade = endgame.record_rush(elapsed, battle.hero.hp, active_mods.size())
				endgame.save_record(record_path)
				_message("Grade %s   %.1fs   /   Enter to return"%[grade,elapsed] if expedition else "Rush cleared   /   Grade %s   %.1fs" % [grade, elapsed])
				return
		elif mode == "survival":
			endgame.record_wave(stage_index)
			endgame.save_record(record_path)
		else:
			finished = true
			endgame.record_secret()
			endgame.save_record(record_path)
			_message("Astral Echo cleared   /   %.1fs" % elapsed)
			return
		_spawn_stage()


func _transfer(_target: String, _recall := false) -> void:
	stage_index = 0
	elapsed = 0.0
	finished = false
	grade = ""
	battle.hero.hp = battle.hero.max_hp()
	_spawn_stage()
