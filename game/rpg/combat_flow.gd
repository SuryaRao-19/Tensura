class_name CombatFlow
extends RefCounted
## One instance per field encounter. The book and wallet outlive the room.
const REWARDS := {"normal":[25,8,"herb"],"elite":[45,18,"silk"],
	"rare":[120,60,"crystal"],"boss":[240,90,"scale"]}
var fight: Encounter
var book: SkillBook
var p: Dictionary
var town: Village
var toast := ""
var toast_time := 0.0
var effects: Array[Dictionary] = []
var decals: Array[Dictionary] = []
const MAX_DECALS := 18
var combo_hits := 0
var combo_timer := 0.0
var last_level := 1
var idle_heal := 0.0
var spirit_time := 0.0


func _init(encounter: Encounter, data: Dictionary, village: Village = null) -> void:
	fight = encounter
	town = village
	book = fight.skills.book
	p = data
	last_level = p.level
	book.progression = p
	book.bar()
	refresh(true)


func refresh(fill := false) -> void:
	var h := fight.hero
	last_level = p.level
	var buffs := {}
	if town:
		buffs.power = int(town.buildings.has("smithy"))
		buffs.armor = int(town.buildings.has("residence"))
	h.stats = PlayerProgression.compute_stats(p,book.form,buffs)
	book.max_mp = h.stats.max_mp
	h.hp = h.max_hp() if fill else mini(h.hp,h.max_hp())
	h.stamina = h.stats.max_stamina if fill else minf(h.stamina,h.stats.max_stamina)
	book.mp = book.max_mp if fill else minf(book.mp,book.max_mp)


func tick(delta: float, fighting: bool) -> void:
	if p.level>last_level:
		refresh(true)
		effect("level",fight.player.position,0.8)
		report("Level %d    /    Points available at shrine"%p.level)
	toast_time = maxf(0,toast_time-delta)
	spirit_time = maxf(0,spirit_time-delta)
	combo_timer = maxf(0,combo_timer-delta)
	if combo_timer<=0:
		combo_hits = 0
	var h := fight.hero
	var regen: float = h.stats.mp_regen
	if h.stats.slime and not fighting:
		regen += 1
		idle_heal += delta
		if idle_heal>=1:
			idle_heal -= 1
			h.hp = mini(h.max_hp(),h.hp+1)
	book.mp = minf(book.max_mp,book.mp+delta*(regen*(1.15 if spirit_time>0 else 1.0)))
	for fx in effects.duplicate():
		fx.life -= delta
		if fx.life<=0:
			effects.erase(fx)
	for dc in decals.duplicate():
		dc.life -= delta
		if dc.life<=0:
			decals.erase(dc)


func decal(kind: String, pos: Vector2, duration := 6.0) -> void:
	decals.append({"id":kind,"pos":pos,"duration":duration,"life":duration})
	if decals.size()>MAX_DECALS:
		decals.remove_at(0)


func effect(id: String, pos: Vector2, duration := 0.45) -> void:
	effects.append({"id":id,"pos":pos,"duration":duration,"life":duration})


func report(message: String) -> void:
	toast = "Great Sage   /   "+message
	toast_time = 2.2


func kill(foe: CaveEnemy) -> void:
	if foe.rewarded or foe.hp>0:
		return
	var tier := "normal"
	if String(foe.uid).begins_with("rare_"):
		tier = "rare"
	elif foe.boss or foe.miniboss:
		tier = "boss"
	elif foe.elite:
		tier = "elite"
	var reward: Array = REWARDS[tier]
	var item: String = reward[2]
	var bag: Dictionary = town.bag if town else p.cargo
	var stock := bag.duplicate()
	var coins: int = reward[1]
	var loot := Goods.label(item)
	# Full packs liquidate the single drop at the same resale quote as shops.
	if Goods.exchange(stock,{},{item:1})!="":
		coins += Goods.price(item,true)
		loot = "sold "+loot
	var balance: int = town.coins if town else p.coins
	coins = mini(coins,Village.CAP-balance)
	var next := p.duplicate(true)
	var levels := PlayerProgression.gain_xp(next,reward[0])
	next.coins = balance+coins
	var first: bool = tier not in next.absorbed_traits
	if first:
		next.absorbed_traits.append(tier)
	var h := fight.hero
	var gain := PlayerProgression.restore(h.stats,p.gluttony_rank,tier)
	# No signals or callbacks until all ledger changes are committed.
	foe.rewarded = true
	if town:
		town.bag.assign(stock)
		town.coins = next.coins
	else:
		next.cargo = stock
	p.assign(next)
	h.hp = mini(h.max_hp(),h.hp+gain.x)
	book.mp = minf(book.max_mp,book.mp+gain.y)
	effect("absorb",foe.position)
	decal("essence",foe.position,5.5)
	fight.cues.play("levelup" if levels else "absorb")
	fight.note(fight.player.position,"+%d HP   +%d MP"%[gain.x,gain.y],Color("91ffda"))
	var title := tier.capitalize()+" essence" if first else "Predator"
	if levels:
		refresh(true)
		effect("level",fight.player.position,0.8)
		title = "Level %d"%p.level
	report("%s   +%d XP   +%d S   %s"%[title,reward[0],coins,loot])


func landed(foe: CaveEnemy, attack: Strike) -> void:
	var id := attack.skill_id
	combo_hits += 1
	combo_timer = 2.6
	if id=="":
		var combo_bonus := mini(4, combo_hits / 3)
		var gain := (18 if attack.predator else 9 if attack.critical else 6) + combo_bonus
		book.mp = minf(book.max_mp,book.mp+roundi(gain*fight.hero.stats.mana_boost))
		if attack.heavy or attack.predator:
			decal("scuff",foe.position,5.0)
		if attack.heavy and foe.mode==CaveEnemy.Mode.STAGGER:
			foe.timer *= fight.hero.stats.poise
		if attack.predator:
			fight.cues.play("synergy")
			report("Predator Counter")
			foe.stagger(0.8)
	if id=="acid_shot":
		foe.acid = 4.0
		decal("acid",foe.position,6.5)
	elif foe.acid>0 and id in ["","body_slam","sword_slash"]:
		foe.acid = 0
		foe.shred = 5.0
		fight.cues.play("synergy")
		report("Corrode Break")
	elif foe.soaked>0 and id in ["lightning_arc","thunder_dash"]:
		fight.cues.play("synergy")
		report("Storm Shock")
		effect("storm",foe.position)
		decal("scorch",foe.position,6.0)
		for nearby in fight.foes:
			if nearby.hp>0 and nearby.position.distance_to(foe.position)<=64 and fight.clear_path(foe.position,nearby.position):
				nearby.stagger(1.2)
				if nearby!=foe:
					fight.resolve_hit(nearby,fight.skills._strike("shock",12,false))
	elif (foe.bound>0 or foe.venom_hits>0) and id in ["fire_bolt","flame_tornado"]:
		fight.cues.play("synergy")
		report("Ignition Burst")
		effect("burn",foe.position,2.0)
		decal("scorch",foe.position,7.5)
		foe.venom_hits = 0
		foe.scorch = 3
		foe.venom_time = 0.4


func paint(canvas: Node2D) -> void:
	# Lingering battle decals grounded beneath characters (scorch, acid, scuffs, essence rings).
	for dc in decals:
		var a := clampf(dc.life/dc.duration,0,1)
		var pos: Vector2 = dc.pos
		match dc.id:
			"scorch":
				canvas.draw_circle(pos,16,Color(0.08,0.04,0.05,0.42*a))
				canvas.draw_arc(pos,15,0,TAU,18,Color(1.0,0.48,0.16,0.34*a),1.5)
			"acid":
				canvas.draw_circle(pos,12,Color(0.45,0.88,0.22,0.28*a))
			"essence":
				canvas.draw_arc(pos,10,0,TAU,16,Color(0.55,0.36,0.96,0.42*a),1.2)
			_:
				canvas.draw_line(pos+Vector2(-10,2),pos+Vector2(10,-2),Color(0.10,0.08,0.16,0.40*a),2.5)
	var target := fight.player.position-Vector2(0,6)
	for fx in effects:
		var t: float = 1.0-fx.life/fx.duration
		var at: Vector2 = fx.pos
		match fx.id:
			"absorb":
				for i in 10:
					var f := maxf(0,t-i*0.032)
					var point := at.lerp(target,f)-Vector2(0,sin(f*PI)*32)
					canvas.draw_circle(point,3.0-0.24*i,Color("72fff9") if i<4 else Color("b77aff"))
				canvas.draw_arc(target,4+t*14,0,TAU,20,Color(0.5,1,0.95,t),1)
			"parry":
				for i in 9:
					var ray := Vector2.RIGHT.rotated(i*TAU/9)
					canvas.draw_line(at+ray*(8+20*t),at+ray*(22+9*t),Color("ffdd76"),2)
			"burn":
				canvas.draw_circle(at,20,Color("a2351f80"))
				canvas.draw_arc(at,18,0,TAU,18,Color("ff9832"),1)
			_:
				canvas.draw_arc(at,4+60*t,0,TAU,40,Color(0.65,0.93,1.0,1-t),2)
