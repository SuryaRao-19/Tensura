class_name SkillRunner
extends RefCounted

const GUARDS := ["regeneration", "barrier", "recovery_shield"]
const THREADS := ["sticky_thread", "steel_thread", "venom_web"]
const COLORS := {
	"acid_shot":"c1fb54",
	"sword_slash":"ffe4a4",
	"tempest_burst":"ffe88a",
	"water_blade":"64e9ff", "sticky_thread":"c6bbff", "steel_thread":"f6ebff",
	"poison_breath":"bede61", "body_slam":"ffb260", "regeneration":"79ffc8",
	"fire_bolt":"ff9256", "wind_cutter":"78f9c3", "lightning_arc":"ffe17a", "barrier":"80adff",
	"tempest_cutter":"58f8fd", "venom_web":"b7f057", "flame_tornado":"ff6945",
	"thunder_dash":"ffe887", "recovery_shield":"75ffca"
}
const NOTES := {
	"acid_shot":"Follow with a physical strike to shred armor.",
	"sword_slash":"Human form. A powerful close cut.",
	"tempest_burst":"Finisher. Hit with three different skills first.",
	"water_blade":"Piercing water line. Soaks foes for lightning.",
	"sticky_thread":"Binds a single foe. Bosses resist binding.",
	"steel_thread":"Cuts through a line and binds enemies.",
	"poison_breath":"Short cone. Poison deals three extra hits.",
	"body_slam":"Breaks shells and staggers nearby foes.",
	"regeneration":"Restore HP and purge poison.",
	"fire_bolt":"Burn through a web for bonus damage.",
	"wind_cutter":"Cuts a long line through multiple targets.",
	"lightning_arc":"Shock enemies. Stronger on soaked targets.",
	"barrier":"Absorb damage for six seconds.",
	"tempest_cutter":"Wide piercing wave. Soaks enemies.",
	"venom_web":"Binds and poisons a group.",
	"flame_tornado":"Burn all nearby foes. Strong against webs.",
	"thunder_dash":"Rush forward and shock along the path.",
	"recovery_shield":"Heal, purge poison and raise a barrier."
}
var battle: Encounter
var book := SkillBook.new()
var barrier := 0
var shield_time := 0.0
var recovery := 0.0
var fx := ""
var origin := Vector2.ZERO
var end := Vector2.ZERO
var remaining := 0.0


func busy() -> bool:
	var h := battle.hero
	return battle.won or h.hp <= 0 or h.hurt > 0 or h.dash_left > 0 or h.charging or h.strike != null or recovery > 0


func prey() -> CaveEnemy:
	var best: CaveEnemy
	var distance := 49.0
	for foe in battle.foes:
		var d := battle.player.position.distance_to(foe.position)
		if d < distance and book.eligible(foe) and battle.clear_path(battle.player.position, foe.position):
			distance = d
			best = foe
	return best


func consume() -> String:
	if busy():
		return "Finish your action first"
	var foe := prey()
	if not foe:
		return "Boss absorption sealed" if battle.boss else "Move near a weakened or defeated foe"
	var message := book.absorb(foe)
	if foe.absorbed:
		if battle.flow:
			battle.flow.kill(foe)
		battle.hero.hp = mini(battle.hero.max_hp(), battle.hero.hp + 4*book.bonus(0))
		battle.hazards = battle.hazards.filter(func(h: Dictionary): return h.source != foe)
		_effect("predator", foe.position, battle.player.position)
		battle.cues.play("mend")
	return message


func switch_form() -> String:
	if busy() or book.locked_scene:
		return "Action unavailable"
	var next := "human" if book.form == "slime" else "slime"
	if next == "human" and not book.shizu_complete:
		return "Slime    /    Human form sealed until Shizu"
	var actor := battle.player
	var circle := CircleShape2D.new()
	circle.radius = 10 if next == "human" else 6
	var query := PhysicsShapeQueryParameters2D.new()
	query.shape = circle
	query.transform = actor.global_transform
	query.exclude = [actor.get_rid()]
	if not actor.get_world_2d().direct_space_state.intersect_shape(query, 1).is_empty():
		return "More space required"
	if not book.change_form(next, true, battle.hero):
		return "Form sealed"
	actor.collider.shape = circle
	if battle.flow:
		battle.flow.refresh()
	return next.capitalize()


func _effect(id: String, start: Vector2, destination: Vector2) -> void:
	fx = id
	origin = start
	end = destination
	remaining = 0.32
	recovery = 0.16
	battle.draw_layer.queue_redraw()


func tick(delta: float) -> void:
	remaining = maxf(0, remaining-delta)
	recovery = maxf(0, recovery-delta)
	shield_time = maxf(0, shield_time-delta)
	if shield_time <= 0:
		barrier = 0
	var fighting := not battle.hazards.is_empty()
	for foe in battle.foes:
		if foe.hp <= 0:
			continue
		fighting = fighting or foe.aggro or foe.strike != null
		foe.soaked = maxf(0, foe.soaked-delta)
		foe.bound = maxf(0, foe.bound-delta)
		foe.acid = maxf(0,foe.acid-delta)
		foe.shred = maxf(0,foe.shred-delta)
		if foe.scorch > 0:
			foe.venom_time -= delta
			if foe.venom_time<=0:
				foe.scorch -= 1
				foe.venom_time += 0.4
				battle.resolve_hit(foe,_strike("burn",7,false))
		elif foe.venom_hits > 0:
			foe.venom_time -= delta
			if foe.venom_time <= 0:
				foe.venom_hits -= 1
				foe.venom_time += 0.6
				var dot := _strike("poison", 4, false)
				battle.resolve_hit(foe, dot)
	book.tick(delta, fighting)
	if battle.flow:
		battle.flow.tick(delta,fighting)


func _strike(id: String, power: int, heavy: bool) -> Strike:
	battle.hero.sequence += 1
	var attack := Strike.new(battle.hero.sequence, &"hero", Vector2.RIGHT, Vector3(0,0.1,0), power, 0, heavy)
	attack.skill_id = id
	attack.advance(0)
	return attack


func _line(start: Vector2, aim: Vector2, reach: int) -> Vector2:
	var tip := start
	for i in range(4, reach+1, 4):
		var next := start + aim*i
		if not battle.room.walkable(Vector2i(next/16)):
			break
		tip = next
	return tip


func mana_cost(id: String) -> int:
	var cost := maxi(4,int(Registry.lookup("skills",id).field("mp")))
	return ceili(cost*battle.hero.stats.mp_cost) if battle.flow else cost


func cast(slot: int, direction: Vector2) -> String:
	if slot < 0 or slot >= book.bar().size() or busy():
		return "Action unavailable"
	var id: String = book.bar()[slot]
	if not book.can_use(id) or not NOTES.has(id):
		return "Empty or sealed slot"
	var data := Registry.lookup("skills", id)
	var cost := mana_cost(id)
	if id == "tempest_burst" and book.charge_sources.size() < 3:
		return "Land three different skills"
	if book.cooldowns.has(id):
		return "Recharging"
	if book.mp < cost:
		return "Low MP"
	var h := battle.hero
	var player := battle.player
	var start := player.position
	var target := battle.locked if battle.locked else battle.nearest()
	if target and (battle.locked or direction.is_zero_approx()):
		direction = start.direction_to(target.position)
	if direction.is_zero_approx():
		direction = player.facing
	direction = direction.normalized()
	var reach := 180
	match id:
		"sword_slash": reach = 58
		"body_slam": reach = 48
		"poison_breath", "thunder_dash": reach = 84
		"flame_tornado": reach = 96
		"tempest_burst": reach = 132
	var tip := _line(start, direction, reach)
	if id == "thunder_dash":
		var collision := player.move_and_collide(tip-start, true)
		if collision:
			tip = start + collision.get_travel()
		if start.distance_to(tip) < 8:
			return "Path blocked"
	if id == "regeneration" and h.hp >= h.max_hp() and h.poisoned <= 0:
		return "Already healthy"
	var power := int(data.field("power")) + book.bonus(1)*2 + int(book.mastery.get(id,0)/3)*3
	if battle.flow:
		var rank: int = battle.flow.p.skill_ranks.get(id,1)
		power = roundi((power+h.stats.magic)*h.stats.mana_boost*(1.0+0.15*(rank-1)))
	if id == "tempest_burst":
		book.charge_sources.clear()
		power *= 2
	book.mp -= cost
	book.cooldowns[id] = float(data.field("cooldown_seconds"))
	_effect(id, start, tip)
	var effective := false
	if id in GUARDS:
		if id != "barrier":
			h.hp = mini(h.max_hp(), h.hp + power)
			h.poisoned = 0
		if id != "regeneration":
			barrier = power
			shield_time = 6
		battle.cues.play("mend")
		effective = battle.foes.any(func(f: CaveEnemy): return f.hp > 0 and f.aggro)
	else:
		battle.cues.play("swing")
		var attack := _strike(id, power, id in ["body_slam","sword_slash"])
		attack.direction = direction
		var victims := battle.foes.duplicate()
		victims.sort_custom(func(a: CaveEnemy,b: CaveEnemy):
			return start.distance_squared_to(a.position) < start.distance_squared_to(b.position))
		for foe: CaveEnemy in victims:
			if foe.hp <= 0 or not battle.clear_path(start, foe.position):
				continue
			var offset := foe.position - start
			var closest := Geometry2D.get_closest_point_to_segment(foe.position, start, tip)
			var width := 20 if id in ["tempest_cutter", "venom_web","sword_slash"] else 7
			if id in ["body_slam","flame_tornado","tempest_burst"]:
				if offset.length() > reach + foe.radius:
					continue
			elif id == "poison_breath":
				if offset.length() > reach + foe.radius or offset.normalized().dot(direction) < 0.55:
					continue
			elif closest.distance_to(foe.position) > foe.radius + width:
				continue
			var combo := (foe.soaked > 0 and id in ["lightning_arc","thunder_dash"]) or (
				(foe.bound > 0 or foe.venom_hits>0) and id in ["fire_bolt","flame_tornado"])
			attack.critical = combo
			var prior_phase := foe.phase
			if not battle.resolve_hit(foe, attack):
				continue
			effective = true
			if combo:
				foe.soaked = 0
				foe.bound = 0
			if foe.phase != prior_phase or foe.hp <= 0:
				if id in ["sticky_thread","fire_bolt"]:
					break
				continue
			if id in ["water_blade","tempest_cutter"]:
				foe.soaked = 4
			if id in THREADS:
				foe.bound = 2.5
				if not foe.boss:
					foe.stagger(0.85)
			if id in ["venom_web","poison_breath"]:
				foe.venom_hits = 3
				foe.venom_time = 0.6
			if id in ["sticky_thread","fire_bolt"]:
				break
		if id == "thunder_dash":
			player.move_and_collide(tip-start)
	if effective:
		book.train(id, battle.room.map_id)
		if id not in GUARDS and book.charge(id):
			return "Tempest Burst ready    /    Cast now" if "tempest_burst" in book.active else "Tempest Burst ready    /    Equip in Sage"
	return SkillBook.title(id)


func mitigate(amount: int) -> int:
	var reduced := maxi(1, roundi(amount * (1.0 - book.bonus(4)*0.05)))
	var absorbed := mini(reduced, barrier)
	barrier -= absorbed
	return reduced - absorbed
