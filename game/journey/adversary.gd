class_name Adversary
extends CaveEnemy
## Uses the cave combat clock, guard and dodge rules. The guide describes live counters.
const PROFILES := {
	"prowler":["Direwolf",46,"Sidestep the first bite. Counter during recovery."],
	"wolf":["Wolf leader",194,"Cross the red charge lane, then punish the long stop."],
	"spark":["Cinder",32,"A single ranged spark. Keep moving across its aim."],
	"ifrit":["Ifrit",292,"Water cools the shell. Strike the exposed core after a fan."],
	"clone":["Fire double",37,"A false flame. Water breaks it quickly."],
	"sister":["Ogre guard",108,"She covers the chief. Block her swing, then disengage."],
	"duelist":["Ogre chief",256,"Nonlethal duel. Stop the guard first to break their rhythm."],
	"raider":["Orc vanguard",84,"Close before a rush. A well-timed guard breaks the line."],
	"archer":["Orc slinger",63,"Dodge sideways as the twin shots separate."],
	"general":["Orc general",332,"A heavy blow cracks the shield. Clear the reserves."],
	"disaster":["Orc Disaster",468,"Leave the hunger ring. Stagger it after a rush, then absorb."]
}
const CHIEFS := ["wolf","ifrit","duelist","general","disaster"]
var role: String
var fight: Encounter
var atlas: StudyCatalog
var pulse := 1.9
var shield := 0.0
var reserves := 1


func _init(id: String,at: Vector2,battle: Encounter,art: StudyCatalog) -> void:
	super("spider" if id in ["archer","ifrit","clone","spark"] else "hatchling",
		StringName("%s_%s_%d"%[battle.room.map_id,id,battle.foes.size()]),at,battle.level)
	role = id
	fight = battle
	atlas = art
	boss = role in CHIEFS
	maximum = roundi(PROFILES[id][1]*[0.75,1.0,1.25][battle.level])
	hp = maximum
	radius = 17 if boss else 9
	get_child(0).shape.radius = radius
	fight.foes.append(self)
	fight.room.actors.add_child(self)
	if boss:
		fight.boss = self


func exposed() -> bool:
	return mode==Mode.STAGGER or (strike!=null and strike.phase==Strike.Phase.RECOVERY)


func health_floor() -> int:
	if role=="duelist" and fight.foes.any(func(f: CaveEnemy): return f!=self and f.hp>0):
		return 1
	return 1 if boss and phase<3 else 0


func hit(attack: Strike) -> int:
	var original := attack.power
	var previous := phase
	if mode in [Mode.TRANSITION,Mode.DEAD] or attack.phase!=Strike.Phase.ACTIVE:
		return 0
	if role=="general" and shield<=0 and not exposed() and mode!=Mode.TRANSITION:
		if attack.heavy:
			shield = 3.2
			fight.note(position,"Guard broken")
		else:
			attack.power = maxi(1,original/3)
	if role in ["ifrit","clone"]:
		if attack.skill_id=="water_blade":
			attack.power += 12
		elif role=="ifrit" and not exposed():
			attack.power = maxi(1,original/2)
	if role=="disaster" and exposed():
		attack.power += 5
	if role=="duelist" and fight.foes.any(func(f: CaveEnemy): return f!=self and f.hp>0):
		attack.power = mini(maxi(0,hp-1),attack.power)
		if hp<=1:
			attack.power = original
			return 0
	# Never skip a chief's phase, even with overkill from a critical strike.
	if boss and phase<3:
		attack.power = mini(attack.power,maxi(1,hp/2))
	var amount := super.hit(attack)
	attack.power = original
	if previous!=phase:
		shield = 0
		pulse = 2.3
	if amount and role=="disaster" and attack.heavy and exposed() and mode!=Mode.STAGGER:
		stagger(1.1)
	return amount


func web_angles() -> Array:
	if role=="ifrit":
		return [-0.56,-0.28,0.0,0.28,0.56] if phase>=2 else [-0.34,0.0,0.34]
	return [-0.17,0.17] if role=="archer" else [0.0]


func _attack(offset: Vector2) -> void:
	if role=="sister" and fight.boss and fight.boss.strike and fight.boss.strike.phase!=Strike.Phase.RECOVERY:
		return
	if kind=="spider":
		serial += 1
		mode = Mode.ATTACK
		var wind := 0.8 if boss else 0.62
		strike = Strike.new(serial,&"cave",offset.normalized(),Vector3(wind,0.12,1.35 if boss else 1.05),
			roundi((16 if boss else 9)*damage_scale),170)
		return
	super._attack(offset)
	if strike.heavy:
		strike.timing.x = maxf(0.7,strike.timing.x)
		strike.timing.y = 0.24 if role=="duelist" else 0.32
		strike.timing.z = 1.35 if role=="wolf" else 0.95
	if role=="disaster":
		strike.power += 4
	if role=="sister":
		strike.timing.x = 0.61
		strike.reach = 36


func advance(delta: float,target: Vector2,room: CaveMap,clear: bool) -> String:
	shield = maxf(0,shield-delta)
	if role=="disaster" and mode!=Mode.TRANSITION and aggro and not exposed():
		pulse -= delta
		if pulse<=0:
			if target.distance_to(position)<65 and clear:
				var before := fight.hero.hp
				fight._receive(self,roundi(9*damage_scale),position)
				if before>fight.hero.hp:
					hp = mini(maximum,hp+10)
					fight.note(position,"Hunger +10")
			pulse = 2.6
	if reserves<phase and mode!=Mode.TRANSITION:
		reserves = phase
		if role in ["ifrit","general"]:
			var spot := home
			for index in 12:
				var choice := position+Vector2.from_angle(TAU*index/12)*90
				if room.walkable(Vector2i(choice/16),false) and choice.distance_to(target)>78:
					spot = choice
					break
			var recruit := Adversary.new("clone" if role=="ifrit" else "raider",spot,fight,atlas)
			recruit.aggro = true
			fight.note(spot,"Double" if role=="ifrit" else "Reserves")
	var effect := super.advance(delta,target,room,clear)
	return "" if effect=="pool" else effect


func _draw() -> void:
	var shade := Color("ff967e") if flash>0 and not Settings.reduced_flashes else Color.WHITE
	draw_circle(Vector2.ZERO,radius+2,Color("1c183980"))
	var study: int = {"ifrit":28,"clone":28,"duelist":8,"sister":12,"disaster":26}.get(role,-1)
	if study>=0:
		var src := atlas.view(atlas.data.studies[study],1 if facing<0 else 3)
		var extent := Vector2(src.size)
		if role=="clone":
			extent *= 0.5
			shade.a = 0.63
		draw_texture_rect_region(atlas.TURNS,Rect2(Vector2(-extent.x/2,5-extent.y),extent),src,shade)
		draw_texture_rect_region(atlas.GEAR,Rect2(Vector2(-extent.x/2,5-extent.y),extent),src,shade)
	else:
		draw_set_transform(Vector2.ZERO,0,Vector2(facing,1)*(1.5 if boss else 1.0))
		var dark := Color("201c35")
		if role in ["wolf","prowler"]:
			var fur := Color("645b7d")*shade
			var ice := Color("ceccdb")*shade
			var mane := Color("9087a5")*shade
			for x in [-13,-8,5,10]:
				draw_rect(Rect2(x,-10,4,11),dark)
				draw_rect(Rect2(x,-2,6,3),dark)
				draw_rect(Rect2(x+1,-9,2,7),fur)
				draw_rect(Rect2(x+1,-2,4,2),ice)
			for k in 12:
				draw_rect(Rect2(-13-k,-16-k/2,3,8-k/2),dark)
				draw_rect(Rect2(-13-k,-15-k/2,2,3),ice if k>7 else mane)
			draw_rect(Rect2(-15,-18,28,11),dark)
			draw_rect(Rect2(-13,-17,22,9),fur)
			draw_rect(Rect2(-12,-17,21,2),mane)
			draw_rect(Rect2(-9,-10,14,2),ice)
			for k in 10:
				draw_rect(Rect2(5-k,-25+k*2,10,4),dark)
				draw_rect(Rect2(6-k,-24+k*2,9,3),mane if k%3 else fur)
				draw_rect(Rect2(11-k/2,-17+k,5,4),ice)
			for x in [6,14]:
				for j in 8:
					draw_rect(Rect2(x-j/2,-30+j,j+1,1),dark)
					if j>2:
						draw_rect(Rect2(x-j/2+2,-30+j,j-2,1),fur)
			draw_rect(Rect2(5,-24,14,13),dark)
			draw_rect(Rect2(7,-23,11,9),fur)
			draw_rect(Rect2(13,-22,5,4),mane)
			draw_rect(Rect2(11,-19,6,3),dark)
			draw_rect(Rect2(13,-18,3,2),Color("ffac4d"))
			draw_rect(Rect2(12,-16,11,6),dark)
			draw_rect(Rect2(13,-15,8,3),ice)
			draw_rect(Rect2(15,-13,2,3),Color.WHITE)
			if boss:
				for n in 6:
					draw_rect(Rect2(16+n,-24-n,5-n,2),ice)
		elif role=="spark":
			for k in 9:
				draw_rect(Rect2(-k,-27+k*2,2*k+1,8),Color("d83d31"))
			draw_rect(Rect2(-4,-13,9,10),Color("ffde6d"))
		else:
			for x in [-8,3]:
				draw_rect(Rect2(x,-14,6,15),dark)
			draw_rect(Rect2(-11,-24,22,18),dark)
			for k in 3:
				draw_rect(Rect2(-9,-20+4*k,18,3),Color("7e5052")*shade)
			draw_rect(Rect2(-7,-33,17,14),dark)
			draw_rect(Rect2(-5,-31,14,10),Color("be865c")*shade)
			draw_rect(Rect2(-7,-33,16,5),Color("576177"))
			draw_rect(Rect2(3,-27,5,2),Color("ffcd58"))
			draw_rect(Rect2(7,-24,2,5),Color.WHITE)
			draw_rect(Rect2(11,-27,2,23),Color("603238"))
			draw_rect(Rect2(10,-32,4,8),Color("a6b7ba"))
			if role=="general" and shield<=0:
				draw_rect(Rect2(5,-20,13,17),dark)
				draw_rect(Rect2(7,-18,9,13),Color("d78b40"))
				draw_rect(Rect2(10,-16,2,9),dark)
		draw_set_transform(Vector2.ZERO)
	if role=="disaster" and not exposed():
		draw_arc(Vector2.ZERO,65,0,TAU,36,Color("ff7063") if pulse<0.6 else Color("d5778c99"),2)
	if exposed() and boss:
		draw_arc(Vector2.ZERO,21,0,TAU,16,Color("79ffdb"),2)
	if not boss:
		draw_rect(Rect2(-11,3,22,3),Color("38223b"))
		draw_rect(Rect2(-11,3,roundi(22.0*hp/maximum),2),Color("ff8071"))
