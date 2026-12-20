class_name PoseClock
extends RefCounted
## Only consumes Strike state. A presentation frame never enables a hitbox.
## The 12 fps authoring track is retimed separately inside each combat phase.

const ACTIVE_START := 2
const ACTIVE_END := 3
const COUNT := 8


static func frame(attack: Strike) -> int:
	match attack.phase:
		Strike.Phase.WINDUP:
			return _sample(attack.elapsed,attack.timing.x,0,ACTIVE_START-1)
		Strike.Phase.ACTIVE:
			return _sample(attack.elapsed-attack.timing.x,attack.timing.y,ACTIVE_START,ACTIVE_END)
		Strike.Phase.RECOVERY:
			return _sample(attack.elapsed-attack.timing.x-attack.timing.y,attack.timing.z,ACTIVE_END+1,COUNT-1)
	return COUNT-1


static func _sample(time: float, span: float, start: int, finish: int) -> int:
	var amount := time/maxf(span,Strike.EPS)
	return clampi(start+floori(amount*(finish-start+1)),start,finish)
