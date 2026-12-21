class_name AnimePortraits
extends RefCounted
## Pure autoload-free lookup for high-res painted anime character bust portraits,
## JRPG role subtitles, and Codex lore cards.

const PATHS := {
	"rimuru_slime": "res://assets/anime_portraits/rimuru_slime.png",
	"rimuru_human": "res://assets/anime_portraits/rimuru_human.png",
	"veldora": "res://assets/anime_portraits/veldora.png",
	"shizu": "res://assets/anime_portraits/shizu.png",
	"ranga": "res://assets/anime_portraits/ranga.png",
	"gobta": "res://assets/anime_portraits/gobta.png",
	"rigurd": "res://assets/anime_portraits/rigurd.png",
	"shuna": "res://assets/anime_portraits/shuna.png",
	"benimaru": "res://assets/anime_portraits/benimaru.png",
	"shion": "res://assets/anime_portraits/shion.png",
	"souei": "res://assets/anime_portraits/souei.png",
	"ifrit": "res://assets/anime_portraits/ifrit.png",
	"great_sage": "res://assets/anime_portraits/great_sage.png",
}
const STUDY_MAP := {
	0: "rimuru_slime", 1: "rimuru_human", 2: "veldora", 3: "shizu",
	4: "ranga", 5: "gobta", 6: "rigurd", 7: "rigurd",
	8: "benimaru", 9: "benimaru", 10: "shuna", 11: "shuna",
	12: "shion", 13: "shion", 14: "souei", 15: "souei", 28: "ifrit",
}
const ROLES := {
	"rimuru_slime": ["Rimuru", "Slime of Tempest", "Born in the Storm Dragon's cave. High magic resist and +25% Gluttony absorption."],
	"rimuru_human": ["Rimuru", "Tempest Sovereign", "Human form carrying Shizu's mask. Faster katana combos, wider parry window & +10% crit."],
	"great_sage": ["Great Sage", "Unique Skill", "Analytical voice guiding synthesis, enemy weaknesses, elemental combos, and skill rank-ups."],
	"veldora": ["Veldora", "Storm Dragon", "First friend and namesake of Tempest, sealed inside Unlimited Imprisonment for three centuries."],
	"shizu": ["Shizu", "Conqueror of Flames", "Traveler who entrusted her mask, her memories, and her wish for the children to Rimuru."],
	"ranga": ["Ranga", "Star Wolf Leader", "Swift vanguard of the Tempest pack. Strikes with storm wind and shadows his master's steps."],
	"gobta": ["Gobta", "Wolf Rider Captain", "Cheerful scout with uncanny survival instincts and a knack for finding shortcuts and loot."],
	"rigurd": ["Rigurd", "Goblin King", "Steward of Tempest who turned a fragile village clearing into a thriving federation hub."],
	"shuna": ["Shuna", "Kijin Shrine Maiden", "Graceful apothecary, weaver, and healer keeping Tempest's hearths and morale steady."],
	"benimaru": ["Benimaru", "Kijin Commander", "Proud tactician wielding black flame and leading the vanguard across the Jura Forest."],
	"shion": ["Shion", "First Secretary", "Fierce bodyguard whose loyalty and heavy greatsword shatter enemy guards."],
	"souei": ["Souei", "Shadow Commander", "Silent shinobi scout whose steel threads and shadow clones watch every road to Tempest."],
	"ifrit": ["Ifrit", "Lord of Flame", "Blazing high spirit bound to Shizu. Weak to Water Blade; telegraphs sweeping eruption rings."],
}
const QUOTES := {
	"rimuru_slime": "\"I started as a tiny blue slime in the dark—now I have a town worth protecting.\"",
	"rimuru_human": "\"Keeping Shizu's mask reminds me why Tempest stays open to everyone.\"",
	"great_sage": "\"Notice: Continuous melee strikes accelerate magicule recovery and skill synergy.\"",
	"veldora": "\"Kuahaha! When we meet beneath the open sky, I expect a grand feast, Rimuru!\"",
	"shizu": "\"Thank you for carrying the rest of the journey with me.\"",
	"ranga": "\"Call once from the shadows, my lord—the storm always answers.\"",
	"gobta": "\"Wait, I survived training with Hakurou?! Nobody tell him I hid behind the bridge!\"",
	"rigurd": "\"Every timber beam and lantern in Tempest stands because you believed in us.\"",
	"shuna": "\"The tea is steeped and the infirmary salves are stocked. Please come back safely.\"",
	"benimaru": "\"Read the flame before drawing steel. Our vanguard never steps back.\"",
	"shion": "\"Leave the heavy shields to me—I'll cleave a straight road through any ambush!\"",
	"souei": "\"Three scouts on the eastern ridge, two torches behind the ruins. The road is clear.\"",
	"ifrit": "\"Water cuts deepest through flame. Meet me inside the ring without hesitation.\"",
}
const ROSTER := [
	"rimuru_human", "rimuru_slime", "great_sage", "veldora", "shizu",
	"ranga", "gobta", "rigurd", "shuna", "benimaru", "shion", "souei", "ifrit"
]
static var _cache: Dictionary = {}


static func key_for(speaker: String, study_id := -1) -> String:
	var low := speaker.to_lower()
	if study_id >= 0 and STUDY_MAP.has(study_id):
		return STUDY_MAP[study_id]
	if low.contains("great sage") or low.contains("sage"):
		return "great_sage"
	if low.contains("veldora"):
		return "veldora"
	if low.contains("shizu"):
		return "shizu"
	if low.contains("ranga"):
		return "ranga"
	if low.contains("gobta"):
		return "gobta"
	if low.contains("rigurd"):
		return "rigurd"
	if low.contains("shuna"):
		return "shuna"
	if low.contains("benimaru"):
		return "benimaru"
	if low.contains("shion"):
		return "shion"
	if low.contains("souei"):
		return "souei"
	if low.contains("ifrit"):
		return "ifrit"
	if low.contains("rimuru") or low == "slime":
		return "rimuru_slime" if (study_id == 0 or low.contains("slime")) else "rimuru_human"
	return ""


static func role(speaker: String, study_id := -1) -> String:
	var k := key_for(speaker, study_id)
	return ROLES[k][1] if ROLES.has(k) else ""


static func info(key: String) -> Array:
	return ROLES[key] if ROLES.has(key) else [key.capitalize(), "", ""]


static func quote(key: String) -> String:
	return QUOTES.get(key, "")


static func resolve(speaker: String, study_id := -1) -> Texture2D:
	var key := key_for(speaker, study_id)
	var low := speaker.to_lower()
	# The two stall keepers use the matching supplied study until painted
	# busts are approved. Read an atlas region without reimporting M05.
	if key == "" and study_id < 0 and low in ["kaijin", "treyni"]:
		if not _cache.has(low):
			var catalog := StudyCatalog.new()
			var portrait := AtlasTexture.new()
			portrait.atlas = catalog.HEADS
			portrait.region = catalog.portrait(catalog.data.studies[20 if low == "kaijin" else 23], 0)
			_cache[low] = portrait
		return _cache[low]
	if key == "" or not PATHS.has(key):
		return null
	if not _cache.has(key):
		var path: String = PATHS[key]
		_cache[key] = load(path) if ResourceLoader.exists(path) else null
	return _cache[key]
