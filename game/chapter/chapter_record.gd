class_name ChapterRecord
extends RefCounted
## Only durable discoveries cross a rest. Reconstruct derived stats from bounded inputs.

const MAPS := ["cave_entry", "cave_pool", "cave_depths", "veldora_chamber"]
const CLAIMS := {
	"cave_entry_beetle_0":"beetle", "cave_entry_spider_1":"spider",
	"cave_pool_beetle_0":"beetle", "cave_pool_spider_1":"spider",
	"cave_depths_beetle_0":"beetle", "cave_depths_spider_1":"keeper",
	"cave_depths_hatchling_4":"hatchling",
	"cave_entry_beetle_2":"beetle", "cave_pool_beetle_2":"beetle",
	"cave_pool_spider_3":"spider", "cave_depths_spider_2":"spider", "cave_depths_beetle_3":"beetle"
}
const FLAGS := ["awake","umbrella","dinner","ticket","herb","rubble","silk","current","keeper","serpent",
	"prison","lonely","family","pact","exit","rest"]


static func capture(book: SkillBook, map: String, flags: Dictionary, echoes: Dictionary, seconds: int, style := {}) -> Dictionary:
	var data := GameState.initial()
	data.chapter_id = "c1"
	data.map_id = map
	data.playtime = seconds
	data.forms = ["slime"]
	data.flags = flags.duplicate()
	data.skills = book.known.duplicate()
	data.inventory = book.materials.duplicate()
	if flags.has("herb"):
		data.inventory.hipokute = 1
	if flags.has("serpent"):
		data.inventory.serpent_scale = 1
	if echoes.size() == 4:
		data.inventory.echo_pearl = 1
	data.quests = {"echoes":echoes.duplicate(), "claims":book.claimed.duplicate(), "earned":book.earned.duplicate()}
	data.equipment = {"slots":book.active.duplicate(), "ranks":book.ranks.duplicate(),
		"traits":book.passives.duplicate(), "builds":[book.presets.get(0),book.presets.get(1)]}
	if not style.is_empty():
		data.equipment.style = style.duplicate()
	if flags.has("pact"):
		data.relationships.veldora = 1 + int(flags.has("lonely")) + int(flags.has("prison"))
	return data.duplicate(true)


static func restore(data: Dictionary) -> SkillBook:
	var book := SkillBook.new()
	book.known = data.skills.duplicate()
	book.active = data.equipment.slots.duplicate()
	book.ranks = data.equipment.ranks.map(func(n): return int(n))
	book.passives = data.equipment.traits.map(func(n): return int(n))
	for i in 2:
		var build: Variant = data.equipment.builds[i]
		if build != null:
			book.presets[i] = {"slots":build.slots.duplicate(),"traits":build.traits.map(func(n): return int(n))}
	book.claimed = data.quests.claims.duplicate()
	for item: String in book.claimed.values():
		book.materials[item] = book.materials.get(item,0)+1
	book.points += book.claimed.size()-book.spent()
	for key: String in data.quests.earned:
		var id := key.get_slice("/",1)
		book.earned[key] = int(data.quests.earned[key])
		book.mastery[id] = book.mastery.get(id,0)+book.earned[key]
	return book


static func _count(n: Variant, low: int, high: int) -> bool:
	return (n is int or n is float) and n >= low and n <= high and floor(n) == n


static func _loadout(build: Dictionary, skills: Array) -> bool:
	if not build.get("slots") is Array or build.slots.size()!=4 or not build.get("traits") is Array:
		return false
	var seen := []
	for id: Variant in build.slots:
		if not id is String or (id!="" and (id not in skills or id in seen)):
			return false
		if id!="":
			seen.append(id)
	if seen.is_empty() or build.traits.size()>4:
		return false
	seen.clear()
	for branch: Variant in build.traits:
		if not _count(branch,0,5) or int(branch) in seen:
			return false
		seen.append(int(branch))
	return true


static func valid(data: Dictionary) -> bool:
	if data.map_id not in MAPS or data.forms != ["slime"] or not data.buildings.is_empty() or not data.cooldowns.is_empty():
		return false
	var flags: Dictionary = data.flags
	for key: String in flags:
		if key not in FLAGS or not flags[key] is bool or not flags[key]:
			return false
	var index := MAPS.find(data.map_id)
	if not flags.has("awake") or (flags.has("exit") and (not flags.has("pact") or index!=3)):
		return false
	if flags.has("family") and not flags.has("pact"):
		return false
	var quests: Dictionary = data.quests
	for key in ["claims","echoes","earned"]:
		if not quests.get(key) is Dictionary:
			return false
	for room: String in quests.echoes:
		if room not in MAPS or not quests.echoes[room] is bool or not quests.echoes[room]:
			return false
	var expected := ["water_blade"]
	for uid: String in quests.claims:
		if not CLAIMS.has(uid):
			return false
		var drop: Array = SkillBook.SOURCES[CLAIMS[uid]]
		if not quests.claims[uid] is String or quests.claims[uid] != drop[1]:
			return false
		if drop[0] not in expected:
			expected.append(drop[0])
	if expected.size()!=data.skills.size() or not expected.all(func(id): return id in data.skills):
		return false
	# Progress survives westward travel. A later discovery still needs its prerequisites.
	var reached := index
	if flags.has("rubble") and ("body_slam" not in expected or not flags.has("herb")):
		return false
	if flags.has("silk") and not flags.has("keeper"):
		return false
	for uid: String in quests.claims:
		reached = maxi(reached,MAPS.find(uid.get_slice("_",0)+"_"+uid.get_slice("_",1)))
	for room: String in quests.echoes:
		reached = maxi(reached,MAPS.find(room))
	if flags.has("current") or flags.has("serpent"):
		reached = maxi(reached,1)
	if flags.has("keeper"):
		reached = maxi(reached,2)
	if flags.has("pact") or flags.has("prison") or flags.has("lonely"):
		reached = 3
	if reached>=1 and not ("cave_entry_beetle_0" in quests.claims or "cave_entry_beetle_2" in quests.claims):
		return false
	if reached>=2 and not ("cave_entry_spider_1" in quests.claims or "cave_pool_spider_1" in quests.claims or "cave_pool_spider_3" in quests.claims):
		return false
	for n in reached:
		if requirement(MAPS[n],flags,expected)!="":
			return false
	if "poison_breath" in expected and not flags.has("keeper"):
		return false
	for key: String in quests.earned:
		if key.get_slice_count("/")!=2 or key.get_slice("/",0) not in MAPS or key.get_slice("/",1) not in expected:
			return false
		if not _count(quests.earned[key],1,SkillBook.CAP):
			return false
	var kit: Dictionary = data.equipment
	if not _loadout(kit,expected) or not kit.get("ranks") is Array or kit.ranks.size()!=6:
		return false
	for rank: Variant in kit.ranks:
		if not _count(rank,0,5):
			return false
	if not kit.get("builds") is Array or kit.builds.size()!=2:
		return false
	for build: Variant in kit.builds:
		if build != null and (not build is Dictionary or build.size()!=2 or not _loadout(build,expected)):
			return false
	var book := restore(data)
	if book.points<0 or book.passives.size()>book.capacity():
		return false
	for branch: int in book.passives:
		if book.ranks[branch]==0:
			return false
	var style := PartyBook.chapter_style(kit.get("style"))
	if kit.has("style") and style.is_empty():
		return false
	var clean := capture(book,data.map_id,flags,quests.echoes,int(data.playtime),style)
	var actual := data.duplicate()
	actual.erase("slot")
	actual.erase("rpg")
	# Serialized JSON uses floats for every numeric field, including trait arrays.
	return JSON.parse_string(JSON.stringify(clean)) == actual


static func requirement(map: String, flags: Dictionary, skills: Array) -> String:
	match map:
		"cave_entry":
			if not flags.has("herb"):
				return "herb"
			if "body_slam" not in skills:
				return "beetle"
			if not flags.has("rubble"):
				return "rubble"
		"cave_pool":
			if not flags.has("current"):
				return "current"
			if "sticky_thread" not in skills:
				return "spider"
		"cave_depths":
			if not flags.has("keeper"):
				return "keeper"
			if not flags.has("silk"):
				return "silk"
		"veldora_chamber":
			if not flags.has("pact"):
				return "dragon"
		_:
			return "pit"
	return ""
