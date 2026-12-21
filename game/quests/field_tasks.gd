extends RefCounted
## Readable at any speed. A wrong answer can be retried without cost.
const TESTS := {
	"chime":[
		["Three anvils ring in order of size, largest first. The biggest gives the lowest note.",
			["Treble","Bass","Middle"],1,"The bass note shakes dust from the largest anvil."],
		["One brother has answered. Which pitch belongs between a deep clang and a high chime?",
			["Middle","Treble","Bass"],0,"The middle hammer has a worn leather grip."],
		["The smallest hammer is waiting for the last note.",
			["Bass","Middle","Treble"],2,"A thin silver note hangs above the others."]],
	"grain":[
		["Three cuts cross the post. A shallow line runs over a deep cut. Which came first?",
			["The shallow line","The deep cut"],1,"A new cut breaks the rim of an older cut."],
		["A fresh chip covers both marks. Where would the next practice swing leave the old record intact?",
			["On bare wood","Across the chip","Along the deep cut"],0,"Look for untouched wood."]],
	"drum":[
		["The drummer taught you to answer in reverse. You hear two quick taps, then a roll. Start with...",
			["A quick tap","A rest","A roll"],2,"The last sound comes back first."],
		["The roll echoes over the water. How many taps should follow?",
			["Two","Three","One"],0,"Count the strokes before the roll."]],
	"bench":[
		["Four benches seat three each. Eleven delegates and three carpenters have arrived. How many seats are missing?",
			["One","Two","Three"],1,"There are twelve places for fourteen people."],
		["A spare plank spans two seats. The grain has split down the middle. Where should the carpenter add a support?",
			["At the left end","At the right end","Under the split"],2,"Support the weakest point."]],
	"float":[
		["The float trembles but stays upright. Gabiru whispers that a real bite pulls it under.",
			["Strike now","Wait for the dive"],1,"A nibble is too soon. Let the fish take the bait."],
		["The float vanishes. The line sings against the current. Pulling harder could snap it.",
			["Give it line","Reel fast"],0,"Let the line run while the fish tires."],
		["The line goes slack. The fish turns toward your feet.",
			["Wait again","Cast upstream","Reel steadily"],2,"Take in the slack before the hook slips free."]]
}
var step := 0


func prompt(game: Node,id: String) -> void:
	var sequence: Array = TESTS[id]
	var row: Array = sequence[step]
	var options: Array = row[1].duplicate()
	options.append("Step away")
	var title: String = Registry.lookup("quests",id).field("title")
	game._tell("field_task",[[title+"   /   %d of %d"%[step+1,sequence.size()],row[0]]],options)


func respond(game: Node,id: String,choice: int) -> bool:
	var row: Array = TESTS[id][step]
	if choice==row[1].size():
		return false
	if choice!=row[2]:
		game._tell("field_retry",[["Great Sage",row[3]]],["Try again","Step away"])
		return false
	step += 1
	if step==TESTS[id].size():
		return true
	prompt(game,id)
	return false
