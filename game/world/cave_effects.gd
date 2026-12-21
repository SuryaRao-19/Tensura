class_name CaveEffects
extends Node2D
## Overlay effects are separate from the collision atlas and never advance simulation.

const CYAN := Color("79ffe1")
const GOLD := Color("ffda86")
var room: CaveMap
var weather := ""
var time := 0.0
var examined := false
var lit := false


func _process(delta: float) -> void:
	if not Settings.reduced_motion:
		time += delta
		queue_redraw()


func _draw() -> void:
	if weather=="Rain":
		for i in 115:
			var at := Vector2(fposmod(i*131-time*56,room.size.x),fposmod(i*71+time*216,room.size.y))
			draw_line(at,at+Vector2(-2,7),Color("bcdfff77"))
	elif weather=="Mist":
		draw_rect(Rect2(Vector2.ZERO,Vector2(room.size)),Color("bcdfff23"))
	elif weather=="Cinders":
		for i in 48:
			var at := Vector2(fposmod(i*173+time*8,room.size.x),fposmod(i*101-time*18,room.size.y))
			draw_rect(Rect2(at,Vector2(2,2)),Color("ff8d56ad"))
	for p in room.water:
		var t := time * 1.7 + p.x * 0.31 + p.y
		var offset := Vector2(roundf(sin(t) * 7), roundf(cos(t * 0.5) * 9))
		draw_rect(Rect2(p + offset, Vector2(6, 1)), Color(0.4, 1, 1, 0.4 + 0.3 * sin(t)))
	for mark: String in room.points:
		var p: Vector2 = room.points[mark]
		var height := roundf(sin(time * 3) * 2)
		if mark in "<>":
			var direction := 1 if mark == ">" else -1
			for i in range(-7, 8):
				var x := direction * (5 - absi(i))
				draw_rect(Rect2(p + Vector2(x-2, i), Vector2(5, 2)), Color("1e213b"))
				draw_rect(Rect2(p + Vector2(x-1, i), Vector2(3, 1)), GOLD)
				draw_rect(Rect2(p + Vector2(x-9*direction, i), Vector2(2, 1)), GOLD)
		elif mark != "E":
			var beacon := mark == "+"
			if beacon and room.has_node("CampaignStage"):
				continue
			var ink := CYAN if beacon else GOLD
			var active := lit if beacon else examined
			draw_rect(Rect2(p + Vector2(-11, -2), Vector2(22, 6)), Color("171933"))
			draw_rect(Rect2(p + Vector2(-9, -4), Vector2(18, 5)), Color("7888a5"))
			draw_rect(Rect2(p + Vector2(-7, -7), Vector2(14, 6)), Color("344665"))
			draw_rect(Rect2(p + Vector2(-5, -6), Vector2(10, 1)), ink)
			var center := p + Vector2(0, height-17)
			for y in range(-7, 8):
				var radius := int((7 - abs(y)) * 0.8)
				draw_rect(Rect2(center + Vector2(-radius, y), Vector2(radius*2+1, 1)), ink)
				if radius > 1 and not active:
					draw_rect(Rect2(center + Vector2(1-radius, y), Vector2(radius*2-1, 1)), Color("183450"))
			if active:
				draw_rect(Rect2(center - Vector2(1, 2), Vector2(3, 5)), Color.WHITE)
	for i in range(110):
		var x := (i * 167) % room.size.x + roundi(3 * cos(time + i))
		var y := (i * 61) % room.size.y + roundi(6 * sin(time + i))
		draw_rect(Rect2i(x, y, 2, 1), Color(0.96, 0.95, 0.59, 0.4 + 0.35 * sin(time * 2 + i)))
