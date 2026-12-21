class_name AnimePortraits
extends RefCounted
## Pure autoload-free lookup for high-res painted anime character bust portraits.

const PATHS := {
	"rimuru_slime": "res://assets/anime_portraits/rimuru_slime.png",
	"rimuru_human": "res://assets/anime_portraits/rimuru_human.png",
	"veldora": "res://assets/anime_portraits/veldora.png",
	"shizu": "res://assets/anime_portraits/shizu.png",
	"ranga": "res://assets/anime_portraits/ranga.png",
	"gobta": "res://assets/anime_portraits/gobta.png",
	"shuna": "res://assets/anime_portraits/shuna.png",
	"benimaru": "res://assets/anime_portraits/benimaru.png",
	"ifrit": "res://assets/anime_portraits/ifrit.png",
	"great_sage": "res://assets/anime_portraits/great_sage.png",
}
const STUDY_MAP := {
	0: "rimuru_slime", 1: "rimuru_human", 2: "veldora", 3: "shizu",
	4: "ranga", 5: "gobta", 8: "benimaru", 9: "benimaru",
	10: "shuna", 11: "shuna", 28: "ifrit",
}
static var _cache: Dictionary = {}


static func resolve(speaker: String, study_id := -1) -> Texture2D:
	var key := ""
	var low := speaker.to_lower()
	if study_id >= 0 and STUDY_MAP.has(study_id):
		key = STUDY_MAP[study_id]
	elif low.contains("great sage") or low.contains("sage"):
		key = "great_sage"
	elif low.contains("veldora"):
		key = "veldora"
	elif low.contains("shizu"):
		key = "shizu"
	elif low.contains("ranga"):
		key = "ranga"
	elif low.contains("gobta"):
		key = "gobta"
	elif low.contains("shuna"):
		key = "shuna"
	elif low.contains("benimaru"):
		key = "benimaru"
	elif low.contains("ifrit"):
		key = "ifrit"
	elif low.contains("rimuru"):
		key = "rimuru_slime" if (study_id == 0 or low.contains("slime")) else "rimuru_human"
	# The two stall keepers use the matching supplied study until painted
	# busts are approved. Read an atlas region without reimporting M05.
	if study_id<0 and low in ["kaijin","treyni"]:
		if not _cache.has(low):
			var catalog := StudyCatalog.new()
			var portrait := AtlasTexture.new()
			portrait.atlas = catalog.HEADS
			portrait.region = catalog.portrait(catalog.data.studies[20 if low=="kaijin" else 23],0)
			_cache[low] = portrait
		return _cache[low]
	if key == "" or not PATHS.has(key):
		return null
	if not _cache.has(key):
		var path: String = PATHS[key]
		_cache[key] = load(path) if ResourceLoader.exists(path) else null
	return _cache[key]
