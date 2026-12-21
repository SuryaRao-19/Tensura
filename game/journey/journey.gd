extends "res://party/party_run.gd"
## A stop is one recoverable unit. No story flags change until its last speech ends.
const CONTACTS := ["tracks","gate","camp","names","request","march","terms"]
const FOLLOW_UPS := {"pack":"appeal","forge":"trial","farewell":"camp","home":"names",
	"rescue":"request","terms":"hunger","feast":"terms"}
const ROLL := [
	["Tempest Origins","Created by Surya Rao    /    LucidForge Studios"],
	["Credits","Godot Engine and original field art. Character studies adapted from the supplied reference kit."],
	["Private fan prototype","Unofficial. Original series rights remain with their respective owners. See Credits on the title screen."],
	["After the feast","Revisit the roads from the square. Story rewards are permanent. The next adventure can wait."]]
const Landmarks := preload("res://quests/landmarks.gd")
var shrine := RestShrine.new()
var conditions := ""
var board := preload("res://quests/board.gd").new()
var c: Chronicle
var host
var dialogue := StoryPanel.new()
var signs := Node2D.new()
var tasks := []
var done := 0
var chief := ""
var active_rare := ""
var remains := Vector2.ZERO
var answer := 0
var page := 0
var destinations := []
var embedded := false


func _start_room() -> void:
	var canvas := CanvasLayer.new()
	canvas.layer = 8
	add_child(canvas)
	for overlay: Control in [panel,dialogue]:
		canvas.add_child(overlay)
		overlay.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
		overlay.hide()
	shrine.install(canvas)
	panel.closed.connect(_resume)
	dialogue.finished.connect(_answer)
	c = Chronicle.restore(JSON.parse_string(JSON.stringify(GameState.state)),SaveService.active_slot)
	if not c or c.place()=="goblin_village":
		add_child(player)
		add_child(signs)
		player.hide()
		hud.hide()
		camera.enabled = false
		if not c:
			dialogue.tell("title","Campaign",[["Jura","Continue a story slot after leaving the cave."]])
			return
	book = c.book
	party = c.party
	anchor = c.place()
	anchor_name = c.visit.capitalize() if c.visit else Road.STOPS[c.stop][2]
	if anchor=="goblin_village":
		host = preload("res://world/maps/goblin_village.tscn").instantiate()
		host.save = c
		host.request_key = bindings.label("requests")
		if "pack" in c.history:
			host.roads_key = bindings.label("roads")
		host.player.party = party
		host.player.costume = PartyArt.new()
		host.player.human = c.form=="human"
		add_child(host)
		CampaignStage.mount(host,host.player,host.actors,host.POSTS.Checkpoint,"square")
		host.player.collider.shape.radius = 10 if host.player.human else 6
		host.set_process_input(false)
		host.camera.make_current()
	else:
		player.party = party
		player.costume = PartyArt.new()
		_enter(anchor,true)
		battle.flow = CombatFlow.new(battle,c.rpg,c.current)
		CampaignStage.mount(room,player,room.actors,room.points.E,room.theme)
		player.collider.shape.radius = 10 if player.human else 6
		room.add_child(signs)
		signs.draw.connect(_markers)
		hud.campaign_slot = c.slot
		hud.region = Road.title(c.stop).to_upper() if not c.visit else "FREE ROAM"
		if c.stop=="hunger":
			hud.region = "THE FINAL MARCH"
		if c.visit:
			hud.region = "EXCURSION" if c.stop!="freedom" else "FREE ROAM"
		else:
			tasks = Road.TASKS.get(c.stop,[])
			_populate()
		_focus()
	AudioService.play_theme(AudioService.theme_for_map(anchor, battle != null and battle.boss != null, battle != null and not _clear()))
	if c.stop!="freedom" and not c.visit:
		var lines: Array = Voices.OPEN[c.stop].duplicate()
		if FOLLOW_UPS.has(c.stop):
			var prior: String = FOLLOW_UPS[c.stop]
			var echo: Array = Voices.CALLBACKS[c.stop]
			lines.push_front([echo[0],echo[1+c.history[prior]]])
		_tell("open",Voices.pages(lines,book.form=="human"))


func _populate() -> void:
	var roles: Array = Road.STOPS[c.stop][5]
	cleared = roles.is_empty()
	var center := Vector2(room.size.x/2,room.points.E.y)
	for i in roles.size():
		var role: String = roles[i]
		if role in Adversary.CHIEFS:
			if c.rpg.chief==c.stop:
				done = tasks.size()
				if c.stop in ["flames","hunger"]:
					remains = center
			else:
				chief = role
		elif role!="sister":
			var spot := center+Vector2((i-1)*94,48 if i%2 else -32)
			if role in ["beetle","spider"]:
				battle.spawn(role,spot)
			else:
				Adversary.new(role,spot,battle,dialogue.catalog)
	_next_wave()


func _clear() -> bool:
	return battle.foes.all(func(f: CaveEnemy): return f.hp==0)


func _next_wave() -> void:
	if battle.boss and battle.boss.hp==0:
		c.rpg.chief = c.stop
		if c.stop in ["flames","hunger"]:
			remains = battle.boss.position
		battle.boss = null
		signs.queue_redraw()
	if not cleared and _clear():
		cleared = true
		if active_rare!="":
			var won_id := active_rare
			active_rare = ""
			battle.locked = null
			battle.hazards.clear()
			for old_foe: CaveEnemy in battle.foes:
				old_foe.queue_free()
			battle.foes.clear()
			var reward_item: String = RareFoes.DEFS[won_id][4]
			var err := c.claim_rare(won_id)
			var note_text: String
			if err=="":
				note_text = Goods.label(reward_item)+"   /   Noncanon reward saved"
			elif err=="Already claimed":
				note_text = "Rematch won   /   Reward already claimed"
			else:
				note_text = err+"   /   Clear space and rematch"
			_tell("note",[[RareFoes.DEFS[won_id][1],note_text]])
		signs.queue_redraw()
	if chief=="" or done<tasks.size() or not _clear():
		return
	var at := Vector2(room.size.x/2,room.points.E.y)
	if absf(at.x-player.position.x)<126:
		at.x += 150 if player.position.x<at.x else -150
	if chief=="duelist":
		Adversary.new("sister",at+Vector2(18,56),battle,dialogue.catalog)
	cleared = false
	Adversary.new(chief,at,battle,dialogue.catalog)
	_message(Adversary.PROFILES[chief][2])
	chief = ""


func _resume(venue: String) -> void:
	super._resume(venue)
	signs.queue_redraw()


func _reward() -> bool:
	return false


func _persist() -> void:
	if battle.hero.hp>0 and battle.foes.is_empty():
		if not c.checkpoint():
			_message("Save failed   /   Last checkpoint retained")


func _transfer(_target: String,_recall := false) -> void:
	changing = true
	if not embedded:
		SceneRouter.go(&"journey")


func _tell(key: String,lines: Array,options := []) -> void:
	if host:
		host.set_physics_process(false)
		host.hud.hide()
	else:
		battle.hero.pending = null
		battle.hero.held = false
		camera.offset = Vector2.ZERO
		hud.hide()
	dialogue.tell(key,anchor_name,lines,options)


func _answer(key: String,choice: int) -> void:
	if host:
		host.set_physics_process(true)
		host.hud.show()
	elif battle:
		hud.show()
	if board.handle(self,key,choice):
		return
	match key:
		"title": SceneRouter.go(&"title")
		"build":
			if choice==1:
				host.ledger.open(0)
				return
			while c.current.need_build():
				var problem := c.run("build",c.current.next_site())
				if problem!="":
					_tell("open",[["Rigurd",problem]])
					return
			host._refresh()
			_close()
		"close":
			answer = choice
			if Road.CHOICES.has(c.stop):
				_tell("response",[["Jura",Voices.ANSWERS[Road.CHAPTERS.find(c.chapter())][choice]]])
			else:
				_recap()
		"response": _recap()
		"recap":
			if c.stop=="feast":
				_tell("credits",ROLL)
			else:
				_depart()
		"credits": _depart()
		"merchant":
			if choice<3:
				var item: String = Landmarks.STALLS[anchor][2][choice]
				var problem := c.buy_local(item)
				_tell("note",[["Trade",problem if problem else Goods.label(item)+"   /   Added to the bag"]])
		"grove":
			if choice==0 and c.grove_path():
				c.grove = true
				c.visit = "secret_grove"
				_save_and_go()
		"return":
			if choice==0:
				active_rare = ""
				c.visit = "jura_path" if anchor=="secret_grove" else ""
				_save_and_go()
		"sanctuary":
			if choice==2 and c.stop=="freedom" and c.visit=="developer_room":
				if c.checkpoint():
					ScreenTransition.transition_to(&"endgame",0)
				else:
					_message("Could not save before the challenge")
			elif choice==0:
				c.visit = ""
				_save_and_go()
		"rare":
			if choice==0:
				var rare_id := RareFoes.for_map(anchor)
				if rare_id!="":
					cleared = false
					active_rare = rare_id
					battle.locked = null
					battle.hazards.clear()
					for old_foe: CaveEnemy in battle.foes:
						old_foe.queue_free()
					battle.foes.clear()
					RareFoes.spawn(rare_id,battle,player.position,room,dialogue.catalog)
					_message(RareFoes.DEFS[rare_id][1]+"   /   East exit stays open")
					signs.queue_redraw()
		"travel":
			if choice<destinations.size():
				c.visit = destinations[choice]
				if c.visit=="goblin_village":
					c.visit = ""
				_save_and_go()
			elif choice==destinations.size():
				page = (page+1)%ceili(c.routes().size()/3.0)
				_travel()
		"task":
			done += 1
			_next_wave()
			signs.queue_redraw()
			_focus()
		"open":
			if host:
				host._follow()


func _close() -> void:
	if anchor=="secret_grove":
		_tell("return",[["Cedar hollow","The stream leads back to Jura Path."]],["Return to Jura","Stay"])
	elif anchor=="developer_room":
		var record := EndgameBook.read_record()
		if not record:
			record = EndgameBook.new()
		record.sanctuary_visited = true
		record.evaluate(c)
		record.save_record()
		var stats := EndgameBook.completion(c,record)
		var ach_lines := []
		for id: String in EndgameBook.ACHIEVEMENTS:
			ach_lines.append(record.achievement_label(id))
		_tell("sanctuary",[
			["Developer Sanctuary (Noncanon)","Created by Surya Rao   /   LucidForge Studios\nUnofficial fan project. Original series by Fuse."],
			["Completion   /   %d%%"%stats.percent,"Story %d/22  •  Memories %d/21  •  Requests %d/20\nLandmarks %d/17  •  Rare %d/3  •  Ach %d/10"%[
				stats.stops,stats.memories,stats.requests,stats.landmarks,stats.rares,stats.achievements]],
			["Achievements", "\n".join(ach_lines.slice(0,5))],
			["More achievements", "\n".join(ach_lines.slice(5,10)) + "\n" + EndgameBook.NG_PLUS_NOTE]
		],["Return to Tempest","Stay here","Boss rush   /   Exhibition"])
	elif c.stop=="freedom":
		_travel()
	elif c.visit:
		_tell("return",[["Village road","Return to the square? Unfinished requests stay in your journal."]],["Return","Stay"])
	elif not c.can_depart():
		_tell("build",[["Rigurd","The council has pledged supplies. Shall we finish the remaining sites together?"]],
			["Commission the work","Choose projects in the ledger"])
	else:
		_tell("close",Voices.pages(Voices.CLOSE[c.stop],book.form=="human"),Road.CHOICES.get(c.stop,[]))


func _recap() -> void:
	if c.stop not in Road.ENDS:
		_depart()
		return
	var index := Road.ENDS.find(c.stop)
	var personal: String = Voices.ANSWERS[index][c.history.get(Road.DECISIONS[index],answer)]
	var notes := ["Two peoples now share one village. Ranga and Gobta can join you.",
		"The craftsmen have settled in. Visit the smithy to make equipment.",
		"Shizu's wish travels with you. Human form and Sword Slash are now available.",
		"The six survivors have names. Invite your new allies from the party menu.",
		"The crossing is safe. The general fell, but the hunger still spreads.",
		"The army has stopped. The people who marched against us need a home.",
		"The Jura Tempest Federation is born. The square is full of light."]
	_tell("recap",[[Road.title(c.stop),notes[index]],["Memory   /   +2 skill points",personal]])


func _depart() -> void:
	if battle and cleared and not battle.foes.is_empty():
		party.credit(anchor,"clear")
	if c.advance(answer):
		_save_and_go()
	else:
		_tell("open",[["Jura","Finish the village projects first."]])


func _save_and_go() -> void:
	if c.checkpoint():
		_transfer(c.place())
	else:
		_tell("title",[["Save failed","The last valid checkpoint is unchanged. Return to the title and check storage."]])


func _travel() -> void:
	var maps := c.routes()
	destinations = maps.slice(page*3,page*3+3)
	var options := destinations.map(func(id: String): return id.capitalize())
	options.append_array(["Next page","Stay here"])
	var hint := "Choose a destination. East markers reopen this list." if c.stop=="freedom" else "Choose a known road. Go east to return to the square."
	_tell("travel",[["Roads of Tempest",hint]],options)


func _physics_process(delta: float) -> void:
	if changing or shrine.visible or dialogue.visible or not c or panel.visible or sage.visible or hud.selection>=0:
		return
	if host:
		if not host.ledger.visible:
			c.elapsed += delta
		return
	if battle.hero.hp<=0:
		return
	c.elapsed += delta
	super._physics_process(delta)
	_next_wave()
	_focus()


func _diary() -> void:
	var entries := [[Road.title(c.stop),hud.objective+"   /   "+c.journal]]
	for i in range(Road.CHAPTERS.find(c.chapter()),-1,-1):
		var id: String = Road.DECISIONS[i]
		if id in c.history:
			var choice: int = c.history[id]
			entries.append([Road.TITLES[i],Road.CHOICES[id][choice]+". "+Voices.ANSWERS[i][choice]])
		for n in 3:
			if not c.memories.has(Road.CHAPTERS[i].left(2)+str(n)):
				continue
			var group: Array = Voices.ASIDES[i]
			if n==2:
				entries.append([Road.TITLES[i],group[n]])
			else:
				entries.append_array(Voices.pages([group[n]],player.human))
	for map: String in c.discoveries:
		var site: Array = Landmarks.SITES[map]
		entries.append([site[0],site[1]])
	for rare_id: String in c.rares:
		var spec: Array = RareFoes.DEFS[rare_id]
		entries.append([spec[1]+" (noncanon)",spec[6]])
	_tell("diary",entries)


func _input(event: InputEvent) -> void:
	if changing:
		return
	if shrine.visible:
		get_viewport().set_input_as_handled()
		shrine.handle(event)
		return
	if dialogue.visible:
		get_viewport().set_input_as_handled()
		dialogue.handle(event)
		return
	if c and bindings.read(event)=="gear" and not panel.visible and not sage.visible and hud.selection<0:
		if (host and not host.ledger.visible) or (battle and battle.hero.hp>0):
			get_viewport().set_input_as_handled()
			_open_shrine()
		return
	if host:
		if not host.ledger.visible and bindings.read(event)=="roads" and "pack" in c.history:
			_travel()
		elif not host.ledger.visible and bindings.read(event)=="requests":
			board.open(self)
		elif not host.ledger.visible and event.is_action_pressed("interact") and host.at_square():
			_close()
		else:
			host._input(event)
		return
	if not c:
		return
	if event.is_action_released("heavy"):
		battle.hero.held = false
	if battle.hero.hp>0 and not panel.visible and not sage.visible and hud.selection<0:
		match bindings.read(event):
			"requests":
				if battle.foes.is_empty():
					board.open(self)
				else:
					_message("Open requests in a peaceful area")
				return
			"diary":
				_diary()
				return
			"absorb":
				if remains!=Vector2.ZERO and _clear() and player.position.distance_to(remains)<50:
					_close()
				else:
					_message("Predator   /   Approach a subdued spirit or the Orc Disaster")
				return
			"medicine":
				var item: String = c.current.outfit[4]
				if item=="" or battle.hero.hp>=battle.hero.max_hp():
					_message("Choose a quick item in the village bag" if item=="" else "Already at full health")
				elif Goods.exchange(c.current.bag,{item:1},{},Goods.SLOTS)=="":
					battle.hero.hp = mini(battle.hero.max_hp(),battle.hero.hp+roundi(Goods.effect(item)*battle.hero.stats.potion))
					if not c.current.bag.has(item):
						c.current.outfit[4] = ""
					battle.cues.play("mend")
					_message("Recovered   /   %d HP"%battle.hero.hp)
				return
	var editing := sage.visible
	super._input(event)
	if editing and not sage.visible:
		_persist()


func _near_contact() -> int:
	if c.stop in CONTACTS:
		for i in 3:
			if player.position.distance_to(room.aside_point(i))<32:
				return i
	return -1


func _shop_here() -> bool:
	return anchor in Landmarks.STALLS and c.discoveries.has(anchor)


func _at_landmark() -> bool:
	return c.visit!="" and anchor in Landmarks.SITES and player.position.distance_to(Landmarks.point(room))<23


func _at_rare() -> bool:
	var id := RareFoes.for_map(anchor)
	return c.visit!="" and id!="" and active_rare=="" and battle.foes.all(func(f: CaveEnemy): return f.hp==0) and player.position.distance_to(RareFoes.point(room))<24


func _at_grove() -> bool:
	return c.grove_path() and player.position.distance_to(Vector2(0,room.points.E.y)+Trail.GROVE_TURN)<28


func _conditions() -> void:
	if not c.visit:
		return
	var watch := Landmarks.watch(c.elapsed)
	var weather := Landmarks.weather(room.theme,c.elapsed)
	var state: String = Landmarks.WATCHES[watch]+"    /    "+weather
	if state!=conditions:
		conditions = state
		hud.region = state.to_upper()
		room.modulate = Landmarks.LIGHT[watch] if weather!="Sheltered" else Color.WHITE
		effects.weather = weather
		effects.queue_redraw()
		signs.queue_redraw()


func _focus() -> void:
	_conditions()
	var destination: Vector2 = room.points[">"]
	var goal: String = "Go east   /   "+anchor_name if not c.visit else "Travel east   /   Choose destination"
	if c.visit and c.stop!="freedom":
		goal = "Go east   /   Return to the square"
	if anchor=="secret_grove":
		goal = "Slime form    /    Follow the mint steps north. East to return"
	if done<tasks.size():
		destination = room.task_point(done,tasks.size())
		goal = "%s    %d / %d"%[tasks[done],done+1,tasks.size()]
	elif not _clear():
		var nearest := INF
		for f in battle.foes:
			var dist := player.position.distance_to(f.position)
			if f.hp>0 and dist<nearest:
				destination = f.position
				nearest = dist
		goal = "Defend the road" if not battle.boss else Adversary.PROFILES[battle.boss.role][0]+"    /    Study with Great Sage"
	elif remains!=Vector2.ZERO:
		destination = remains
		goal = ("Down" if hud.controller else bindings.label("absorb"))+"    Predator    /    Take in the remaining power"
	hud.focus_marker = destination
	hud.objective = Road.STOPS[c.stop][3] if not c.visit else "Roads of Tempest"
	hud.journal = c.journal
	sage.chapter_hint = goal
	if message_time>0:
		return
	var request: String = board.nearby(self) if battle.foes.is_empty() else ""
	var contact := _near_contact()
	var button := "A    " if hud.controller else "Enter    "
	if _at_landmark():
		goal = button+(Landmarks.merchant(anchor,c.elapsed) if _shop_here() else Landmarks.SITES[anchor][0])
	elif _at_grove():
		goal = button+"Explore the cedar hollow"
	elif _at_rare():
		goal = button+RareFoes.DEFS[RareFoes.for_map(anchor)][1]
	elif active_rare!="" and not _clear():
		goal = RareFoes.DEFS[active_rare][1]+"   /   East exit escapes"
	elif request:
		goal = button+Registry.lookup("quests",request).field("title")
	elif contact>=0:
		goal = button+("Examine" if contact==2 else "Talk")
	elif player.position.distance_to(destination)<36 and (done<tasks.size() or (_clear() and remains==Vector2.ZERO)):
		goal = button+(tasks[done] if done<tasks.size() else "Continue")
	if player.position.distance_to(room.points.E)<35:
		goal = ("R3" if hud.controller else bindings.label("gear"))+"    Rest shrine    /    "+goal
	hud.hint = goal


func _open_shrine() -> void:
	var near: bool = host.at_square() if host else player.position.distance_to(room.points.E)<35
	if battle and (battle.partner.danger() or active_rare!="" or battle.boss):
		near = false
	var destinations := []
	for id: String in c.routes():
		if c.can_visit(id) or (id=="goblin_village" and c.visit!=""):
			destinations.append(id)
	shrine.open(c.rpg,book,battle,c.current,anchor if near else "",destinations,_shrine_save,_shrine_go,host)


func _shrine_save(resting: bool) -> bool:
	if not c.checkpoint():
		return false
	if resting and battle:
		battle.rest()
		cleared = _clear()
	if host:
		host._refresh()
	return true


func _shrine_go(id: String) -> bool:
	if id not in c.rpg.shrines_discovered or not (c.can_visit(id) or (id=="goblin_village" and c.visit!="")):
		return false
	var prior := c.visit
	var last: String = c.rpg.last_shrine
	c.visit = "" if id=="goblin_village" else id
	c.rpg.last_shrine = id
	if not c.checkpoint():
		c.visit = prior
		c.rpg.last_shrine = last
		return false
	_transfer(c.place())
	return true


func interact() -> void:
	var escaping := active_rare!="" and c.visit!="" and player.position.distance_to(room.points[">"])<36
	if battle.partner.danger() and not escaping:
		_message("Reach safety first")
		return
	if escaping:
		_close()
		return
	if _at_landmark():
		if _shop_here():
			Landmarks.shop(self)
			return
		var site: Array = Landmarks.SITES[anchor]
		var problem := c.discover()
		var result := problem if problem else "Diary updated    /    "+Goods.label(site[2])
		if _shop_here():
			result += ". Inspect the box again to trade."
		_tell("note",[[site[0],site[1]],["Field notes",result]])
		signs.queue_redraw()
		return
	if _at_grove():
		_tell("grove",[["Jura","A thread of cool air escapes between two roots. Someone has tied a reed to the branch above."]],["Enter the hollow","Stay on the road"])
		return
	if _at_rare():
		var rare_id := RareFoes.for_map(anchor)
		var spec: Array = RareFoes.DEFS[rare_id]
		var peak: bool = Landmarks.watch(c.elapsed)==spec[3]
		var status := "Active this watch" if peak else "Off-watch — tracks still warm"
		var reward_note := "Reward claimed" if c.rares.has(rare_id) else "One-time "+Goods.label(spec[4])
		_tell("rare",[[spec[1]+"   /   Noncanon",status+"   /   "+reward_note+". Escape east anytime. No story flags change."]],
			["Rematch" if c.rares.has(rare_id) else "Challenge","Leave it"])
		return
	if battle.foes.is_empty():
		var request: String = board.nearby(self)
		if request:
			board.investigate(self,request)
			return
	var contact := _near_contact()
	if contact>=0:
		c.memories[c.chapter().left(2)+str(contact)] = 1
		c.form = book.form
		c.sync()
		signs.queue_redraw()
		var aside: Array = Voices.ASIDES[Road.CHAPTERS.find(c.chapter())]
		var line: Array = [-2,aside[2]] if contact==2 else aside[contact]
		var conversation := [line]
		if c.chapter() in ["c5","c6","c7","epilogue"] and contact==0:
			conversation.append([line[0],"You wear that face like a promise." if player.human else "I still can't read your expression when you're round."])
		_tell("memory",Voices.pages(conversation,player.human))
		return
	if done<tasks.size() and player.position.distance_to(room.task_point(done,tasks.size()))<36:
		var face := _speaker()
		_tell("task",Voices.pages([[face,Road.CLUES[c.stop][done]]],player.human))
	elif _clear() and done==tasks.size() and remains==Vector2.ZERO and player.position.distance_to(room.points[">"])<36:
		_close()
	else:
		_message("Follow the green marker on the map")


func _speaker() -> int:
	return Road.SPEAKERS[c.stop][done] if c.stop in Road.SPEAKERS else -2


func _marker(at: Vector2,face: int,color: Color) -> void:
	if face>=0:
		var art := dialogue.catalog
		var src := art.view(art.data.studies[face],0)
		var dest := Rect2(at-Vector2(src.size.x/2,src.size.y),Vector2(src.size))
		signs.draw_set_transform(at+Vector2(2,0),0,Vector2(1,0.38))
		signs.draw_circle(Vector2.ZERO,12,Color("18323280"))
		signs.draw_set_transform(Vector2.ZERO)
		signs.draw_texture_rect_region(art.TURNS,dest,src)
		signs.draw_texture_rect_region(art.GEAR,dest,src)
		at.y -= src.size.y
	else:
		signs.draw_arc(at,11,0,TAU,12,color,2)
		at.y -= 12
	var center := at-Vector2(0,9)
	signs.draw_rect(Rect2(center-Vector2(7,5),Vector2(14,10)),Color("171b32"))
	signs.draw_rect(Rect2(center-Vector2(6,4),Vector2(12,8)),color)
	signs.draw_line(center+Vector2(0,3),center+Vector2(0,7),color,3)
	for x in [-3,0,3]:
		signs.draw_circle(center+Vector2(x,0),1,Color("171b32"))


func _prop(at: Vector2,kind: String) -> void:
	var ink := Color("291d34")
	var brass := Color("ffbe66")
	signs.draw_rect(Rect2(at+Vector2(-10,-3),Vector2(21,5)),Color("23203872"))
	match kind:
		"camp","farewell":
			for i in [-1,1]:
				signs.draw_line(at+Vector2(-10,3*i),at+Vector2(10,-3*i),ink,5)
				signs.draw_line(at+Vector2(-10,3*i),at+Vector2(10,-3*i),Color("a75c46"),2)
			for i in 13:
				var w := 7-i/2
				signs.draw_rect(Rect2(at+Vector2(-w+i%3,-4-i),Vector2(2*w,2)),Color("fb6339"))
				if i<9:
					signs.draw_rect(Rect2(at+Vector2(-w/2,-3-i),Vector2(w,2)),brass)
		"march","rescue","pack":
			signs.draw_rect(Rect2(at+Vector2(-2,-31),Vector2(4,32)),ink)
			signs.draw_rect(Rect2(at+Vector2(-1,-29),Vector2(1,29)),brass)
			for i in 16:
				var pos := at+Vector2(i+1,roundi(sin(i*0.4)*2)-28)
				signs.draw_rect(Rect2(pos,Vector2(1,12)),Color("b13448"))
				signs.draw_rect(Rect2(pos+Vector2.DOWN*9,Vector2(1,1)),brass)
		"tracks":
			for x in [-1,1]:
				var paw := at+Vector2(x*5,x*3)
				signs.draw_circle(paw,3,ink)
				for i in [-1,0,1]:
					signs.draw_circle(paw+Vector2(4-abs(i),i*3),1.25,ink)
		_:
			signs.draw_rect(Rect2(at+Vector2(-7,-9),Vector2(15,11)),ink)
			signs.draw_rect(Rect2(at+Vector2(-6,-8),Vector2(13,9)),Color("975438"))
			signs.draw_rect(Rect2(at+Vector2(-6,-6),Vector2(13,2)),brass)
			signs.draw_rect(Rect2(at+Vector2(-1,-6),Vector2(3,4)),ink)


func _markers() -> void:
	hud.request_marks.clear()
	if c.visit and anchor in Landmarks.SITES:
		var site := Landmarks.point(room)
		_prop(site,"chest")
		if _shop_here():
			_marker(site,-1,Color("ffcb72"))
		elif not c.discoveries.has(anchor):
			_marker(site,-1,Color("8af8d1"))
	if c.grove_path():
		var turn := Vector2(0,room.points.E.y)+Trail.GROVE_TURN
		_marker(turn,-1,Color("ffe37e"))
	if c.visit!="" and RareFoes.for_map(anchor)!="" and active_rare=="":
		var rare_id := RareFoes.for_map(anchor)
		var spot := RareFoes.point(room)
		_prop(spot,"tracks")
		_marker(spot,-1,RareFoes.DONE_COLOR if c.rares.has(rare_id) else RareFoes.MARK_COLOR)
	if battle.foes.is_empty():
		for id: String in c.requests.active_at(anchor):
			var point: Vector2 = board.task.point(room,id)
			hud.request_marks.append(point)
			_prop(point,"tracks" if Registry.lookup("quests",id).field("action")=="track" else "request")
			_marker(point,-1,board.INK)
	if c.stop in CONTACTS:
		var group: Array = Voices.ASIDES[Road.CHAPTERS.find(c.chapter())]
		for i in 3:
			var heard := c.memories.has(c.chapter().left(2)+str(i))
			var face: int = group[i][0] if i<2 else -1
			if face in Road.SPEAKERS.get(c.stop,[]) or face==Road.STOPS[c.stop][4] or (party.selected>=0 and face==PartyBook.STUDIES[party.selected]):
				face = -1
			if face<0:
				_prop(room.aside_point(i),"camp" if c.stop=="camp" and i==0 else "memory")
			_marker(room.aside_point(i),face,Color("749397") if heard else Color("7aeaff"))
	if done<tasks.size():
		var at: Vector2 = room.task_point(done,tasks.size())
		if _speaker()<0:
			_prop(at,c.stop)
		elif c.stop in ["camp","farewell"]:
			_prop(at+Vector2(-24,3),c.stop)
		_marker(at,_speaker(),Color("c7ff6b"))
	elif remains!=Vector2.ZERO:
		_marker(remains,-1,Color("ffbd79"))
	elif chief=="" and _clear():
		_marker(room.points[">"],-1 if c.visit else Road.STOPS[c.stop][4],Color("c7ff6b"))
