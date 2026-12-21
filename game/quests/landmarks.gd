extends RefCounted
## Each field keeps one permanent rubbing in the diary and one physical reward.
const SITES := {
	"jura_path":["Twin cedars","Two ropes still bridge the trunks. Goblin children once slept above the reach of wolves.","resin"],
	"wolf_glade":["Watch stone","Someone has scratched a paw beside each goblin handprint on the rock.","hide"],
	"trade_road":["The lost mile","An arrow points both ways. A copper nail beneath it marks the shorter road in floods.","salt"],
	"dwargon_gate":["Miner's tally","Each notch is a worker who went below. Beside every notch is a second cut for coming home.","ore"],
	"dwargon_market":["Bent measure","A dent in the brass weight makes it slightly heavy. The baker gives every customer the difference.","bread"],
	"smithy":["Apprentice marks","On the underside of the bench four tiny hammers surround a single anvil.","ingot"],
	"forest_camp":["Enamel stove","A pot has left a perfect circle. Just outside it a second, smaller cup has worn through the paint.","tea"],
	"ifrit_arena":["Glass rain","The fire turned sand into a sheet of amber glass. A single fern left its shape behind.","crystal"],
	"ogre_ruins":["A lintel in the ash","A charred doorframe records a child's height over six winters. The longest mark is fresh.","silk"],
	"training_ground":["Cedar dummy","The newest gouges are ankle high. Someone has been training the smallest guards.","oil"],
	"marsh_gate":["Tide post","Two bands of red cord mark water deep enough for a loaded boat. Below them are claw marks.","reed"],
	"lizard_camp":["Drying rack","The reed hooks are set in pairs. A fishing crew always leaves a place for a missing partner.","fish"],
	"marsh_crossing":["Sunken pier","The oldest planks were once shields. Their leather grips still hold the mooring lines.","scale"],
	"battlefield":["An empty drum","The skin is gone. Under the rim are the names of children waiting for the drummer.","cloth"],
	"orc_arena":["Seed jar","Inside a cracked ration pot lie three grains wrapped in cloth. Someone saved enough for spring.","grain"],
	"council":["A round table","Every chair leaves a different print. Even the smallest feet have marked the floor.","ink"],
	"secret_grove":["Moonwell","Look down and the water holds the sky. Look up and there is only cedar.","bloom"]
}


static func point(room: Trail) -> Vector2:
	if room.map_id=="jura_path":
		return Vector2(612,room.points.E.y-48)
	var index := SITES.keys().find(room.map_id)
	return Vector2(roundf(room.size.x*(0.36+0.09*(index%5))),room.points.E.y+(52 if index%2==0 else -52))
