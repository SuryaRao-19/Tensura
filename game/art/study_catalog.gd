class_name StudyCatalog
extends RefCounted
## The review atlas is never a runtime unlock or an approval record.

const FILE := "res://data/art_studies.json"
var TURNS: Texture2D = load("res://assets/studies/turns.png")
var GEAR: Texture2D = load("res://assets/studies/equipment.png")
var HEADS: Texture2D = load("res://assets/studies/portraits.png")
var MASKS: Texture2D = load("res://assets/studies/masks.png")
var data: Dictionary = JSON.parse_string(FileAccess.get_file_as_string(FILE))


func view(row: Dictionary, facing: int) -> Rect2i:
	return Rect2i(facing*int(row.frame[0]),int(row.y),int(row.frame[0]),int(row.frame[1]))


func portrait(row: Dictionary, expression: int) -> Rect2i:
	return Rect2i(expression*128,int(row.portrait_y),128,128)


func validate() -> String:
	if data.get("version") != 1 or data.get("facings") != ["Front","Left","Back","Right"]:
		return "Bad direction contract"
	if data.get("expressions") != ["Neutral","Happy","Concerned","Angry","Sad"]:
		return "Bad expressions"
	var ids := {}
	var cast := {}
	var y := 0
	for row: Dictionary in data.studies:
		if ids.has(row.id) or not Registry.lookup("characters",row.actor) or row.id != row.actor+"_"+row.stage:
			return "Invalid stage"
		if row.approval != "pending":
			return "Review-only catalog"
		var rect := view(row,0)
		if row.y != y or row.portrait_y != ids.size()*128 or not Rect2i(Vector2i.ZERO,TURNS.get_size()).encloses(view(row,3)):
			return "Invalid region"
		if row.pivot != [float(rect.size.x/2),float(rect.size.y)]:
			return "Invalid foot pivot"
		if row.palette.size() < 12 or row.palette.size() > 24:
			return "Invalid palette"
		y += rect.size.y
		ids[row.id] = true
		cast[row.actor] = true
	if y != TURNS.get_height() or TURNS.get_size() != GEAR.get_size() or cast.size() != Registry.count("characters"):
		return "Incomplete roster"
	if HEADS.get_size() != Vector2(640,128*ids.size()) or MASKS.get_size() != Vector2(128,128*ids.size()):
		return "Portrait sheet mismatch"
	return ""
