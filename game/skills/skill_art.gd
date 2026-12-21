class_name SkillArt
extends RefCounted
## Five-pixel rune masks. Distinct silhouettes remain visible during cooldown.

const GLYPHS := {
	"acid_shot":[4,14,31,10,17],
	"sword_slash":[3,6,12,30,8],
	"tempest_burst":[4,21,14,31,4],
	"water_blade":[1,3,6,12,24], "sticky_thread":[21,14,31,14,21],
	"steel_thread":[5,10,21,10,20], "poison_breath":[14,31,21,14,10],
	"body_slam":[4,14,31,4,27], "regeneration":[4,4,31,4,4],
	"barrier":[31,17,17,10,4], "fire_bolt":[4,6,23,31,14],
	"wind_cutter":[7,8,31,2,28], "lightning_arc":[6,12,31,6,12],
	"tempest_cutter":[9,19,6,25,18], "venom_web":[17,14,21,14,4],
	"flame_tornado":[21,31,14,12,6], "thunder_dash":[20,10,5,10,20],
	"recovery_shield":[31,21,31,14,4]
}


static func glyph(canvas: CanvasItem, pos: Vector2, id: String, size := 2) -> void:
	if not GLYPHS.has(id):
		return
	var mask: Array = GLYPHS[id]
	for row in 5:
		for x in 5:
			if mask[row] & (16 >> x):
				canvas.draw_rect(Rect2(pos+Vector2(x,row)*size,Vector2.ONE*size),Color(SkillRunner.COLORS[id]))


static func effects(canvas: Node2D, runner: SkillRunner) -> void:
	var fight := runner.battle
	var p := fight.player.position
	for foe in fight.foes:
		var pos := foe.position
		if runner.book.eligible(foe):
			var center := pos - Vector2(0, 39 if foe.hp > 0 else 9)
			canvas.draw_circle(center, 8, Color("0c1536"))
			canvas.draw_arc(center, 6, 0, TAU, 8, Color("f5abff"), 2)
			canvas.draw_circle(center, 2, Color.WHITE)
		elif foe.hp > 0:
			if foe.bound > 0:
				canvas.draw_arc(pos,18,0,TAU,8,Color("e8caff"),2)
			if foe.soaked > 0 or foe.venom_hits > 0:
				glyph(canvas, pos-Vector2(5,44), "poison_breath" if foe.venom_hits else "water_blade")
	if runner.barrier > 0:
		canvas.draw_arc(p-Vector2(0,6),21,0,TAU,12,Color("91eaff"),2)
	if runner.remaining <= 0:
		return
	var t := 1.0 - runner.remaining / 0.32
	var ink := Color(SkillRunner.COLORS.get(runner.fx,"de87ff"))
	ink.a = 1.0-t
	var start := runner.origin - Vector2(0,6)
	var finish := runner.end - Vector2(0,6)
	if runner.fx in SkillRunner.GUARDS or runner.fx in ["body_slam","flame_tornado","tempest_burst"]:
		var radius := 132 if runner.fx == "tempest_burst" else 96 if runner.fx == "flame_tornado" else 48 if runner.fx == "body_slam" else 25
		canvas.draw_arc(start, radius*(0.7+0.3*t), 0, TAU, 32, ink, 3)
	elif runner.fx == "poison_breath":
		var angle := start.direction_to(finish).angle()
		for i in range(-4,5):
			canvas.draw_circle(start + Vector2.from_angle(angle + i*0.23)*70*t,8,ink)
	else:
		canvas.draw_line(start,finish,ink,4)
		for i in 12:
			var at := start.lerp(finish,fmod(i*0.09+t,1.0))
			at += start.direction_to(finish).orthogonal() * sin(i*2.4+t*TAU) * 10
			canvas.draw_rect(Rect2(at.round(),Vector2(3,3)),ink)
