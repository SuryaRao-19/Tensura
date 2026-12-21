class_name PartyBook
extends RefCounted
## Story eligibility is independent of the practice profile. Study IDs point to supplied designs.

const CAST := ["ranga","gobta","benimaru","shion","souei","hakurou","shuna","geld_successor"]
const STUDIES := [4,5,9,13,15,17,11,27]
const NAMES := ["Ranga","Gobta","Benimaru","Shion","Souei","Hakurou","Shuna","Geld"]
const ROLES := ["Vanguard","Scout","Flame captain","Breaker","Shadow scout","Sword teacher","Healer","Shield bearer"]
const MOVES := ["Gale Fang","Tripwire","Ember Circle","Mountain Split","Shadow Thread","Draw Cut","Lotus Ward","Iron Shelter"]
const DETAILS := ["A gust knocks one foe off balance.","Snare a foe and open a counter.",
	"Scorch a cluster around the target.","Crush one foe and interrupt its strike.",
	"Bind the target with steel thread.","Cut through a guard with a critical hit.",
	"Heal both partners and raise a ward.","Raise a shield and grant brief protection."]
const COLORS := ["87dafa","a8dc85","ff795b","cd99ff","729aff","ffdc97","ffabd4","e7ad68"]
const LINES := [
	["I know your step even on wet stone. Yours is the only one that splashes twice.",
	"A pack used to mean the voices behind me. Now it means knowing who's coming back."],
	["You saw that dodge, right? Good. I'd hate to fall over that precisely for nothing.",
	"I used to watch the road for trouble. Now I watch for people who need a way home."],
	["A fire tells you where the wind is going. Watch it before you draw your blade.",
	"When I count heads after a fight, I still start with the people we lost."],
	["Stay close. If anything gets through, I'll have words with it. Very short words.",
	"Being trusted to stand beside someone feels different from being told to guard them."],
	["The quiet path is the one with the fewest surprised birds.",
	"You always look back to see if I'm there. I notice, even from the shadows."],
	["A heavy swing announces itself twice. Once in the shoulders, once in the feet.",
	"Today you stopped before the last strike. That takes more practice than landing it."],
	["Give me your sleeve. You can't expect that stitch to hold through another fight.",
	"Every loose thread gives me another excuse to sit down with everyone."],
	["I'll take the weight. Keep the path clear.","A wall is only worth building if it has a door."]]
const ORDERS := ["Follow","Assist","Hold"]
const CHARMS := ["Trail bell","Fang","Bastion","Spring"]
const WEAPONS := ["Unarmed","Iron blade","Tempest edge","Rune sabre"]
const ARMOUR := ["Travel coat","Guard mail","Focus weave","Duel coat"]
const TRINKETS := ["Empty","Ruby stud","River pearl","Oak clasp","Wind charm","Moon seal"]
const OUTFITS := ["Canon","Dusk","Ember","Grove","Snow","Orchid","Sunset","Lagoon","Starfall","Stormheart"]
# Trim, mask, cloak, scarf, blade and aura. Any layer can subsequently be changed.
const ENSEMBLES := [[0,0,0,0,0,0],[3,1,1,5,1,3],[0,0,2,1,2,2],[2,0,3,4,4,1],
	[5,1,1,4,0,1],[3,0,2,3,3,3],[1,1,2,4,2,2],[4,0,3,5,1,1],[4,1,1,3,3,3],[2,1,3,0,4,2]]
const ERRANDS := [["First tracks","cave_entry/clear"],["Cross the bridge","cave_entry/link"],
	["Fire on water","cave_pool/clear"],["Crack the shell","cave_depths/link"],
	["Thread the pool","cave_pool/link"],["A measured cut","serpent_pit/link"],
	["Safe passage","cave_depths/clear"],["Hold the line","serpent_pit/clear"]]
const AURAS := ["Off","Tide","Embers","Violet","Bloom"]
const TITLES := ["Traveller","Pathfinder","Twin strike","Pack leader"]
const STYLE := {"coat":0,"trim":0,"mask":0,"cloak":0,"scarf":0,"sword":0,"aura":0,"title":0}
const LIMITS := {"coat":10,"trim":6,"mask":2,"cloak":4,"scarf":6,"sword":5,"aura":5,"title":4}
const ORDINARY := ["coat","aura","title"]
const FILE := "user://party_practice.json"
const COOLDOWN := 8.0

var selected := -1
var order := 0
var recruited := []
var gear := [0,0,0,0]
var charms := [0,0,0,0,0,0,0,0]
var look := STYLE.duplicate()
var marks := {}
var talks := {}
var sets := [null,null,null]
var cooldown := 0.0
var mounted := false
var story := false
var town: Village
var request_bonds := {}
var routes := ["cave_entry","cave_pool","cave_depths","serpent_pit"]


func campaign(world: Village, places: Array, current_chapter: String) -> void:
	town = world
	routes = places
	chapter = current_chapter
	flags = {"wolf_named":world.step>=1,"gobta_joined":world.step>=1,
		"shizu_complete":world.step>=3,"ogres_named":world.step>=4}


var chapter := "c5"
var flags := {"wolf_named":true,"gobta_joined":true,"ogres_named":true,"shizu_complete":true}


func _init(campaign := false) -> void:
	story = campaign
	if story:
		chapter = "c1"
		flags = {}


func eligible(i: int) -> bool:
	if i<0 or i>=CAST.size():
		return false
	var later := chapter in ["c5","c6","c7","epilogue"]
	if i==7:
		return chapter=="epilogue" and flags.get("credits_seen",false) and flags.get("successor_verified",false)
	if i>=2:
		return later and flags.get("ogres_named",false)
	return (later or chapter in ["c2","c3","c4"]) and flags.get("wolf_named" if i==0 else "gobta_joined",false)


func human_ready() -> bool:
	return chapter in ["c4","c5","c6","c7","epilogue"] and flags.get("shizu_complete",false)


func invite(i: int) -> bool:
	if not eligible(i):
		return false
	selected = i
	mounted = false
	if CAST[i] not in recruited:
		recruited.append(CAST[i])
	return true


func score(i: int) -> int:
	if i<0 or i>=CAST.size():
		return 0
	var total: int = request_bonds.get(CAST[i],0)
	for room: String in routes:
		for action in ["link","clear"]:
			total += int(marks.has(CAST[i]+"/"+room+"/"+action))
	return mini(8,total)


func credit(room: String, action: String) -> bool:
	if selected<0 or not eligible(selected) or CAST[selected] not in recruited or room not in routes or action not in ["clear","link"]:
		return false
	var id: String = CAST[selected]+"/"+room+"/"+action
	if marks.has(id):
		return false
	marks[id] = true
	return true


func talked(i: int) -> int:
	return int(talks.get(CAST[i],0))


func story_line(i: int) -> int:
	return mini(2,1+int(score(i)>=2)) if CAST[i] in recruited else 0


func unlock(key: String, n: int) -> bool:
	if story:
		return key in ORDINARY and n < {"coat":8,"aura":4,"title":2}[key]
	if key=="coat" and n>=8:
		return marks.size()>=1 if n==8 else not talks.is_empty() and 2 in talks.values()
	if key=="aura" and n==4:
		return marks.size()>=2
	if key=="title" and n>=2:
		return marks.keys().any(func(id): return id.ends_with("/link")) if n==2 else recruited.size()>=7
	return true


func edit(key: String, n: int) -> bool:
	if key not in ORDINARY and not human_ready():
		return false
	if not LIMITS.has(key) or n<0 or n>=LIMITS[key] or not unlock(key,n):
		return false
	look[key] = n
	return true


func outfit(n: int) -> bool:
	if story or not human_ready() or not edit("coat",n):
		return false
	var layers := ["trim","mask","cloak","scarf","sword","aura"]
	for i in layers.size():
		look[layers[i]] = ENSEMBLES[n][i]
	return true


func errand_done(i: int) -> bool:
	if town:
		return score(i)>=2
	return marks.has(CAST[i]+"/"+ERRANDS[i][1])


func equip(index: int, item: int) -> bool:
	if town:
		return item==0 and index in range(4)
	if story or not human_ready() or index<0 or index>3 or item<0 or item>=(4 if index<2 else 6):
		return false
	if index>=2 and item!=0 and gear[5-index]==item:
		return false
	gear[index] = item
	return true


func stats(human: bool) -> Vector3i:
	# Melee damage, flat protection and skill power.
	if not human or not human_ready():
		return Vector3i.ZERO
	if town:
		return Vector3i(town.power()-6,town.armor(),Goods.effect(town.outfit[2]))
	var value: Vector3i = [Vector3i.ZERO,Vector3i(3,0,0),Vector3i(5,0,-1),Vector3i(1,0,3)][gear[0]]
	value += [Vector3i.ZERO,Vector3i(0,3,0),Vector3i(0,0,2),Vector3i(2,1,0)][gear[1]]
	for item: int in gear.slice(2):
		value += [Vector3i.ZERO,Vector3i(2,0,0),Vector3i(0,0,2),Vector3i(0,1,0),Vector3i(1,0,1),Vector3i(0,1,1)][item]
	return value


func kit() -> Dictionary:
	return {"member":CAST[selected] if selected>=0 else "", "order":order,
		"gear":gear.duplicate(),"charms":charms.duplicate(),"look":look.duplicate()}


func _load_kit(data: Variant) -> bool:
	if not data is Dictionary or data.size()!=5 or not data.get("member") is String or not _number(data.get("order"),3):
		return false
	if data.member!="" and (data.member not in recruited or not eligible(CAST.find(data.member))):
		return false
	if not data.get("gear") is Array or data.gear.size()!=4 or not data.get("charms") is Array or data.charms.size()!=8:
		return false
	gear = [0,0,0,0]
	for i in 4:
		if not _number(data.gear[i],6) or not equip(i,int(data.gear[i])):
			return false
	for i in 8:
		if not _number(data.charms[i],4) or (data.charms[i]!=0 and CAST[i] not in recruited):
			return false
		charms[i] = int(data.charms[i])
	if not data.get("look") is Dictionary or data.look.size()!=STYLE.size():
		return false
	for key: String in STYLE:
		if not _number(data.look.get(key),LIMITS[key]) or (data.look[key]!=0 and not edit(key,int(data.look[key]))):
			return false
	for key: String in STYLE:
		look[key] = int(data.look[key])
	selected = CAST.find(data.member)
	order = int(data.order)
	return true


func preset(i: int, write: bool) -> bool:
	if story or i<0 or i>=sets.size():
		return false
	if write:
		sets[i] = kit()
		return true
	var original := kit()
	if not _load_kit(sets[i]):
		_load_kit(original)
		return false
	mounted = false
	return true


static func _number(n: Variant, end: int) -> bool:
	return (n is int or n is float) and n>=0 and n<end and n==floor(n)


static func chapter_style(data: Variant) -> Dictionary:
	if not data is Dictionary or data.size()!=ORDINARY.size():
		return {}
	var result := {}
	for key: String in ORDINARY:
		if not _number(data.get(key),{"coat":8,"aura":4,"title":2}[key]):
			return {}
		result[key] = int(data[key])
	return result


func style_snapshot() -> Dictionary:
	return {"coat":look.coat,"aura":look.aura,"title":look.title}


func snapshot() -> Dictionary:
	return {"version":1,"recruited":recruited.duplicate(),"current":kit(),"sets":sets.duplicate(true),
		"marks":marks.duplicate(),"talks":talks.duplicate()}


static func decode(data: Variant, world: Village = null, places := [], current_chapter := "", bonds := {}) -> PartyBook:
	if not data is Dictionary or data.size()!=6 or not _number(data.get("version"),2) or data.version!=1:
		return null
	if not data.get("recruited") is Array or not data.get("marks") is Dictionary or not data.get("talks") is Dictionary:
		return null
	var result := PartyBook.new()
	if world:
		result.campaign(world,places,current_chapter)
		result.request_bonds = bonds.duplicate()
	for id: Variant in data.recruited:
		if not id is String or id in result.recruited or not result.invite(CAST.find(id)):
			return null
	for id: Variant in data.marks:
		if not id is String or id.get_slice_count("/")!=3 or not data.marks[id] is bool or not data.marks[id]:
			return null
		result.selected = CAST.find(id.get_slice("/",0))
		if id.get_slice("/",0) not in result.recruited or not result.credit(id.get_slice("/",1),id.get_slice("/",2)):
			return null
	for id: Variant in data.talks:
		if not id is String or id not in result.recruited or not _number(data.talks[id],3):
			return null
		if data.talks[id]<1 or data.talks[id]>result.story_line(CAST.find(id)):
			return null
		result.talks[id] = int(data.talks[id])
	if not data.get("sets") is Array or data.sets.size()!=3:
		return null
	for i in 3:
		if data.sets[i]!=null:
			if not result._load_kit(data.sets[i]):
				return null
			result.sets[i] = result.kit()
	return result if result._load_kit(data.get("current")) else null


static func read(path := FILE) -> PartyBook:
	if not FileAccess.file_exists(path):
		return null
	return decode(JSON.parse_string(FileAccess.get_file_as_string(path)))


func save(path := FILE) -> bool:
	if town or story or (FileAccess.file_exists(path) and not read(path)):
		return false
	var file := FileAccess.open(path+".tmp",FileAccess.WRITE)
	if not file:
		return false
	file.store_string(JSON.stringify(snapshot()))
	file.close()
	if not read(path+".tmp"):
		return false
	if FileAccess.file_exists(path):
		if DirAccess.copy_absolute(path,path+".bak.tmp")!=OK or not read(path+".bak.tmp"):
			return false
		if DirAccess.rename_absolute(path+".bak.tmp",path+".bak")!=OK:
			return false
	return DirAccess.rename_absolute(path+".tmp",path)==OK
