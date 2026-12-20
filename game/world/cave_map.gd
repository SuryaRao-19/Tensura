class_name CaveMap
extends Node2D

const TILE := 16
const BLOCKED := "#~C"

@export var map_id: String
@export var room_name: String
@export var discovery: String
@export var west: String
@export var east: String
@export var terrain: Texture2D
@export var plan: PackedStringArray
var points: Dictionary[String, Vector2] = {}
var size: Vector2i
var grid := AStarGrid2D.new()
var actors := Node2D.new()
var terrain_layer := TileMapLayer.new()
var water: Array[Vector2] = []


func _ready() -> void:
	size = Vector2i(terrain.get_size())
	terrain_layer.name = "Ground"
	add_child(terrain_layer)
	var triggers := Node2D.new()
	triggers.name = "Triggers"
	add_child(triggers)
	actors.name = "Actors"
	actors.y_sort_enabled = true
	add_child(actors)
	for y in plan.size():
		for x in plan[y].length():
			var mark := plan[y][x]
			var center := Vector2(x * 32 + 16, y * 32 + 16)
			if mark == "~":
				water.append(center)
			if mark in "E+*<>":
				var marker := Marker2D.new()
				marker.name = {"E": "Entry", "+": "Checkpoint", "*": "Discovery", "<": "West", ">": "East"}[mark]
				marker.position = center
				triggers.add_child(marker)
				points[mark] = center
	_build_layers()


func walkable(cell: Vector2i, slime := true) -> bool:
	if not Rect2i(Vector2i.ZERO, size / TILE).has_point(cell):
		return false
	var mark := plan[cell.y >> 1][cell.x >> 1]
	if mark == "g":
		return slime and cell.x % 2 == 1
	return not mark in BLOCKED


func _build_layers() -> void:
	# Each map is its own painted atlas. Art, physics and nav share a 16px grid.
	var atlas := TileSetAtlasSource.new()
	atlas.texture = terrain
	atlas.texture_region_size = Vector2i.ONE * TILE
	var tiles := TileSet.new()
	tiles.tile_size = Vector2i.ONE * TILE
	tiles.add_physics_layer()
	tiles.add_source(atlas, 0)
	terrain_layer.tile_set = tiles
	grid.region = Rect2i(Vector2i.ZERO, size / TILE)
	grid.diagonal_mode = AStarGrid2D.DIAGONAL_MODE_NEVER
	grid.update()
	var nav := NavigationRegion2D.new()
	var poly := NavigationPolygon.new()
	var vertices := PackedVector2Array()
	var cols := grid.region.size.x + 1
	for y in range(grid.region.size.y + 1):
		for x in cols:
			vertices.append(Vector2(x, y) * TILE)
	poly.vertices = vertices
	for y in grid.region.size.y:
		for x in grid.region.size.x:
			var cell := Vector2i(x, y)
			atlas.create_tile(cell)
			terrain_layer.set_cell(cell, 0, cell)
			if walkable(cell):
				var index := y * cols + x
				poly.add_polygon(PackedInt32Array([index, index+1, index+cols+1, index+cols]))
			else:
				grid.set_point_solid(cell)
				var data := atlas.get_tile_data(cell, 0)
				data.add_collision_polygon(0)
				data.set_collision_polygon_points(0, 0, PackedVector2Array([
					Vector2(-8,-8), Vector2(8,-8), Vector2(8,8), Vector2(-8,8)]))
	nav.navigation_polygon = poly
	nav.name = "Navigation"
	add_child(nav)


func spawn_from(origin: String) -> Vector2:
	if origin == east:
		return points[">"] + Vector2.LEFT * 32
	return points["E"]


func nearest(point: Vector2) -> String:
	for mark: String in points:
		if mark != "E" and points[mark].distance_to(point) <= 28:
			return mark
	return ""


func guide_slime(position_in_room: Vector2, direction: Vector2) -> Vector2:
	# A small lateral assist lets digital input enter a 16px gap with a 12px body.
	# Steer via physics rather than teleporting through the lip of the wall.
	var ahead := Vector2i(position_in_room + direction * 17) / 32
	if plan[ahead.y][ahead.x] != "g":
		return direction
	var offset := float(ahead.x * 32 + 24) - position_in_room.x
	if absf(offset) > 12 or absf(offset) <= 1:
		return direction
	return Vector2(signf(offset), direction.y).normalized()
