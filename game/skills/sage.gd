class_name Sage
extends RefCounted
## Local analysis only. Reads room and combat state without changing objectives.

const FOES := {
	"beetle": ["Amber beetle", "Crack its shell with a heavy strike."],
	"spider": ["Web spider", "Step across the web line before it fires."],
	"keeper": ["Brood keeper", "Expect a hatchling below 60% HP."],
	"hatchling": ["Hatchling", "A rare source of steel thread."],
	"serpent": ["Pit serpent", "Leave the red lane. Avoid poison pools."]
}


static func scan(foe: CaveEnemy, book: SkillBook) -> Array:
	if foe is Adversary:
		var entry: Array = Adversary.PROFILES[foe.role]
		return ["%s    %d / %d HP"%[entry[0],foe.hp,foe.maximum],entry[2],
			"Phase %d"%foe.phase if foe.boss else "No sample"]
	var role := "keeper" if foe.elite else foe.kind
	var profile: Array = FOES[role]
	var info := "%s    %d / %d HP" % [profile[0],foe.hp,foe.maximum]
	var reward := "Scripted only   /   Phase " + str(foe.phase)
	if not foe.boss:
		var source: Array = SkillBook.SOURCES[role]
		reward = SkillBook.title(source[0]) + "   +   " + source[1]
		if book.claimed.has(String(foe.uid)):
			reward = "Sample collected"
		elif book.eligible(foe):
			reward = "Ready   /   " + reward
		else:
			reward = "At 25% HP   /   " + reward
	return [info, profile[1], reward]


static func objective(battle: Encounter, found: Dictionary) -> String:
	if battle.boss:
		return "Hit with three different skills to charge a finisher.   %d / 3" % battle.skills.book.charge_sources.size()
	if not found.has(battle.room.map_id):
		return "Find this room’s gold echo. Check narrow gaps."
	if found.size() < 4:
		return "Echoes %d / 4    Search the other rooms." % found.size()
	return "All echoes found. The pact gate remains sealed."


static func hall(battle: Encounter) -> bool:
	if battle.boss:
		return true
	var p := battle.player.position
	return p.distance_to(battle.room.points["E"]) <= 40 or battle.room.nearest(p) == "+"
