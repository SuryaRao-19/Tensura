extends "res://world/exploration.gd"
## Isolated field exercise. No campaign save, research or story flag is read or written.
var profile_path := PartyBook.FILE
var party: PartyBook
var panel := PartyPanel.new()
var cleared := false


func _start_room() -> void:
	party = PartyBook.read(profile_path)
	if not party:
		party = PartyBook.read(profile_path+".bak")
	if not party:
		party = PartyBook.new()
	book.chapter = party.chapter
	book.shizu_complete = party.human_ready()
	book.known = ["water_blade","sticky_thread","body_slam","poison_breath"]
	book.active = book.known.duplicate()
	player.party = party
	player.costume = PartyArt.new()
	hud.get_parent().add_child(panel)
	panel.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	panel.closed.connect(_resume)
	_enter(anchor)
	panel.open(battle,bindings,hud.controller)
	if FileAccess.file_exists(profile_path) and not PartyBook.read(profile_path):
		panel.notice = "Damaged profile protected. Practice is read-only."


func _enter(id: String, recall := false) -> void:
	super._enter(id,recall)
	cleared = battle.foes.is_empty()
	Partner.new().setup(battle,party,player.costume)
	player.human = book.form=="human"


func _persist() -> void:
	if not party.save(profile_path):
		_message("Practice not saved   /   Check profile and backup")


func _resume(venue: String) -> void:
	if not party.mounted and not player.human:
		player.collider.shape.radius = 6
	if venue!="":
		anchor = venue
		anchor_mark = "E"
		_enter(venue,true)
		anchor_name = room.room_name
	else:
		battle.partner.choose()
	player.queue_redraw()
	hud.queue_redraw()
	_persist()


func _reward() -> bool:
	if not cleared and battle.hero.hp>0 and battle.foes.all(func(f: CaveEnemy): return f.hp<=0):
		cleared = true
		if party.credit(room.map_id,"clear"):
			_message("Room cleared together   /   Bond +1")
			_persist()
			return true
	return false


func _physics_process(delta: float) -> void:
	if panel.visible or changing:
		return
	super._physics_process(delta)
	_reward()


func _ride() -> void:
	if party.mounted:
		party.mounted = false
		player.collider.shape.radius = 6
		battle.partner.recover()
	elif party.selected!=0 or not party.eligible(0) or player.human:
		_message("Ride with Ranga in slime form")
		return
	elif battle.partner.danger() or battle.partner.hp<=0 or battle.skills.busy():
		_message("Mount outside combat")
		return
	else:
		var shape := CircleShape2D.new()
		shape.radius = 10
		var query := PhysicsShapeQueryParameters2D.new()
		query.shape = shape
		query.transform = player.global_transform
		query.exclude = [player.get_rid()]
		if not player.get_world_2d().direct_space_state.intersect_shape(query,1).is_empty():
			_message("More room needed to mount")
			return
		player.collider.shape = shape
		party.mounted = true
		battle.partner.window = 0
	battle.partner.choose()
	_message("Riding Ranga   /   Speed +35%" if party.mounted else "Dismounted")


func _input(event: InputEvent) -> void:
	if changing:
		return
	if panel.visible:
		get_viewport().set_input_as_handled()
		panel.handle(event)
		return
	var action := bindings.read(event)
	if battle.hero.hp>0 and not sage.visible and hud.selection<0 and action in ["party","ride","order","call","form"]:
		hud.controller = event is InputEventJoypadButton
		get_viewport().set_input_as_handled()
		if action=="party":
			if not battle.won and (battle.partner.danger() or battle.skills.busy() or battle.partner.hp<=0):
				_message("Move to safety before changing party")
			else:
				camera.offset = Vector2.ZERO
				panel.open(battle,bindings,hud.controller)
		elif not battle.won:
			match action:
				"ride": _ride()
				"order":
					party.order = (party.order+1)%3
					_message(PartyBook.ORDERS[party.order])
				"call":
					var before := party.marks.size()
					_message(battle.partner.support())
					if not _reward() and party.marks.size()!=before:
						_persist()
				"form":
					if party.mounted:
						_message("Dismount first")
					else:
						_message(battle.skills.switch_form())
						if player.human!=(book.form=="human"):
							player.human = book.form=="human"
							player.form_glow = 0.35
		hud.queue_redraw()
		return
	super._input(event)
