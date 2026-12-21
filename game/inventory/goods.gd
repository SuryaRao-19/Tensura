class_name Goods
extends RefCounted
## Fixed coin quotes. Craft inputs are valued at retail, never at the sell price.
const LIMIT := 99
const SLOTS := 40
const TYPES := ["Material","Provision","Blade","Armor","Charm","Decor","Shield","ManaBrew","Accessory"]
const QUALITY := ["Common","Fine","Rare"]
# Each row is display name, price, category, quality, effect strength.
const ITEMS := {
	"wood":["Cedar",5,0,0,0], "stone":["Stone",4,0,0,0], "ore":["Iron ore",9,0,0,0],
	"herb":["Hipokute",7,0,0,0], "grain":["Barley",3,0,0,0], "fish":["River trout",7,0,0,0],
	"flax":["Flax",6,0,0,0], "clay":["Clay",5,0,0,0], "hide":["Hide",10,0,0,0],
	"salt":["Rock salt",5,0,0,0], "coal":["Charcoal",6,0,0,0], "water":["Spring water",2,0,0,0],
	"resin":["Pine resin",7,0,0,0], "fruit":["Wild plum",4,0,0,0], "honey":["Honey",8,0,1,0],
	"reed":["Marsh reed",5,0,0,0], "crystal":["Spirit quartz",17,0,1,0],
	"silk":["Spider silk",13,0,1,0], "scale":["Marsh scale",16,0,1,0],
	"bloom":["Moonflower",18,0,2,0], "plank":["Planed board",10,0,0,0],
	"ingot":["Iron bar",22,0,1,0], "cloth":["Linen",12,0,0,0], "brick":["Kiln brick",10,0,0,0],
	"cord":["Reed cord",9,0,0,0], "steel":["Tempered steel",46,0,1,0],
	"ink":["Blue ink",15,0,1,0], "oil":["Resin oil",13,0,1,0],
	"bread":["Flatbread",8,1,0,12], "stew":["Trout stew",14,1,0,21],
	"tea":["Plum tea",10,1,0,15], "salve":["Herbal salve",9,1,0,15],
	"potion":["Healing potion",26,1,1,40], "tonic":["Moon tonic",44,1,2,75],
	"knife":["Scout knife",30,2,0,3], "sword":["Iron sword",54,2,1,6],
	"katana":["Steel blade",102,2,2,10], "rune_blade":["Etched blade",132,2,2,14],
	"vest":["Hide vest",29,3,0,2], "mail":["Ring mail",56,3,1,4],
	"plate":["Scale coat",110,3,2,7], "ward":["Warded coat",140,3,2,9],
	"bead":["Glass bead",17,4,0,1], "pin":["Silver pin",30,4,1,2],
	"seal":["River seal",47,4,2,4], "fence":["Cedar fence",19,5,0,1],
	"flag":["Indigo flag",26,5,1,2], "lamp":["Oil lantern",35,5,1,3],
	"pot":["Glazed pot",24,5,0,4], "garland":["Silk garland",43,5,2,5],
	"mana_tonic":["Mana Potion",24,7,0,45], "mana_elixir":["Spirit Elixir",48,7,1,85],
	"stamina_brew":["Wind Brew",18,7,0,60], "wood_buckler":["Cedar Buckler",28,6,0,10],
	"iron_shield":["Iron Shield",58,6,1,22], "steel_kite":["Magic-Steel Shield",112,6,2,36],
	"aegis_ward":["Tempest Aegis",165,6,2,50], "mana_crest":["Mana Crest",45,8,1,25],
	"sage_ring":["Sage's Band",88,8,2,40], "gluttony_fang":["Predator Fang",72,8,2,25],
	"ember_cloak":["Flame-Ward Charm",64,8,1,30], "wolf_boots":["Storm Anklet",68,8,1,20]
}
# Station, bill of materials. One output per transaction.
const RECIPES := {
	"plank":["workshop",{"wood":2}], "cloth":["workshop",{"flax":2}],
	"brick":["workshop",{"clay":2}], "cord":["workshop",{"reed":2}],
	"ingot":["smithy",{"ore":2,"coal":1}], "steel":["smithy",{"ingot":2,"coal":1}],
	"ink":["research",{"resin":1,"herb":1,"water":1}], "oil":["workshop",{"resin":2}],
	"bread":["tavern",{"grain":2,"water":1}], "stew":["tavern",{"fish":1,"salt":1,"grain":1}],
	"tea":["tavern",{"fruit":2,"water":1}], "salve":["infirmary",{"herb":1,"water":1}],
	"potion":["infirmary",{"salve":2,"honey":1}], "tonic":["research",{"potion":1,"bloom":1}],
	"knife":["smithy",{"ingot":1,"wood":2}], "sword":["smithy",{"ingot":2,"plank":1}],
	"katana":["smithy",{"sword":1,"steel":1,"coal":1}],
	"rune_blade":["research",{"katana":1,"crystal":1,"ink":1}],
	"vest":["workshop",{"hide":2,"cloth":1}], "mail":["smithy",{"vest":1,"ingot":1,"coal":1}],
	"plate":["smithy",{"mail":1,"steel":1,"scale":1}],
	"ward":["research",{"plate":1,"crystal":1,"ink":1}],
	"bead":["workshop",{"stone":3,"resin":1}], "pin":["smithy",{"bead":1,"ore":2}],
	"seal":["research",{"pin":1,"crystal":1}], "fence":["workshop",{"plank":2}],
	"flag":["workshop",{"cloth":2,"wood":1}], "lamp":["workshop",{"oil":1,"ingot":1}],
	"pot":["workshop",{"brick":2,"resin":1}], "garland":["workshop",{"silk":3,"fruit":1}]
}


static func label(id: String) -> String:
	return ITEMS[id][0] if ITEMS.has(id) else "None"


static func price(id: String, resale := false) -> int:
	var value: int = ITEMS[id][1]
	return value/2 if resale else value


static func effect(id: String) -> int:
	return ITEMS[id][4] if ITEMS.has(id) else 0


static func bill(items: Dictionary) -> String:
	var parts := PackedStringArray()
	for id: String in items:
		parts.append("%d %s"%[items[id],label(id)])
	return " + ".join(parts)


static func valid(items: Variant, slots := SLOTS) -> bool:
	if not items is Dictionary or items.size()>slots:
		return false
	for id: Variant in items:
		if not id is String or not ITEMS.has(id) or not integer(items[id],1,LIMIT):
			return false
	return true


static func integer(value: Variant, low: int, high: int) -> bool:
	return (value is int or value is float) and value>=low and value<=high and value==floor(value)


static func exchange(bag: Dictionary, take: Dictionary, give: Dictionary, slots := SLOTS) -> String:
	# A consumed final stack frees a slot. Never mutate the live bag on failure.
	if not valid(take,50) or not valid(give,50):
		return "Invalid quantity"
	var next := bag.duplicate()
	for id: String in take:
		if next.get(id,0)<take[id]:
			return "Need %d %s"%[take[id],label(id)]
		next[id] -= take[id]
		if next[id]==0:
			next.erase(id)
	for id: String in give:
		next[id] = next.get(id,0)+give[id]
		if next[id]>LIMIT:
			return label(id)+" stack full"
	if next.size()>slots:
		return "No free slot"
	bag.assign(next)
	return ""
