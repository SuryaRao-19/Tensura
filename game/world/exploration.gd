extends Node2D
## The survey is local to this scene. It cannot set campaign flags or write a save.

const ROOMS := ["cave_entry", "cave_pool", "cave_depths", "veldora_chamber"]
const HALF_VIEW := Vector2(240, 135)
var room: CaveMap
var effects: CaveEffects
var player := CaveExplorer.new()
var camera := Camera2D.new()
var focus_point := Vector2.ZERO
var hud := CaveHud.new()
var found := {}
var anchor := "cave_entry"
var anchor_mark := "E"
var anchor_name := "Entrance"
var message_time := 0.0
var changing := false


func _ready() -> void:
	CaveExplorer.bind_inputs()
	add_child(camera)
	var canvas := CanvasLayer.new()
	add_child(canvas)
	canvas.add_child(hud)
	hud.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_enter("cave_entry")


func _enter(id: String, recall := false) -> void:
	var origin := ""
	if room:
		origin = room.map_id
		room.actors.remove_child(player)
		remove_child(room)
		room.queue_free()
	var scene: PackedScene = load(Registry.lookup("maps", id).field("scene"))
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
	hud.show_room(room, player)
	message_time = 0
	hud.hint = ""
	_follow(0, true)


func _follow(delta: float, snap := false) -> void:
	var target := player.position.clamp(HALF_VIEW, Vector2(room.size) - HALF_VIEW)
	focus_point = target if snap or Settings.reduced_motion else focus_point.lerp(target, 1.0 - exp(-12.0 * delta))
	camera.position = focus_point.round()


func _physics_process(delta: float) -> void:
	if changing or hud.selection >= 0:
		return
	var command := CaveExplorer.read_command()
	if command.direction.x == 0 and command.direction.y != 0:
		command.direction = room.guide_slime(player.position, command.direction)
	player.advance(command, delta)
	_follow(delta)
	message_time -= delta
	if message_time <= 0:
		var mark := room.nearest(player.position)
		var prompt: String = {"+": "Set return anchor", "*": "Read echo stone",
			">": "East passage", "<": "West passage"}.get(mark, "")
		hud.hint = "" if prompt.is_empty() else ("A    " if hud.controller else "Enter    ") + prompt
	hud.queue_redraw()


func _input(event: InputEvent) -> void:
	if event is InputEventJoypadButton or (event is InputEventJoypadMotion and absf(event.axis_value) > CaveExplorer.DEAD_ZONE):
		hud.controller = true
	elif event is InputEventKey:
		hud.controller = false
	if changing:
		return
	if event.is_action_pressed("ui_cancel") or event.is_action_pressed("map") or (
			event is InputEventJoypadButton and event.button_index == JOY_BUTTON_START and event.pressed):
		hud.selection = 0 if hud.selection < 0 else -1
		hud.checkpoint = anchor_name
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
	elif event.is_action_pressed("ui_accept"):
		interact()
	hud.queue_redraw()


func interact() -> void:
	var mark := room.nearest(player.position)
	match mark:
		"+":
			anchor = room.map_id
			anchor_name = room.room_name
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
