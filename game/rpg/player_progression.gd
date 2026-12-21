class_name PlayerProgression
extends RefCounted
## Persistent inputs only. Combat always recomputes from a fresh snapshot.
const CAP := 50
const SLOTS := {"weapon":[2],"shield":[6],"armor":[3],"accessory":[4,8]}
# Block fraction, extra parry time, elemental resistance. Stability lives in Goods.
const SHIELDS := {
	"":[0.0,0.0,0.0], "wood_buckler":[0.4,0.04,0.0], "iron_shield":[0.6,0.06,0.0],
	"steel_kite":[0.75,0.09,0.1], "aegis_ward":[0.85,0.12,0.2]
}
const TIERS := {"normal":1.0,"elite":1.6,"rare":2.2,"boss":3.5}


static func initial() -> Dictionary:
	return {
		"level":1,"xp":0,"stat_points":0,"skill_points":0,"coins":40,"cargo":{},"chief":"",
		"stats":{"vitality":0,"strength":0,"agility":0,"magicule":0,"stamina":0},
		"equipped":{"weapon":"knife","shield":"wood_buckler","armor":"vest","accessory":""},
		"skill_ranks":{"water_blade":1,"predator":1},"hotbar":["water_blade","","","",""],
		"gluttony_rank":1,"potion_charges":3,"max_potion_charges":3,
		"shrines_discovered":["sanctuary"],"last_shrine":"sanctuary","absorbed_traits":[]
	}


static func xp_to_next(level: int) -> int:
	return 45+22*level+6*level*level if level<CAP else 0


static func gain_xp(p: Dictionary, amount: int) -> int:
	if amount<=0 or p.level>=CAP:
		return 0
	var before: int = p.level
	p.xp += mini(amount,1000000)
	while p.level<CAP and p.xp>=xp_to_next(p.level):
		p.xp -= xp_to_next(p.level)
		p.level += 1
		p.stat_points += 3
		p.skill_points += 1
	if p.level==CAP:
		p.xp = 0
	return p.level-before


static func spend(p: Dictionary, id: String, known: Array) -> bool:
	if p.stats.has(id) and p.stat_points>0:
		p.stats[id] += 1
		p.stat_points -= 1
		return true
	if p.skill_points<1 or (id!="predator" and id not in known) or p.skill_ranks.get(id,1)>=5:
		return false
	p.skill_points -= 1
	p.skill_ranks[id] = p.skill_ranks.get(id,1)+1
	p.gluttony_rank = p.skill_ranks.predator
	return true


static func fits(slot: String, id: String) -> bool:
	return SLOTS.has(slot) and (id=="" or (Goods.ITEMS.has(id) and Goods.ITEMS[id][2] in SLOTS[slot]))


static func equip(p: Dictionary, bag: Dictionary, slot: String, id: String) -> String:
	if not fits(slot,id) or p.equipped[slot]==id:
		return "Select different gear"
	var old: String = p.equipped[slot]
	var error := Goods.exchange(bag,{id:1} if id else {},{old:1} if old else {})
	if error=="":
		p.equipped[slot] = id
	return error


static func trade(p: Dictionary, bag: Dictionary, stock: Array, id: String, sell := false) -> String:
	if not Goods.ITEMS.has(id) or (not sell and id not in stock):
		return "Unavailable"
	var balance: int = p.coins + (Goods.price(id,true) if sell else -Goods.price(id))
	if balance<0 or balance>Village.CAP:
		return "Insufficient silver or wallet full"
	var error := Goods.exchange(bag,{id:1} if sell else {},{} if sell else {id:1})
	if error=="":
		p.coins = balance
	return error


static func compute_stats(p: Dictionary, form := "slime", buffs := {}) -> Dictionary:
	var a: Dictionary = p.stats
	var e: Dictionary = p.equipped
	var charm: String = e.accessory
	var human := form=="human"
	var shield: Array = SHIELDS[e.shield]
	var legacy := Goods.effect(charm) if charm in ["bead","pin","seal"] else 0
	return {
		"max_hp":100+12*a.vitality+buffs.get("hp",0),
		"max_mp":40+10*a.magicule+{"mana_crest":25,"sage_ring":40}.get(charm,0),
		"max_stamina":100+2.5*a.agility+8*a.stamina+(20 if charm=="wolf_boots" else 0),
		"potion":1.0+0.005*a.vitality, "poise":1.0+0.01*a.strength,
		"melee":2.5*a.strength+Goods.effect(e.weapon)+buffs.get("power",0),
		"armor":Goods.effect(e.armor)+buffs.get("armor",0),
		"magic":2.5*a.magicule+legacy,"mana_boost":1.15 if charm=="mana_crest" else 1.0,
		"mp_cost":0.9 if charm=="sage_ring" else 1.0,
		"mp_regen":0.8*a.magicule+(1.5 if charm=="sage_ring" else 0.0),
		"stamina_regen":18.0+2*a.stamina,"block_cost":maxf(0.15,1.0-0.01*a.stamina),
		"speed":1.0+0.02*a.agility,"dash":1.12 if charm=="wolf_boots" else 1.0,
		"attack_speed":(1.0+0.02*a.agility)*(1.15 if human and e.weapon=="katana" else 1.0),
		"dodge":1.0+0.005*a.agility,"crit":0.1 if human else 0.0,
		"block":shield[0],"parry":(0.12+shield[1])*(1.2 if human else 1.0),
		"stability":Goods.effect(e.shield),"magic_resist":shield[2]+(0.0 if human else 0.2),
		"fire_resist":0.30 if charm=="ember_cloak" else 0.0,
		"slime":not human,"absorb":(1.0 if human else 1.25)*(1.25 if charm=="gluttony_fang" else 1.0)
	}


static func restore(stats: Dictionary, rank: int, tier: String) -> Vector2i:
	var factor: float = stats.absorb*TIERS[tier]
	return Vector2i(roundi(stats.max_hp*(0.06+0.02*rank)*factor),
		roundi(stats.max_mp*(0.10+0.03*rank)*factor))


static func _unique(values: Variant, allowed: Array, blanks := false) -> bool:
	if not values is Array:
		return false
	var seen := {}
	for value: Variant in values:
		if not value is String:
			return false
		if blanks and value=="":
			continue
		if value not in allowed or seen.has(value):
			return false
		seen[value] = true
	return true


static func decode(raw: Variant, known: Array, places: Array, stop := "") -> Dictionary:
	var p := initial()
	if not raw is Dictionary or not p.has_all(raw.keys()):
		return {}
	for key: String in raw:
		if p[key] is Dictionary:
			if not raw[key] is Dictionary:
				return {}
			if key in ["stats","equipped"] and not p[key].has_all(raw[key].keys()):
				return {}
			p[key].merge(raw[key],true)
		else:
			p[key] = raw[key]
	var limits := {"level":[1,CAP],"xp":[0,20000],"stat_points":[0,147],"skill_points":[0,49],
		"coins":[0,Village.CAP],"gluttony_rank":[1,5],"potion_charges":[0,9],"max_potion_charges":[1,9]}
	for key: String in limits:
		if not Goods.integer(p[key],limits[key][0],limits[key][1]):
			return {}
		p[key] = int(p[key])
	if p.xp>=maxi(1,xp_to_next(p.level)) or p.potion_charges>p.max_potion_charges:
		return {}
	if not p.chief is String or (p.chief!="" and (p.chief!=stop or not Road.STOPS[stop][5].any(
			func(role: String): return role in Adversary.CHIEFS))):
		return {}
	if not Goods.valid(p.cargo):
		return {}
	for id: String in p.cargo:
		p.cargo[id] = int(p.cargo[id])
	for slot: String in SLOTS:
		if not p.equipped[slot] is String or not fits(slot,p.equipped[slot]):
			return {}
	var points: int = p.stat_points
	for id: String in p.stats:
		if not Goods.integer(p.stats[id],0,147):
			return {}
		p.stats[id] = int(p.stats[id])
		points += p.stats[id]
	if points>3*(p.level-1):
		return {}
	points = p.skill_points
	for id: Variant in p.skill_ranks:
		if not id is String or (id!="predator" and id not in known) or not Goods.integer(p.skill_ranks[id],1,5):
			return {}
		p.skill_ranks[id] = int(p.skill_ranks[id])
		points += p.skill_ranks[id]-1
	if points>p.level-1 or p.gluttony_rank!=p.skill_ranks.predator:
		return {}
	if not _unique(p.hotbar,known,true) or p.hotbar.size()!=5 or p.hotbar.count("")==5:
		return {}
	if not _unique(p.shrines_discovered,places+["sanctuary"]) or not p.last_shrine is String:
		return {}
	if p.last_shrine not in p.shrines_discovered or not _unique(p.absorbed_traits,TIERS.keys()):
		return {}
	return p.duplicate(true)
