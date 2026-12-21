extends Node2D
## The survey is local to this scene. It cannot set campaign flags or write a save.

const ROOMS := ["cave_entry", "cave_pool", "cave_depths", "veldora_chamber"]
const HALF_VIEW := Vector2(240, 135)
@export var trial := false
var battle: Encounter
var room: CaveMap
var effects: CaveEffects
var player := CaveExplorer.new()
var camera := Camera2D.new()
var focus_point := Vector2.ZERO
var hud := CaveHud.new()
var book: SkillBook
var sage := SagePanel.new()
var bindings := SkillInput.new()
var found := {}
var anchor := "cave_entry"
var anchor_mark := "E"
var anchor_name := "Entrance"
var message_time := 0.0
var changing := false


func _ready() -> void:
	BattleInput.bind()
	CaveExplorer.bind_inputs()
	book = SkillBook.new(trial)
	if trial:
		book.restore_recipes(SaveService.read_research().get("recipes", []))
		anchor = "serpent_pit"
		anchor_name = "Trial entrance"
	add_child(camera)
	var canvas := CanvasLayer.new()
	add_child(canvas)
	canvas.add_child(hud)
	canvas.add_child(sage)
	sage.hide()
	sage.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	hud.bindings = bindings
	hud.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_start_room()


func _start_room() -> void:
	_enter(anchor)


func _enter(id: String, recall := false) -> void:
	var origin := ""
	if room:
		origin = room.map_id
		room.actors.remove_child(player)
		remove_child(room)
		room.queue_free()
	var scene: PackedScene = preload("res://world/maps/serpent_pit.tscn") if id == "serpent_pit" else load(Registry.lookup("maps", id).field("scene"))
	room = scene.instantiate()
	add_child(room)
	room.actors.add_child(player)
	player.position = room.points[anchor_mark] if recall else room.spawn_from(origin)
	player.velocity = Vector2.ZERO
	player.facing = Vector2.LEFT if origin == room.east else Vector2.RIGHT
	effects = CaveEffects.new()
	effects.room = room
	effects.name = "Above"
	room.add_child(effects)
	effects.examined = found.has(id)
	effects.lit = anchor == id and anchor_mark == "+"
	var health := battle.hero.hp if battle and not recall else 100
	player.modulate = Color.WHITE
	battle = Encounter.new()
	battle.setup(room, player, Settings.difficulty)
	battle.hero.hp = health
	battle.skills.book = book
	if recall:
		book.mp = 40
		book.charge_sources.clear()
	hud.battle = battle
	hud.checkpoint = anchor_name
	hud.show_room(room, player)
	message_time = 0
	hud.hint = ""
	_follow(0, true)
	AudioService.play_theme(AudioService.theme_for_map(id, battle.boss != null))


func _follow(delta: float, snap := false) -> void:
	var target := player.position.clamp(HALF_VIEW, Vector2(room.size) - HALF_VIEW)
	focus_point = target if snap or Settings.reduced_motion else focus_point.lerp(target, 1.0 - exp(-12.0 * delta))
	camera.position = focus_point.round()
	camera.offset = Vector2.ZERO
	if battle.shake > 0 and not Settings.reduced_motion and Settings.shake_enabled:
		camera.offset.x = 1 if Engine.get_physics_frames() % 2 else -1


func _physics_process(delta: float) -> void:
	if changing or sage.visible or hud.selection >= 0 or battle.hero.hp <= 0 or battle.won:
		return
	var command := CaveExplorer.read_command()
	if command.direction.x == 0 and command.direction.y != 0:
		command.direction = room.guide_slime(player.position, command.direction)
	battle.step(command, delta, Input.is_action_pressed("guard"))
	_follow(delta)
	message_time -= delta
	if message_time <= 0:
		var mark := room.nearest(player.position)
		var prompt: String = {"+": "Set return anchor", "*": "Read echo stone",
			">": "East passage", "<": "West passage"}.get(mark, "")
		hud.hint = "" if prompt.is_empty() else ("A    " if hud.controller else "Enter    ") + prompt
		if battle.skills.prey():
			hud.hint = ("Down" if hud.controller else bindings.label("absorb")) + "    Predator"
	hud.queue_redraw()


func _input(event: InputEvent) -> void:
	if event is InputEventJoypadButton or (event is InputEventJoypadMotion and absf(event.axis_value) > CaveExplorer.DEAD_ZONE):
		hud.controller = true
	elif event is InputEventKey:
		hud.controller = false
	if changing:
		return
	var cancel: bool = event.is_action_pressed("ui_cancel") or (
		event is InputEventJoypadButton and event.pressed and event.button_index == JOY_BUTTON_B)
	if event.is_action_released("heavy"):
		battle.hero.held = false
	if battle.hero.hp <= 0 or battle.won:
		if event.is_action_pressed("interact"):
			_transfer(anchor, true)
		elif cancel:
			SceneRouter.go(&"title")
		return
	var skill := bindings.read(event)
	if sage.visible:
		sage.controller = hud.controller
		sage.handle(event,cancel,skill == "sage")
		get_viewport().set_input_as_handled()
		return
	if hud.selection < 0 and skill in ["sage","absorb","form","slot0","slot1","slot2","slot3","slot4"]:
		if skill == "sage":
			battle.hero.pending = null
			camera.offset = Vector2.ZERO
			sage.open(battle,found,bindings,hud.controller)
		elif skill == "absorb":
			_message(battle.skills.consume())
		elif skill == "form":
			_message(battle.skills.switch_form())
		else:
			_cast(int(skill.right(1)))
			message_time = 2.4 if hud.hint.begins_with("Tempest Burst ready") else 0.85
		hud.queue_redraw()
		get_viewport().set_input_as_handled()
		return
	if hud.selection >= 0 and (hud.guide or event.is_action_pressed("target")):
		if cancel or event.is_action_pressed("map"):
			hud.guide = false
		elif event.is_action_pressed("target"):
			hud.guide = not hud.guide
		hud.queue_redraw()
		return
	if hud.selection < 0:
		if battle.skills.recovery > 0 and (event.is_action_pressed("light") or event.is_action_pressed("heavy")):
			return
		for action: StringName in [&"dodge", &"light", &"heavy", &"target"]:
			if event.is_action_pressed(action):
				var aim := BattleInput.right_stick()
				if event is InputEventMouseButton:
					aim = player.position.direction_to(get_global_mouse_position())
				if action == &"dodge":
					aim = CaveExplorer.read_command().direction
				battle.command(action, aim)
				return
	if cancel or event.is_action_pressed("map") or (
			event is InputEventJoypadButton and event.button_index == JOY_BUTTON_START and event.pressed):
		hud.selection = 0 if hud.selection < 0 else -1
		hud.checkpoint = anchor_name
		battle.hero.pending = null
		camera.offset = Vector2.ZERO
	elif hud.selection >= 0:
		if event.is_action_pressed("ui_up"):
			hud.selection = posmod(hud.selection-1, 3)
		elif event.is_action_pressed("ui_down"):
			hud.selection = (hud.selection+1) % 3
		elif event.is_action_pressed("ui_accept"):
			match hud.selection:
				0: hud.selection = -1
				1: _transfer(anchor, true)
				2: SceneRouter.go(&"title")
	elif event.is_action_pressed("interact") and not trial:
		interact()
	hud.queue_redraw()


func _cast(slot: int) -> void:
	_message(battle.skills.cast(slot,BattleInput.right_stick()))


func interact() -> void:
	var mark := room.nearest(player.position)
	match mark:
		"+":
			anchor = room.map_id
			anchor_name = room.room_name
			hud.checkpoint = anchor_name
			anchor_mark = "+"
			effects.lit = true
			effects.queue_redraw()
			_message("Return anchor set   /   " + room.room_name)
		"*":
			found[room.map_id] = true
			hud.discoveries = found.size()
			effects.examined = true
			effects.queue_redraw()
			_message(("All four echoes found!   " if found.size() == 4 else "") + room.discovery)
		"<", ">":
			var target := room.west if mark == "<" else room.east
			if Registry.can_travel(room.map_id, target, ["c1"]) and target in ROOMS:
				_transfer(target)
			else:
				_message("The forest path is sealed until the pact.")
		_:
			_message("Find the gold echo stones.   Aqua marks a return anchor.")


func _message(text: String) -> void:
	message_time = 2.4
	hud.hint = text


func _transfer(target: String, recall := false) -> void:
	if changing:
		return
	changing = true
	hud.selection = -1
	if not Settings.reduced_motion:
		await create_tween().tween_method(_fade, 0.0, 1.0, 0.12).finished
	_enter(target, recall)
	if not Settings.reduced_motion:
		await create_tween().tween_method(_fade, 1.0, 0.0, 0.12).finished
	changing = false


func _fade(value: float) -> void:
	hud.fade = value
	hud.queue_redraw()
