class_name HeroCombat
extends RefCounted

const BUFFER := 0.15
const DODGE := 0.18
const IMMUNE := 0.12
const COOLDOWN := 0.65
const PARRY := 0.12
const FULL_CHARGE := 0.5

var hp := 100
var strike: Strike
var combo := 0
var combo_window := 0.0
var sequence := 0
var pending: ActionCommand
var remaining := 0.0
var aim := Vector2.RIGHT
var charge := 0.0
var charging := false
var held := false
var guarding := false
var guard_time := 0.0
var guard_cooldown := 0.0
var counter := 0.0
var dash_left := 0.0
var dash_velocity := Vector2.ZERO
var cooldown := 0.0
var hurt := 0.0
var grace := 0.0
var poisoned := 0.0
var next_tick := 0.0
var slow := 0.0
var push := Vector2.ZERO
var flash := 0.0
var hitstop := 0.0


func queue(command: ActionCommand) -> void:
	if command.action_id == &"heavy":
		held = true
	if pending and pending.action_id == &"dodge" and command.action_id != &"dodge":
		return
	pending = command
	remaining = BUFFER


func _start_attack(direction: Vector2, heavy: bool) -> void:
	sequence += 1
	var charged := heavy and charge + Strike.EPS >= FULL_CHARGE
	var index := combo if not heavy and combo_window > 0 else 0
	var frames: Vector3 = Strike.LIGHT[index]
	var strength: int = [9, 12, 18][index]
	var reach := 37.0
	if heavy:
		frames = Vector3(0.10 if charged else 0.20, 0.15, 0.32)
		strength = 38 if charged else 19
		reach = 53.0 if charged else 42.0
	strike = Strike.new(sequence, &"hero", direction, frames, strength, reach, heavy)
	strike.critical = counter > 0
	counter = 0
	combo = 0 if heavy else (index + 1) % 3
	combo_window = 0.0 if heavy else frames.x + frames.y + frames.z + 0.32
	charge = 0.0
	charging = false
	guarding = false


func step(delta: float, guard_down: bool) -> void:
	cooldown = maxf(0, cooldown - delta)
	dash_left = maxf(0, dash_left - delta)
	hurt = maxf(0, hurt - delta)
	grace = maxf(0, grace - delta)
	guard_cooldown = maxf(0, guard_cooldown - delta)
	combo_window = maxf(0, combo_window - delta)
	counter = maxf(0, counter - delta)
	slow = maxf(0, slow - delta)
	flash = maxf(0, flash - delta)
	hitstop = maxf(0, hitstop - delta)
	push = push.move_toward(Vector2.ZERO, 850 * delta)
	if poisoned > 0:
		poisoned = maxf(0, poisoned - delta)
		next_tick -= delta
		if next_tick <= Strike.EPS:
			hp = maxi(0, hp - 2)
			next_tick += 0.6
	if strike:
		strike.advance(delta)
		if strike.phase == Strike.Phase.DONE:
			strike = null
	if charging:
		charge = minf(charge + delta, FULL_CHARGE)
		if not held:
			_start_attack(aim, true)
	var can_act := hurt <= Strike.EPS and dash_left <= Strike.EPS
	var can_guard := can_act and not strike and not charging and guard_cooldown <= Strike.EPS
	guard_time = guard_time + delta if guarding else 0.0
	guarding = guard_down and can_guard
	if not pending:
		return
	var action := pending.action_id
	if can_act and action == &"dodge" and cooldown <= Strike.EPS and (
			not strike or strike.phase == Strike.Phase.RECOVERY):
		charging = false
		charge = 0.0
		strike = null
		guarding = false
		dash_left = DODGE
		dash_velocity = pending.direction.normalized() * 220.0
		cooldown = COOLDOWN
		pending = null
	elif can_act and not strike and not charging and action != &"dodge":
		if action == &"heavy":
			aim = pending.direction
			charging = true
			guarding = false
			charge = 0.0
		else:
			_start_attack(pending.direction, false)
		pending = null
	else:
		remaining -= delta
		if remaining <= Strike.EPS:
			pending = null


func motion(walk: Vector2, delta: float) -> Vector2:
	if dash_left > Strike.EPS:
		# The last dash step covers only the remaining fraction of a physics tick.
		return dash_velocity * minf(1, dash_left / delta)
	if hurt > 0:
		return push
	var factor := 0.55 if slow > 0 else 1.0
	if strike or charging or guarding:
		factor *= 0.48
	return walk * factor + push


func receive(amount: int, origin: Vector2, heavy := false, status := "") -> String:
	if hp <= 0 or grace > Strike.EPS:
		return ""
	if dash_left > DODGE - IMMUNE + Strike.EPS:
		counter = 0.65
		return "Perfect dodge"
	if guarding and guard_time < PARRY - Strike.EPS:
		counter = 0.8
		return "Parry"
	var result := ""
	if guarding:
		if heavy:
			guard_cooldown = 0.75
			guarding = false
			result = "Guard break"
		else:
			amount = maxi(1, roundi(amount * 0.2))
			result = "Block"
	if not guarding:
		hurt = 0.15
		push = -origin.normalized() * 90.0
		strike = null
		charging = false
		charge = 0.0
		combo_window = 0.0
		if status == "poison" and poisoned <= 0:
			poisoned = 1.81
			next_tick = 0.6
		if status == "web":
			slow = 1.4
	hp = maxi(0, hp - amount)
	grace = 0.5
	flash = 0.12
	return result if not result.is_empty() else "-%d" % amount
