extends Node

const ROUTES := {
	&"title": "res://ui/title.tscn",
	&"cave": "res://world/exploration.tscn",
}


func go(route: StringName) -> Error:
	if not ROUTES.has(route):
		return ERR_DOES_NOT_EXIST
	return get_tree().change_scene_to_file(ROUTES[route])
