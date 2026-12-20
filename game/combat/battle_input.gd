class_name BattleInput
extends RefCounted

const MAPPINGS := {
	"light": [MOUSE_BUTTON_LEFT, JOY_BUTTON_X],
	"heavy": [MOUSE_BUTTON_RIGHT, JOY_BUTTON_Y],
	"dodge": [0, JOY_BUTTON_B],
	"guard": [0, JOY_BUTTON_LEFT_SHOULDER],
	"target": [MOUSE_BUTTON_MIDDLE, JOY_BUTTON_RIGHT_STICK],
	"interact": [0, JOY_BUTTON_A],
}


static func bind() -> void:
	for action: String in MAPPINGS:
		if InputMap.has_action(action):
			InputMap.action_erase_events(action)
		else:
			InputMap.add_action(action)
		var mapping: Array = MAPPINGS[action]
		var key := InputEventKey.new()
		key.physical_keycode = KEY_ENTER if action == "interact" else Settings.keys[action]
		InputMap.action_add_event(action, key)
		var pad := InputEventJoypadButton.new()
		pad.button_index = mapping[1]
		InputMap.action_add_event(action, pad)
		if mapping[0]:
			var mouse := InputEventMouseButton.new()
			mouse.button_index = mapping[0]
			InputMap.action_add_event(action, mouse)


static func stick(raw: Vector2) -> Vector2:
	return raw.normalized() if raw.length() > 0.24 else Vector2.ZERO


static func right_stick() -> Vector2:
	for device in Input.get_connected_joypads():
		var value := stick(Vector2(Input.get_joy_axis(device, JOY_AXIS_RIGHT_X),
			Input.get_joy_axis(device, JOY_AXIS_RIGHT_Y)))
		if value != Vector2.ZERO:
			return value
	return Vector2.ZERO
