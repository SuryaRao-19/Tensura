class_name Chronicle
extends VillageSave
## The settlement and the party live in this story slot. No practice files are opened.
const Landmarks := preload("res://quests/landmarks.gd")
var rpg := PlayerProgression.initial()
var discoveries := {}
var rares := {}
var requests := Requests.new()
var cave := {}
var history := {}
var memories := {}
var stop := "tracks"
var visit := ""
var grove := false
var form := "slime"
var book: SkillBook
var party: PartyBook
var elapsed := 0.0
var slot := 0
var journal := ""


func load_profile() -> void:
	pass


func place() -> String:
	return Road.STOPS[stop][1] if visit=="" else visit


func chapter() -> String:
	return Road.chapter(stop)


func routes() -> Array:
	var places := []
	for id: String in Road.ORDER:
		var map: String = Road.STOPS[id][1]
		if map not in places:
			places.append(map)
		if id==stop:
			break
	if grove:
		places.append("secret_grove")
	if stop=="freedom":
		places.append("developer_room")
	return places


func start(data: Dictionary, active: int) -> void:
	slot = active
	cave = data.duplicate(true)
	cave.erase("slot")
	rpg = cave.get("rpg",PlayerProgression.initial())
	cave.erase("rpg")
	# Add the village founding grant once. Keep cave overflow in the field satchel.
	current.coins = mini(Village.CAP,current.coins+rpg.coins)
	for id: String in rpg.cargo.keys():
		if Goods.exchange(current.bag,{},{id:rpg.cargo[id]})=="":
			rpg.cargo.erase(id)
	elapsed = cave.playtime
	book = ChapterRecord.restore(cave)
	book.journey = true
	party = PartyBook.new()
	party.look.merge(PartyBook.chapter_style(cave.equipment.get("style")),true)
	sync()


func sync() -> void:
	rpg.coins = current.coins
	book.chapter = chapter()
	book.shizu_complete = current.step>=3
	book.form = form
	party.campaign(current,routes(),chapter())
	party.request_bonds = requests.bonds()
	journal = "%d / 22   •   %d memories"%[history.size(),memories.size()]


func grove_path() -> bool:
	return place()=="jura_path" and "names" in history and Registry.can_travel(
		"jura_path","secret_grove",["c5"])


func can_visit(target: String) -> bool:
	if target=="developer_room":
		return stop=="freedom" and Registry.can_travel("council","developer_room",["epilogue"],true)
	if target=="secret_grove" and not grove:
		return false
	if stop=="freedom":
		return target in routes()
	if Road.STOPS[stop][1]!="goblin_village" or target=="goblin_village":
		return false
	return target in routes() and "pack" in history


func can_depart() -> bool:
	return visit=="" and not (stop in ["shelter","forge","home","feast"] and current.need_build())


func advance(answer: int) -> bool:
	if stop=="freedom" or answer<0 or answer>int(Road.CHOICES.has(stop)) or not can_depart():
		return false
	if Road.EVENTS.has(stop) and current.event(Road.EVENTS[stop])!="":
		return false
	form = book.form
	var previous := stop
	rpg.chief = ""
	history[previous] = answer
	stop = Road.ORDER[Road.ORDER.find(previous)+1]
	sync()
	for skill: String in Road.GRANTS.get(previous,[]):
		book._learn(skill,false)
	if previous in Road.ENDS:
		book.points += 2
	if previous=="pack":
		book._learn("acid_shot",false)
		party.invite(1)
		party.invite(0)
	if previous=="farewell":
		form = "human"
		book.form = form
	return true


func personal() -> Dictionary:
	var result: Dictionary = cave.relationships.duplicate()
	for id: String in memories:
		if id.right(1)!="2":
			result[id] = 1
	for id: String in history:
		if Road.CHOICES.has(id):
			result[id+"/"+str(history[id])] = 1
	for id: String in party.recruited:
		result[id] = party.score(PartyBook.CAST.find(id))
	var earned_bonds := requests.bonds()
	for speaker: String in earned_bonds:
		result["request/"+speaker] = earned_bonds[speaker]
	return result


func request(id: String,event: String,answer := -1) -> String:
	var before := requests.rows.duplicate(true)
	var stock := current.bag.duplicate()
	var error := requests.apply(id,event,history,current.bag,place(),book.form,answer)
	if error!="":
		return error
	var previous := rpg.duplicate(true)
	var silver := current.coins
	if event=="claim":
		PlayerProgression.gain_xp(rpg,90)
		current.coins = mini(Village.CAP,current.coins+35)
	if not checkpoint():
		rpg.assign(previous)
		current.coins = silver
		requests.rows = before
		current.bag.assign(stock)
		sync()
		return "Could not save. Request unchanged."
	EventBus.quest_updated.emit(StringName(id),StringName(requests.stage(id)))
	return ""


func buy_local(item: String) -> String:
	if visit not in discoveries or visit not in Landmarks.STALLS or item not in Landmarks.STALLS[visit][2]:
		return "No offer here"
	var price := Goods.price(item)
	if current.coins<price:
		return "Not enough coins"
	var stock := current.bag.duplicate()
	var error := Goods.exchange(current.bag,{},{item:1})
	if error!="":
		return error
	current.coins -= price
	if not checkpoint():
		current.coins += price
		current.bag.assign(stock)
		return "Could not save. Coins returned."
	return ""


func discover() -> String:
	if not visit or not can_visit(visit) or visit not in Landmarks.SITES:
		return "No landmark here"
	if discoveries.has(visit):
		return "Already recorded"
	var item: String = Landmarks.SITES[visit][2]
	var stock := current.bag.duplicate()
	var error := Goods.exchange(current.bag,{},{item:1})
	if error!="":
		return error
	discoveries[visit] = true
	var previous := rpg.duplicate(true)
	PlayerProgression.gain_xp(rpg,25)
	if not checkpoint():
		rpg.assign(previous)
		discoveries.erase(visit)
		current.bag.assign(stock)
		return "Could not save. Landmark unchanged."
	return ""


func claim_rare(id: String) -> String:
	if not visit or not can_visit(visit) or id not in RareFoes.DEFS or RareFoes.DEFS[id][0]!=visit:
		return "No rare challenger here"
	if rares.has(id):
		return "Already claimed"
	var item: String = RareFoes.DEFS[id][4]
	var stock := current.bag.duplicate()
	var error := Goods.exchange(current.bag,{},{item:1})
	if error!="":
		return error
	rares[id] = true
	if not checkpoint():
		rares.erase(id)
		current.bag.assign(stock)
		return "Could not save. Reward unchanged."
	return ""


func record() -> Dictionary:
	book.bar()
	var data := GameState.initial()
	data.rpg = rpg.duplicate(true)
	data.rpg.coins = current.coins
	data.chapter_id = chapter()
	data.map_id = place()
	data.playtime = int(elapsed)
	data.skills = book.known.duplicate()
	data.forms = ["slime","human"] if current.step>=3 else ["slime"]
	data.inventory = current.bag.duplicate()
	data.buildings = current.buildings.duplicate()
	data.companion = party.kit().member
	data.flags = {"stop":stop,"visit":visit,"form":form,"credits_seen":stop=="freedom"}
	data.relationships = personal()
	data.quests = {"origin":cave,"history":history,"memories":memories,"earned":book.earned}
	# Omit the extension until the first acceptance so existing M09 slots round-trip.
	if not discoveries.is_empty():
		data.quests.discoveries = discoveries
	if not rares.is_empty():
		data.quests.rares = rares
	if grove:
		data.quests.grove = true
	if not requests.rows.is_empty():
		data.quests.requests = requests.rows
	data.equipment = {"village":current.snapshot(),"party":party.snapshot(),"slots":book.active,
		"ranks":book.ranks,"traits":book.passives,"builds":[book.presets.get(0),book.presets.get(1)]}
	return data.duplicate(true)


func checkpoint() -> bool:
	form = book.form
	sync()
	return slot>0 and SaveService.checkpoint(slot,record())==OK


func run(verb: String,id := "",count := 1) -> String:
	if verb in ["event","recover"]:
		return "Finish the current story objective"
	var old := current
	var next := Village.decode(old.snapshot())
	var worn: Dictionary = rpg.equipped.duplicate()
	var slot := ""
	if verb=="equip" and id in Goods.ITEMS:
		for key: String in PlayerProgression.SLOTS:
			if PlayerProgression.fits(key,id):
				slot = key
	elif verb=="remove":
		slot = {"Blade":"weapon","Armor":"armor","Charm":"accessory"}.get(id,"")
	var problem := PlayerProgression.equip(rpg,next.bag,slot,id if verb=="equip" else "") if slot else next.act(verb,id,count)
	if problem!="":
		return problem
	current = next
	if not checkpoint():
		current = old
		rpg.equipped = worn
		sync()
		return "Save failed. Nothing changed."
	return ""


static func _valid_origin(data: Variant) -> bool:
	if not data is Dictionary or data.size()!=GameState.initial().size() or not data.has_all(GameState.initial().keys()):
		return false
	for key: String in ["flags","quests","equipment","inventory","relationships","buildings","cooldowns"]:
		if not data[key] is Dictionary:
			return false
	if not data.get("player") is Dictionary:
		return false
	if not data.skills is Array or not data.forms is Array or not data.map_id is String or not data.flags.has("exit"):
		return false
	return Goods.integer(data.playtime,0,2147483647) and ChapterRecord.valid(data)


static func restore(data: Dictionary,active: int) -> Chronicle:
	var q: Dictionary = data.quests
	var flags: Dictionary = data.flags
	if not _valid_origin(q.get("origin")) or not q.get("history") is Dictionary or not q.get("memories") is Dictionary:
		return null
	if not flags.get("stop") is String or flags.stop not in Road.ORDER or not flags.get("visit") is String:
		return null
	var c := Chronicle.new()
	c.start(q.origin,active)
	c.stop = flags.stop
	c.visit = flags.visit
	if not Goods.integer(data.playtime,int(c.elapsed),2147483647):
		return null
	c.elapsed = data.playtime
	var progress := 0
	for id: String in Road.ORDER:
		if id==c.stop:
			break
		if not Goods.integer(q.history.get(id),0,int(Road.CHOICES.has(id))):
			return null
		c.history[id] = int(q.history[id])
		progress += int(Road.EVENTS.has(id))
		for skill: String in Road.GRANTS.get(id,[]):
			c.book._learn(skill,false)
		if id=="pack" and "acid_shot" in data.skills:
			c.book._learn("acid_shot",false)
	if q.history.size()!=c.history.size() or data.skills!=c.book.known:
		return null
	if q.has("grove"):
		if not q.grove is bool or not q.grove or "names" not in c.history:
			return null
		c.grove = true
	if c.visit!="" and not c.can_visit(c.visit):
		return null
	for key: String in q.memories:
		if key.length()!=3 or not key.right(1) in ["0","1","2"] or not Goods.integer(q.memories[key],1,1):
			return null
		var idx := Road.CHAPTERS.find(key.left(2)) if not key.begins_with("e") else 6
		if idx<0 or idx>Road.CHAPTERS.find(c.chapter()) or (idx==6 and key.left(2)!="ep"):
			return null
		c.memories[key] = 1
	if not q.get("discoveries",{}) is Dictionary:
		return null
	for map: String in q.get("discoveries",{}):
		if map not in Landmarks.SITES or map not in c.routes():
			return null
		if not q.discoveries[map] is bool or not q.discoveries[map]:
			return null
		c.discoveries[map] = true
	if not q.get("rares",{}) is Dictionary:
		return null
	for id: String in q.get("rares",{}):
		if id not in RareFoes.DEFS or RareFoes.DEFS[id][0] not in c.routes():
			return null
		if not q.rares[id] is bool or not q.rares[id]:
			return null
		c.rares[id] = true
	c.requests = Requests.decode(q.get("requests",{}),c.history,c.routes())
	if not c.requests:
		return null
	var kit: Dictionary = data.equipment
	c.current = Village.decode(kit.get("village"))
	if not c.current or c.current.step!=progress or not flags.get("form") is String:
		return null
	if flags.form not in (["slime","human"] if progress>=3 else ["slime"]):
		return null
	c.form = flags.form
	c.party = PartyBook.decode(kit.get("party"),c.current,c.routes(),c.chapter(),c.requests.bonds())
	if not c.party or (progress>=1 and not ("ranga" in c.party.recruited and "gobta" in c.party.recruited)):
		return null
	c.sync()
	if not ChapterRecord._loadout(kit,c.book.known) or not kit.get("ranks") is Array or kit.ranks.size()!=6:
		return null
	if not kit.get("builds") is Array or kit.builds.size()!=2 or not q.get("earned") is Dictionary:
		return null
	for n: Variant in kit.ranks:
		if not Goods.integer(n,0,5):
			return null
	var points := c.book.points+c.book.spent()
	for id: String in Road.ENDS:
		if id in c.history:
			points += 2
	c.book.active = kit.slots.duplicate()
	c.book.ranks = kit.ranks.map(func(n): return int(n))
	c.book.points = points-c.book.spent()
	c.book.passives = kit.traits.map(func(n): return int(n))
	if c.book.points<0 or c.book.passives.size()>c.book.capacity():
		return null
	for branch: int in c.book.passives:
		if c.book.ranks[branch]==0:
			return null
	c.book.presets.clear()
	for i in 2:
		var build: Variant = kit.builds[i]
		if build!=null:
			if not build is Dictionary or build.size()!=2 or not ChapterRecord._loadout(build,c.book.known):
				return null
			c.book.presets[i] = {"slots":build.slots.duplicate(),"traits":build.traits.map(func(n): return int(n))}
	for key: String in q.earned:
		if c.book.earned.has(key):
			continue
		var skill := key.get_slice("/",1)
		if key.get_slice_count("/")!=2 or key.get_slice("/",0) not in c.routes() or skill not in c.book.known:
			return null
		if not Goods.integer(q.earned[key],1,SkillBook.CAP):
			return null
		c.book.earned[key] = int(q.earned[key])
		c.book.mastery[skill] = c.book.mastery.get(skill,0)+int(q.earned[key])
		if c.book.mastery[skill]>SkillBook.MAX_MASTERY:
			return null
	c.rpg = PlayerProgression.decode(data.get("rpg",{}),c.book.known,c.routes()+ChapterRecord.MAPS,c.stop)
	if c.rpg.is_empty() or data.get("rpg",{}).get("coins",c.current.coins)!=c.current.coins:
		return null
	c.rpg.coins = c.current.coins
	var actual := data.duplicate()
	actual.rpg = JSON.parse_string(JSON.stringify(c.rpg))
	actual.erase("slot")
	if JSON.parse_string(JSON.stringify(c.record()))!=actual:
		return null
	# Preserve pre-RPG village gear without applying a second weapon bonus.
	for i in 3:
		var item: String = c.current.outfit[i]
		if item:
			var key: String = ["weapon","armor","accessory"][i]
			var prior: String = c.rpg.equipped[key]
			if prior and Goods.exchange(c.current.bag,{},{prior:1})!="" and Goods.exchange(c.rpg.cargo,{},{prior:1})!="":
				return null
			c.rpg.equipped[key] = item
			c.current.outfit[i] = ""
	# Migrate a pre-rotation chapter without rewriting historical unlock order.
	if "pack" in c.history and "acid_shot" not in c.book.known:
		c.book._learn("acid_shot",false)
		c.book.known.erase("acid_shot")
		c.book.known.insert(c.book.known.find("regeneration")+1,"acid_shot")
	return c
