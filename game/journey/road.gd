class_name Road
extends RefCounted
## Stable checkpoint names. Each departure requires the encounter and its closing conversation.
const ORDER := ["tracks","appeal","pack","shelter","ore","gate","commission","trial","forge",
	"camp","flames","farewell","ashes","names","home","request","rescue","general",
	"march","hunger","terms","feast","freedom"]
# Chapter, destination, heading, field objective, NPC study at the objective, hostiles.
const STOPS := {
	"tracks":["c2","jura_path","Jura Forest","Read the tracks by the old road",-1,["prowler","prowler"]],
	"appeal":["c2","goblin_village","A borrowed roof","Hear the elder at the square",6,[]],
	"pack":["c2","wolf_glade","The broken fence","Hold the gap, then stop the leader",-1,["prowler","prowler","wolf"]],
	"shelter":["c2","goblin_village","One fire","Repair the village at the square",7,[]],
	"ore":["c3","trade_road","Trade Road","Collect three fallen ore samples",-1,["beetle","spider"]],
	"gate":["c3","dwargon_gate","Dwargon","Treat the injured miner",-1,[]],
	"commission":["c3","dwargon_market","The last blank","Find the molds for Kaijin",20,[]],
	"trial":["c3","smithy","A craftsman's word","Stand with Kaijin before Gazel",21,[]],
	"forge":["c3","goblin_village","The first anvil","Open the workshop in the square",20,[]],
	"camp":["c4","forest_camp","A meal for four","Speak to Shizu at both fires",3,[]],
	"flames":["c4","ifrit_arena","Borrowed flame","Break the fire line and subdue Ifrit",-1,["spark","spark","ifrit"]],
	"farewell":["c4","forest_camp","A face to remember","Return to Shizu by the embers",3,[]],
	"ashes":["c5","ogre_ruins","Rain on the ashes","Check two homes, survive the duel",8,["sister","duelist"]],
	"names":["c5","training_ground","A place at the table","Speak to the six survivors",8,[]],
	"home":["c5","goblin_village","A new yard","Open the yard and research hall",17,[]],
	"request":["c6","marsh_gate","The dryad's request","Meet Treyni across the reeds",23,[]],
	"rescue":["c6","lizard_camp","The missing patrol","Open two escape routes",22,["raider","archer","raider"]],
	"general":["c6","marsh_crossing","Across the causeway","Break the general's guard",22,["general"]],
	"march":["c7","battlefield","An empty ration","Cut the supply spell at two flags",24,["archer","raider","raider"]],
	"hunger":["c7","orc_arena","Hunger","Subdue the Orc Disaster",-1,["disaster"]],
	"terms":["epilogue","council","What we owe","Hear each delegation before voting",7,[]],
	"feast":["epilogue","goblin_village","The first lantern","Finish the council and gather everyone",7,[]],
	"freedom":["epilogue","goblin_village","Tempest","Travel from the square",7,[]]
}
const CHAPTERS := ["c2","c3","c4","c5","c6","c7","epilogue"]
const TITLES := ["Forest Allies","Dwargon","Flame and Mask","Ogre Survivors","Gathering Storm","Orc Disaster","Birth of Tempest"]
const EVENTS := {"pack":"wolf_named","trial":"craftsmen_returned","farewell":"shizu_complete",
	"names":"ogres_named","rescue":"marsh_alliance","hunger":"postwar","feast":"federation"}
const GRANTS := {"pack":["regeneration"],"trial":["wind_cutter"],"flames":["fire_bolt"],
	"farewell":["barrier","sword_slash"],"names":["lightning_arc"],"general":["recovery_shield"]}
const ENDS := ["shelter","forge","farewell","home","general","hunger","feast"]
const DECISIONS := ["appeal","trial","camp","names","request","hunger","terms"]
const CHOICES := {
	"appeal":["Ask about the missing scouts","Ask who needs shelter"],
	"trial":["Describe the broken promise","Stand by the craftsman's choice"],
	"camp":["Tell her about the train","Ask what she misses"],
	"names":["Offer a home","Promise to listen"],
	"request":["Propose a shared watch","Offer a rescue party"],
	"hunger":["Share the weight","Listen to his last wish"],
	"terms":["Begin with food","Begin with shelter"]
}
const SPEAKERS := {"camp":[3,3],"names":[8,10,12,14,16,18],"terms":[23,22,-2],
	"trial":[21,20],"gate":[-1,-2],"request":[23,22],"farewell":[3,-2]}
const TASKS := {
	"gate":["Assess the wound","Administer the medicine"],
	"trial":["Hear the charge","Hear Kaijin's answer"],
	"farewell":["Return the mask","Sit with Shizu"],
	"names":["Young chief","Weaver","Bodyguard","Scout","Sword master","Smith"],
	"request":["Hear the dryad","Find the envoy"],
	"tracks":["West print","East print"],
	"pack":["Raise the barricade"],
	"ore":["Iron seam","Red stone","Heavy fragment"],
	"commission":["Blade mold","Grip mold"],
	"camp":["A pot on the fire","The second fire"],
	"flames":["Lead the scouts out"],
	"ashes":["Cold hearth","Scorched lintel"],
	"rescue":["Free the sentry","Lower the rope"],
	"march":["Break the west seal","Break the east seal"],
	"terms":["Forest delegation","Marsh delegation","Orc delegation"]
}
const CLUES := {
	"gate":["Fractures detected. The potion made from cave herbs can restore the injured limb.",
		"The miner touches his fingers to his thumb, one at a time. The whole gatehouse starts cheering."],
	"trial":["An order for twenty blades fell due today. A minister of this court alleges that you struck him.",
		"I finished the order. And I hit him. If I must choose which of those to regret, I regret neither."],
	"farewell":["That mask kept a fire inside me. I hope you find a better use for it.",
		"Somewhere very far away, a child runs through a burning street. Her mother's hand slips out of hers."],
	"names":["I gave the order to fall back. My father stayed to buy us time. That was the last order I gave.",
		"Our patterns tell you where a family came from. If I could find a loom, I could make a village again.",
		"I kept looking over my shoulder for the little ones. I was supposed to be at the back of the line.",
		"Orc tracks, all heading the same way. They crossed the river without stopping to drink.",
		"The boy still grips his sword even when he sleeps. Let him lay it down here for a while.",
		"Give me a hammer. I want to make something they can't burn."],
	"request":["The marsh keeps the forest alive. If the waterways fall, there is no second line of defense.",
		"My father weighs your offer. I can show you the missing patrol's route while he decides."],
	"tracks":["The tracks turn away from a nest. The pack went hungry rather than trample its young.",
		"Smaller prints follow a larger set. One paw drags."],
	"pack":["The loose boards lock together. Behind you, the villagers fall silent."],
	"ore":["A glint beneath the roots.","A warm red seam runs through the stone.","The last fragment fits the gap in the broken cart."],
	"commission":["A line of tiny notches marks the length of each blade.","The grips are sized for different hands. These are someone's tools."],
	"camp":["The children I taught always fought over the burnt rice. I started burning a little on purpose.",
		"When the fire gets too loud, tell me something ordinary. What did morning sound like where you lived?"],
	"flames":["The last scout reaches the tree line. Now the fire has nowhere else to turn."],
	"ashes":["Six bowls. The seventh is upside down in the ash.","The axe marks came from outside. Someone tried to hold the door shut."],
	"rescue":["The sentry grabs your hand. Two more tails vanish into the reeds.","A rope goes taut. The last swimmer hauls herself onto the bank."],
	"march":["The spell breaks. An orc stares down at his empty hands.","The second banner falls. The army still marches, following a deeper hunger."],
	"terms":["The forest can spare wood if the roads remain open.","The marsh offers boats to carry the first harvest.","The survivors offer their hands. Their children need food tonight."]
}


static func chapter(id: String) -> String:
	return STOPS[id][0]


static func title(id: String) -> String:
	return TITLES[CHAPTERS.find(chapter(id))]


static func maps() -> Array:
	var result := []
	for key: String in ORDER:
		var place: String = STOPS[key][1]
		if place not in result:
			result.append(place)
	return result
