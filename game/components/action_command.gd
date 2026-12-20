class_name ActionCommand
extends RefCounted
## Local command boundary. No scene references, device state or network transport.

var actor_id: StringName
var action_id: StringName
var direction: Vector2
var tick: int


func _init(actor: StringName, action: StringName, aim: Vector2, simulation_tick: int) -> void:
	actor_id = actor
	action_id = action
	direction = aim.limit_length()
	tick = simulation_tick
