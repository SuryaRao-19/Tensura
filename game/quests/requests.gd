class_name Requests
extends RefCounted
## Each claimed row is its own receipt. No mission evidence occupies an inventory slot.
var rows := {}


func stage(id: String) -> String:
	return rows[id].state if rows.has(id) else "inactive"


func available(history: Dictionary) -> Array:
	var ids := []
	for id: String in Registry.quest_ids():
		if Registry.lookup("quests",id).field("gate") in history:
			ids.append(id)
	return ids


func active_at(map: String) -> Array:
	var ids := []
	for id: String in rows:
		if stage(id)=="active" and Registry.lookup("quests",id).field("map")==map:
			ids.append(id)
	return ids


func bonds() -> Dictionary:
	var result := {}
	for id: String in rows:
		if stage(id)=="claimed":
			var speaker: String = Registry.lookup("quests",id).field("speaker")
			result[speaker] = result.get(speaker,0)+1
	return result


func apply(id: String,event: String,history: Dictionary,bag: Dictionary,place := "",form := "",answer := -1) -> String:
	var quest := Registry.lookup("quests",id)
	if not quest or quest.field("gate") not in history:
		return "Request unavailable"
	match stage(id):
		"inactive":
			if event!="accept":
				return "Accept the request first"
			rows[id] = {"state":"active","answer":-1}
		"active":
			if place!=quest.field("map") or event!=quest.field("action") or answer not in [0,1]:
				return "Check the location and task"
			if event=="slip" and form!="slime":
				return "Slip through in slime form"
			rows[id] = {"state":"completed","answer":answer}
		"completed":
			if event!="claim":
				return "Collect the reward in Requests"
			var item: String = quest.field("reward")
			var error := Goods.exchange(bag,{},{item:1})
			if error!="":
				return error
			rows[id].state = "claimed"
		_:
			return "Already claimed"
	return ""


static func decode(raw: Variant,history: Dictionary,places: Array) -> Requests:
	if not raw is Dictionary or raw.size()>Registry.count("quests"):
		return null
	var result := Requests.new()
	for id: Variant in raw:
		if not id is String or not raw[id] is Dictionary or raw[id].size()!=2:
			return null
		var quest := Registry.lookup("quests",id)
		var entry: Dictionary = raw[id]
		if not quest or quest.field("gate") not in history or not entry.get("state") is String:
			return null
		if entry.state=="active":
			if not Goods.integer(entry.get("answer"),-1,-1):
				return null
		elif entry.state in ["completed","claimed"]:
			if quest.field("map") not in places or not Goods.integer(entry.get("answer"),0,1):
				return null
		else:
			return null
		result.rows[id] = {"state":entry.state,"answer":int(entry.answer)}
	return result
