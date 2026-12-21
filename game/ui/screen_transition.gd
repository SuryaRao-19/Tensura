extends CanvasLayer
## Cinematic JRPG scene transition autoload (diagonal slash, iris, diamond crystal wipe).

signal transition_midpoint()

var rect := ColorRect.new()
var mat := ShaderMaterial.new()
var transitioning := false
var _tween: Tween


func _ready() -> void:
	layer = 95
	mat.shader = preload("res://shaders/transition.gdshader")
	mat.set_shader_parameter("progress", 0.0)
	rect.material = mat
	rect.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	rect.visible = false
	add_child(rect)


func transition_to(route: StringName, style := 0, duration := 0.34) -> Error:
	if transitioning:
		return ERR_BUSY
	if not SceneRouter.ROUTES.has(route):
		return ERR_DOES_NOT_EXIST
	if Settings.reduced_motion or DisplayServer.get_name() == "headless":
		return SceneRouter.go(route)
	transitioning = true
	mat.set_shader_parameter("style", style % 3)
	rect.visible = true
	rect.mouse_filter = Control.MOUSE_FILTER_STOP
	if _tween and _tween.is_running():
		_tween.kill()
	_tween = create_tween()
	_tween.tween_method(_set_progress, 0.0, 1.0, duration * 0.5).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_IN)
	_tween.tween_callback(func():
		SceneRouter.go(route)
		transition_midpoint.emit()
	)
	_tween.tween_method(_set_progress, 1.0, 0.0, duration * 0.5).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	_tween.tween_callback(_finish)
	return OK


func _set_progress(v: float) -> void:
	mat.set_shader_parameter("progress", v)


func _finish() -> void:
	rect.visible = false
	rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	transitioning = false
