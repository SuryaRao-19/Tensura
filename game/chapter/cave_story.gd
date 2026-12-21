class_name CaveStory
extends RefCounted
## Original dialogue for this adaptation. The pact and the order of names are fixed.

const TITLE := "01     /     STORM DRAGON CAVE"
const ARRIVAL := {
	"cave_entry":[
		["Slime","If I can feel every bump in the floor, I can find my way around. That patch of green smells almost like a pharmacy.",0,2],
		["Great Sage","Find the green herb just east of here. Move with WASD or the left stick. Enter or A examines a nearby object."]],
	"cave_pool":[
		["Slime","Every ripple is flowing the wrong way. Even the water wants to know what's at the bottom of this cave.",0,0],
		["Great Sage","Stand inside the blue ring on the bridge and cast Water Blade. Follow the current north, then east. The violet pool is optional."]],
	"cave_depths":[
		["Slime","There's silk all over the walls. One thread just pulled back.",0,2],
		["Great Sage","Brood keeper detected. Head north around the lake, then east and south. Dodge across its web line. Watch for a second attacker."]],
	"veldora_chamber":[
		["Slime","The dripping stopped. I've been listening to someone breathe.",0,2],
		["A distant voice","Little one. You have passed the same rock twice. Shall I give you directions?",2,1],
		["Slime","I nearly jump out of my skin. Well, the part I'd have to imagine is skin.",0,2]]
}
const HERB := [
	["Great Sage","Hipokute herb stored. Its medicinal properties can help restore your body when you rest."],
	["Slime","So I can keep things inside me. I'm my own emergency kit.",0,1],
	["Great Sage","Defeat the amber beetle, or weaken it to a quarter of its health. Use Predator near the violet mark. A sample can teach you a skill."],
	["Great Sage","Follow the east passage. Aqua crystals restore health and save progress when enemies are calm. Gold stones hold optional memories."]]
const NOTES := {
	"cave_entry":["One drop falls. The stone answers a beat later. I try it twice. Somewhere far away, something tries it twice too.", "A reply. So the cave isn't quite empty."],
	"cave_pool":["Two notes, high and low. I let a drop fall between them. For a moment the whole pool hums.", "The current carries sound farther than the air does."],
	"cave_depths":["Even the web strings sing. Just under their rattle I hear the same low note I heard at the entrance.", "Someone's been keeping time with me."],
	"veldora_chamber":["A chord, low and warm. I know that sound. It's the voice from the other side of the seal.", "All that time, we were listening to each other."]}

const GREETING := [
	["Veldora","I am Veldora, the Storm Dragon. I have put considerable effort into sounding approachable. Was it effective?",2,0],
	["Slime","You shook a rock loose. But you're the first person who's said hello, so I'm giving you full marks.",0,1],
	["Veldora","Person! It has been a very long time since anyone called me that.",2,1],
	["Slime","He shows me how to read the magicules around us. The world opens up all at once. Water. Stone. Wings. And a wall that isn't there.",0,2],
	["Veldora","Unlimited Imprisonment. A hero sealed me here three centuries ago. You may come closer. I cannot.",2,2]]
const PRISON := [
	["Slime","If the hero could put that wall up, can't you take it apart?",0,2],
	["Veldora","The spell encloses me in a space of its own. I can strike at it forever and still have only the inside to study.",2,3],
	["Great Sage","A second observer outside the barrier could analyze its structure in parallel."],
	["Slime","Two sides of the same problem. Now that gives me an idea.",0,0]]
const LONELY := [
	["Slime","When the water started tapping in time with me, was that you?",0,0],
	["Veldora","I was conducting an experiment in acoustics. A dragon needs pursuits worthy of his intellect.",2,1],
	["Slime","And before that?",0,2],
	["Veldora","I used to count the hours between visitors. After the first hundred years, I found the dripping more reliable.",2,4],
	["Slime","Then I'm glad you answered.",0,0]]
const FRIEND := [
	["Slime","I came from a world with trains and convenience stores. I had a job. Friends. Then I died. I haven't said that out loud until now.",0,4],
	["Veldora","You describe a very long journey for someone who has barely moved.",2,2],
	["Slime","It'd be easier if I had a friend here. What about you?",0,0],
	["Veldora","I accept! I mean, if you insist. You shall have the friendship of the great Storm Dragon.",2,1],
	["Slime","I'd shake his hand, but we've both got a problem with that right now.",0,1]]
const NAMES := [
	["Veldora","Give us a name to share. Something that will tell the world we belong to the same family.",2,0],
	["Slime","The air stirs when he laughs. Even the still water rises. A storm in a place without a sky.",0,0],
	["Slime","Tempest. How does Veldora Tempest sound?",0,1],
	["Veldora","Splendid! And for you, my friend, I choose Rimuru. Rimuru Tempest.",2,1],
	["Rimuru","I try the name once. Then again. It feels like finding a key in my pocket and knowing there's a door somewhere that fits.",0,1]]
const PLAN := [
	["Rimuru","What if I take you with me? Predator could hold the prison with you inside it. Sage could study it from the outside.",0,2],
	["Great Sage","Analysis can begin upon absorption. A time of release cannot be predicted."],
	["Veldora","Then I shall work from within. When we meet again, you must show me what the sky looks like from your height.",2,1],
	["Rimuru","Deal. And if you hear two taps, that's me checking in.",0,1],
	["Veldora","I shall be listening, Rimuru.",2,0]]
const QUIET := [
	["Great Sage","Veldora and Unlimited Imprisonment stored together. Analysis in progress."],
	["Rimuru","The chamber is empty. My name comes back to me in a much smaller echo.",0,4],
	["Rimuru","I tap twice. Deep inside me, so faint I almost miss it, something taps twice in reply.",0,1],
	["Rimuru","Come on, then. Let's go find us a sky.",0,0]]
