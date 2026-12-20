class_name CaveHud
extends Control

const GOLD := Color("ffda86")
const AQUA := Color("7bffdf")
const PANEL := Color("091425ee")
const WHITE := Color("edf9ff")
var room: CaveMap
var player: CaveExplorer
var hint := ""
var discoveries := 0
var selection := -1
var checkpoint := ""
var fade := 0.0
var controller := false
var minimap: ImageTexture


func show_room(next: CaveMap, actor: CaveExplorer) -> void:
	room = next
	player = actor
	var image := Image.create_empty(room.size.x / 16, room.size.y / 16, false, Image.FORMAT_RGBA8)
	for y in image.get_height():
		for x in image.get_width():
			var color := Color("587287") if room.walkable(Vector2i(x, y)) else Color("111f36")
			if room.plan[y >> 1][x >> 1] == "~":
				color = Color("16506f")
			image.set_pixel(x, y, color)
	minimap = ImageTexture.create_from_image(image)
	queue_redraw()


func label(x: int, y: int, text: String, color := WHITE, size := 10) -> void:
	draw_string(ThemeDB.fallback_font, Vector2(x, y), text, HORIZONTAL_ALIGNMENT_LEFT, -1, size, color)


func _draw() -> void:
	if not room:
		return
	if selection < 0:
		draw_rect(Rect2i(9, 8, 143, 33), PANEL)
		draw_rect(Rect2i(9, 8, 2, 33), GOLD)
		label(18, 21, "STORM DRAGON CAVE", GOLD, 8)
		label(18, 35, room.room_name, WHITE, 11)
		label(122, 35, "%d / 4" % discoveries, AQUA, 9)
	var scale_factor := mini(4, 196 / minimap.get_width()) if selection >= 0 else 1
	var extent := minimap.get_size() * scale_factor
	var origin := Vector2(112, 121) - extent/2 if selection >= 0 else Vector2(468 - extent.x, 12)
	if selection >= 0:
		draw_rect(Rect2i(0, 0, 480, 270), Color("051126df"))
		label(36, 30, room.room_name, WHITE, 14)
		label(36, 207, "Pink      You", Color("ff92a9"))
		label(36, 221, "Gold     Echo stone", GOLD)
		label(36, 236, "Aqua    Checkpoint", AQUA)
		label(36, 251, "White   Passage")
		label(245, 43, "CAVE SURVEY", GOLD, 14)
		label(245, 65, "Echo stones     %d / 4" % discoveries)
		label(245, 81, "Anchor     " + checkpoint, AQUA)
		for i in 3:
			if selection == i:
				draw_rect(Rect2i(240, 97 + i*23, 177, 21), Color("22516a"))
			label(248, 112 + i*23, ["Resume", "Return to anchor", "Leave for title"][i], GOLD if selection == i else WHITE)
		label(245, 191, "Leaving resets this survey.", GOLD, 9)
		label(245, 216, "Left stick    RB run    A interact" if controller else "WASD   Shift run   Enter interact")
		label(245, 233, "D-pad    A select    B close" if controller else "↑ ↓   Enter select    Esc close")
	draw_rect(Rect2(origin - Vector2(3,3), extent + Vector2(6,6)), PANEL)
	draw_texture_rect(minimap, Rect2(origin, extent), false)
	for mark: String in room.points:
		if mark != "E":
			var point := origin + room.points[mark] / 16 * scale_factor
			var color := AQUA if mark == "+" else GOLD if mark == "*" else WHITE
			var radius := 3 if selection >= 0 else 1
			draw_rect(Rect2(point-Vector2.ONE*radius, Vector2.ONE*(2*radius+1)), color)
	var here := (origin + player.position / 16 * scale_factor).round()
	draw_circle(here, 4 if selection >= 0 else 2, Color("10172c"))
	draw_circle(here, 3 if selection >= 0 else 1, Color("ff7993"))
	if selection < 0:
		var text := hint
		if text.is_empty():
			text = "Stick  Move     RB  Run     Back  Map" if controller else "WASD  Move     Shift  Run     M  Map"
		var w := ceili(ThemeDB.fallback_font.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, 10).x) + 18
		draw_rect(Rect2i((480-w)/2, 241, w, 20), PANEL)
		label((480-w)/2+9, 255, text, WHITE if hint.is_empty() else GOLD)
	if fade > 0:
		draw_rect(Rect2i(0, 0, 480, 270), Color(0.04, 0.07, 0.14, fade))
