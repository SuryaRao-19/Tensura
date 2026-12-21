class_name EndgameBook
extends RefCounted
## Pure endgame logic and isolated record persistence. Never modifies story slots or flags.

const FILE := "user://endgame_record.json"
const BOSS_RUSH := ["wolf", "ifrit", "duelist", "general", "disaster"]
const SECRET_ID := "storm_echo"
const MODIFIERS := {
	"no_heal": ["No heal", "Disable healing shards and potions during the run."],
	"brisk": ["Brisk", "Foes have 85% HP but deal 125% damage."],
	"tough": ["Tough", "Foes have 135% HP and deal 115% damage."]
}
const GRADES := ["S", "A", "B", "C"]
# [title, description, hidden]
const ACHIEVEMENTS := {
	"first_pact": ["First Pact", "Unite the goblins and direwolves.", false],
	"federation_born": ["Birth of Tempest", "Reach the epilogue credits.", false],
	"all_requests": ["Open Ear", "Claim all twenty Jura requests.", false],
	"all_landmarks": ["Cartographer", "Record all seventeen regional landmarks.", false],
	"rare_hunter": ["Off the Trail", "Defeat all three noncanon rare challengers.", false],
	"boss_rush_clear": ["Gauntlet Cleared", "Finish the five-boss noncanon rush.", false],
	"s_rank_run": ["Clean Form", "Earn an S rating in Boss Rush or Survival.", true],
	"survival_wave_5": ["Last Slime Standing", "Clear wave 5 in Survival.", false],
	"secret_echo": ["Astral Echo", "Defeat the post-credits secret echo challenger.", true],
	"sanctuary_visitor": ["Behind the Curtain", "Visit the noncanon Developer Sanctuary.", true]
}
const NG_PLUS_NOTE := "NG+ blueprint preserved: carry titles and records after core QA release."

var best_rush_sec := -1.0
var best_rush_grade := ""
var best_wave := 0
var secret_cleared := false
var sanctuary_visited := false
var unlocked: Dictionary = {}


static func rate(seconds: float, hp_pct: int, mod_count := 0) -> String:
	var score := 0
	if seconds <= 90.0:
		score += 2
	elif seconds <= 160.0:
		score += 1
	if hp_pct >= 65:
		score += 2
	elif hp_pct >= 35:
		score += 1
	score += mini(2, mod_count)
	if score >= 4:
		return "S"
	if score == 3:
		return "A"
	if score == 2:
		return "B"
	return "C"


static func modifier_scales(active_mods: Array) -> Vector2:
	var hp_mult := 1.0
	var dmg_mult := 1.0
	if "brisk" in active_mods:
		hp_mult *= 0.85
		dmg_mult *= 1.25
	if "tough" in active_mods:
		hp_mult *= 1.35
		dmg_mult *= 1.15
	return Vector2(hp_mult, dmg_mult)


static func survival_wave(wave: int) -> Array:
	var idx := maxi(1, wave)
	var pool := ["beetle", "spider", "prowler", "raider", "archer", "spark"]
	var count := mini(5, 1 + (idx + 1) / 2)
	var roster: Array = []
	for i in count:
		roster.append(pool[(idx + i * 2) % pool.size()])
	if idx % 3 == 0:
		roster.append("miniboss_prowler")
	return roster


static func completion(c: Chronicle, record: EndgameBook) -> Dictionary:
	var stops := c.history.size() if c else 0
	var memories := c.memories.size() if c else 0
	var claimed := 0
	if c:
		for id: String in c.requests.rows:
			if c.requests.stage(id) == "claimed":
				claimed += 1
	var landmarks := c.discoveries.size() if c else 0
	var rares := c.rares.size() if c else 0
	var ach := record.unlocked.size() if record else 0
	var earned := stops + memories + claimed + landmarks + rares + ach
	var total := 22 + 21 + 20 + 17 + RareFoes.DEFS.size() + ACHIEVEMENTS.size()
	return {
		"stops": stops,
		"memories": memories,
		"requests": claimed,
		"landmarks": landmarks,
		"rares": rares,
		"achievements": ach,
		"earned": earned,
		"total": total,
		"percent": int(roundf(100.0 * float(earned) / float(maxi(1, total))))
	}


func evaluate(c: Chronicle = null) -> Array:
	var newly: Array = []
	if c:
		if "pack" in c.history and _grant("first_pact"):
			newly.append("first_pact")
		if c.stop == "freedom" and _grant("federation_born"):
			newly.append("federation_born")
		var claimed := 0
		for id: String in c.requests.rows:
			if c.requests.stage(id) == "claimed":
				claimed += 1
		if claimed >= Registry.count("quests") and _grant("all_requests"):
			newly.append("all_requests")
		if c.discoveries.size() >= 17 and _grant("all_landmarks"):
			newly.append("all_landmarks")
		if c.rares.size() >= RareFoes.DEFS.size() and _grant("rare_hunter"):
			newly.append("rare_hunter")
	if best_rush_grade != "" and _grant("boss_rush_clear"):
		newly.append("boss_rush_clear")
	if best_rush_grade == "S" and _grant("s_rank_run"):
		newly.append("s_rank_run")
	if best_wave >= 5 and _grant("survival_wave_5"):
		newly.append("survival_wave_5")
	if secret_cleared and _grant("secret_echo"):
		newly.append("secret_echo")
	if sanctuary_visited and _grant("sanctuary_visitor"):
		newly.append("sanctuary_visitor")
	return newly


func _grant(id: String) -> bool:
	if id not in ACHIEVEMENTS or unlocked.has(id):
		return false
	unlocked[id] = true
	return true


func record_rush(seconds: float, hp_pct: int, mod_count := 0) -> String:
	var grade := rate(seconds, hp_pct, mod_count)
	if best_rush_sec < 0.0 or seconds < best_rush_sec:
		best_rush_sec = maxf(0.0, seconds)
	if best_rush_grade == "" or GRADES.find(grade) < GRADES.find(best_rush_grade):
		best_rush_grade = grade
	evaluate()
	return grade


func record_wave(wave: int) -> void:
	if wave > best_wave:
		best_wave = wave
	evaluate()


func record_secret() -> void:
	secret_cleared = true
	evaluate()


func achievement_label(id: String) -> String:
	var meta: Array = ACHIEVEMENTS[id]
	var earned := unlocked.has(id)
	if meta[2] and not earned:
		return "Hidden   /   Keep exploring"
	var badge := "[OK] " if earned else "[  ] "
	return badge + String(meta[0]) + " — " + String(meta[1])


func snapshot() -> Dictionary:
	return {
		"best_rush_sec": best_rush_sec,
		"best_rush_grade": best_rush_grade,
		"best_wave": best_wave,
		"secret_cleared": secret_cleared,
		"sanctuary_visited": sanctuary_visited,
		"unlocked": unlocked.duplicate()
	}


static func decode(raw: Variant) -> EndgameBook:
	if not raw is Dictionary:
		return null
	for key: String in ["best_rush_sec", "best_rush_grade", "best_wave", "secret_cleared", "sanctuary_visited", "unlocked"]:
		if not raw.has(key):
			return null
	if not (raw.best_rush_sec is float or raw.best_rush_sec is int):
		return null
	if float(raw.best_rush_sec) < -1.0 or not is_finite(float(raw.best_rush_sec)):
		return null
	if not raw.best_rush_grade is String or (raw.best_rush_grade != "" and raw.best_rush_grade not in GRADES):
		return null
	if not Goods.integer(raw.best_wave, 0, 999):
		return null
	if not raw.secret_cleared is bool or not raw.sanctuary_visited is bool:
		return null
	if not raw.unlocked is Dictionary:
		return null
	var book := EndgameBook.new()
	for id: Variant in raw.unlocked:
		if not id is String or id not in ACHIEVEMENTS or not raw.unlocked[id] is bool or not raw.unlocked[id]:
			return null
		book.unlocked[id] = true
	book.best_rush_sec = float(raw.best_rush_sec)
	book.best_rush_grade = raw.best_rush_grade
	book.best_wave = int(raw.best_wave)
	book.secret_cleared = raw.secret_cleared
	book.sanctuary_visited = raw.sanctuary_visited
	return book


func save_record(path := FILE) -> bool:
	var file := FileAccess.open(path, FileAccess.WRITE)
	if not file:
		return false
	file.store_string(JSON.stringify(snapshot(), "\t"))
	file.close()
	return true


static func read_record(path := FILE) -> EndgameBook:
	if not FileAccess.file_exists(path):
		return EndgameBook.new()
	var parsed: Variant = JSON.parse_string(FileAccess.get_file_as_string(path))
	return decode(parsed)
