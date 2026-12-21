class_name PartyPanel
extends Control
## Modal, controlled by the owning scene. It never writes a campaign slot.
signal closed(venue: String)

const INK := Color("0c152b")
const PAPER := Color("edfbff")
const SEA := Color("7ff4db")
const GOLD := Color("ffdb91")
const MUTED := Color("98accb")
const TABS := ["Roster","Bonds","Style","Equipment","Presets","Field"]
const TINT := ["Original","Rose","Mint","Lilac","Ivory","Sky"]
const STYLES := {"coat":PartyBook.OUTFITS,"trim":TINT,"mask":["Off","On"],
	"cloak":["Off","Navy","Wine","Pine"],"scarf":TINT,
	"sword":["Steel","Ice","Amber","Rose","Jade"],"aura":PartyBook.AURAS,"title":PartyBook.TITLES}
const ITEMS := [PartyBook.WEAPONS,PartyBook.ARMOUR,PartyBook.TRINKETS,PartyBook.TRINKETS]
const VENUES := ["cave_entry","cave_pool","cave_depths","serpent_pit"]
var model: PartyBook
var art: PartyArt
var controls: SkillInput
var tab := 0
var cursor := 0
var face := 0
var pad := false
var notice := ""
var line := ""
var preview_human := true


func open(fight: Encounter, bindings: SkillInput, controller: bool) -> void:
	fight.hero.pending = null
	fight.hero.held = false
	model = fight.player.party
	art = fight.player.costume
	controls = bindings
	pad = controller
	tab = 2 if model.story else 0
	cursor = maxi(0,model.selected)
	preview_human = model.human_ready()
	notice = ""
	line = ""
	show()
	queue_redraw()


func style_keys() -> Array:
	return PartyBook.ORDINARY if model.story or not model.human_ready() else PartyBook.STYLE.keys()


func rows() -> Array:
	var result := []
	match tab:
		0,1:
			for i in PartyBook.CAST.size():
				var status := "Locked"
				if model.eligible(i):
					status = "Active" if model.selected==i else "Join" if PartyBook.CAST[i] not in model.recruited else "Select"
					if tab==1:
						status = "Talk" if model.story_line(i)>model.talked(i) else "%d / 8"%model.score(i)
				result.append([PartyBook.NAMES[i],status])
			if tab==0 and not model.story:
				result.append(["Travel solo",""])
		2:
			for key: String in style_keys():
				result.append(["Palette" if key=="coat" else key.capitalize(),STYLES[key][model.look[key]]])
			result.append(["Restore original",""])
		3:
			for i in 4:
				if model.town:
					result.append([VillagePlan.SLOTS[i],Goods.label(model.town.outfit[i])])
				else:
					result.append([["Weapon","Body","Accessory I","Accessory II"][i],ITEMS[i][model.gear[i]]])
			result.append(["Ally charm",PartyBook.CHARMS[model.charms[model.selected]] if model.selected>=0 else "None"])
		4:
			for i in 3:
				var name_tag := "Empty"
				if model.sets[i]:
					var idx := PartyBook.CAST.find(model.sets[i].member)
					name_tag = PartyBook.NAMES[idx] if idx>=0 else "Solo"
				result.append(["Recall   %d"%(i+1),name_tag])
			for i in 3:
				result.append(["Store    %d"%(i+1),"Replace" if model.sets[i] else "Save"])
			if model.human_ready():
				result.append(["Outfit kit",PartyBook.OUTFITS[model.look.coat]])
		5:
			result = [["Order",PartyBook.ORDERS[model.order]],["Entrance","Travel"],["Mirror pool","Travel"],
				["Depths","Travel"],["Serpent pit","Travel"]]
	return result


func change(step: int) -> void:
	notice = ""
	match tab:
		0:
			if cursor==8:
				model.selected = -1
				model.mounted = false
			elif model.invite(cursor):
				notice = PartyBook.NAMES[cursor]+" joined you. Visit Bonds to talk."
			else:
				notice = "Story requirement unmet."
		1:
			if not model.eligible(cursor) or not PartyBook.CAST[cursor] in model.recruited:
				notice = "Invite this companion first."
			else:
				var seen := model.talked(cursor)
				var n := mini(seen,model.story_line(cursor)-1)
				line = PartyBook.LINES[cursor][n]
				model.talks[PartyBook.CAST[cursor]] = n+1
				if n==1 and seen==1:
					notice = "Bond story complete   /   Stormheart palette available"
		2:
			if cursor==style_keys().size():
				model.look = PartyBook.STYLE.duplicate()
			else:
				var key: String = style_keys()[cursor]
				var n: int = model.look[key]
				for i in PartyBook.LIMITS[key]:
					n = posmod(n+step,PartyBook.LIMITS[key])
					if model.edit(key,n):
						break
					notice = "Skipped locked colors or titles."
				preview_human = model.human_ready() and (preview_human or key not in PartyBook.ORDINARY)
		3:
			if cursor<4 and model.town:
				notice = "Use the ledger bag to change equipment."
			elif cursor<4:
				var n: int = model.gear[cursor]
				for i in ITEMS[cursor].size():
					n = posmod(n+step,ITEMS[cursor].size())
					if model.equip(cursor,n):
						break
			elif model.selected>=0:
				model.charms[model.selected] = posmod(model.charms[model.selected]+step,4)
			else:
				notice = "Select a companion first."
		4:
			if cursor==6:
				var n: int = model.look.coat
				for i in PartyBook.OUTFITS.size():
					n = posmod(n+step,PartyBook.OUTFITS.size())
					if model.outfit(n):
						break
				notice = "Applied "+PartyBook.OUTFITS[n]+" layers. Edit them under Style."
			elif model.preset(cursor%3,cursor>=3):
				notice = "Stored" if cursor>=3 else "Restored"
			else:
				notice = "No valid preset in that slot."
		5:
			if cursor==0:
				model.order = posmod(model.order+step,3)
			else:
				_close(VENUES[cursor-1])
	queue_redraw()


func _close(venue := "") -> void:
	hide()
	closed.emit(venue)


func handle(event: InputEvent) -> void:
	var button := -1
	var key := -1
	if event is InputEventJoypadButton and event.pressed:
		button = event.button_index
		pad = true
	elif event is InputEventKey and event.pressed and not event.echo:
		key = event.physical_keycode
		pad = false
	elif event is InputEventMouseButton and event.pressed and event.button_index==MOUSE_BUTTON_LEFT:
		var p: Vector2 = event.position
		if line!="":
			line = ""
		elif p.y<30:
			var next := int(p.x/80)
			if next in ([0,2] if model.story else range(5 if model.town else 6)):
				tab = next
				cursor = 0
				notice = ""
		elif p.x<196 and p.y>=36 and p.y<36+rows().size()*20:
			cursor = int((p.y-36)/20)
			change(1)
		elif p.y>=240:
			_close()
		else:
			face = (face+1)%4
		queue_redraw()
		return
	else:
		return
	if line!="":
		line = ""
	elif key==KEY_ESCAPE or button==JOY_BUTTON_B or (key>=0 and controls.read(event)=="party"):
		_close()
	elif event.is_action_pressed("ui_left") or event.is_action_pressed("ui_right"):
		var step := -1 if event.is_action_pressed("ui_left") else 1
		tab = 2-tab if model.story else posmod(tab+step,5 if model.town else 6)
		cursor = maxi(0,model.selected) if tab<=1 else 0
		notice = ""
	elif event.is_action_pressed("ui_up") or event.is_action_pressed("ui_down"):
		cursor = posmod(cursor+(-1 if event.is_action_pressed("ui_up") else 1),rows().size())
		notice = ""
	elif key==KEY_Z or button==JOY_BUTTON_Y:
		face = (face+1)%4
	elif (key==KEY_F or button==JOY_BUTTON_LEFT_SHOULDER) and model.human_ready():
		preview_human = not preview_human
	elif key==KEY_BACKSPACE or button==JOY_BUTTON_X:
		if tab in [2,3] or (tab==4 and cursor==6) or (tab==5 and cursor==0):
			change(-1)
	elif event.is_action_pressed("ui_accept") or button==JOY_BUTTON_A:
		change(1)
	queue_redraw()


func label(x: int,y: int,value: String,ink := PAPER,size := 10) -> void:
	draw_string(ThemeDB.fallback_font,Vector2(x,y),value,HORIZONTAL_ALIGNMENT_LEFT,-1,size,ink)


func _draw() -> void:
	if not model:
		return
	draw_rect(Rect2(0,0,480,270),INK)
	draw_rect(Rect2(198,35,271,181),Color("142741"))
	for i in 6:
		if (model.story and i not in [0,2]) or (model.town and i==5):
			continue
		if i==tab:
			draw_rect(Rect2(80*i+6,6,72,22),Color("204459"))
			draw_rect(Rect2(80*i+6,27,72,2),SEA)
		label(13+i*80,21,TABS[i],SEA if tab==i else MUTED,10)
	var list := rows()
	for i in list.size():
		var y := 36+i*20
		if i==cursor:
			draw_rect(Rect2(10,y,181,19),Color("244861"))
			draw_rect(Rect2(10,y,2,19),GOLD)
		label(18,y+13,list[i][0],GOLD if i==cursor else PAPER)
		label(111,y+13,list[i][1],MUTED if list[i][1]=="Locked" else SEA,9)
	if tab<=1:
		_roster()
	else:
		_profile()
	draw_rect(Rect2(0,240,480,30),Color("162943"))
	var mode := "CAMPAIGN    /    Equipment in the ledger" if model.town else "CHAPTER 1    /    Save at a crystal" if model.story else "PRACTICE    /    Separate from story slots"
	label(14,232,mode if notice.is_empty() else notice,GOLD,10)
	label(14,259,"D-pad   Browse      A   Select      X   Previous      Y   Turn      B   Close" if pad else
		"← →   Tabs      ↑ ↓   Browse      Enter   Select      Backspace   Previous      Z   Turn      Esc   Close",PAPER,9)


func _roster() -> void:
	if cursor==8:
		label(217,88,"Travel solo",SEA,16)
		label(217,114,"Keep your bonds and equipment.")
		return
	var i := cursor
	var ink := Color(PartyBook.COLORS[i])
	if not model.eligible(i):
		label(217,89,"Sealed",GOLD,16)
		label(217,117,["Chapter 2   /   Name the wolf","Chapter 2   /   Meet Gobta"][i] if i<2 else
			"Chapter 5   /   After naming" if i<7 else "Postgame   /   Verification pending")
		return
	art.portrait(self,Rect2(202,36,112,112),PartyBook.STUDIES[i],1 if line else 0)
	label(319,59,PartyBook.NAMES[i],ink,15)
	label(320,76,PartyBook.ROLES[i],PAPER)
	art.companion(self,Vector2(380,141),i,face)
	if line:
		draw_multiline_string(ThemeDB.fallback_font,Vector2(212,164),line,HORIZONTAL_ALIGNMENT_LEFT,242,10,4,PAPER)
	elif tab==0:
		label(211,162,PartyBook.MOVES[i]+"    /    8 s",ink,12)
		label(211,180,PartyBook.DETAILS[i])
		label(211,201,"Call after your hit to link within 1.6 s.",MUTED,9)
	else:
		label(211,163,"Bond   %d / 8      •      Talks   %d / 2"%[model.score(i),model.talked(i)],ink,12)
		var task: Array = PartyBook.ERRANDS[i]
		var place: String = ["Entrance","Mirror pool","Depths","Serpent pit"][VENUES.find(task[1].get_slice("/",0))]
		var goal := "Clear" if task[1].ends_with("clear") else "Link"
		label(211,182,"Earn two marks together for +3 support." if model.town else task[0]+"    /    "+("Done" if model.errand_done(i) else goal+" in "+place),GOLD)
		label(211,201,"Link or clear each area. Earn 2 for a new talk.",MUTED,9)


func _profile() -> void:
	var human := preview_human or (tab==3 and model.human_ready())
	label(214,54,PartyBook.TITLES[model.look.title].to_upper(),GOLD,11)
	label(397,54,"Human" if human else "Slime",SEA)
	for i in 4:
		var x := 239+64*i
		draw_circle(Vector2(x,124),19,Color("1d3853"))
		art.player(self,Vector2(x,133),model,human,(i+face)%4)
	var details := ["","",""]
	match tab:
		2:
			details = ["Slime colors, aura and title","Equipment opens after Shizu.","Original colors are always available."] if not model.human_ready() else [
				"LB   Preview form" if pad else "F   Preview form    /    Cosmetic only",
				"Earn marks and finish a bond for rare dyes.",
				"Titles reward a link and seven recruits."]
		3:
			var bonus := model.stats(true)
			details = ["Melee %+d     Armor %+d     Skill %+d"%[bonus.x,bonus.y,bonus.z],"Gear bonuses apply in human form.",
				["Bell   /   Faster travel","Fang   /   +3 basic attack","Bastion   /   -3 incoming damage","Spring   /   +10 rescue HP"][model.charms[model.selected]] if model.selected>=0 else "Accessories must be unique."]
		4:
			details = ["Ten outfit kits    /    Enter to cycle","Replace colors, layers, blade and aura.","Keeps your title, stats and saved presets."] if cursor==6 else ["Three field presets","Save an ally, order, charms, look and gear.","Your form and cooldown stay unchanged."]
		5:
			details = ["New area resets the encounter.","Left   Support     LT + Left   Order" if pad else "%s   Support     %s   Order"%[controls.label("call"),controls.label("order")],
				"Up   Form     LT + Right   Ride" if pad else "%s   Form     %s   Ride Ranga as slime"%[controls.label("form"),controls.label("ride")]]
	for i in 3:
		label(210,164+i*19,details[i],SEA if i==0 else PAPER,10)
