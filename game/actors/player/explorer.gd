class_name CaveExplorer
extends CharacterBody2D

const WALK := 90.0
const RUN := 130.0
const DEAD_ZONE := 0.22
var campaign_art := false
var combat_pose: HeroCombat
var animation_time := 0.0
var party: PartyBook
var costume: PartyArt
var human := false
var form_glow := 0.0
var facing := Vector2.DOWN
var stride := 0.0
var moving := false
var collider := CollisionShape2D.new()


func _ready() -> void:
	motion_mode = MOTION_MODE_FLOATING
	var circle := CircleShape2D.new()
	circle.radius = 6
	collider.shape = circle
	add_child(collider)


static func bind_inputs() -> void:
	var keys := [KEY_A, KEY_D, KEY_W, KEY_S, KEY_SHIFT, KEY_M]
	var names := ["walk_left", "walk_right", "walk_up", "walk_down", "run", "map"]
	for i in names.size():
		var action: StringName = names[i]
		if InputMap.has_action(action):
			continue
		InputMap.add_action(action, DEAD_ZONE)
		var key := InputEventKey.new()
		key.physical_keycode = keys[i]
		InputMap.action_add_event(action, key)
		if i < 4:
			var stick := InputEventJoypadMotion.new()
			stick.axis = JOY_AXIS_LEFT_X if i < 2 else JOY_AXIS_LEFT_Y
			stick.axis_value = -1.0 if i % 2 == 0 else 1.0
			InputMap.action_add_event(action, stick)
		else:
			var button := InputEventJoypadButton.new()
			button.button_index = JOY_BUTTON_RIGHT_SHOULDER if i == 4 else JOY_BUTTON_BACK
			InputMap.action_add_event(action, button)


static func read_command() -> ActionCommand:
	var vector := Input.get_vector("walk_left", "walk_right", "walk_up", "walk_down", DEAD_ZONE)
	var action := &"run" if Input.is_action_pressed("run") else &"walk"
	return ActionCommand.new(&"player", action, vector, Engine.get_physics_frames())


func advance(command: ActionCommand, delta: float, combat: HeroCombat = null) -> void:
	combat_pose = combat
	animation_time += delta
	velocity = command.direction * (RUN if command.action_id == &"run" else WALK)
	form_glow = maxf(0,form_glow-delta)
	if party and party.mounted:
		velocity *= 1.35
	if combat:
		velocity = combat.motion(velocity, delta)
	if velocity != Vector2.ZERO:
		facing = Vector2(signf(velocity.x), 0) if absf(velocity.x) > absf(velocity.y) else Vector2(0, signf(velocity.y))
	move_and_slide()
	moving = get_position_delta().length_squared() > 0.001
	if combat and combat.strike:
		var aim := combat.strike.direction
		facing = Vector2(signf(aim.x), 0) if absf(aim.x) > absf(aim.y) else Vector2(0, signf(aim.y))
	if combat and combat.hitstop > 0:
		return
	stride += delta * (velocity.length() * 0.095 if moving else 2.4)
	queue_redraw()


func _draw() -> void:
	if campaign_art and party and party.look==PartyBook.STYLE and not party.mounted and form_glow<=0:
		CampaignStage.draw_hero(self,combat_pose,animation_time)
		return
	if party and (human or party.mounted or party.look.coat or party.look.aura or form_glow>0):
		var face := PartyArt.direction(facing)
		draw_circle(Vector2.ZERO,10,Color("11152c99"))
		if form_glow>0 and not Settings.reduced_motion:
			draw_arc(Vector2.ZERO,26-40*form_glow,0,TAU,16,Color("a2fff2"),2)
		if party.mounted:
			costume.companion(self,Vector2(0,3),0,face)
		costume.player(self,Vector2(0,-29 if party.mounted else 3),party,human,face)
		return
	# A 24-pixel study based on the supplied blue slime silhouette.
	var bounce := 0 if Settings.reduced_motion else roundi(sin(stride) * (2 if moving else 1))
	draw_rect(Rect2(-10, -2, 20, 5), Color("11152c99"))
	draw_rect(Rect2(-7, 3, 14, 1), Color("11152c66"))
	var palette := ["b3ffff", "79efff", "51dbff", "35c3fa", "359deb", "5374d8"]
	for row in range(16 + bounce):
		var t := float(row) / (15 + bounce)
		var width := roundi(3 + 8 * sqrt(maxf(0, 1 - pow(2 * t - 1, 2))) + t - bounce * 0.4)
		var y := row - 15 - bounce
		draw_rect(Rect2i(-width-1, y-1, width*2+2, 3), Color("102849"))
	for row in range(16 + bounce):
		var t := float(row) / (15 + bounce)
		var width := roundi(3 + 8 * sqrt(maxf(0, 1 - pow(2 * t - 1, 2))) + t - bounce * 0.4)
		draw_rect(Rect2i(-width, row-15-bounce, width*2, 1), Color(palette[int(t*5)]))
	draw_rect(Rect2i(-5, -13-bounce, 6, 2), Color.WHITE)
	draw_rect(Rect2i(-7, -11-bounce, 3, 2), Color("e2ffff"))
	if facing != Vector2.UP:
		for offset in [-4, 3]:
			var x: int = offset + int(facing.x * 5)
			draw_rect(Rect2i(x, -6, 2, 2), Color("10385a"))
