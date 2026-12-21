class_name RareFoes
extends RefCounted
## Optional noncanon challengers during excursions. Safe escape east, scoped reward, no story flags.
const DEFS := {
	"gilded_beetle":["jura_path","Gilded Carapace","beetle",0,"crystal",Color("ffd970"),
		"An amber-shelled wanderer rarely seen off the road. Heavy blows crack its guard."],
	"ash_weaver":["trade_road","Ash Weaver","spider",1,"silk",Color("ff9e7d"),
		"A soot-veined spinner patrolling at dusk. Sidestep its fanned webs and close in."],
	"jade_prowler":["marsh_crossing","Reed Stalker","prowler",2,"scale",Color("80f2c8"),
		"A mist-coated stray wolf near the old piers. Cross its lunge and counter cleanly."]
}
const MARK_COLOR := Color("b794f6")
const DONE_COLOR := Color("7d9891")


static func for_map(map_id: String) -> String:
	for id: String in DEFS:
		if DEFS[id][0]==map_id:
			return id
	return ""


static func point(room: Trail) -> Vector2:
	return Vector2(784.0,room.points.E.y+(64.0 if room.map_id=="jura_path" else -64.0))


static func spawn(id: String,battle: Encounter,player_pos: Vector2,room: Trail,art: StudyCatalog) -> CaveEnemy:
	var spec: Array = DEFS[id]
	var role: String = spec[2]
	var spot := point(room)
	for offset: Vector2 in [Vector2(-112,0),Vector2(112,0),Vector2(0,-64),Vector2(0,64)]:
		var candidate := player_pos+offset
		if candidate.distance_to(room.points.E)>44 and candidate.distance_to(room.points[">"])>44:
			if room.walkable(Vector2i(candidate/16),false):
				spot = candidate
				break
	var foe: CaveEnemy
	if role=="prowler":
		foe = Adversary.new("prowler",spot,battle,art)
		foe.maximum = roundi(96*[0.75,1.0,1.25][battle.level])
	else:
		foe = battle.spawn(role,spot,id=="gilded_beetle")
		foe.maximum = roundi((76 if role=="beetle" else 72)*[0.75,1.0,1.25][battle.level])
	foe.uid = StringName("rare_"+id)
	foe.boss = false
	foe.miniboss = true
	foe.hp = foe.maximum
	foe.modulate = spec[5]
	foe.aggro = true
	return foe


static func guide_entry(uid: StringName) -> Array:
	var id := String(uid).trim_prefix("rare_")
	if not DEFS.has(id):
		return []
	return [DEFS[id][1]+" (noncanon)",DEFS[id][6]]
