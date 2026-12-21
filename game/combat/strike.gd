class_name Strike
extends RefCounted
## A single authored animation timeline drives the active frames and their visual arc.

enum Phase { WINDUP, ACTIVE, RECOVERY, DONE }
const LIGHT := [
	Vector3(0.10, 0.08, 0.18),
	Vector3(0.12, 0.10, 0.20),
	Vector3(0.18, 0.12, 0.28),
]
const EPS := 0.000001
var timing: Vector3
var direction: Vector2
var power: int
var reach: float
var heavy: bool
var source_team: StringName
var elapsed := 0.0
var phase := Phase.WINDUP
var victims := {}
var serial: int
var predator := false
var critical := false
var skill_id := ""


func _init(id: int, team: StringName, aim: Vector2, frames: Vector3, strength: int, radius: float, charged := false) -> void:
	serial = id
	source_team = team
	direction = aim.normalized()
	timing = frames
	power = strength
	reach = radius
	heavy = charged


static func damage(base: int, attack: int, coefficient: float, defense: int, element := 1.0, crit := 1.0) -> int:
	var raw := (base + attack * coefficient) * 100.0 / (100 + maxi(0, defense))
	return maxi(1, roundi(raw * clampf(element, 0.25, 2.0) * crit))


func advance(delta: float) -> void:
	elapsed += delta
	if elapsed + EPS >= timing.x + timing.y + timing.z:
		phase = Phase.DONE
	elif elapsed + EPS >= timing.x + timing.y:
		phase = Phase.RECOVERY
	elif elapsed + EPS >= timing.x:
		phase = Phase.ACTIVE


func claim(id: StringName, team: StringName) -> bool:
	if team == source_team or phase != Phase.ACTIVE or victims.has(id):
		return false
	victims[id] = true
	return true


func overlaps(offset: Vector2, radius: float) -> bool:
	return offset.length() <= reach + radius and (
		offset.length() <= radius or direction.dot(offset.normalized()) >= (0.0 if heavy else 0.30))
