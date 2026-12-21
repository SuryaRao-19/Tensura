class_name Village
extends RefCounted
## A command either changes the entire ledger or nothing. An empty error means success.
const P := preload("res://settlement/village_plan.gd")
const CAP := 999999
var step := 0
var buildings := {}
var jobs := []
var families := 0
var trade := ""
var renown := 0
var drills := 0
var health := 100
var trips := 0
var coins := 68
var bag := {"wood":3,"grain":4,"ore":2,"coal":1,"water":3,"herb":2,"salve":2}
var chest := {}
var outfit := ["","","","","salve"]


func stage() -> int:
	var result := 0
	for group: Array in P.BATCHES:
		for site: String in group:
			if not buildings.has(site):
				return result
		result += 1
	return mini(result,3) if step<7 else result


func pledged() -> Vector3i:
	# Derived from unique story grants minus finished sites. No merchant can reach it.
	var total := Vector3i.ZERO
	for i in P.GATES.size():
		if step>=P.GATES[i]:
			total += P.grant(i+1)
	for site: String in buildings:
		total -= P.cost(site)
	return total


func keepsakes() -> Array:
	var result := []
	if step>=1:
		result.append("Pack token")
	if step>=3:
		result.append("Shizu's mask")
	if step>=7:
		result.append("Founding charter")
	return result


func population() -> int:
	return 12+step*4+families*3+buildings.size()*2


func capacity() -> int:
	return int(buildings.has("residence"))*2+int(buildings.has("storage"))+int(buildings.has("tavern"))


func defense() -> int:
	return int(buildings.has("stable"))*3+int("watch" in jobs)*4+drills


func power() -> int:
	return 6+Goods.effect(outfit[0])+Goods.effect(outfit[2])


func armor() -> int:
	return Goods.effect(outfit[1])


func stock() -> Array:
	if not buildings.has("market"):
		return []
	var ids := ["wood","stone","ore","herb","grain","fish","flax","clay","hide","salt","coal",
		"water","resin","fruit","honey","bread","salve"]
	if buildings.has("smithy"):
		ids.append_array(["knife","vest","bead"])
	if step>=4:
		ids.append_array(["silk","crystal"])
	if step>=5:
		ids.append_array(["reed","scale"])
	if renown>=2:
		ids.append_array(["bloom","potion"])
	if trade=="forge":
		ids.append_array(["ingot","steel","sword"])
	if trade=="river":
		ids.append_array(["cord","cloth","tea"])
	if buildings.has("smithy"):
		ids.append_array(["wood_buckler","iron_shield","steel_kite","aegis_ward"])
	if buildings.has("infirmary"):
		ids.append_array(["mana_tonic","mana_elixir","stamina_brew"])
	if buildings.has("research"):
		ids.append_array(["mana_crest","sage_ring","gluttony_fang","ember_cloak","wolf_boots"])
	return ids


func harvest(area: String, local := false) -> Dictionary:
	var index := P.AREAS.find(area)
	if index<0 or (index==2 and step<2) or (index==3 and step<5):
		return {}
	var gain: Dictionary = P.YIELDS[index].duplicate()
	for job: String in jobs:
		var id: String = P.CROPS[P.JOBS.find(job)]
		gain[id] = gain.get(id,0)+1
	if local or trips%3==2:
		var rare: String = ["honey","clay","crystal","silk"][index]
		gain[rare] = gain.get(rare,0)+1
	return gain


func next_site() -> String:
	for id: String in P.SITES:
		if not buildings.has(id):
			return id
	return ""


func need_build() -> bool:
	return step in P.GATES and buildings.size()<(P.GATES.find(step)+1)*3


func event(id: String) -> String:
	if step>=7 or id!=P.EVENTS[step]:
		return "Story event out of sequence"
	if need_build():
		return "Finish this building phase first"
	step += 1
	return ""


func build(site: String) -> String:
	var tier := P.tier(site)
	if tier==0 or buildings.has(site):
		return "Invalid or completed project"
	if step<P.GATES[tier-1] or stage()<tier-1:
		return "Requires "+P.MILESTONES[P.GATES[tier-1]-1]
	if site=="smithy" and not buildings.has("workshop"):
		return "Build the workshop first"
	if site=="council" and buildings.size()!=11:
		return "Finish the tavern and infirmary first"
	var rest := pledged()-P.cost(site)
	if rest.x<0 or rest.y<0 or rest.z<0:
		return "Insufficient pledged supplies"
	buildings[site] = tier
	return ""


func _move(source: Dictionary, target: Dictionary, id: String, n: int) -> String:
	if not buildings.has("storage"):
		return "Build the storehouse first"
	if source.get(id,0)<n:
		return "Not enough in stock"
	var error := Goods.exchange(target,{},{id:n},50 if is_same(target,chest) else Goods.SLOTS)
	if error.is_empty():
		Goods.exchange(source,{id:n},{},50)
		if not bag.has(outfit[4]):
			outfit[4] = ""
	return error


func _trade(id: String, n: int, sale: bool) -> String:
	if not buildings.has("market") or (not sale and id not in stock()):
		return "Unavailable at this market"
	var amount := Goods.price(id,sale)*n
	if not sale and amount>coins:
		return "Not enough coins"
	if sale and coins+amount>CAP:
		return "Coin purse full"
	var error := Goods.exchange(bag,{id:n},{}) if sale else Goods.exchange(bag,{},{id:n})
	if error=="":
		coins += amount if sale else -amount
	return error


func _equip(id: String) -> String:
	var slot := P.KINDS.find(Goods.ITEMS[id][2])
	if slot<0 or not bag.has(id):
		return "Select gear or a provision"
	if slot<=2 and step<3:
		return "Human gear opens after Shizu"
	if slot==3 and not buildings.has("residence"):
		return "Repair the residence first"
	if slot!=4:
		var old: String = outfit[slot]
		var error := Goods.exchange(bag,{id:1},{old:1} if old!="" else {})
		if error!="":
			return error
	outfit[slot] = id
	return ""


func _work(verb: String, id: String) -> String:
	match verb:
		"gather","forage":
			var gain := harvest(id,verb=="forage")
			if trips>=2147483647:
				return "Outing limit reached"
			if gain.is_empty():
				return "Route not open"
			var error := Goods.exchange(bag,{},gain)
			if error!="":
				return error
			trips += 1
		"family":
			if families>=capacity():
				return "Build housing for another household"
			var error := Goods.exchange(bag,{"grain":2},{})
			if error!="":
				return error
			families += 1
		"job":
			var index := P.JOBS.find(id)
			if index<0 or not buildings.has(P.JOB_SITES[index]):
				return "Build the matching service first"
			if id in jobs:
				jobs.erase(id)
			elif jobs.size()>=families:
				return "Recruit a family or release a job"
			else:
				jobs.append(id)
		"drill":
			if not buildings.has("training") or step<3:
				return "Open the training yard first"
			var damage := maxi(3,26-armor()-power()/2-defense()/2)
			if health<=damage:
				return "Rest or use a provision first"
			health -= damage
			drills = mini(6,drills+1)
		"rest":
			if not buildings.has("infirmary"):
				return "Build the infirmary first"
			health = 100
		"treaty":
			if not buildings.has("council") or step<7 or id not in ["river","forge"]:
				return "Requires the founding council"
			trade = id
		"order":
			if not buildings.has("market") or renown>=P.ORDERS.size() or id!=P.ORDERS[renown]:
				return "Delivery closed"
			var error := Goods.exchange(bag,{id:2},{})
			if error!="":
				return error
			renown += 1
		_:
			return "Unknown service"
	return ""


func act(verb: String, id := "", n := 1) -> String:
	if n<1 or n>99 or (n!=1 and verb not in ["buy","sell","deposit","withdraw"]):
		return "Invalid quantity"
	if verb=="event":
		return event(id)
	if verb=="build":
		return build(id)
	if verb=="remove":
		var slot := P.SLOTS.find(id)
		if slot<0 or outfit[slot]=="":
			return "Slot is empty"
		if slot!=4:
			var error := Goods.exchange(bag,{},{outfit[slot]:1})
			if error!="":
				return error
		outfit[slot] = ""
		return ""
	if verb in ["buy","sell","deposit","withdraw","equip","craft","use"]:
		if not Goods.ITEMS.has(id):
			return "Protected or unknown item"
		var error := ""
		match verb:
			"buy","sell": error = _trade(id,n,verb=="sell")
			"deposit": error = _move(bag,chest,id,n)
			"withdraw": error = _move(chest,bag,id,n)
			"equip": error = _equip(id)
			"craft":
				if not Goods.RECIPES.has(id):
					return "No recipe"
				var recipe: Array = Goods.RECIPES[id]
				if not buildings.has(recipe[0]):
					return "Requires "+P.SITES[recipe[0]][0]
				error = Goods.exchange(bag,recipe[1],{id:1})
			"use":
				if Goods.ITEMS[id][2]!=1 or health>=100:
					return "No healing needed"
				error = Goods.exchange(bag,{id:1},{})
				if error=="":
					health = mini(100,health+Goods.effect(id))
		if error=="" and not bag.has(outfit[4]):
			outfit[4] = ""
		return error
	return _work(verb,id)


func snapshot() -> Dictionary:
	return {"version":1,"step":step,"buildings":buildings,"jobs":jobs,"families":families,
		"trade":trade,"renown":renown,"drills":drills,"health":health,"trips":trips,
		"coins":coins,"bag":bag,"chest":chest,"outfit":outfit}.duplicate(true)


static func decode(data: Variant) -> Village:
	var v := Village.new()
	if not data is Dictionary or data.size()!=v.snapshot().size() or not data.has_all(v.snapshot().keys()):
		return null
	var limits := {"version":1,"step":7,"families":4,"renown":4,"drills":6,"health":100,"trips":2147483647,"coins":CAP}
	for field: String in limits:
		if not Goods.integer(data[field],1 if field in ["version","health"] else 0,limits[field]):
			return null
		if field!="version":
			v.set(field,int(data[field]))
	if not data.buildings is Dictionary or not data.jobs is Array or not data.outfit is Array or data.outfit.size()!=5:
		return null
	if not Goods.valid(data.bag) or not Goods.valid(data.chest,50):
		return null
	# Rebuild in dependency order even when JSON object keys were sorted.
	for site: String in P.SITES:
		if data.buildings.has(site):
			var t := P.tier(site)
			if not Goods.integer(data.buildings[site],t,t) or v.build(site)!="":
				return null
		elif v.step>P.GATES[P.tier(site)-1]:
			return null
	if data.buildings.size()!=v.buildings.size() or v.families>v.capacity():
		return null
	if (v.drills or v.health<100) and not v.buildings.has("training"):
		return null
	if v.renown and not v.buildings.has("market"):
		return null
	if not data.chest.is_empty() and not v.buildings.has("storage"):
		return null
	if not data.trade is String or (data.trade!="" and v.act("treaty",data.trade)!=""):
		return null
	for job: Variant in data.jobs:
		if not job is String or job in v.jobs or v.act("job",job)!="":
			return null
	v.outfit.fill("")
	v.bag.clear()
	for id: String in data.bag:
		v.bag[id] = int(data.bag[id])
	for id: String in data.chest:
		v.chest[id] = int(data.chest[id])
	for i in 5:
		var id: Variant = data.outfit[i]
		if not id is String:
			return null
		if id=="":
			continue
		if not Goods.ITEMS.has(id) or Goods.ITEMS[id][2]!=P.KINDS[i]:
			return null
		if (i<=2 and v.step<3) or (i==3 and not v.buildings.has("residence")) or (i==4 and not v.bag.has(id)):
			return null
		v.outfit[i] = id
	return v
