class_name Encounter
extends Node2D
## The room owns all combatants and hazards. Only exploration advances the clock.

const SHOT_SPEED := 150.0
const SHOT_LIFE := 1.1
const SHOT_RADIUS := 10.0
const GROUPS := {
	"cave_entry": [Vector2(304,272), Vector2(528,272)],
	"cave_pool": [Vector2(208,304), Vector2(336,176)],
	"cave_depths": [Vector2(144,208), Vector2(528,304)]
}
var flow: CombatFlow
var partner: Partner
var room: CaveMap
var player: CaveExplorer
var cues := CombatCues.new()
var skills := SkillRunner.new()
var hero := HeroCombat.new()
var foes: Array[CaveEnemy] = []
var boss: CaveEnemy
var locked: CaveEnemy
var hazards: Array[Dictionary] = []
var labels: Array[Dictionary] = []
var level: int
var won := false
var shake := 0.0
var shards: Array[Vector2] = []
var draw_layer := CombatEffects.new()


func setup(map: CaveMap, actor: CaveExplorer, difficulty: int) -> void:
	skills.battle = self
	room = map
	player = actor
	level = difficulty
	room.add_child(self)
	add_child(cues)
	room.add_child(draw_layer)
	draw_layer.battle = self
	if room.map_id == "serpent_pit":
		boss = spawn("serpent", Vector2(352,144))
	elif GROUPS.has(room.map_id):
		var points: Array = GROUPS[room.map_id]
		spawn("beetle", points[0])
		spawn("spider", points[1], room.map_id == "cave_depths")
		shards.append({"cave_entry": Vector2(208,304), "cave_pool": Vector2(272,272),
			"cave_depths": Vector2(144,272)}[room.map_id])


func spawn(role: String, at: Vector2, elite := false) -> CaveEnemy:
	var id := StringName("%s_%s_%d" % [room.map_id, role, foes.size()])
	var foe := CaveEnemy.new(role, id, at, level, elite)
	foes.append(foe)
	room.actors.add_child(foe)
	return foe


func rest() -> void:
	hero = HeroCombat.new()
	flow.refresh(true)
	skills.book.cooldowns.clear()
	skills.recovery = 0
	skills.barrier = 0
	hazards.clear()
	locked = null
	for foe in foes:
		if foe.boss or foe.miniboss:
			continue
		foe.hp = foe.maximum
		foe.mode = CaveEnemy.Mode.PATROL
		foe.position = foe.home
		foe.aggro = false
		foe.rewarded = false
		foe.strike = null
		foe.venom_hits = 0
		foe.scorch = 0
		foe.bound = 0
		foe.soaked = 0
		foe.acid = 0
		foe.shred = 0
		foe.push = Vector2.ZERO
		foe.show()
	cues.play("mend")


func clear_path(start: Vector2, end: Vector2) -> bool:
	var steps := maxi(1, ceili(start.distance_to(end) / 4))
	for i in range(1,steps+1):
		if not room.walkable(Vector2i(start.lerp(end, float(i)/steps) / 16)):
			return false
	return true


func nearest() -> CaveEnemy:
	var best: CaveEnemy
	var distance := 200.0
	for foe in foes:
		var d := foe.position.distance_to(player.position)
		if foe.hp > 0 and d < distance and clear_path(player.position, foe.position):
			best = foe
			distance = d
	return best


func command(action: StringName, direction: Vector2) -> void:
	if action == &"target":
		locked = nearest() if not locked else null
		return
	if action != &"dodge":
		var target := locked if locked else nearest()
		if target and (locked or direction.is_zero_approx()):
			direction = player.position.direction_to(target.position)
	if direction.is_zero_approx():
		direction = player.facing
	hero.queue(ActionCommand.new(&"player", action, direction, Engine.get_physics_frames()))


func note(at: Vector2, message: String, color := Color("fff79a")) -> void:
	labels.append({"pos": at, "text": message, "color": color, "life": 0.65})


func step(move: ActionCommand, delta: float, guard: bool) -> void:
	if won or hero.hp <= 0:
		return
	if flow and hero.parried and hero.hitstop>0:
		hero.hitstop = maxf(0,hero.hitstop-delta)
		return
	for label in labels.duplicate():
		label.life -= delta
		if label.life <= 0:
			labels.erase(label)
	shake = maxf(0, shake - delta)
	skills.tick(delta)
	if won:
		draw_layer.queue_redraw()
		return
	var health := hero.hp
	var previous_dash := hero.dash_left
	var previous_sequence := hero.sequence
	hero.step(delta, guard)
	if hero.dash_left > previous_dash:
		cues.play("dodge")
	elif hero.sequence != previous_sequence:
		cues.play("swing")
	if health > hero.hp:
		EventBus.damage_applied.emit(&"poison", &"player", health - hero.hp)
		note(player.position, "-2", Color("c9ff76"))
	if hero.hp <= 0:
		return
	player.advance(move, delta, hero)
	if hero.strike and hero.strike.phase == Strike.Phase.ACTIVE:
		_resolve(hero.strike)
	if partner and not won:
		partner.step(delta)
	if won:
		draw_layer.queue_redraw()
		return
	for foe in foes:
		if foe.hp <= 0:
			continue
		var clear := clear_path(foe.position, player.position)
		var previous_serial := foe.serial
		var effect := foe.advance(delta, player.position, room, clear)
		if (foe.boss or foe.miniboss) and foe.serial != previous_serial:
			cues.play("warning")
		if effect == "web":
			for angle: float in foe.web_angles():
				hazards.append({"source": foe, "pos": foe.position, "v": foe.strike.direction.rotated(angle)*SHOT_SPEED,
					"bolt": foe is Adversary, "life": SHOT_LIFE, "amount": foe.strike.power})
		elif effect == "pool":
			for i in foe.phase:
				var pos := foe.position.lerp(foe.lunge_start, float(i+1) / (foe.phase+1))
				hazards.append({"source": foe, "pos": pos, "v": Vector2.ZERO,
					"life": 2.3, "amount": roundi(7 * foe.damage_scale)})
		var attack := foe.strike
		if attack and foe.kind != "spider" and attack.overlaps(player.position-foe.position, 6) and clear:
			if attack.claim(&"player", &"hero"):
				_receive(foe, attack.power, foe.position, attack.heavy)
		if partner and partner.visible and attack and foe.kind!="spider":
			if attack.overlaps(partner.position-foe.position,6) and clear_path(foe.position,partner.position) and attack.claim(&"partner",&"hero"):
				partner.hurt(attack.power)
		if foe.elite and foe.hp < foe.maximum * 0.6 and not foe.summoned:
			foe.summoned = true
			note(foe.position, "Brood call")
			var child := spawn("hatchling", foe.home)
			child.aggro = true
		if foe.aggro:
			for ally in foes:
				if ally != foe and ally.position.distance_to(foe.position) < 112:
					ally.aggro = true
	_hazards(delta)
	if locked and (locked.hp == 0 or locked.position.distance_to(player.position) > 210):
		locked = null
	player.modulate = Color("ff8877") if hero.flash > 0 and not Settings.reduced_flashes else Color.WHITE
	draw_layer.queue_redraw()


func _resolve(attack: Strike) -> void:
	for shard in shards.duplicate():
		if attack.overlaps(shard-player.position, 7) and clear_path(player.position, shard):
			shards.erase(shard)
			cues.play("mend")
			hero.hp = mini(hero.max_hp(), hero.hp + 15)
			note(shard, "Mend", Color("83ffdb"))
	for foe in foes:
		if not attack.overlaps(foe.position - player.position, foe.radius) or not clear_path(player.position, foe.position):
			continue
		resolve_hit(foe, attack)


func resolve_hit(foe: CaveEnemy, attack: Strike, source: StringName = &"player") -> bool:
	var original := attack.power
	if attack.skill_id == "":
		attack.power += skills.book.bonus(2) + _equipment().x
	elif source==&"player":
		attack.power = maxi(1,attack.power+_equipment().z)
	if flow and source==&"player" and attack.skill_id=="":
		attack.power += roundi(hero.stats.melee)
	var phase := foe.phase
	var amount := foe.hit(attack)
	attack.power = original
	if not amount:
		return false
	cues.play("impact")
	if flow and source==&"player":
		flow.landed(foe,attack)
	if source==&"player":
		hero.hitstop = 0.04
		shake = 0.07 if attack.heavy else 0.035
		if partner:
			partner.tag(foe)
	EventBus.damage_applied.emit(source, foe.uid, amount)
	note(foe.position, ("Crit! " if attack.critical else "") + str(amount))
	if foe.hp == 0:
		hero.hp = mini(hero.max_hp(), hero.hp + 2*skills.book.bonus(5))
		if flow:
			flow.kill(foe)
		EventBus.enemy_defeated.emit(foe.uid)
		if foe.boss:
			hazards.clear()
			won = not foe is Adversary
	elif phase != foe.phase:
		hazards.clear()
		note(foe.position + Vector2(-18, -20), "Phase %d" % foe.phase, Color("ffc59a"))
	return true


func _equipment() -> Vector3i:
	return partner.party.stats(skills.book.form=="human") if partner else Vector3i.ZERO


func _receive(foe: CaveEnemy, amount: int, at: Vector2, heavy := false, status := "") -> void:
	var before := hero.hp
	if hero.grace <= Strike.EPS and not hero.evading() and not hero.perfect():
		if flow:
			var fire: bool = foe is Adversary and foe.role=="ifrit"
			var resist: float = hero.stats.magic_resist if fire or status!="" else 0.0
			if fire:
				resist += hero.stats.fire_resist
			amount = roundi((amount-hero.stats.armor)*(1.0-resist))
		amount = skills.mitigate(maxi(1,amount-_equipment().y))
		if amount == 0:
			note(player.position, "Barrier", Color("91fff2"))
			return
	var result := hero.receive(amount, at - player.position, heavy, status)
	if result.is_empty():
		return
	cues.play("impact" if hero.hp < before else "parry")
	if result=="Parry" and flow:
		hero.hitstop = 0.075
		flow.effect("parry",player.position,0.24)
		flow.report("Perfect Parry    /    Strike now")
	if result == "Parry" and (flow or status.is_empty()):
		foe.stagger(0.65)
	if hero.hp < before:
		EventBus.damage_applied.emit(foe.uid, &"player", before - hero.hp)
		shake = 0.08
	note(player.position, result, Color("ff9387") if hero.hp < before else Color("79ffe1"))


func _hazards(delta: float) -> void:
	for hazard in hazards.duplicate():
		var from: Vector2 = hazard.pos
		hazard.pos += hazard.v * delta
		hazard.life -= delta
		var pool: bool = hazard.v == Vector2.ZERO
		if hazard.life <= 0 or not clear_path(from, hazard.pos):
			hazards.erase(hazard)
			continue
		if partner and partner.visible and partner.position.distance_to(hazard.pos)<=(19 if pool else SHOT_RADIUS):
			partner.hurt(hazard.amount)
		if player.position.distance_to(hazard.pos) <= (19 if pool else SHOT_RADIUS):
			_receive(hazard.source, hazard.amount, hazard.pos, false, "poison" if pool else "" if hazard.get("bolt",false) else "web")
			if not pool:
				hazards.erase(hazard)
