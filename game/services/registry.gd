extends Node

const CATALOG := "res://data/catalog.json"
var _indexes: Dictionary = {}
var _routes: Dictionary = {}


func _ready() -> void:
	var error := load_catalog(JSON.parse_string(FileAccess.get_file_as_string(CATALOG)))
	if not error.is_empty():
		push_error(error)
		get_tree().quit(1)


func lookup(group: String, id: String) -> Definition:
	return _indexes.get(group, {}).get(id)


func count(group: String) -> int:
	return _indexes.get(group, {}).size()


func load_catalog(source: Variant) -> String:
	# Stage the whole graph so a bad record cannot partially replace the current one.
	if not source is Dictionary or not source.get("world") is Dictionary:
		return "Missing world"
	var world: Dictionary = source.world
	if world.get("tile_size") != 16 or not world.get("edges") is Array:
		return "Invalid world layout"
	var staged := {}
	for group: String in ["chapters", "maps", "characters", "skills"]:
		var rows: Variant = world.get(group) if group == "maps" else source.get(group)
		if not rows is Array or rows.is_empty():
			return "Missing " + group
		var index: Dictionary[String, Definition] = {}
		for row: Variant in rows:
			if not row is Dictionary or not row.get("id") is String or not row.id.is_valid_identifier():
				return "Invalid ID in " + group
			if index.has(row.id):
				return "Duplicate ID: " + row.id
			index[row.id] = Definition.new(row)
		staged[group] = index
	for chapter: Dictionary in source.chapters:
		var entry: Definition = staged.maps.get(chapter.get("entry_map"))
		if not entry or entry.field("chapter") != chapter.id:
			return "Invalid chapter entry: " + chapter.id
	for map: Dictionary in world.maps:
		if not staged.chapters.has(map.get("chapter")) or map.get("spawn") != "entry":
			return "Invalid map: " + map.id
	var routes := {}
	for edge: Variant in world.edges:
		if not edge is Dictionary or not staged.maps.has(edge.get("a")) or not staged.maps.has(edge.get("b")):
			return "Dangling portal"
		if not edge.get("bidirectional") is bool:
			return "Invalid direction"
		routes.get_or_add(edge.a, []).append(edge.b)
		if edge.bidirectional:
			routes.get_or_add(edge.b, []).append(edge.a)
	for skill: Dictionary in source.skills:
		if not staged.chapters.has(skill.get("unlock_chapter")) or skill.get("effect_id") != skill.id:
			return "Invalid skill: " + skill.id
		if skill.get("kind") not in ["active", "unique"] or not skill.get("name") is String:
			return "Invalid skill metadata: " + skill.id
		for field: String in ["mp", "power", "cooldown_seconds"]:
			var value: Variant = skill.get(field)
			if not (value is float or value is int) or not is_finite(value) or value < 0:
				return "Invalid skill balance: " + skill.id
		if skill.mp > 12 or skill.mp != floor(skill.mp) or skill.cooldown_seconds <= 0:
			return "Invalid skill cost: " + skill.id
	for id: String in SkillRunner.NOTES:
		if not staged.skills.has(id) or staged.skills[id].field("kind") != "active":
			return "Missing playable skill: " + id
	for actor: Dictionary in source.characters:
		if not staged.chapters.has(actor.get("first_chapter")):
			return "Invalid character: " + actor.id
	_routes = routes
	_indexes = staged
	return ""


func can_travel(origin: String, target: String, unlocked: Array, credits_seen := false) -> bool:
	if not target in _routes.get(origin, []):
		return false
	if target == "developer_room" and not credits_seen:
		return false
	return lookup("maps", target).field("chapter") in unlocked
