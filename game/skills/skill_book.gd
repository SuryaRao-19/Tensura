class_name SkillBook
extends RefCounted
## Plain progression data. The survey and the trial each own a book, never a campaign slot.

const BRANCHES := ["Predator", "Elementalist", "Swordsman", "Sage", "Guardian", "Companion"]
const PASSIVES := ["Assimilation", "Resonance", "Precision", "Clarity", "Carapace", "Rally"]
const BENEFITS := ["+4 HP per absorption", "+2 skill power", "+1 melee power", "+0.2 idle MP per second",
	"+5% damage resistance", "+2 HP per defeated enemy"]
const COSTS := [1, 1, 2, 2, 3]
const RECIPES := {
	"tempest_cutter": ["water", "wind"], "venom_web": ["thread", "poison"],
	"flame_tornado": ["fire", "wind"], "thunder_dash": ["lightning", "movement"],
	"recovery_shield": ["regeneration", "barrier"]
}
const STOCK := {"water":1, "wind":2, "thread":1, "poison":1, "fire":1,
	"lightning":1, "movement":1, "regeneration":1, "barrier":1}
const SOURCES := {
	"beetle": ["body_slam", "shell"], "spider": ["sticky_thread", "thread"],
	"keeper": ["poison_breath", "poison"], "hatchling": ["steel_thread", "silk"]
}
const PRACTICE := ["water_blade", "sticky_thread", "body_slam", "regeneration",
	"poison_breath", "steel_thread", "fire_bolt", "wind_cutter", "lightning_arc", "barrier"]
const CAP := 3
const MAX_MASTERY := 12

var journey := false
var training := false
var chapter := "c1"
var active := ["water_blade", "", "", ""]
var known := ["water_blade"]
var materials := {}
var claimed := {}
var mastery := {}
var earned := {}
var cooldowns := {}
var ranks := [0,0,0,0,0,0]
var passives := []
var presets := {}
var charge_sources := []
var progression := {}
var max_mp := 40
var mp := 40.0
var form := "slime"
var shizu_complete := false
var locked_scene := false
var points := 3


func _init(lab := false) -> void:
	training = lab
	if training:
		points = 15
		known = PRACTICE.duplicate()
		active = known.slice(0,4)
		materials = STOCK.duplicate()


static func stats(level: int) -> Vector2i:
	var growth := clampi(level, 1, 20) - 1
	return Vector2i(100 + 8*growth, 40 + 3*growth)


static func title(id: String) -> String:
	return Registry.lookup("skills", id).field("name") if id != "" else "Empty"


func can_use(id: String) -> bool:
	if locked_scene or chapter == "prologue" or not known.has(id):
		return false
	var skill := Registry.lookup("skills", id)
	if not skill or skill.field("kind") != "active":
		return false
	if training:
		return id in PRACTICE or id in RECIPES or id == "tempest_burst"
	if journey:
		return (form=="human" and shizu_complete) if id=="sword_slash" else id in PRACTICE or id in ["recovery_shield","acid_shot"]
	if id in ["sword_slash", "cyclone_slash"]:
		return shizu_complete and form == "human" and chapter in ["c4","c5","c6","c7"]
	if id == "wolf_charge":
		return false
	return skill.field("unlock_chapter") == "c1" and chapter in ["c1","c2","c3","c4","c5","c6","c7"]


func eligible(foe: CaveEnemy) -> bool:
	return chapter == "c1" and not training and not locked_scene and form == "slime" and (
		not foe.boss and foe.kind in SOURCES and not claimed.has(String(foe.uid))
		and foe.hp * 4 <= foe.maximum and not foe.absorbed)


func absorb(foe: CaveEnemy) -> String:
	if not eligible(foe):
		return "No eligible target"
	var drop: Array = SOURCES["keeper" if foe.elite else foe.kind]
	var id: String = drop[0]
	var item: String = drop[1]
	var skill := Registry.lookup("skills", id)
	if not skill or skill.field("unlock_chapter") != chapter:
		return "Skill sealed"
	if materials.get(item,0) >= 99 or (not materials.has(item) and materials.size() >= 40):
		return "Inventory full"
	var alive := foe.hp > 0
	foe.absorbed = true
	foe.hp = 0
	foe.strike = null
	foe.mode = CaveEnemy.Mode.DEAD
	foe.hide()
	claimed[String(foe.uid)] = item
	materials[item] = materials.get(item,0) + 1
	points += 1
	var learned := _learn(id)
	if alive:
		EventBus.enemy_defeated.emit(foe.uid)
	return ("Learned " + title(id) if learned else item.capitalize() + " +1") + "    /    +1 point"


func _learn(id: String, announce := true) -> bool:
	if known.has(id):
		return false
	known.append(id)
	if "" in active:
		active[active.find("")] = id
	elif not progression.is_empty() and progression.hotbar[4]=="":
		progression.hotbar[4] = id
	if announce:
		EventBus.skill_unlocked.emit(StringName(id))
	return true


func restore_recipes(ids: Array) -> void:
	for id: String in ids:
		if preview(id) == "":
			_apply_recipe(id, false)


func _apply_recipe(id: String, announce: bool) -> void:
	for item: String in RECIPES[id]:
		materials[item] -= 1
	_learn(id, announce)


func preview(id: String) -> String:
	if not RECIPES.has(id):
		return "Unknown recipe"
	if not training:
		return "Practice in Serpent trial"
	if known.has(id):
		return "Already learned"
	for item: String in RECIPES[id]:
		if materials.get(item,0) < 1:
			return "Missing " + item
	return ""


func synthesize(id: String, confirmed: bool, commit := Callable()) -> String:
	var error := preview(id)
	if error != "":
		return error
	if not confirmed:
		return "Confirm synthesis"
	if commit.is_valid() and not commit.call(id):
		return "Could not record recipe"
	_apply_recipe(id, true)
	return "Learned " + title(id)


func bar() -> Array:
	if progression.is_empty():
		return active
	var fifth: String = progression.hotbar[4]
	if fifth=="" or fifth in active or fifth not in known:
		fifth = ""
		for skill: String in known:
			if skill not in active:
				fifth = skill
				break
	progression.hotbar = active+[fifth]
	return progression.hotbar


func equip(slot: int, id: String) -> bool:
	if slot < 0 or slot >= bar().size() or not can_use(id):
		return false
	var slots := bar()
	var other := slots.find(id)
	if other >= 0:
		slots[other] = slots[slot]
	slots[slot] = id
	if slots.size()==5:
		# Old builds require a non-empty first page.
		if slots.slice(0,4).count("")==4:
			progression.hotbar = active+[""]
			return false
		active = slots.slice(0,4)
	return true


func preset(index: int, save: bool) -> bool:
	if index < 0 or index > 1:
		return false
	if save:
		presets[index] = {"slots":active.duplicate(), "traits":passives.duplicate()}
		return true
	if not presets.has(index):
		return false
	var build: Dictionary = presets[index]
	if build.slots.size() != 4 or build.traits.size() > capacity():
		return false
	var unique := []
	for id: String in build.slots:
		if id == "":
			continue
		if not can_use(id) or id in unique:
			return false
		unique.append(id)
	for branch: int in build.traits:
		if branch < 0 or branch >= ranks.size() or ranks[branch] == 0 or branch in unique:
			return false
		unique.append(branch)
	active = build.slots.duplicate()
	passives = build.traits.duplicate()
	return true


func spent() -> int:
	var total := 0
	for rank: int in ranks:
		for i in rank:
			total += COSTS[i]
	return total


func capacity() -> int:
	return 2 + int(spent() >= 5) + int(spent() >= 10)


func invest(branch: int, node: int) -> bool:
	if branch < 0 or branch >= ranks.size() or node < 0 or node >= COSTS.size():
		return false
	if ranks[branch] != node or points < COSTS[node]:
		return false
	points -= COSTS[node]
	ranks[branch] += 1
	if node == 0 and passives.size() < capacity():
		passives.append(branch)
	return true


func toggle(branch: int) -> bool:
	if branch < 0 or branch >= ranks.size() or ranks[branch] == 0:
		return false
	if branch in passives:
		passives.erase(branch)
	elif passives.size() < capacity():
		passives.append(branch)
	else:
		return false
	return true


func respec(at_hall: bool) -> bool:
	if not at_hall:
		return false
	points += spent()
	ranks.fill(0)
	passives.clear()
	return true


func bonus(branch: int) -> int:
	return ranks[branch] if branch in passives else 0


func train(id: String, encounter: String) -> void:
	if not can_use(id) or encounter.is_empty():
		return
	var key := encounter + "/" + id
	if earned.get(key,0) < CAP and mastery.get(id,0) < MAX_MASTERY:
		earned[key] = earned.get(key,0) + 1
		mastery[id] = mastery.get(id,0) + 1


func charge(id: String) -> bool:
	if not training or id == "tempest_burst" or not can_use(id) or id in charge_sources:
		return false
	if charge_sources.size() >= 3:
		return false
	charge_sources.append(id)
	if charge_sources.size() == 3:
		_learn("tempest_burst")
		return true
	return false


func tick(delta: float, fighting: bool) -> void:
	for id: String in cooldowns.keys():
		cooldowns[id] -= delta
		if cooldowns[id] <= Strike.EPS:
			cooldowns.erase(id)
	if not fighting:
		mp = minf(max_mp, mp + delta * (1.0 + 0.2 * bonus(3)))


func change_form(next: String, clear: bool, hero: HeroCombat) -> bool:
	if locked_scene or not clear or hero.hp <= 0 or chapter == "prologue":
		return false
	if next != "slime" and not (next == "human" and shizu_complete and chapter in ["c4","c5","c6","c7","epilogue"]):
		return false
	# Both bodies share the same health pool. No timers or ratios are recalculated.
	form = next
	return true
