class_name Partner
extends Node2D
## No physics body. Navigation never pushes the player or changes player hitboxes.

var party: PartyBook
var battle: Encounter
var art: PartyArt
var member := -1
var hp := 60
var attack_time := 0.0
var invulnerable := 0.0
var quiet := 0.0
var stuck := 0.0
var facing := 0
var flashed := 0.0
var linked: CaveEnemy
var window := 0.0
var trail := Vector2.ZERO
var show_trail := 0.0
var way := Vector2.ZERO
var rethink := 0.0


func setup(fight: Encounter, model: PartyBook, palette: PartyArt) -> void:
	battle = fight
	party = model
	art = palette
	fight.room.actors.add_child(self)
	fight.partner = self
	choose()


func choose() -> void:
	if party.selected!=member:
		member = party.selected
		hp = 60
		window = 0
		linked = null
		attack_time = 0.35
		recover()
	visible = member>=0 and not party.mounted
	queue_redraw()


func safe(point: Vector2) -> bool:
	return battle.room.walkable(Vector2i(point/16),false) and not battle.hazards.any(
		func(h: Dictionary): return h.pos.distance_to(point)<24)


func recover() -> void:
	var hero := battle.player.position
	for radius in [36,24,52,68]:
		for i in 12:
			var candidate: Vector2 = (hero+Vector2.from_angle(PI+i*TAU/12)*radius).round()
			if safe(candidate) and battle.clear_path(hero,candidate):
				position = candidate
				stuck = 0
				rethink = 0
				return
	position = battle.room.points["E"]


func danger() -> bool:
	return not battle.hazards.is_empty() or battle.foes.any(func(f: CaveEnemy):
		return f.hp>0 and (f.aggro or f.strike or f.position.distance_to(battle.player.position)<128))


func tag(foe: CaveEnemy) -> void:
	if hp>0 and member>=0 and foe.hp>0 and not party.mounted:
		linked = foe
		window = 1.6


func hurt(amount: int) -> void:
	if member<0 or hp<=0 or invulnerable>0 or party.mounted:
		return
	amount = maxi(1,amount-(3 if party.charms[member]==2 else 0))
	hp = maxi(0,hp-amount)
	invulnerable = 0.65
	flashed = 0.13
	quiet = 0
	battle.note(position,"Down" if hp==0 else "-%d"%amount,Color("ff9393"))
	queue_redraw()


func victim(radius: float) -> CaveEnemy:
	var chosen: CaveEnemy
	var best := radius
	for foe in battle.foes:
		var dist := position.distance_to(foe.position)
		if foe.hp<=0 or foe.mode==CaveEnemy.Mode.TRANSITION or dist>radius or not battle.clear_path(position,foe.position):
			continue
		if foe==linked and window>0:
			return foe
		if foe==battle.locked or dist<best:
			best = -1.0 if foe==battle.locked else dist
			chosen = foe
	return chosen


func hit(target: CaveEnemy, power: int, strong := false) -> bool:
	var strike := Strike.new(0,&"hero",position.direction_to(target.position),Vector3(0,0.1,0),power,0,strong)
	strike.advance(0)
	strike.skill_id = "partner"
	strike.critical = member==5 and strong
	if not battle.resolve_hit(target,strike,StringName(PartyBook.CAST[member])):
		return false
	trail = target.position
	show_trail = 0.17
	facing = PartyArt.direction(target.position-position)
	return true


func support() -> String:
	if member<0:
		return "Select a companion first"
	if party.cooldown>0:
		return "Support recharging"
	if hp<=0:
		if position.distance_to(battle.player.position)>38 or not battle.clear_path(position,battle.player.position):
			return "Move closer to rescue"
		hp = 40 if party.charms[member]==3 else 30
		invulnerable = 1.5
		party.cooldown = PartyBook.COOLDOWN
		battle.cues.play("mend")
		return "Rescued"
	if party.mounted:
		return "Dismount to call support"
	var target := victim(160)
	var combo: bool = window>0 and target and target==linked
	if member==6 or member==7:
		battle.hero.hp = mini(battle.hero.max_hp(),battle.hero.hp+22)
		hp = mini(60,hp+16)
		battle.skills.barrier = maxi(battle.skills.barrier,25 if member==7 else 14)
		battle.skills.shield_time = 5
		battle.cues.play("mend")
	elif not target:
		return "No target in reach"
	if target:
		var power: int = int(party.errand_done(member))*3 + [16,11,18,29,14,19,5,5][member]+party.score(member)+(9 if combo else 0)
		if not hit(target,power,member in [3,5]):
			return "Target protected"
		if member==2:
			for foe in battle.foes:
				if foe!=target and foe.hp>0 and foe.position.distance_to(target.position)<55 and battle.clear_path(position,foe.position):
					hit(foe,11)
		if target.hp>0 and not target.boss and target.mode!=CaveEnemy.Mode.TRANSITION:
			if member in [1,4]:
				target.bound = 2.2 if member==4 else 1.0
				if member==1:
					battle.hero.counter = 1.2
			if member in [0,1,3,4]:
				target.stagger(0.85)
	if combo:
		party.credit(battle.room.map_id,"link")
		battle.note(position,"Linked!",Color("9effeb"))
	window = 0
	party.cooldown = PartyBook.COOLDOWN
	return ("Linked   /   " if combo else "")+PartyBook.MOVES[member]


func _travel(goal: Vector2, delta: float) -> void:
	var dist := position.distance_to(goal)
	if dist<6:
		stuck = 0
		return
	rethink -= delta
	if rethink<=0 or way.distance_to(position)<3:
		rethink = 0.15
		way = goal
		if not battle.clear_path(position,goal):
			var path := battle.room.grid.get_id_path(Vector2i(position/16),Vector2i(goal/16))
			if path.size()>1:
				way = Vector2(path[1])*16+Vector2(8,8)
	var next := position.move_toward(way,delta*((166 if dist>110 else 126)+(14 if party.charms[member]==0 else 0)))
	if safe(next):
		facing = PartyArt.direction(next-position)
		position = next
	if position.distance_to(goal)>=dist-0.2:
		stuck += delta
	else:
		stuck = maxf(0,stuck-2*delta)
	if stuck>1.1 or position.distance_to(battle.player.position)>235:
		recover()


func step(delta: float) -> void:
	party.cooldown = maxf(0,party.cooldown-delta)
	if member<0:
		return
	invulnerable = maxf(0,invulnerable-delta)
	attack_time -= delta
	window = maxf(0,window-delta)
	show_trail = maxf(0,show_trail-delta)
	flashed = maxf(0,flashed-delta)
	if linked and linked.hp<=0:
		window = 0
	if party.mounted:
		position = battle.player.position
		return
	var fighting := danger()
	quiet = 0 if fighting else quiet+delta
	if hp<=0:
		if quiet>=2:
			hp = 60
			recover()
			battle.note(position,"Recovered")
		queue_redraw()
		return
	if quiet>=3:
		hp = 60
	var target := victim(145)
	var assist := party.order==1
	var reach := 115 if member in [4,6] else 36
	if party.order!=2:
		var hero := battle.player.position
		if target and assist and target.position.distance_to(hero)<165:
			if position.distance_to(target.position)>reach-4:
				_travel(target.position,delta)
		elif position.distance_to(hero)>45 or not safe(position):
			_travel(hero,delta)
		elif position.distance_to(hero)<18:
			_travel(hero-battle.player.facing*34,delta)
	if target and attack_time<=0 and (assist or target.aggro) and position.distance_to(target.position)<=reach:
		var bonus: int = party.score(member)/2 + (3 if party.charms[member]==1 else 0)
		hit(target,5+bonus)
		attack_time = 0.98 if member!=1 else 0.72
	queue_redraw()


func _draw() -> void:
	if member<0:
		return
	var ink := Color(PartyBook.COLORS[member])
	var offset := position-battle.player.position
	var overlap := absf(offset.x)<(39 if member==0 else 23) and absf(offset.y)<36
	var tint := Color("ff9999") if flashed>0 else Color.WHITE
	if overlap:
		tint.a = 0.52
	draw_circle(Vector2.ZERO,9,Color("0a102d88"))
	if hp<=0:
		draw_arc(Vector2(0,-10),11,0,TAU,16,ink,2)
		draw_line(Vector2(0,-16),Vector2(0,-4),ink,3)
		draw_line(Vector2(-6,-10),Vector2(6,-10),ink,3)
		return
	art.companion(self,Vector2(0,2),member,facing,1,tint)
	draw_rect(Rect2(-8,3,16,2),Color("162239"))
	draw_rect(Rect2(-8,3,roundi(16.0*hp/60),2),ink)
	if show_trail>0:
		draw_line(Vector2(0,-16),trail-position-Vector2(0,8),ink,2)
		draw_arc(trail-position-Vector2(0,8),9,0,TAU,8,Color.WHITE,1)
