extends "res://world/exploration.gd"
## The campaign reuses the survey's movement, command transport and 60 Hz combat loop.

const STORY := CaveStory.TITLE
const PATROLS := {
	"cave_entry":[["beetle",Vector2(592,176)]],
	"cave_pool":[["beetle",Vector2(496,112)],["spider",Vector2(624,176)]],
	"cave_depths":[["spider",Vector2(368,112)],["beetle",Vector2(848,336)]]
}
var shrine := RestShrine.new()
var rpg := PlayerProgression.initial()
var fashion := PartyBook.new(true)
var wardrobe := PartyPanel.new()
var flags := {}
var panel := StoryPanel.new()
var duet := EchoDuet.new()
var topics := []
var landmarks: ChapterLandmarks
var elapsed := 0.0
var visited := {}
var save_failed := false


func _start_room() -> void:
	player.party = fashion
	player.costume = PartyArt.new()
	hud.get_parent().add_child(wardrobe)
	wardrobe.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	wardrobe.hide()
	hud.get_parent().add_child(panel)
	panel.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	panel.finished.connect(_answer)
	hud.get_parent().add_child(duet)
	duet.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	duet.answered.connect(_echo_answer)
	shrine.install(hud.get_parent())
	hud.campaign_slot = SaveService.active_slot
	if GameState.state.chapter_id != "c1" or not hud.campaign_slot:
		# Direct scene previews have no permission to touch a player's save.
		flags = {"awake":true}
		hud.campaign_slot = 0
		_enter("cave_entry")
		return
	elapsed = GameState.state.playtime
	_enter(GameState.state.map_id,true)
	if flags.has("exit"):
		_recap()
	elif room.map_id=="cave_entry" and not flags.has("herb"):
		_tell("arrival",CaveStory.ARRIVAL.cave_entry)


func _enter(id: String, recall := false) -> void:
	shrine.close()
	if recall:
		var data := GameState.state
		if data.chapter_id=="c1":
			id = data.map_id
			fashion.look = PartyBook.STYLE.duplicate()
			fashion.look.merge(PartyBook.chapter_style(data.equipment.get("style")),true)
			flags = data.flags.duplicate()
			found = data.quests.echoes.duplicate()
			book = ChapterRecord.restore(data)
			rpg = data.get("rpg",PlayerProgression.initial()).duplicate(true)
	var pit := id=="serpent_pit"
	if not pit:
		anchor = id
		anchor_mark = "+" if recall and flags.has("rest") else "E"
	super._enter(id,recall)
	CampaignStage.mount(room,player,room.actors,room.points.get("+",room.points.E),"cave")
	if pit:
		battle.flow = CombatFlow.new(battle,rpg)
	if not pit:
		anchor_name = room.room_name
		hud.checkpoint = anchor_name
		battle.flow = CombatFlow.new(battle,rpg)
		book.cooldowns.clear()
		hud.discoveries = found.size()
		for patrol: Array in PATROLS.get(id,[]):
			battle.spawn(patrol[0],patrol[1])
		if id=="veldora_chamber":
			# Keep the optional stone on the south bank, clear of the dragon.
			room.points["*"] = Vector2(208,304)
			room.get_node("Triggers/Discovery").position = room.points["*"]
		if id=="cave_depths":
			var keeper := battle.foes[1]
			keeper.miniboss = true
			keeper.maximum *= 3
			keeper.hp = keeper.maximum
			keeper.summoned = book.claimed.has("cave_depths_hatchling_4")
			if flags.has("keeper"):
				keeper.hp = 0
				keeper.mode = CaveEnemy.Mode.DEAD
				keeper.hide()
				keeper.absorbed = true
		# Claimed enemies stay gone. Unclaimed targets can always be retried.
		for foe: CaveEnemy in battle.foes:
			if book.claimed.has(String(foe.uid)):
				foe.absorbed = true
				foe.mode = CaveEnemy.Mode.DEAD
				foe.hp = 0
				foe.hide()
		landmarks = ChapterLandmarks.new()
		landmarks.map = id
		landmarks.flags = flags
		landmarks.catalog = panel.catalog
		room.add_child(landmarks)
		room.move_child(landmarks,room.actors.get_index())
		if not recall and hud.campaign_slot:
			_save(false)
			if not visited.has(id):
				_tell("arrival",CaveStory.ARRIVAL[id])
		visited[id] = true
	_update_goal()


func _save(rest: bool) -> bool:
	if rest:
		flags.rest = true
	else:
		flags.erase("rest")
	var next := ChapterRecord.capture(book,room.map_id,flags,found,int(elapsed),fashion.style_snapshot())
	book.bar()
	next.rpg = rpg.duplicate(true)
	save_failed = SaveService.checkpoint(hud.campaign_slot,next)!=OK
	if save_failed:
		anchor = GameState.state.map_id
		_message("Save failed. Previous checkpoint retained.")
	else:
		anchor = room.map_id
		_message("Saved   /   Slot 0%d    •    %s" % [hud.campaign_slot,room.room_name])
	return not save_failed


func _tell(id: String, pages: Array, options := []) -> void:
	battle.hero.pending = null
	battle.hero.held = false
	camera.offset = Vector2.ZERO
	if room.map_id=="veldora_chamber" and not flags.has("pact"):
		camera.position = Vector2(386,197)
	hud.hide()
	panel.pad = hud.controller
	panel.tell(id,STORY,pages,options)


func _follow(delta: float, snap := false) -> void:
	super._follow(delta,snap)
	if room.map_id=="veldora_chamber" and not flags.has("pact") and player.position.y>200:
		camera.position.y -= minf(player.position.y-200,58)


func _input(event: InputEvent) -> void:
	if changing:
		return
	if shrine.visible:
		get_viewport().set_input_as_handled()
		shrine.handle(event)
		return
	if duet.visible:
		get_viewport().set_input_as_handled()
		duet.handle(event)
		return
	if panel.visible:
		get_viewport().set_input_as_handled()
		panel.handle(event)
		return
	if wardrobe.visible:
		get_viewport().set_input_as_handled()
		wardrobe.handle(event)
		player.queue_redraw()
		return
	if not sage.visible and hud.selection<0 and battle.hero.hp>0 and not battle.won and bindings.read(event)=="gear":
		get_viewport().set_input_as_handled()
		_open_shrine()
		return
	if not sage.visible and hud.selection<0 and battle.hero.hp>0 and not battle.won and bindings.read(event)=="party":
		get_viewport().set_input_as_handled()
		wardrobe.open(battle,bindings,event is InputEventJoypadButton)
		return
	super._input(event)


func _physics_process(delta: float) -> void:
	if changing or shrine.visible or hud.selection>=0 or sage.visible or wardrobe.visible:
		return
	elapsed += delta
	if panel.visible or duet.visible or battle.hero.hp<=0:
		return
	super._physics_process(delta)
	if battle.boss and battle.won:
		_tell("victory",[["Great Sage","The pool grows still. One iridescent scale floats up from the depths. The way back is clear."]])
		return
	if room.map_id=="cave_depths" and battle.foes[1].hp==0 and not flags.has("keeper"):
		_flag("keeper")
		battle.hazards.clear()
		_message("The brood keeper falls. The east passage is open.")
	_update_goal()
	if not battle.boss and message_time<=0 and not battle.skills.prey():
		var prefix := "A    " if hud.controller else "Enter    "
		match landmarks.near(player.position):
			"herb": hud.hint = prefix+"Gather Hipokute"
			"dragon": hud.hint = prefix+"Speak to the Storm Dragon"
			"current","rubble","silk": hud.hint = _skill_hint(landmarks.near(player.position))
			"pit": hud.hint = prefix+"Examine the violet pool"
		if room.nearest(player.position)=="+":
			hud.hint = prefix+"Rest    /    "+("R3" if hud.controller else bindings.label("gear"))+"    Shrine and shops"
		if room.map_id=="veldora_chamber" and room.nearest(player.position)==">":
			hud.hint = prefix+("Leave for the forest" if flags.has("pact") else "Sealed until the pact")


func _flag(id: String) -> void:
	if not flags.has(id):
		flags[id] = true
		EventBus.quest_updated.emit(&"storm_dragon_cave",StringName(id))


const FIELD := {"rubble":["body_slam","Clear the rubble","gold"],"current":["water_blade","Break the current","blue"],
	"silk":["sticky_thread","Secure the loose threads","lilac"]}


func _skill_hint(mark: String) -> String:
	var skill: String = FIELD[mark][0]
	var index := book.bar().find(skill)
	if index==-1:
		return ("Equip " if skill in book.known else "Learn ")+SkillBook.title(skill)+" first"
	var key := ["RT X","RT Y","RT A","RT B","RT RB"][index] as String if hud.controller else bindings.label("slot%d"%index)
	return key+"   "+SkillBook.title(skill)+"    /    "+FIELD[mark][1]


func _cast(slot: int) -> void:
	var skill: String = book.bar()[slot]
	var ready := not book.cooldowns.has(skill)
	super._cast(slot)
	if battle.boss or not ready or not book.cooldowns.has(skill):
		return
	var mark := landmarks.near(player.position)
	if not FIELD.has(mark) or skill!=FIELD[mark][0]:
		return
	if mark!=ChapterRecord.requirement(room.map_id,flags,book.known):
		_message(hud.objective)
		return
	_flag(mark)
	landmarks.queue_redraw()
	battle.cues.play("mend")
	var result := {"rubble":"The rock splits. A current tugs at the fragments.",
		"current":"The current breaks. A voice carries across the pool.",
		"silk":"The strands tighten. The web hums like a harp."}
	_message(result[mark])


func _update_goal() -> void:
	var goal := ""
	var marker := Vector2.ZERO
	var absorb := "Down" if hud.controller else bindings.label("absorb")
	var need := ChapterRecord.requirement(room.map_id,flags,book.known)
	match need:
		"herb":
			goal = "Gather the green herb to the east"
			marker = ChapterLandmarks.HERB
		"beetle","spider":
			goal = "Weaken %s   /   %s  Predator"%[need,absorb]
			marker = battle.foes[0 if need=="beetle" else 1].position
		"rubble","current","silk":
			goal = "%s at the %s ring"%[SkillBook.title(FIELD[need][0]),FIELD[need][2]]
			marker = {"rubble":ChapterLandmarks.RUBBLE,"current":ChapterLandmarks.CURRENT,"silk":ChapterLandmarks.SILK}[need]
		"keeper":
			goal = "Defeat the brood keeper"
			marker = battle.foes[1].position
		"dragon":
			goal = "Speak at the golden seal"
			marker = ChapterLandmarks.SEAL
		"pit": goal = "Dodge across the lunge. Strike as it rests."
		_:
			goal = "East to the forest" if room.map_id=="veldora_chamber" else "Follow the east passage"
			marker = room.points[">"]
	hud.focus_marker = marker
	hud.objective = goal
	sage.chapter_hint = goal
	hud.journal = "Echoes  %d/4     %s" % [found.size(),"Scale found" if flags.has("serpent") else "Violet pool optional"]
	if save_failed:
		hud.objective = "Save failed   /   Retry at an aqua crystal"


func interact() -> void:
	if battle.boss:
		return
	var nearby := landmarks.near(player.position)
	match nearby:
		"herb":
			_flag("herb")
			landmarks.queue_redraw()
			battle.cues.play("mend")
			var tutorial := CaveStory.HERB.duplicate()
			var attack := "Tap X to strike. Hold Y and release to crack a shell. B dodges. Hold LB to guard." if hud.controller else (
				"Tap %s to strike. Hold %s and release to crack a shell. %s dodges. Hold %s to guard." % [
					Settings.key_label("light"),Settings.key_label("heavy"),Settings.key_label("dodge"),Settings.key_label("guard")])
			var tips := "D-pad down uses Predator. Click the left stick to open Great Sage." if hud.controller else (
				"%s uses Predator. %s opens Great Sage." % [bindings.label("absorb"),bindings.label("sage")])
			tutorial.insert(2,["Great Sage",attack])
			tutorial.insert(4,["Great Sage",tips+" The green dot on the map marks your next objective."])
			_tell("herb",tutorial)
			return
		"current","rubble","silk":
			_message(_skill_hint(nearby))
			return
		"pit":
			if flags.has("serpent"):
				_message("The serpent's scale catches the light.")
			elif _danger():
				_message("Clear nearby threats before entering the pool.")
			else:
				_tell("pit",[["Great Sage","A serpent waits below. This fight is optional. Win a scale or return to the pool checkpoint."]],["Stay in the cave","Dive in"])
			return
		"dragon":
			_tell("dragon",CaveStory.GREETING)
			return
	var mark := room.nearest(player.position)
	match mark:
		"+":
			if _danger():
				_message("Move away from enemies before resting.")
				return
			_open_shrine()
			if shrine.visible:
				shrine.choose("Rest and save")
		"*":
			if found.has(room.map_id):
				_echo_answer(true)
			else:
				hud.hide()
				battle.hero.pending = null
				battle.hero.held = false
				duet.start(ROOMS.find(room.map_id),hud.controller)
		">":
			_update_goal()
			if ChapterRecord.requirement(room.map_id,flags,book.known)!="":
				_message(hud.objective)
			elif room.map_id=="veldora_chamber":
				if flags.has("pact"):
					_tell("leave",[["Rimuru","There's sunlight through that crack. Ready to go?",0,1]],["Step into the light","Stay a little longer"])
			else:
				super.interact()
		"<": super.interact()
		_: _message(hud.objective)


func _open_shrine() -> void:
	var site := ""
	if not battle.boss and room.nearest(player.position)=="+" and not _danger():
		site = room.map_id
	var destinations := []
	for id: String in ChapterRecord.MAPS:
		destinations.append(id)
		if ChapterRecord.requirement(id,flags,book.known)!="":
			break
	shrine.open(rpg,book,battle,null,site,destinations,_shrine_save,_shrine_go)


func _shrine_save(resting: bool) -> bool:
	var previous := flags.duplicate()
	if not _save(true):
		flags = previous
		landmarks.flags = flags
		return false
	anchor_mark = "+"
	anchor_name = room.room_name
	hud.checkpoint = anchor_name
	effects.lit = true
	effects.queue_redraw()
	if resting:
		battle.rest()
	return true


func _shrine_go(id: String) -> bool:
	if id not in rpg.shrines_discovered or id not in ChapterRecord.MAPS:
		return false
	var next := ChapterRecord.capture(book,id,flags,found,int(elapsed),fashion.style_snapshot())
	next.flags.rest = true
	next.rpg = rpg.duplicate(true)
	next.rpg.last_shrine = id
	if SaveService.checkpoint(hud.campaign_slot,next)!=OK:
		return false
	_transfer(id,true)
	return true


func _echo_answer(success: bool) -> void:
	hud.show()
	if not success:
		return
	var first := not found.has(room.map_id)
	found[room.map_id] = true
	hud.discoveries = found.size()
	effects.examined = true
	effects.queue_redraw()
	var note: Array = CaveStory.NOTES[room.map_id]
	var pages := [["Echo stone    /    %d of 4"%found.size(),note[0]],
		["Slime" if not flags.has("pact") else "Rimuru",note[1],0,0]]
	if first and found.size()==4:
		pages.append(["Four notes for a friend","The four notes settle into a single pearl. You keep it somewhere safe, next to the sound of a friend's voice."])
		EventBus.quest_updated.emit(&"four_notes",&"complete")
	_tell("echo",pages)


func _danger() -> bool:
	return not battle.hazards.is_empty() or battle.foes.any(func(f: CaveEnemy): return f.hp>0 and (f.aggro or f.strike!=null))


func _conversation() -> void:
	var labels := {"prison":"Ask about the prison","lonely":"Ask how he spends his days",
		"friend":"Offer friendship","leave":"Come back later"}
	topics = labels.keys().filter(func(k): return not flags.has(k))
	var options := topics.map(func(k): return labels[k])
	_tell("talk",[["Slime","Three centuries. What do you even say to someone who's waited that long?",0,2]],options)


func _answer(id: String, index: int) -> void:
	hud.show()
	match id:
		"pit":
			if index==1 and _save(false):
				_transfer("serpent_pit")
		"victory":
			# Discard fight-only mastery and cooldowns. Award the scale once on dry land.
			_enter(anchor,true)
			_flag("serpent")
			landmarks.queue_redraw()
			_save(false)
		"dragon","prison","lonely": _conversation()
		"talk":
			match topics[index]:
				"prison":
					_flag("prison")
					_tell("prison",CaveStory.PRISON)
				"lonely":
					_flag("lonely")
					_tell("lonely",CaveStory.LONELY)
				"friend": _tell("friend",CaveStory.FRIEND)
		"friend":
			_tell("name",[["Veldora","And what shall we call this bond?",2,0]],["A family","Two travelling companions"])
		"name":
			if index==0:
				_flag("family")
			var pages := CaveStory.NAMES.duplicate()
			if index==1:
				pages[0] = ["Veldora","Then we need a name for our travelling party. One we can both carry.",2,1]
			_tell("plan",pages+CaveStory.PLAN)
		"plan":
			_flag("pact")
			landmarks.queue_redraw()
			_save(false)
			var quiet := CaveStory.QUIET.duplicate()
			if found.size()==4:
				quiet.insert(2,["Rimuru","The pearl starts to sing. Four little notes, one from each stone. Then he plays them back to me, one octave lower.",0,1])
			_tell("quiet",quiet)
		"leave":
			if index==0:
				_flag("exit")
				if _save(false):
					_recap()
				else:
					flags.erase("exit")
		"recap":
			if index==0 and hud.campaign_slot:
				var story := Chronicle.new()
				story.start(GameState.state,hud.campaign_slot)
				if story.checkpoint():
					SceneRouter.go(&"journey")
					return
				_tell("recap",[["Great Sage","Could not save the crossing. The cave checkpoint is safe."]],["Retry","Title"])
			else:
				SceneRouter.go(&"title")
			return
	_update_goal()


func _recap() -> void:
	var memory := "A stranger out there might be walking home under my umbrella." if flags.has("umbrella") else "The rain from my old life seems a long way away."
	if flags.has("dinner"):
		memory = "I hope those two made it to the noodle shop. I hope he got a word in."
	elif flags.has("ticket"):
		memory = "That old ticket wouldn't get me home now. But maybe I can make a new home."
	var bond := "family" if flags.has("family") else "travelling companions"
	var summary := "%d skills    •    %d / 4 echoes    •    %s\nSlot 0%d saved. The road to Jura is open." % [book.known.size(),found.size(),"Serpent scale" if flags.has("serpent") else "Serpent unchallenged",hud.campaign_slot]
	var daylight := preload("res://chapter/daylight.gd").new()
	panel.get_parent().add_child(daylight)
	panel.get_parent().move_child(daylight,panel.get_index())
	_tell("recap",[["Rimuru Tempest",memory+" This time I'm taking a friend with me.",0,1],
		["Storm Dragon Cave    /    Complete","Reborn as a slime, I met a sealed dragon. We chose the name Tempest as "+bond+". The search for a way to free him has begun."],
		["Beyond the cave",summary]],["Enter Jura","Return to title"])
