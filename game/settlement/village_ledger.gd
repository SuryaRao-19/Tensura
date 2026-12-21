class_name VillageLedger
extends Control

signal changed(verb: String, id: String)
signal track(site: String)
signal leave
const P := preload("res://settlement/village_plan.gd")
const TABS := ["Village","Work","Buy","Sell","Craft","Bag","Store","Profile"]
const GOLD := Color("ffdb8d")
const GREEN := Color("7bf2ce")
const PAPER := Color("fff5dd")
const MUTE := Color("abbed7")
const RED := Color("ff997e")
var save: VillageSave
var v: Village:
	get: return save.current
var tab := 0
var row := 0
var entries := []
var offset := 0
var sort_mode := 0
var quantity := 1
var pad := false
var message := ""
var error := false
var dialog := ""
var confirming := false
var withdrawing := false
var location := ""


func open(page: int, target := "", controller := false) -> void:
	pad = controller
	quantity = 1
	message = ""
	dialog = ""
	confirming = false
	tab = page
	row = 0
	show()
	refresh(target)


func add(title: String, value: String, verb: String, id: String, detail: String) -> void:
	entries.append([title,value,verb,id,detail])


func _projects() -> void:
	if save.damaged:
		add("Restore backup" if save.recovery else "Damaged profile","", "recover" if save.recovery else "info","",
			"Preserve the damaged file and restore the previous checkpoint." if save.recovery else "No valid backup. The original file is protected.")
		return
	if not save is Chronicle and v.step<7 and not v.need_build():
		add(P.MILESTONES[v.step],"Practice","event",P.EVENTS[v.step],
			"Preview the next story milestone. Campaign slots stay unchanged.\n\n"+P.NOTES[v.step])
	for id: String in P.SITES:
		var tier := P.tier(id)
		if tier>v.stage()+1:
			continue
		var done := v.buildings.has(id)
		var unlocked: bool = v.step>=P.GATES[tier-1]
		var status := "Visit" if done else "Build" if unlocked else "Locked"
		var info: String = P.SITES[id][4]+"\n\n"
		if done:
			info += "Open this service in the ledger."
		elif unlocked:
			info += "Project cost\n"+P.materials(P.cost(id))+"\nPaid from pledged supplies."
		else:
			info += "Opens after "+P.MILESTONES[P.GATES[tier-1]-1]+"."
		add(P.SITES[id][0],status,"visit" if done else "build",id,info)


func _work() -> void:
	for i in P.AREAS.size():
		var id: String = P.AREAS[i]
		var gain := v.harvest(id,id==location)
		var desc := "Opens after "+("Dwargon." if i==2 else "the marsh alliance.")
		if gain:
			desc = Goods.bill(gain)+"\n\n"+("At the source. Local loot guaranteed." if id==location else "Crew included. Local loot every third trip or at the source.")
		add(["Cedar grove","River spring","Mining ridge","Marsh route"][i],"Gather" if gain else "Locked","forage" if id==location else "gather",id,desc)
	add("Welcome family","2 barley","family","residence","Settle a household to fill a job.\n\nHouseholds  %d / %d\nBarley in bag  %d"%[v.families,v.capacity(),v.bag.get("grain",0)])
	for i in P.JOBS.size():
		var id: String = P.JOBS[i]
		add(id.capitalize(),"Release" if id in v.jobs else "Assign","job",id,
			"Requires "+P.SITES[P.JOB_SITES[i]][0]+".\n\n+1 "+Goods.label(P.CROPS[i])+" per outing.\nFree households  "+str(v.families-v.jobs.size()))
	add("Watch drill","Train","drill","training","Test worn equipment. Defense reduces drill damage. Earn up to 6 defense.\n\nHealth  %d     Power  %d     Armor  %d"%[v.health,v.power(),v.armor()])
	add("Infirmary","Rest","rest","infirmary","Recover all health at no cost.")
	if v.renown<P.ORDERS.size():
		var order: String = P.ORDERS[v.renown]
		add("Market delivery","+1 trust","order",order,"Deliver 2 "+Goods.label(order)+" to the market.\n\nTrust adds rare stock and changes the welcome at the stalls.")
	for id in ["river","forge"]:
		add("Marsh delegates" if id=="river" else "Dwarf delegates","Active" if v.trade==id else "Treaty","treaty",id,
			"After the founding council, choose a visiting caravan.\n\n"+("Marsh traders offer cord, cloth and tea." if id=="river" else "The forge caravan brings metal and swords."))


func _worn(index: int) -> String:
	if save is Chronicle and index<3:
		return save.rpg.equipped[["weapon","armor","accessory"][index]]
	return v.outfit[index]


func _goods() -> void:
	var source := v.chest if tab==6 and withdrawing else v.bag
	var ids: Array = v.stock() if tab==2 else Goods.RECIPES.keys() if tab==4 else source.keys()
	if sort_mode:
		ids.sort_custom(func(a: String,b: String):
			if sort_mode==1:
				return Goods.label(a)<Goods.label(b)
			return Goods.ITEMS[a][2]<Goods.ITEMS[b][2] if Goods.ITEMS[a][2]!=Goods.ITEMS[b][2] else Goods.label(a)<Goods.label(b))
	for id: String in ids:
		var item: Array = Goods.ITEMS[id]
		var qty: int = source.get(id,0)
		var value := ""
		var action := ""
		var detail := "%s    /    %s    /    Held %d\n"%[Goods.TYPES[item[2]],Goods.QUALITY[item[3]],qty]
		if item[2]==1:
			detail += "Restores %d HP.\n"%item[4]
		elif item[2] in [2,3,4]:
			var slot := P.KINDS.find(item[2])
			detail += "%s %+d    /    Worn %+d\n"%["Armor" if slot==1 else "Power",item[4],Goods.effect(_worn(slot))]
		elif item[2]==5:
			detail += "Display at the residence.\n"
		match tab:
			2,3:
				var price := Goods.price(id,tab==3)
				value = "%d c"%price
				action = "sell" if tab==3 else "buy"
				detail += "\n%s %d for %d coins.\n"%[action.capitalize(),quantity,price*quantity]
				detail += "Fixed price. Resale rounds down." if tab==3 else "Welcome back, neighbor!" if v.renown>=2 else "Welcome to the forest market."
			4:
				var recipe: Array = Goods.RECIPES[id]
				value = "Make" if v.buildings.has(recipe[0]) else "Locked"
				action = "craft"
				detail += P.SITES[recipe[0]][0]+"\n"
				for part: String in recipe[1]:
					detail += "%s   %d / %d\n"%[Goods.label(part),v.bag.get(part,0),recipe[1][part]]
			5:
				value = "× %d"%qty
				action = "info" if item[2] in [0,7] else "equip"
				if item[2]==0:
					var uses := PackedStringArray()
					for key: String in Goods.RECIPES:
						if Goods.RECIPES[key][1].has(id):
							uses.append(Goods.label(key))
					detail += "\nUsed in "+", ".join(uses)+"." if uses else "\nTrade or supply the village."
				elif item[2]==7:
					detail += "\nUse in the field satchel."
				elif item[2]==1:
					detail += "\nSelect for quick use. Press Y or Q in the village to consume one."
				else:
					detail += "\nEquip to swap with the current item."
			6:
				value = "× %d"%qty
				action = "withdraw" if withdrawing else "deposit"
				detail += "\n%s %d.\nBag %d / 40    Store %d / 50"%[action.capitalize(),quantity,v.bag.size(),v.chest.size()]
		add(item[0],value,action,id,detail)
	if entries.is_empty():
		add("No stock","","info","","Build the market to trade." if tab==2 else "This container is empty.")


func _profile() -> void:
	add("Save and return","Title","leave","","Changes save automatically at the checkpoint.")
	for i in 5:
		var id := _worn(i)
		add(P.SLOTS[i],Goods.label(id),"remove" if id else "info",P.SLOTS[i],
			"Power  %d     Armor  %d     HP  %d\n\n%s"%[v.power(),v.armor(),v.health,"Remove this item." if id else "Choose an item under Bag."])
	for item: String in v.keepsakes():
		add(item,"Story","info","","Protected story keepsake. It takes no bag space and cannot be traded.")


func refresh(target := "") -> void:
	entries.clear()
	match tab:
		0: _projects()
		1: _work()
		7: _profile()
		_: _goods()
	if target!="":
		for i in entries.size():
			if entries[i][3]==target:
				row = i
				break
	row = clampi(row,0,entries.size()-1)
	offset = clampi(row-4,0,maxi(0,entries.size()-8))
	queue_redraw()


func visit(site: String) -> void:
	var service: Array = {"smithy":[4,"ingot"],"workshop":[4,"plank"],"research":[4,"ink"],
		"market":[2,""],"storage":[6,""],"tavern":[4,"bread"],"infirmary":[1,"infirmary"],
		"stable":[1,"watch"],"farm":[1,"grower"],"training":[1,"training"],"residence":[1,"residence"],
		"council":[1,"river"]}[site]
	open(service[0],service[1],pad)


func choose() -> void:
	var entry: Array = entries[row]
	var verb: String = entry[2]
	var id: String = entry[3]
	if verb=="info":
		message = entry[0]+"   /   Details at right"
		queue_redraw()
		return
	if verb=="visit":
		visit(id)
		return
	if verb in ["buy","sell","event","recover","treaty","craft","leave","order"] and not confirming:
		confirming = true
		queue_redraw()
		return
	confirming = false
	if verb=="leave":
		leave.emit()
		return
	var count := quantity if verb in ["buy","sell","deposit","withdraw"] else 1
	var result := save.run(verb,id,count)
	error = result!=""
	message = result if error else entry[0]+"   /   Saved"
	if not error:
		changed.emit(verb,id)
		if verb=="event":
			dialog = P.NOTES[v.step-1]
		if tab==0:
			row = 0
			refresh(v.next_site() if v.need_build() else "")
			return
	refresh()


func handle(event: InputEvent) -> void:
	var key := -1
	var button := -1
	var mouse := false
	if event is InputEventMouseButton and event.pressed and event.button_index in [MOUSE_BUTTON_WHEEL_UP,MOUSE_BUTTON_WHEEL_DOWN]:
		if not confirming and dialog=="":
			row = clampi(row+(-1 if event.button_index==MOUSE_BUTTON_WHEEL_UP else 1),0,entries.size()-1)
			refresh()
		return
	if event is InputEventKey and event.pressed and not event.echo:
		key = event.physical_keycode
		pad = false
	elif event is InputEventJoypadButton and event.pressed:
		button = event.button_index
		pad = true
	elif event is InputEventMouseButton and event.pressed and event.button_index==MOUSE_BUTTON_LEFT:
		mouse = true
		pad = false
	else:
		return
	var cancel := key==KEY_ESCAPE or button==JOY_BUTTON_B
	var accept := key==KEY_ENTER or key==KEY_SPACE or button==JOY_BUTTON_A
	if dialog!="":
		if accept or cancel or mouse:
			dialog = ""
	elif confirming:
		if accept or (mouse and event.position.y<238):
			choose()
		elif cancel or mouse:
			confirming = false
	elif tab==0 and (key==KEY_T or button==JOY_BUTTON_Y) and P.SITES.has(entries[row][3]):
		track.emit(entries[row][3])
		hide()
	elif cancel or key==KEY_M:
		hide()
	elif mouse:
		var pos: Vector2 = event.position
		if pos.y<32:
			open(clampi(int(pos.x/60),0,7))
		elif pos.y>=240:
			hide()
		elif pos.x<=211 and pos.y>=64 and pos.y<224:
			var i := offset+int((pos.y-64)/20)
			if i<entries.size():
				if i==row:
					choose()
				else:
					row = i
					refresh()
	elif accept:
		choose()
	elif event.is_action_pressed("ui_left") or event.is_action_pressed("ui_right"):
		open(posmod(tab+(-1 if event.is_action_pressed("ui_left") else 1),8),"",pad)
	elif event.is_action_pressed("ui_up") or event.is_action_pressed("ui_down"):
		row = posmod(row+(-1 if event.is_action_pressed("ui_up") else 1),entries.size())
		message = ""
		refresh()
	elif key==KEY_X or button==JOY_BUTTON_X:
		if tab in [2,3,6]:
			quantity = 5 if quantity==1 else 10 if quantity==5 else 1
		elif tab in [4,5]:
			sort_mode = (sort_mode+1)%3
		refresh()
	elif tab==6 and (key==KEY_Z or button==JOY_BUTTON_Y):
		withdrawing = not withdrawing
		row = 0
		refresh()
	queue_redraw()


func label(x: int,y: int,msg: String,color := PAPER,size := 10) -> void:
	draw_string(ThemeDB.fallback_font,Vector2(x,y),msg,HORIZONTAL_ALIGNMENT_LEFT,-1,size,color)


func _draw() -> void:
	if not save or entries.is_empty():
		return
	draw_rect(Rect2(0,0,480,270),Color("0b182a"))
	for i in TABS.size():
		if i==tab:
			draw_rect(Rect2(3+i*60,5,55,24),Color("245261"))
			draw_rect(Rect2(3+i*60,28,55,2),GREEN)
		label(10+i*60,21,TABS[i],GREEN if i==tab else MUTE)
	draw_rect(Rect2(10,36,460,22),Color("18344a"))
	label(17,51,"Tempest" if v.step==7 else "Goblin Village",GOLD,11)
	label(121,51,"Stage %d    /    %d people    /    Defense %d    /    Trust %d"%[v.stage(),v.population(),v.defense(),v.renown],PAPER,9)
	label(413,51,"%d c"%v.coins,GOLD,10)
	for i in mini(8,entries.size()-offset):
		var index := i+offset
		var y := 64+i*20
		if index==row:
			draw_rect(Rect2(10,y,201,19),Color("254963"))
			draw_rect(Rect2(10,y,2,19),GOLD)
		label(17,y+13,entries[index][0],GOLD if row==index else PAPER,10)
		label(132,y+13,entries[index][1],GREEN if entries[index][1]!="Locked" else MUTE,9)
	var selected: Array = entries[row]
	draw_rect(Rect2(217,64,253,158),Color("142940"))
	label(228,83,selected[0],GOLD,12)
	draw_multiline_string(ThemeDB.fallback_font,Vector2(228,103),selected[4],HORIZONTAL_ALIGNMENT_LEFT,231,10,6,PAPER)
	if tab==0:
		label(228,193,"PLEDGED SUPPLIES",MUTE,8)
		label(228,209,P.materials(v.pledged()),GREEN)
	else:
		label(228,208,"Bag   %d / 40      •      %s"%[v.bag.size(),P.STAGES[v.stage()]],GREEN,9)
	label(14,235,"%d / %d"%[row+1,entries.size()],MUTE,9)
	label(72,235,message,RED if error else GREEN,9)
	var extra := ""
	if tab==0 and P.SITES.has(selected[3]):
		extra = "Y   Locate    " if pad else "T   Locate    "
	if tab in [2,3,6]:
		extra = "X   Qty ×%d    "%quantity
	if tab in [4,5]:
		extra = "X   Sort    "
	if tab==6:
		extra += ("Y" if pad else "Z")+("   Deposit    " if withdrawing else "   Withdraw    ")
	var help := "D-pad   Browse    A   Select    B   Close" if pad else "← →   Tabs    ↑ ↓   Browse    Enter   Select    Esc   Close"
	if confirming:
		help = "A   Confirm     B   Cancel" if pad else "Enter   Confirm     Esc   Cancel"
		extra = selected[2].capitalize()+"   /   "+selected[0]+"    "
	draw_rect(Rect2(0,242,480,28),Color("5f3636" if confirming else "1b3649"))
	label(14,260,extra+help,GOLD if confirming else PAPER,9)
	if dialog!="":
		draw_rect(Rect2(0,0,480,270),Color("08132bca"))
		draw_rect(Rect2(46,66,388,138),Color("172f45"))
		draw_rect(Rect2(46,66,3,138),GOLD)
		label(66,93,P.MILESTONES[v.step-1],GOLD,15)
		draw_multiline_string(ThemeDB.fallback_font,Vector2(66,120),dialog,HORIZONTAL_ALIGNMENT_LEFT,340,12,4,PAPER)
		label(66,190,"A   Continue" if pad else "Enter   Continue",GREEN,10)
