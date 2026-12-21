class_name CaveEnemy
extends CharacterBody2D

enum Mode { PATROL, CHASE, RETREAT, ATTACK, STAGGER, TRANSITION, DEAD }
const HEALTH := {"beetle": 44, "spider": 34, "serpent": 210, "hatchling": 18}
const ALERT := 132.0
var kind: String
var uid: StringName
var home: Vector2
var hp: int
var maximum: int
var mode := Mode.PATROL
var boss := false
var phase := 1
var timer := 0.0
var clock := 0.0
var serial := 0
var strike: Strike
var flash := 0.0
var push := Vector2.ZERO
var aggro := false
var elite := false
var miniboss := false
var summoned := false
var absorbed := false
var bound := 0.0
var acid := 0.0
var shred := 0.0
var scorch := 0
var rewarded := false
var soaked := 0.0
var venom_time := 0.0
var venom_hits := 0
var facing := -1
var damage_scale: float
var radius := 9.0
var lunge_start: Vector2


func _init(role: String, id: StringName, origin: Vector2, level: int, champion := false) -> void:
	kind = role
	uid = id
	boss = role == "serpent"
	elite = champion
	home = origin
	position = origin
	damage_scale = [0.6, 1.0, 1.4][level]
	maximum = roundi(HEALTH[kind] * [0.75, 1.0, 1.25][level] * (1.4 if elite else 1.0))
	hp = maximum
	motion_mode = MOTION_MODE_FLOATING
	collision_layer = 0
	radius = 16.0 if boss else 9.0
	var body := CollisionShape2D.new()
	var circle := CircleShape2D.new()
	circle.radius = radius
	body.shape = circle
	add_child(body)


func stagger(duration: float) -> void:
	if mode in [Mode.TRANSITION, Mode.DEAD]:
		return
	timer = duration
	mode = Mode.STAGGER
	strike = null


func health_floor() -> int:
	return 0


func hit(attack: Strike) -> int:
	if mode in [Mode.TRANSITION, Mode.DEAD] or not attack.claim(uid, &"cave"):
		return 0
	var shell := kind == "beetle" and mode == Mode.CHASE and not attack.heavy
	var defense := roundi((70 if shell else 8)*(0.65 if shred>0 else 1.0))
	var amount := Strike.damage(attack.power, 5 if attack.skill_id == "" else 0, 1.0, defense,
		1.25 if kind == "beetle" and attack.heavy else 1.0, 2.0 if attack.predator else 1.6 if attack.critical else 1.0)
	var before := hp
	hp = maxi(health_floor(), hp - amount)
	flash = 0.09
	aggro = true
	if hp == 0:
		mode = Mode.DEAD
		strike = null
		hide()
	elif (boss or miniboss) and phase < 3 and hp * 100 <= maximum * (70 if phase == 1 else 35):
		phase += 1
		venom_hits = 0
		bound = 0
		soaked = 0
		timer = 1.0
		mode = Mode.TRANSITION
		strike = null
	elif not boss:
		push = attack.direction * (120 if attack.heavy else 50)
		if attack.heavy or attack.critical:
			stagger(0.45)
	return before - hp


func web_angles() -> Array:
	if not miniboss or phase == 1:
		return [0.0]
	return [-0.32,0.32] if phase==2 else [-0.52,0.0,0.52]


func _attack(offset: Vector2) -> void:
	serial += 1
	mode = Mode.ATTACK
	var frames := Vector3(0.4, 0.14, 0.58)
	var power := 14
	var reach := 27.0
	var heavy := false
	if boss:
		heavy = offset.length() > 44 or serial % 2 == 1
		frames = Vector3(0.9 - phase * 0.06, 0.32, 1.08 - phase * 0.12) if heavy else Vector3(0.43, 0.16, 0.62)
		power = 22 if heavy else 13
		reach = 25.0 if heavy else 42.0
		lunge_start = position
	elif kind == "spider":
		frames = Vector3(0.74,0.1,1.22) if miniboss else Vector3(0.55, 0.1, 1.12)
		power = 10
		reach = 165
	strike = Strike.new(serial, &"cave", offset if offset.length() > 0 else Vector2.LEFT,
		frames, roundi(power * damage_scale), reach, heavy)


func advance(delta: float, target: Vector2, room: CaveMap, clear: bool) -> String:
	if hp <= 0:
		return ""
	clock += delta
	flash = maxf(0, flash - delta)
	var offset := target - position
	var distance := offset.length()
	var effect := ""
	velocity = Vector2.ZERO
	if mode in [Mode.TRANSITION, Mode.STAGGER]:
		timer -= delta
		if timer <= Strike.EPS:
			mode = Mode.CHASE
	elif strike:
		var previous := strike.phase
		strike.advance(delta)
		if strike.phase == Strike.Phase.ACTIVE:
			if strike.heavy:
				velocity = strike.direction * (345 + 40 * phase)
			if kind == "spider" and previous == Strike.Phase.WINDUP:
				effect = "web"
		elif strike.phase == Strike.Phase.RECOVERY and previous == Strike.Phase.ACTIVE and strike.heavy:
			effect = "pool"
		elif strike.phase == Strike.Phase.DONE:
			strike = null
			mode = Mode.CHASE
	else:
		if absf(offset.x) > 1:
			facing = int(signf(offset.x))
		if (clear and distance < ALERT) or (boss and clock >= 1.3):
			aggro = true
		elif distance > 235 and not boss:
			aggro = false
		var ranged := kind == "spider"
		if not aggro:
			mode = Mode.PATROL
			if not boss:
				velocity = position.direction_to(home + Vector2.RIGHT * sin(clock * 1.4) * 22) * 22
		elif ranged and distance < 48 and fmod(clock, 2.0) < 0.7:
			mode = Mode.RETREAT
			velocity = -offset.normalized() * 64
		elif clear and distance <= (154 if boss else 122 if ranged else 26):
			_attack(offset)
		else:
			mode = Mode.CHASE
			var waypoint := target
			if not clear:
				var path := room.grid.get_id_path(Vector2i(position / 16), Vector2i(target / 16))
				if path.size() > 1:
					waypoint = Vector2(path[1]) * 16 + Vector2(8, 8)
			velocity = position.direction_to(waypoint) * (74 if boss else 53)
	velocity += push
	push = push.move_toward(Vector2.ZERO, delta * 720)
	move_and_slide()
	queue_redraw()
	return effect


func _draw() -> void:
	EnemyArt.paint(self)
