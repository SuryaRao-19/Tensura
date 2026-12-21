class_name SagePanel
extends Control

const GOLD := Color("ffda86")
const CYAN := Color("88f9e4")
const WHITE := Color("effaff")
const MUTED := Color("a3bcd2")
const DARK := Color("09162a")
const SELECT := Color("1a475e")
const TABS := ["Analysis","Skills","Branches","Synthesis","Builds"]
const BUILDS := ["Save preset I", "Use preset I", "Save preset II", "Use preset II", "Free respec"]
var battle: Encounter
var book: SkillBook
var chapter_hint := ""
var survey: Dictionary
var bindings: SkillInput
var controller := false
var tab := 0
var row := 0
var slot := -1
var confirming := false
var notice := ""


func open(fight: Encounter, found: Dictionary, controls: SkillInput, pad: bool) -> void:
	battle = fight
	book = fight.skills.book
	survey = found
	bindings = controls
	controller = pad
	tab = 0
	row = 0
	var target := battle.locked if battle.locked else battle.nearest()
	if target:
		row = battle.foes.find(target)
	_reset()
	show()
	queue_redraw()


func _reset() -> void:
	confirming = false
	slot = -1
	notice = ""


func handle(event: InputEvent, cancel: bool, toggle: bool) -> void:
	var up := event.is_action_pressed("ui_up",true)
	var down := event.is_action_pressed("ui_down",true)
	var left := event.is_action_pressed("ui_left")
	var right := event.is_action_pressed("ui_right")
	var accept := event.is_action_pressed("ui_accept") or event.is_action_pressed("interact")
	if toggle:
		hide()
	elif cancel:
		if confirming or slot >= 0:
			_reset()
		else:
			hide()
	elif slot >= 0:
		if up or down or left or right:
			slot = posmod(slot + (-1 if up or left else 1),book.bar().size())
		elif accept:
			notice = "Equipped" if book.equip(slot,book.known[row]) else "Sealed"
			slot = -1
	elif left or right:
		_reset()
		tab = posmod(tab + (1 if right else -1), TABS.size())
		row = 0
	elif up or down:
		_reset()
		var sizes := [maxi(1,battle.foes.size()),book.known.size(),6,SkillBook.RECIPES.size(),BUILDS.size()]
		row = posmod(row + (1 if down else -1), sizes[tab])
	elif tab == 2 and (event.is_action_pressed("target") or event.is_action_pressed("light")):
		notice = "Traits updated" if book.toggle(row) else "Learn rank 1 or unequip a trait"
	elif accept:
		_choose()
	queue_redraw()


func _choose() -> void:
	match tab:
		0:
			tab = 1
			row = 0
		1:
			slot = maxi(0, book.bar().find(book.known[row]))
			notice = ""
		2:
			notice = "Rank gained" if book.invest(row,book.ranks[row]) else "Max rank or too few points"
		3:
			var id: String = SkillBook.RECIPES.keys()[row]
			notice = book.preview(id)
			if notice.is_empty():
				if confirming:
					notice = book.synthesize(id, true, SaveService.record_recipe)
					confirming = false
				else:
					confirming = true
					notice = "Confirm to spend both materials"
		4:
			if row < 4:
				var save := row%2 == 0
				if book.preset(row/2,save):
					notice = "Preset stored" if save else "Preset equipped"
				else:
					notice = "Empty or incompatible preset"
			elif not Sage.hall(battle):
				notice = "Visit an entrance or aqua anchor"
			elif confirming:
				book.respec(true)
				confirming = false
				notice = "All points refunded"
			else:
				confirming = true
				notice = "Confirm to refund branch points"


func text(x: int, y: int, value: String, ink := WHITE, size := 10) -> void:
	draw_string(ThemeDB.fallback_font, Vector2(x,y), value, HORIZONTAL_ALIGNMENT_LEFT,-1,size,ink)


func _draw() -> void:
	if not battle:
		return
	draw_rect(Rect2i(0,0,480,270),Color("040d21bc"))
	draw_rect(Rect2i(12,9,456,252),DARK)
	draw_rect(Rect2i(12,9,456,252),Color("36617a"),false)
	draw_rect(Rect2i(12,9,456,2),CYAN)
	for i in 2:
		draw_arc(Vector2(36,30),11-i*4,0,TAU,4,CYAN if i == 0 else GOLD,1)
	draw_circle(Vector2(36,30),2,WHITE)
	text(55,35,"GREAT SAGE",WHITE,15)
	text(184,34,"JURA" if book.journey else "COMPANIONS" if battle.partner else "CHAPTER 1" if chapter_hint else "TRIAL RESEARCH" if book.training else "CAVE SURVEY",CYAN,9)
	text(317,34,"%d MP     %d points" % [book.mp,book.points],GOLD)
	for i in TABS.size():
		var x := 24 + 87*i
		draw_rect(Rect2i(x,49,84,22),SELECT if tab == i else Color("112439"))
		text(x+10,64,TABS[i],WHITE if tab == i else MUTED)
		if tab == i:
			draw_rect(Rect2i(x,70,84,2),GOLD)
	match tab:
		0: _analysis()
		1: _skills()
		2: _branches()
		3: _recipes()
		4: _builds()
	draw_rect(Rect2i(24,232,432,1),Color("23465c"))
	var action: String = ["Skills","Equip","Learn","Review","Select"][tab]
	if confirming:
		action = "Confirm"
	if slot >= 0:
		action = "Set slot"
	var help := ("D-pad   Navigate      A   " if controller else "Arrows   Navigate      Enter   ") + action
	if tab == 2:
		help += "      X   Trait" if controller else "      " + Settings.key_label("target") + "   Trait"
	help += "      B   Back" if controller else "      Esc   Back"
	text(28,249,help,MUTED,9)


func _analysis() -> void:
	if not battle.foes.is_empty():
		var foe := battle.foes[row]
		var info := Sage.scan(foe,book)
		text(31,97,"TARGET    %d / %d" % [row+1,battle.foes.size()],GOLD,9)
		text(31,119,info[0],WHITE,13)
		text(31,139,info[1],WHITE,9 if foe is Adversary else 10)
		text(31,158,info[2],CYAN)
		var p := Vector2(386,127)
		for i in 3:
			draw_arc(p,36-i*9,0,TAU,8,Color("235371"),1)
		draw_arc(p,36,-PI/2,-PI/2+TAU*foe.hp/foe.maximum,48,CYAN,2)
		SkillArt.glyph(self,p-Vector2(10,10),"venom_web" if foe.boss else "sticky_thread" if foe.kind == "spider" else "body_slam",4)
	else:
		text(31,116,"No hostiles in this chamber.",CYAN,13)
	text(31,184,"GUIDANCE",GOLD,9)
	text(31,202,chapter_hint if book.journey else "Link with an ally after landing a hit." if battle.partner else chapter_hint if chapter_hint else Sage.objective(battle,survey))
	var key := "D-pad down" if controller else bindings.label("absorb")
	if book.journey:
		text(31,220,key+"   Predator at the gold seal.     Form   /   "+book.form.capitalize(),MUTED,9)
	else:
		text(31,220,key+"   Predator near a violet mark.    Slime form active.",MUTED,9)


func _list(names: Array) -> void:
	var top := clampi(row-3,0,maxi(0,names.size()-6))
	for i in range(top,mini(top+6,names.size())):
		var y := 81 + 21*(i-top)
		if i == row:
			draw_rect(Rect2i(25,y,146,20),SELECT)
			draw_rect(Rect2i(25,y,2,20),GOLD)
		var id: String = names[i]
		if tab in [1,3]:
			SkillArt.glyph(self,Vector2(34,y+5),id)
			text(51,y+14,SkillBook.title(id),WHITE if i == row else MUTED)
		else:
			text(36,y+14,id,WHITE if i == row else MUTED)
	if names.size() > 6:
		text(31,222,"%d / %d skills" % [row+1,names.size()],MUTED,9)
	if notice != "":
		text(185,222,notice,GOLD,9)


func _slots() -> void:
	for i in book.bar().size():
		var x := 186 + i*53
		draw_rect(Rect2i(x,170,50,31),SELECT if slot == i else Color("122c43"))
		if slot == i:
			draw_rect(Rect2i(x,170,50,31),GOLD,false)
		SkillArt.glyph(self,Vector2(x+34,181),book.bar()[i])
		text(x+8,190,["X","Y","A","B","RB"][i] if controller else bindings.label("slot%d"%i),CYAN)


func _skills() -> void:
	_list(book.known)
	var id: String = book.known[row]
	var data := Registry.lookup("skills",id)
	text(185,99,SkillBook.title(id),CYAN,13)
	text(185,117,"%d MP     %.2f s     Mastery %d / 12" % [battle.skills.mana_cost(id),data.field("cooldown_seconds"),book.mastery.get(id,0)],GOLD)
	text(185,138,SkillRunner.NOTES[id],WHITE,9)
	var rank := int(book.mastery.get(id,0) / 3)
	text(185,157,"Pick a slot with arrows" if slot >= 0 else "Power +%d    /    +3 per 3 mastery" % (rank*3),MUTED,9)
	_slots()


func _branches() -> void:
	_list(SkillBook.BRANCHES)
	var rank: int = book.ranks[row]
	text(185,98,SkillBook.PASSIVES[row],CYAN,13)
	text(185,116,SkillBook.BENEFITS[row] + " per rank",WHITE,9)
	for i in 5:
		var x := 187 + 50*i
		var ink := CYAN if rank > i else GOLD if rank == i else MUTED
		draw_rect(Rect2i(x,127,40,25),SELECT if rank > i else Color("132741"))
		text(x+16,144,str(i+1),ink,11)
	text(185,172,"Max rank" if rank == 5 else "Next rank costs %d" % SkillBook.COSTS[rank],GOLD)
	text(185,193,("Equipped" if row in book.passives else "Inactive") + "    %d / %d traits" % [book.passives.size(),book.capacity()])


func _recipes() -> void:
	var recipes := SkillBook.RECIPES.keys()
	_list(recipes)
	var id: String = recipes[row]
	text(185,97,SkillBook.title(id),CYAN,13)
	text(185,116,SkillRunner.NOTES[id],WHITE,9)
	for i in 2:
		var item: String = SkillBook.RECIPES[id][i]
		text(185,138+i*19,"1 × " +item.capitalize())
		text(366,138+i*19,"%d owned"%book.materials.get(item,0),MUTED)
	var status := book.preview(id)
	text(185,191,"Ready to synthesize" if status == "" else status,GOLD)
	text(31,221,"TRAINING ONLY",CYAN,9)


func _builds() -> void:
	_list(BUILDS)
	text(185,98,"Research hall" if Sage.hall(battle) else "Field loadout",CYAN,13)
	text(185,119,"Presets retain slots and equipped traits.")
	text(185,138,"Use at an entrance or anchor to respec.",MUTED,9)
	_slots()
