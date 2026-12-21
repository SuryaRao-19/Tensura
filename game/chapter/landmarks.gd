class_name ChapterLandmarks
extends Node2D

const HERB := Vector2(176,272)
const RUBBLE := Vector2(592,272)
const SILK := Vector2(784,432)
const CURRENT := Vector2(336,272)
const PIT := Vector2(240,304)
const SEAL := Vector2(304,240)
var map := ""
var flags: Dictionary
var catalog: StudyCatalog
var time := 0.0


func _process(delta: float) -> void:
	if not Settings.reduced_motion:
		time += delta
		queue_redraw()


func near(at: Vector2) -> String:
	match map:
		"cave_entry":
			if not flags.has("herb") and at.distance_to(HERB)<=26:
				return "herb"
			if not flags.has("rubble") and at.distance_to(RUBBLE)<=44:
				return "rubble"
		"cave_pool":
			if at.distance_to(PIT)<=22:
				return "pit"
			if not flags.has("current") and at.distance_to(CURRENT)<=32:
				return "current"
		"cave_depths":
			if not flags.has("silk") and at.distance_to(SILK)<=36:
				return "silk"
		"veldora_chamber":
			if at.distance_to(SEAL)<=48 and not flags.has("pact"):
				return "dragon"
	return ""


func _ring(p: Vector2,r: float,ink: Color) -> void:
	draw_circle(p,r,Color(ink,0.17))
	for i in 3:
		var angle := time+i*TAU/3
		draw_arc(p,r,angle,angle+1.6,18,ink,1)
		var tip := (p+Vector2.from_angle(angle)*r).round()
		draw_rect(Rect2(tip-Vector2.ONE,Vector2(3,3)),Color.WHITE)


func _draw() -> void:
	match map:
		"cave_entry":
			if not flags.has("rubble"):
				_ring(RUBBLE,33,Color("f9be65"))
				for i in 7:
					var p := RUBBLE+Vector2(i*17%33-16,i*31%19-10)
					draw_rect(Rect2(p-Vector2(6,6),Vector2(13,12)),Color("18263e"))
					draw_rect(Rect2(p-Vector2(5,5),Vector2(11,8)),Color("916576"))
					draw_rect(Rect2(p-Vector2(4,5),Vector2(7,2)),Color("ffd982"))
			if not flags.has("herb"):
				_ring(HERB,16,Color("acff80"))
				for i in 5:
					var a := Vector2.from_angle(-PI*0.91+i*0.64)
					for j in 14:
						var pos := (HERB+a*j).round()
						var r := 2 if j>4 and j<11 else 1
						draw_rect(Rect2(pos,Vector2(r*2,r*2)),Color("39bc84") if j<9 else Color("abef6a"))
				draw_rect(Rect2(HERB-Vector2(1,2),Vector2(4,5)),Color("ffe799"))
		"cave_pool":
			if not flags.has("current"):
				_ring(CURRENT,23,Color("65daff"))
				_ring(CURRENT,12,Color("b3f6ff"))
			if not flags.has("serpent"):
				_ring(PIT,13,Color("d198ff"))
		"cave_depths":
			if not flags.has("silk"):
				_ring(SILK,29,Color("e7b1ff"))
				for i in 8:
					var img := Vector2.from_angle(i*PI/4)
					draw_line(SILK,SILK+img*28,Color("dabcea"))
				for i in 3:
					draw_arc(SILK,6+6*i,0,TAU,8,Color("eebaff"),1)
		"veldora_chamber":
			if flags.has("pact"):
				return
			var p := SEAL-Vector2(0,72)
			draw_circle(p,85,Color("102044b3"))
			_ring(p,82,Color("ffcc88"))
			for i in 6:
				var a := i*TAU/6+time*0.09
				draw_line(p+Vector2.from_angle(a)*82,p+Vector2.from_angle(a+2*PI/3)*82,Color("f5ba7d88"))
			draw_texture_rect_region(catalog.TURNS,Rect2(p-Vector2(80,80),Vector2(160,160)),catalog.view(catalog.data.studies[2],0))
			_ring(SEAL,15,Color("ffd686"))
