extends CanvasLayer
## Optional pixel-safe CRT scanline overlay (off by default, never blocks pointer input).

var overlay := Control.new()


func _ready() -> void:
	layer = 100
	overlay.name = "CrtLines"
	overlay.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	overlay.mouse_filter = Control.MOUSE_FILTER_IGNORE
	overlay.draw.connect(_draw_scanlines)
	overlay.resized.connect(overlay.queue_redraw)
	add_child(overlay)
	EventBus.presentation_changed.connect(sync_visibility)
	sync_visibility()


func sync_visibility() -> void:
	overlay.visible = Settings.crt_filter
	if overlay.visible:
		overlay.queue_redraw()


func _draw_scanlines() -> void:
	var h := int(overlay.size.y) if overlay.size.y > 0 else 270
	var w := int(overlay.size.x) if overlay.size.x > 0 else 480
	for y in range(0, h, 2):
		overlay.draw_rect(Rect2(0, y, w, 1), Color(0, 0, 0, 0.16))
	overlay.draw_rect(Rect2(0, 0, w, 2), Color(0, 0, 0, 0.25))
	overlay.draw_rect(Rect2(0, h - 2, w, 2), Color(0, 0, 0, 0.25))
