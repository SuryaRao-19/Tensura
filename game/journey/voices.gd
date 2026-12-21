class_name Voices
extends RefCounted
## Original dialogue. Portrait indices refer to revision 01, including pre-naming studies.
const OPEN := {
	"tracks":[[0,"I thought sunlight would feel hot. Mostly it makes me wish I could show Veldora."],[-1,"Two trails. One circles the road. The other leads towards voices."]],
	"appeal":[[6,"We heard the great dragon was gone. So did everything that used to fear him.",2],[0,"You walked all this way to ask a slime for help?"],[6,"I walked all this way to ask someone who would stop."]],
	"pack":[[5,"I tied the fence twice. If the knots give out, could you mention the twice?",2],[0,"Get everyone behind it. Leave the wolves a way out."]],
	"shelter":[[7,"I hardly recognize my hands. But they still remember how to tie a roof."],[4,"My pack will sleep outside the fence. So nothing reaches it.",0]],
	"ore":[[5,"Dwarves can build anything. Even a cart that doesn't leave half its load behind."],[0,"Let's start by returning the half we found."]],
	"gate":[[-2,"A bell rings underground. A worker stumbles through the gate, carrying an injured miner."],[0,"Clear a space. I have something from the cave that might help."]],
	"commission":[[20,"They moved my deadline up. Twenty swords, and I have a single finished blade.",2],[0,"May I borrow it? I have a very unusual way of taking measurements."]],
	"trial":[[20,"He insulted you. I hit him. Now the minister gets to call that a crime.",3],[0,"Next time, let me handle the insult. I'm very hard to bruise."],[21,"This court will hear what you choose to defend.",0]],
	"forge":[[20,"No shop, no roof, no contract. Just a clearing and a queue of people with broken tools.",1],[0,"You can set your own hours. Apparently they start now."]],
	"camp":[[3,"A slime with a Japanese sense of humor. I had almost forgotten what a bad pun sounded like.",1],[0,"Give me a minute. I have much worse ones."]],
	"flames":[[3,"Move them away from me. Ifrit is taking the fire back.",2],[0,"I can hear you through it. Keep talking. I'll get them out."]],
	"farewell":[[3,"I can feel the wind again. I didn't know how long it had been.",0],[0,"I've got room by the fire. We can stay another night.",2]],
	"ashes":[[-2,"Rain falls through a roof that no longer exists."],[8,"That mask. A masked stranger came before the orcs. Tell me where they went.",3],[0,"I think you have the wrong stranger. Let me put the mask down first."]],
	"names":[[8,"Six of us. I used to be able to count six houses just from my window.",4],[10,"We need an ally. My brother still thinks he has to do this alone.",2]],
	"home":[[9,"The children have started calling the clearing a parade ground.",1],[11,"I asked them to leave a little room for drying cloth.",1]],
	"request":[[23,"A forest can survive a fire. Seeds remain beneath the ash. This hunger leaves nothing.",2],[0,"You want me to stop the Orc Lord. Who is standing between him and us?"]],
	"rescue":[[22,"My patrol went ahead to win a glorious victory. I would settle for hearing them complain again.",2],[0,"Keep shouting. Even underwater, nobody could miss that voice."]],
	"general":[[15,"The shield wall is turning. The rescued patrol has a narrow way out."],[9,"Then we keep it open. Face the general. I'll watch the reeds."]],
	"march":[[24,"All that trouble to make a king, and the fool still thinks about feeding his people.",3],[0,"So the names, the weapons, the march... you arranged it?"]],
	"hunger":[[25,"First we ate the seed grain. Then the bark. Then there was nothing left to name.",4],[-2,"The one who drove the army forward is gone. A terrible new shape rises in his place."],[-1,"Orc Disaster. Its hunger restores it. Watch for the pause after a charge."]],
	"terms":[[7,"There are more survivors than we have places to sleep.",2],[-2,"An orc stands before the council. He carries no weapon. He asks to answer for his people."]],
	"feast":[[11,"The last lantern needs a place to hang.",1],[0,"I know a good spot. Right where the fence used to be."]],
	"freedom":[[0,"Tomorrow we have a road to mend. Tonight I want to walk it.",1]]
}
const CLOSE := {
	"tracks":[[5,"I was following the wolves. I think they started following me back.",2],[0,"Stay close. Which way is home?"]],
	"appeal":[[6,"My son died trying to buy us one more night. I cannot ask another family to pay that price.",4],[0,"Then this time we'll decide together."]],
	"pack":[[-2,"The leader falls. His son steps between you and the trembling pack."],[0,"I'm not asking you to forget him. I'm asking where you want to go now."],[-2,"The young wolf lowers his head. One by one, the pack follows."],[0,"Ranga. A name for the wind that brought us together."],[-2,"By morning every goblin has a name. The elder, now Rigurd, looks strong enough to lift his house."],[4,"Call once. I will hear you.",1]],
	"shelter":[[0,"Rigurd, that's a fine roof. Do we have anyone who knows how to put a door in it?"],[7,"The craftsmen of Dwargon, if we can persuade them to come."]],
	"ore":[[5,"Three pieces. That's the whole load."],[0,"And there's the gate. Try to look like paying customers."]],
	"gate":[[-2,"The miner sits up. The guard puts away his spear and draws a route through the market."],[20,"You saved a friend of mine. Come by the forge. I owe you a drink."]],
	"commission":[[-1,"Pattern recorded. Available metal sufficient for the remaining blades."],[20,"All twenty. Each balance point exactly where I put it.",1],[-2,"By evening the order is complete. The celebration ends when a minister pours his drink over you."]],
	"trial":[[21,"Kaijin, you could still return to my service. Is this truly the road you choose?"],[20,"I gave my word. There's a village waiting for me."],[21,"Then leave this kingdom. Take your companions with you. I hope your new home deserves you.",2]],
	"forge":[[20,"Come listen. The first sound from the new forge ought to belong to everyone."],[-2,"The first thing Kaijin makes is a hinge for the elder's door."]],
	"camp":[[3,"The sound I remember is a kettle. My mother would take it off just before it whistled.",4],[-2,"The kettle beside you begins to glow. The water inside has already boiled away."]],
	"flames":[[-1,"Predator has contained the spirit. Its host is free."],[0,"Shizu? You can come back now. The others are safe.",2]],
	"farewell":[[3,"There are children I left behind. If you find them, listen to what they want to be."],[3,"I don't want this world to be the last place that holds me. Would you carry me instead?",4],[0,"Yes. And when I meet them, I'll tell them how you liked your rice.",4],[-2,"For a long time the fire makes the only sound. A small hand closes around the mask."],[1,"One face in the water. Two lifetimes of things to say.",4]],
	"ashes":[[16,"Lower your blade. Look at the way our opponent protected the injured.",0],[8,"You could have finished it. Why didn't you?",2],[0,"I came looking for survivors. I still am."]],
	"names":[[0,"Benimaru. Shuna. Shion. Souei. Hakurou. Kurobe. Tell me if I got any of those wrong."],[-2,"The cost of six names catches up with you. When you wake, six familiar voices sound different."],[9,"You slept through three meals. My sister insists you eat all three."]],
	"home":[[17,"A practice sword for each hand that wants one. Even yours.",1],[15,"The scouts found an army moving into the marsh. No fires. No supply carts."]],
	"request":[[23,"The lizardmen still hold the waterways. They cannot hold them alone."],[0,"Then let's get there before another village has to count its survivors."]],
	"rescue":[[22,"They're all here. I counted twice.",1],[0,"Good. Now count us in too. We'll hold the crossing together."]],
	"general":[[22,"You gave my people time to reach the bank. They will remember."],[9,"The general has fallen. Why are the others still advancing?",2]],
	"march":[[-2,"Gelmud orders his creation to obey. The Orc Lord turns on him instead."],[25,"I have no use for a master who cannot feed them.",3],[-1,"A new evolution is underway. Withdraw beyond the hunger ring."]],
	"hunger":[[26,"If I stop, who carries what we did? Who feeds the ones who followed me?",4],[0,"I can make room for the hunger. You don't have to carry it any farther.",4]],
	"terms":[[0,"No one here gets to inherit another person's guilt. We can decide what to build together."],[23,"Then let every people at this table have a voice in what comes next."]],
	"feast":[[7,"The council has agreed. A federation of the peoples of Jura.",1],[0,"Tempest. I wish the first person who shared that name could see this.",1],[-2,"A gust catches the lantern. For a moment, the paper sounds like a very large laugh."]],
	"freedom":[]
}
# Two optional conversations and one environmental clue per chapter.
const ASIDES := [
	[[5,"I marked the safe trail with sticks. Then the pups took them."],[6,"My son used to take the first watch. I still wake when his shift ends."],"The oldest fence post is worn smooth at the height of a child's hand."],
	[[20,"My first hammer was a stone on a string. My second was worse."],[5,"If they ask, I was inspecting the bread for poison."],"A brass scale balances a sword against twenty identical weights."],
	[[3,"A mask is a convenient excuse when you forget how to smile."],[5,"She gave me the crispy bit. I thought she was saving it for herself."],"A small drawing of five children is tucked into a travel journal."],
	[[8,"I was supposed to inherit a village. I don't know how to inherit a memory."],[10,"My brother thinks I can't hear him sharpen his blade at night."],"A loom stands untouched. The thread breaks where the wall once stood."],
	[[23,"The reeds bend downstream. A returning boat leaves a different pattern."],[22,"My sister can tell when I'm lying by the tip of my tail."],"Reed knots above the flood line mark the safe crossing."],
	[[9,"Our village had stores for winter. What would we have done if they failed?"],[15,"The youngest orcs are carrying the oldest. Keep our blades clear of them."],"The last supply sack holds a handful of pebbles."],
	[[7,"I've run out of seats. It may be the happiest problem I've ever had."],[11,"I left an empty space on the banner. There will be more names."],"Each lantern carries a scrap of cloth from a different home."]
]
const CALLBACKS := {
	"pack":[5,"I took the shortcut you asked about. The scouts are safe.","The little ones are under the mill. The fence is ours."],
	"forge":[20,"The clerk wrote down every last word. A small mercy for my reputation.","You stood up for my word in there. I'll make good on it."],
	"farewell":[3,"I dreamed of your train. For once, I knew where to get off.","I remembered what I missed. A voice telling me I was home."],
	"home":[11,"We found a place for the loom beside the window.","We embroidered each name you listened to. See them along the edge?"],
	"rescue":[22,"Your watch spotted the gap. We can reach the far bank.","Your rescue party brought ropes. My men need them."],
	"terms":[0,"I promised him I'd take some of the weight. That starts here.","He asked me to feed his people. Let's start with the children."],
	"feast":[7,"The first grain boat arrived at sunset. Everyone ate.","The last family moved in before the rain. All the roofs held."]
}
const ANSWERS := [
	["A young scout sketches a shortcut in the dirt.","The elder shows you where the youngest sleep."],
	["Gazel asks the clerk to record the deadline.","Kaijin straightens at the sound of your voice."],
	["Shizu taps the rhythm of wheels on rails.","Shizu turns the kettle in her hands."],
	["The weaver asks if there is room for a loom.","The young chief tells you the names of the fallen."],
	["Treyni points out a sheltered lookout.","Treyni traces a path to the stranded patrol."],
	["For the first time, the hunger quiets.","His last wish is a meal for every child."],
	["The first boats will bring grain.","The first work crews will raise roofs."]
]


static func pages(lines: Array,human: bool) -> Array:
	var result := []
	for line: Array in lines:
		var face: int = line[0]
		if face<0:
			result.append(["Great Sage" if face==-1 else "Jura",line[1]])
			continue
		if face==0 and human:
			face = 1
		var name_tag: String = ["Rimuru","Rimuru","Veldora","Shizu","Ranga","Gobta","Rigurd","Rigurd",
			"Benimaru","Benimaru","Shuna","Shuna","Shion","Shion","Souei","Souei","Hakurou","Hakurou",
			"Kurobe","Kurobe","Kaijin","Gazel","Gabiru","Treyni","Gelmud","Geld","Geld","Geld","Ifrit"][face]
		name_tag = {6:"Village elder",8:"Young chief",10:"Weaver",12:"Bodyguard",14:"Scout",
			16:"Sword master",18:"Smith"}.get(face,name_tag)
		result.append([name_tag,line[1],face,line[2] if line.size()>2 else 0])
	return result
