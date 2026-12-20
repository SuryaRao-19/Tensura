extends Node2D

var elapsed := 0.0


func _process(delta: float) -> void:
	if not Settings.reduced_motion:
		elapsed += delta
		queue_redraw()


func _draw() -> void:
	for i in range(40):
		var x := 215 + (i * 73) % 255 + roundi(4 * sin(elapsed + i))
		var y := 243 - int(fmod(i * 31 + elapsed * (2 + i % 4), 177))
		var brightness := 0.6 + 0.4 * sin(2 * elapsed + i)
		draw_rect(Rect2i(x, y, 1 + i % 2, 1), Color(1, 0.87, 0.5, brightness))
