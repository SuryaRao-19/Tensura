extends Node

const ROUTES := {
	&"title": "res://ui/title.tscn",
	&"cave": "res://world/exploration.tscn",
	&"party": "res://party/party_run.tscn",
	&"journey": "res://journey/journey.tscn",
	&"village": "res://world/maps/goblin_village.tscn",
	&"trial": "res://world/trial.tscn",
	&"opening": "res://world/maps/modern_world.tscn",
	&"chapter": "res://chapter/campaign.tscn",
	&"art": "res://art/gallery.tscn",
	&"endgame": "res://endgame/endgame_arena.tscn",
	&"hd2d": "res://hd2d/hd2d_cave.tscn",
	&"rpg3d": "res://rpg3d/world3d.tscn",
}


func go(route: StringName) -> Error:
	if not ROUTES.has(route):
		return ERR_DOES_NOT_EXIST
	return get_tree().change_scene_to_file(ROUTES[route])
