class_name RestShrine
extends Control
## The same keyboard/controller ledger serves the cave, roads and square.
const P := preload("res://rpg/player_progression.gd")
const PAGES := ["Rest shrine","Attributes","Skill ranks","Travel","Equipment","Satchel",
	"Apothecary","Blacksmith","Arcane charms","Roadside trader","Sell","Codex & bonds"]
const STOCK := [
	["salve","potion","tonic","mana_tonic","mana_elixir","stamina_brew","stew","tea"],
	["knife","sword","vest","mail","wood_buckler","iron_shield","ore","coal"],
	["mana_crest","gluttony_fang","ember_cloak","wolf_boots","sage_ring"],
	["herb","bread","mana_tonic","stamina_brew","wood_buckler"]
]
const INK := Color("f0f6fc")
const AQUA := Color("a78bfa")
const GOLD := Color("ffd992")
const RED := Color("ff988a")
const OBSIDIAN := Color("0b0d10f2")
const CARD := Color("171b22")
const BORDER := Color("30363d")
const VIOLET := Color("8b5cf6")
var page := 0
var cursor := 0
var rows := []
var available := []
var p: Dictionary
var bag: Dictionary
var book: SkillBook
var town: Village
var battle: Encounter
var place := ""
var message := ""
var speaker := ""
var portrait: Texture2D
var commit: Callable
var travel: Callable
var routes: Array
var paused_host: Node2D
var slot := ""
var portrait_rect := TextureRect.new()


func _init() -> void:
	portrait_rect.position = Vector2(252,46)
	portrait_rect.size = Vector2(56,56)
	portrait_rect.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	portrait_rect.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	portrait_rect.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	portrait_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	portrait_rect.hide()
	add_child(portrait_rect)


func install(canvas: Node) -> void:
	canvas.add_child(self)
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	hide()


func open(data: Dictionary, skills: SkillBook, encounter: Encounter, village: Village,
		site: String, destinations: Array, save: Callable, go: Callable, host: Node2D = null) -> void:
	p = data
	town = village
	book = skills
	battle = encounter
	place = site
	routes = destinations
	commit = save
	travel = go
	paused_host = host
	if town:
		p.coins = town.coins
	bag = town.bag if town else p.cargo
	if host:
		host.set_physics_process(false)
	if battle:
		battle.hero.pending = null
		battle.hero.held = false
	available = [4,5,11] if not site else [0,1,2,3,4,5,6,7,8,9,10,11]
	_select(available[0])
	show()


func close() -> void:
	portrait_rect.hide()
	hide()
	if paused_host:
		paused_host.set_physics_process(true)
	paused_host = null


func _select(index: int) -> void:
	page = index
	cursor = 0
	slot = ""
	message = ""
	speaker = "Great Sage"
	if page==4 or page==5:
		speaker = "Rimuru Slime" if book.form=="slime" else "Rimuru Human"
	if town and town.step>=4:
		speaker = {6:"Shuna",7:"Kaijin",8:"Treyni",9:"Gobta"}.get(page,speaker)
	elif town and town.step>=1 and page==9:
		speaker = "Gobta"
	if page==7 and town and town.step>=2:
		speaker = "Kaijin"
	portrait = AnimePortraits.resolve(speaker)
	_list()


func _list() -> void:
	rows = []
	match page:
		0: rows = ["Rest and save"]
		1: rows = p.stats.keys()
		2: rows = ["predator"]+book.known
		3:
			for id: String in routes:
				if id!=place and id in p.shrines_discovered:
					rows.append(id)
		4:
			if not slot:
				rows = P.SLOTS.keys()
			else:
				if p.equipped[slot]:
					rows.append("")
				for id: String in bag:
					if P.fits(slot,id):
						rows.append(id)
		5:
			if battle:
				rows.append("charge")
				for id: String in bag:
					if Goods.ITEMS[id][2] in [1,7]:
						rows.append(id)
			if town:
				rows.append_array(p.cargo.keys())
		10: rows = bag.keys()
		11: rows = AnimePortraits.ROSTER.duplicate()
		_:
			rows = STOCK[page-6].duplicate()
			if page==7 and town and town.buildings.has("smithy"):
				rows.append_array(["katana","plate","steel_kite","ingot"])
				if town.buildings.has("research"):
					rows.append_array(["rune_blade","ward","aegis_ward","steel"])
			if page==9:
				rows.append(["silk","crystal","scale","bloom"][posmod(place.hash()+p.level,4)])
	cursor = clampi(cursor,0,maxi(0,rows.size()-1))
	queue_redraw()


func handle(event: InputEvent) -> void:
	if event.is_action_pressed("ui_cancel"):
		if slot:
			_select(4)
		else:
			close()
	elif event.is_action_pressed("ui_left") or event.is_action_pressed("ui_right"):
		var direction := 1 if event.is_action_pressed("ui_right") else -1
		_select(available[posmod(available.find(page)+direction,available.size())])
	elif rows and (event.is_action_pressed("ui_up") or event.is_action_pressed("ui_down")):
		cursor = posmod(cursor+(1 if event.is_action_pressed("ui_down") else -1),rows.size())
		message = ""
		queue_redraw()
	elif rows and event.is_action_pressed("ui_accept"):
		choose(rows[cursor])


func choose(id: String) -> void:
	if id not in rows:
		return
	if page==11:
		var info := AnimePortraits.info(id)
		speaker = info[0]
		portrait = AnimePortraits.resolve(id)
		var q := AnimePortraits.quote(id)
		message = q if q else info[1]
		queue_redraw()
		return
	if page==3:
		if travel.call(id):
			close()
		else:
			message = "Destination unavailable"
			queue_redraw()
		return
	if page==4 and not slot:
		slot = id
		cursor = 0
		message = ""
		_list()
		return
	var before := p.duplicate(true)
	var stock := bag.duplicate()
	var quick: String = town.outfit[4] if town else ""
	message = ""
	var consume := false
	match page:
		0:
			p.potion_charges = p.max_potion_charges
			if place not in p.shrines_discovered:
				p.shrines_discovered.append(place)
			p.last_shrine = place
		1,2:
			if not P.spend(p,id,book.known):
				message = "No points available or rank capped"
		4: message = P.equip(p,bag,slot,id)
		5:
			if town and p.cargo.has(id):
				message = Goods.exchange(bag,{},{id:1})
				if not message:
					Goods.exchange(p.cargo,{id:1},{})
			elif id=="charge":
				if p.potion_charges<=0 or battle.hero.hp>=battle.hero.max_hp():
					message = "Rest to refill or recover after taking damage"
				else:
					p.potion_charges -= 1
					consume = true
			else:
				message = Goods.exchange(bag,{id:1},{})
				consume = message==""
		_: message = P.trade(p,bag,rows,id,page==10)
	if not message:
		if town:
			town.coins = p.coins
			if quick and not bag.has(quick):
				town.outfit[4] = ""
		# Away from a shrine, changes are part of the current unsaved sortie.
		if place and not commit.call(page==0):
			p.assign(before)
			if town:
				town.coins = p.coins
				town.outfit[4] = quick
				bag.assign(stock)
			else:
				bag = p.cargo
			message = "Save failed. Changes rolled back."
		else:
			message = "Saved" if place else "Applied   /   Save at a shrine"
			if battle:
				battle.flow.refresh(page==0)
				if consume:
					_drink(id)
			if page==4:
				slot = ""
	if not town:
		bag = p.cargo
	_list()


func _drink(id: String) -> void:
	var h := battle.hero
	match id:
		"mana_tonic","mana_elixir":
			book.mp = minf(book.max_mp,book.mp+Goods.effect(id))
			if id=="mana_elixir":
				battle.flow.spirit_time = 20
		"stamina_brew":
			h.stamina = minf(h.stats.max_stamina,h.stamina+60)
			h.wind_time = 20
		_:
			h.hp = mini(h.max_hp(),h.hp+roundi((40 if id=="charge" else Goods.effect(id))*h.stats.potion))
	battle.cues.play("mend")


func _name(id: String) -> String:
	match page:
		1: return "%s    %d"%[id.capitalize(),p.stats[id]]
		2: return "%s    %d/5"%[SkillBook.title(id) if id!="predator" else "Predator",p.skill_ranks.get(id,1)]
		4:
			if not slot:
				return id.capitalize()+"   /   "+Goods.label(p.equipped[id])
			return Goods.label(id) if id else "Unequip"
		5: return "Hipokute charge" if id=="charge" else ("Collect " if town and id in p.cargo else "")+Goods.label(id)
		0,3: return id.capitalize()
		11: return AnimePortraits.info(id)[0]
	return "%s    %d S"%[Goods.label(id),Goods.price(id,page==10)]


func _line(x: int, y: int, value: String, ink := INK, size := 10, width := 205) -> void:
	draw_string(ThemeDB.fallback_font,Vector2(x,y),value,HORIZONTAL_ALIGNMENT_LEFT,width,size,ink)


func _preview(id: String) -> void:
	if page==11:
		var entry := AnimePortraits.info(id)
		speaker = entry[0]
		portrait = AnimePortraits.resolve(id)
		_line(252,126,entry[1],GOLD,10,196)
		draw_multiline_string(ThemeDB.fallback_font,Vector2(252,146),entry[2],HORIZONTAL_ALIGNMENT_LEFT,196,9,4,INK)
		var essences: Array = p.get("absorbed_traits",[])
		_line(252,202,"Essences   %s"%[", ".join(essences) if essences else "None yet"],AQUA,8,196)
		return
	var target := slot
	if id and id in Goods.ITEMS:
		for k: String in P.SLOTS:
			if P.fits(k,id):
				target = k
		_line(252,116,"In bag  %d    /    %s"%[bag.get(id,0),Goods.TYPES[Goods.ITEMS[id][2]]],GOLD)
	if page==11:
		var entry := AnimePortraits.info(id)
		speaker = entry[0]
		portrait = AnimePortraits.resolve(id)
		_line(252,126,entry[1],GOLD,10,196)
		draw_multiline_string(ThemeDB.fallback_font,Vector2(252,146),entry[2],HORIZONTAL_ALIGNMENT_LEFT,196,9,4,INK)
		var essences: Array = p.get("absorbed_traits",[])
		_line(252,202,"Essences   %s"%[", ".join(essences) if essences else "None yet"],AQUA,8,196)
		return
	if page==4 and not slot:
		target = id
		id = p.equipped[id]
	if page==11:
		var entry := AnimePortraits.info(id)
		speaker = entry[0]
		portrait = AnimePortraits.resolve(id)
		_line(252,126,entry[1],GOLD,10,196)
		draw_multiline_string(ThemeDB.fallback_font,Vector2(252,146),entry[2],HORIZONTAL_ALIGNMENT_LEFT,196,9,4,INK)
		var essences: Array = p.get("absorbed_traits",[])
		_line(252,202,"Essences   %s"%[", ".join(essences) if essences else "None yet"],AQUA,8,196)
		return
	if page==4 and not slot:
		var live := P.compute_stats(p,book.form)
		_line(252,136,"HP %d    MP %d    Stamina %d"%[live.max_hp,live.max_mp,live.max_stamina],AQUA)
		_line(252,153,"Melee %.1f    Armor %d    Spell %.1f"%[live.melee,live.armor,live.magic])
		_line(252,170,"Block %d%%    Parry %.2f s"%[live.block*100,live.parry])
		_line(252,187,"Mana boost %d%%    Absorb %.2fx"%[roundi(100*(live.mana_boost-1)),live.absorb])
		return
	if not target and page!=1:
		var tips := {"mana_tonic":"+45 MP","mana_elixir":"+85 MP   /   Regen +15% for 20 s",
			"stamina_brew":"+60 stamina   /   Regen +20% for 20 s","predator":"Rank up absorption on defeat"}
		var tip: String = tips.get(id,"")
		if page==0:
			tip = "Refill pools and charges"
			_line(252,160,"Ordinary foes return.",GOLD)
			_line(252,182,"Slime   /   Resist and absorb" if book.form=="slime" else "Human   /   Parry and crit",AQUA)
		if page==2 and id!="predator":
			tip = "+15% skill power per rank"
		if page==3:
			tip = "Travel to a lit shrine"
		if id in Goods.ITEMS and Goods.ITEMS[id][2]==1:
			tip = "+%d HP"%Goods.effect(id)
		_line(252,138,tip,AQUA)
		return
	var trial := p.duplicate(true)
	if target:
		_line(252,128,"Worn   /   "+Goods.label(p.equipped[target]))
		trial.equipped[target] = id
	else:
		trial.stats[id] += 1
	var old := P.compute_stats(p,book.form)
	var next := P.compute_stats(trial,book.form)
	var y := 144
	for key: String in old:
		if y>216:
			break
		if old[key] is bool or old[key]==next[key]:
			continue
		var diff: float = next[key]-old[key]
		var good := diff<0 if key in ["mp_cost","block_cost"] else diff>0
		_line(252,y,"%s  %.2f  %+.2f"%[key.capitalize(),old[key],diff],AQUA if good else RED,9)
		y += 12
	if y==144:
		_line(252,y,"No stat change",AQUA)


func _draw() -> void:
	draw_rect(Rect2(0,0,480,270),Color("03050ad4"))
	draw_rect(Rect2(12,10,456,250),OBSIDIAN)
	draw_rect(Rect2(12,10,456,250),VIOLET,false,1.2)
	draw_rect(Rect2(12,10,3,250),VIOLET)
	draw_rect(Rect2(241,49,1,167),BORDER)
	_line(25,31,"‹  "+PAGES[page]+"  ›",GOLD,13)
	_line(240,30,"Lv %d   XP %d/%d    %d S"%[p.level,p.xp,P.xp_to_next(p.level),p.coins],AQUA,11)
	draw_line(Vector2(23,40),Vector2(456,40),BORDER)
	var top := clampi(cursor-3,0,maxi(0,rows.size()-8))
	for i in range(top,mini(top+8,rows.size())):
		var y := 63+(i-top)*20
		if i==cursor:
			draw_rect(Rect2(21,y-14,211,19),Color("1f2438"))
			draw_rect(Rect2(21,y-14,2,19),VIOLET)
		_line(27,y,_name(rows[i]),GOLD if i==cursor else INK)
	if page==11 and rows:
		var cid: String = rows[cursor]
		var entry := AnimePortraits.info(cid)
		speaker = entry[0]
		portrait = AnimePortraits.resolve(cid)
	if portrait:
		_line(316,54,speaker,GOLD,10,134)
		draw_rect(Rect2(250,44,60,60),CARD)
		draw_rect(Rect2(250,44,60,60),VIOLET,false,1.2)
		portrait_rect.texture = portrait
		portrait_rect.show()
	else:
		portrait_rect.hide()
	_line(316,69,"Attributes   %d"%p.stat_points,AQUA)
	_line(316,83,"Skill points   %d"%p.skill_points,AQUA)
	_line(316,97,"Potions   %d/%d"%[p.potion_charges,p.max_potion_charges])
	if rows:
		_preview(rows[cursor])
	else:
		_line(27,67,"No linked shrine" if page==3 else "No items here")
	_line(26,229,message if message else place.capitalize()+"   /   "+book.form.capitalize(),GOLD,10,424)
	_line(26,249,"Left / right   Pages       Up / down   Select       Enter / A   Confirm       Esc / B   Back",Color("b4a7d6"),8,430)
