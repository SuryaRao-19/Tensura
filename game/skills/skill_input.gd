class_name SkillInput
extends RefCounted

const DEFAULTS := {"slot0":KEY_Q,"slot1":KEY_E,"slot2":KEY_R,"slot3":KEY_F,"slot4":KEY_X,"gear":KEY_U,
	"absorb":KEY_G,"sage":KEY_T,"form":KEY_C,
	"party":KEY_P,"call":KEY_V,"order":KEY_H,"ride":KEY_N,"medicine":KEY_B,"diary":KEY_I,"requests":KEY_O,"roads":KEY_Y}
const PAD := [JOY_BUTTON_X,JOY_BUTTON_Y,JOY_BUTTON_A,JOY_BUTTON_B]
var keys := DEFAULTS.duplicate()


func _init() -> void:
	# Preserve existing M03 remaps. Display the replacement wherever it is used.
	for action: String in keys:
		if keys[action] in Settings.keys.values():
			for code in range(KEY_1, KEY_9+1):
				if not code in keys.values() and not code in Settings.keys.values():
					keys[action] = code
					break


func label(action: String) -> String:
	return OS.get_keycode_string(keys[action])


func read(event: InputEvent) -> String:
	if event is InputEventKey and event.pressed and not event.echo:
		for action: String in keys:
			if event.physical_keycode == keys[action]:
				return action
	if event is InputEventJoypadButton and event.pressed:
		var modifier := Input.get_joy_axis(event.device,JOY_AXIS_TRIGGER_LEFT)>0.45
		if modifier and event.button_index==JOY_BUTTON_RIGHT_STICK:
			return "gear"
		if modifier and event.button_index==JOY_BUTTON_START:
			return "roads"
		if event.button_index==JOY_BUTTON_DPAD_RIGHT:
			return "ride" if modifier else "party"
		if event.button_index==JOY_BUTTON_DPAD_LEFT:
			return "order" if modifier else "call"
		if event.button_index == JOY_BUTTON_LEFT_STICK:
			return "requests" if modifier else "sage"
		if event.button_index == JOY_BUTTON_DPAD_DOWN:
			return "medicine" if modifier else "absorb"
		if event.button_index == JOY_BUTTON_DPAD_UP:
			return "diary" if modifier else "form"
		if event.button_index==JOY_BUTTON_RIGHT_SHOULDER and Input.get_joy_axis(event.device,JOY_AXIS_TRIGGER_RIGHT)>0.45:
			return "slot4"
		if event.button_index in PAD and Input.get_joy_axis(event.device, JOY_AXIS_TRIGGER_RIGHT) > 0.45:
			return "slot%d" % PAD.find(event.button_index)
	return ""
