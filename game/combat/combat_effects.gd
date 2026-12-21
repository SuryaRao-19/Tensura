class_name CombatEffects
extends Node2D

const AQUA := Color("77ffed")
const GOLD := Color("ffd782")
const RED := Color("ff765f")
var battle: Encounter


func _draw() -> void:
	SkillArt.effects(self, battle.skills)
	if battle.flow:
		battle.flow.paint(self)
	var p := battle.player.position
	var hero := battle.hero
	for shard in battle.shards:
		draw_colored_polygon(PackedVector2Array([shard+Vector2(-6,-7), shard+Vector2(0,-20),
			shard+Vector2(6,-7), shard]), Color("4bd399"))
		draw_line(shard+Vector2(0,-16), shard+Vector2(0,-5), Color.WHITE, 2)
		draw_line(shard+Vector2(-4,-10), shard+Vector2(4,-10), Color.WHITE, 2)
	for hazard in battle.hazards:
		var at: Vector2 = hazard.pos
		if hazard.v == Vector2.ZERO:
			draw_circle(at, 19, Color("6b922cb8"))
			draw_arc(at, 19, 0, TAU, 32, Color("c3f86b"), 1)
			for i in 6:
				draw_circle(at + Vector2.from_angle(i) * 11, 2 + sin(hazard.life*6+i), Color("cff788"))
		else:
			draw_line(at, at-hazard.v*0.09, Color("ff8956") if hazard.get("bolt",false) else Color("b1b7ff"), 2)
			draw_circle(at, 5, Color("e4c5ff"))
			draw_circle(at, 3, Color.WHITE)
	for foe in battle.foes:
		if foe.hp <= 0:
			continue
		if foe == battle.locked:
			draw_arc(foe.position, foe.radius+5, 0, TAU, 24, GOLD, 1)
		if foe.mode == CaveEnemy.Mode.TRANSITION:
			draw_arc(foe.position, 30 + foe.timer*12, 0, TAU, 48, GOLD, 2)
		if foe.strike:
			_warning(foe)
	if hero.dash_left > 0:
		for step_i in 3:
			var trail := p - Vector2(0,6) - hero.dash_velocity * (0.04 * (step_i + 1))
			draw_circle(trail, 7.0 - step_i * 1.6, Color(0.545, 0.361, 0.965, 0.35 - step_i * 0.09))
		draw_line(p-Vector2(0,6), p-Vector2(0,6)-hero.dash_velocity*0.13, Color("67e8f977"), 5)
	if hero.guarding or hero.counter > 0:
		draw_arc(p-Vector2(0,6), 17, 0, TAU, 24, AQUA if hero.guarding else GOLD, 2)
	if hero.charging:
		draw_arc(p, 19, -PI/2, -PI/2+TAU*hero.charge/HeroCombat.FULL_CHARGE, 36, GOLD, 3)
	if hero.strike and hero.strike.phase != Strike.Phase.RECOVERY:
		var a := hero.strike
		var angle := a.direction.angle()
		var spread := PI/2 if a.heavy else acos(0.3)
		var active := a.phase == Strike.Phase.ACTIVE
		if active:
			draw_arc(p, a.reach+2, angle-spread, angle+spread, 36, Color(0.545, 0.361, 0.965, 0.42), 11)
		draw_arc(p, a.reach, angle-spread, angle+spread, 36,
			(GOLD if a.heavy else AQUA) if active else Color("bfffff88"), 5 if active else 1)
		if active:
			draw_arc(p, a.reach-2.5, angle-spread, angle+spread, 36, Color.WHITE, 2)
	for label in battle.labels:
		var at: Vector2 = label.pos - Vector2(7, 34 + (0 if Settings.reduced_motion else (0.65-label.life)*24))
		draw_string_outline(ThemeDB.fallback_font, at, label.text, HORIZONTAL_ALIGNMENT_LEFT, -1, 11, 4, Color("161531"))
		draw_string(ThemeDB.fallback_font, at, label.text, HORIZONTAL_ALIGNMENT_LEFT, -1, 11, label.color)


func _warning(foe: CaveEnemy) -> void:
	var a := foe.strike
	if a.phase == Strike.Phase.RECOVERY:
		return
	var origin := foe.position
	var active := a.phase == Strike.Phase.ACTIVE
	var ink := Color.WHITE if active else RED
	if battle.flow and not active:
		var theta := a.direction.angle()
		var progress := clampf(a.elapsed/maxf(0.001,a.timing.x),0,1)
		draw_arc(origin,a.reach,theta-0.7,theta+0.7,18,Color(1,0.28,0.12,0.22),7)
		draw_arc(origin,a.reach,theta-0.7,theta-0.7+1.4*progress,18,ink,2)
	if a.heavy or foe.kind == "spider":
		var width := 31 if a.heavy else 10
		var remaining := maxf(0, a.timing.y - maxf(0, a.elapsed - a.timing.x))
		var distance := a.reach + 6 + (remaining * (345 + 40*foe.phase) if a.heavy else 0.0)
		for angle: float in foe.web_angles():
			var aim := a.direction.rotated(angle)
			var end := origin + aim * distance
			draw_line(origin, end, Color("ff543341"), 2*width)
			for sign_value in [-1,1]:
				var edge: Vector2 = aim.orthogonal() * width * sign_value
				draw_line(origin + edge, end + edge, ink, 1)
			draw_dashed_line(origin, end, ink, 2, 5)
	else:
		var angle := a.direction.angle()
		draw_arc(origin, a.reach+6, angle-acos(0.3), angle+acos(0.3), 32, ink, 3)
	if not active:
		draw_arc(origin, 16, -PI/2, -PI/2+TAU*a.elapsed/a.timing.x, 32, GOLD, 2)
