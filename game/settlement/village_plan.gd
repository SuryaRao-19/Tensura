class_name VillagePlan
extends RefCounted
## The order of these story events is a contract for later campaign integration.
const EVENTS := ["wolf_named","craftsmen_returned","shizu_complete","ogres_named",
	"marsh_alliance","postwar","federation"]
const MILESTONES := ["Wolf pact","Return from Dwargon","Farewell to Shizu",
	"Survivors named","Marsh alliance","Reconciliation","Founding council"]
const NOTES := [
	"Two bowls by the fire tonight. One for the watchman, one for the wolf who kept watch with him.",
	"The cart from Dwargon carries a single anvil. Before the wheels stop, three hands reach for it.",
	"Someone has folded a scarf by the hearth. No one is ready to put it away.",
	"The newcomers ask for a quiet place to train. By dawn the yard is already swept.",
	"A reed boat brings word from the marsh. Its crew asks for salt and somewhere to dry their nets.",
	"Put the new beams by the east road. The people who once marched against us need roofs too.",
	"Every bench at the council table is full. The last lantern goes up over a town called Tempest."
]
const STAGES := ["Tents","Wolf pens","Trade quarter","Training grounds","Festival"]
const GATES := [1,2,4,6]
const BATCHES := [["residence","stable","farm"],["workshop","smithy","market"],
	["training","research","storage"],["infirmary","tavern","council"]]
# Name, wood, stone, ore, permanent service.
const SITES := {
	"residence":["Residence",8,3,0,"House new families and display crafted decor."],
	"stable":["Wolf pens",6,2,0,"Watch patrols protect the forest road."],
	"farm":["Farm",4,3,0,"A grower brings barley on each outing."],
	"workshop":["Workshop",7,4,1,"Weave cloth and craft furnishings or vests."],
	"smithy":["Smithy",4,8,4,"Smelt ore and forge or improve gear."],
	"market":["Market",7,4,1,"Buy fixed stock and sell at half price."],
	"training":["Training yard",6,5,2,"Test your loadout and drill the watch."],
	"research":["Research hall",5,7,3,"Enchant steel and study rare medicines."],
	"storage":["Storehouse",9,4,1,"Store one extra stack of every item."],
	"infirmary":["Infirmary",6,5,2,"Rest for free and brew remedies."],
	"tavern":["Tavern",8,4,1,"Cook meals and supply the evening table."],
	"council":["Council hall",10,10,4,"Host delegations and open the festival."]
}
const SLOTS := ["Blade","Armor","Charm","Decor","Quick"]
const KINDS := [2,3,4,5,1]
const JOBS := ["grower","miner","watch","weaver"]
const JOB_SITES := ["farm","smithy","stable","workshop"]
const CROPS := ["grain","ore","hide","flax"]
const AREAS := ["grove","spring","ridge","marsh"]
const YIELDS := [{"wood":3,"herb":1,"resin":1},{"water":3,"fish":1,"fruit":1},
	{"stone":3,"ore":2,"coal":1},{"reed":3,"scale":1,"salt":1}]
const ORDERS := ["grain","fish","plank","bread"]



static func tier(site: String) -> int:
	for i in BATCHES.size():
		if site in BATCHES[i]:
			return i+1
	return 0


static func grant(t: int) -> Vector3i:
	var total := Vector3i.ZERO
	for site: String in BATCHES[t-1]:
		total += cost(site)
	return total


static func cost(site: String) -> Vector3i:
	var row: Array = SITES[site]
	return Vector3i(row[1],row[2],row[3])


static func materials(v: Vector3i) -> String:
	return "%d wood    %d stone    %d ore"%[v.x,v.y,v.z]
