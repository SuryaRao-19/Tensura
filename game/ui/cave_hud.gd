class_name CaveHud
extends Control

const GOLD := Color("ffd992")
const AQUA := Color("7bffdf")
const VIOLET := Color("8b5cf6")
const BORDER := Color("30363d")
const PANEL := Color("0b0d10e8")
const WHITE := Color("f0f6fc")
var bindings: SkillInput
var battle: Encounter
var room: CaveMap
var player: CaveExplorer
var guide := false
var region := ""
var objective := ""
var journal := ""
var campaign_slot := 0
var request_marks := []
var focus_marker := Vector2.ZERO
var hint := ""
var discoveries := 0
var selection := -1
var checkpoint := ""
var fade := 0.0
var controller := false
var minimap: ImageTexture


func show_room(next: CaveMap, actor: CaveExplorer) -> void:
	room = next
	player = actor
	var image := Image.create_empty(room.size.x / 16, room.size.y / 16, false, Image.FORMAT_RGBA8)
	for y in image.get_height():
		for x in image.get_width():
			var color := Color("587287") if room.walkable(Vector2i(x, y)) else Color("111f36")
			if room.plan[y >> 1][x >> 1] == "~":
				color = Color("16506f")
			image.set_pixel(x, y, color)
	minimap = ImageTexture.create_from_image(image)
	queue_redraw()


func label(x: int, y: int, text: String, color := WHITE, size := 10) -> void:
	draw_string(ThemeDB.fallback_font, Vector2(x, y), text, HORIZONTAL_ALIGNMENT_LEFT, -1, size, color)


func _draw() -> void:
	if not room:
		return
	if guide and selection >= 0:
		_field_guide()
		return
	if selection < 0:
		draw_rect(Rect2i(9, 8, 143, 33), PANEL)
		draw_rect(Rect2i(9, 8, 143, 33), BORDER, false, 1.0)
		draw_rect(Rect2i(9, 8, 2, 33), VIOLET)
		label(18, 21, region if region else "CHALLENGE" if battle.boss and campaign_slot else "TRAINING" if battle.boss else "STORM DRAGON CAVE", GOLD, 8)
		label(18, 35, room.room_name, WHITE, 11)
		if not battle.boss and not region:
			label(122, 35, "%d / 4" % discoveries, AQUA, 9)
		_bars()
		if battle.partner:
			_partner_bar()
		if campaign_slot and not battle.boss and not region:
			draw_rect(Rect2i(156,8,244,20), PANEL)
			label(164,22,objective,AQUA,10)
			var keeper := battle.foes[1] if room.map_id=="cave_depths" else null
			if keeper and keeper.hp>0 and keeper.aggro:
				draw_rect(Rect2i(156,30,244,21),PANEL)
				label(164,44,"KEEPER    /    %d"%keeper.phase,GOLD,9)
				draw_rect(Rect2i(250,37,141,5),Color("472639"))
				draw_rect(Rect2i(250,37,roundi(141.0*keeper.hp/keeper.maximum),5),Color("ff8787"))
	var scale_factor := mini(4, 196 / minimap.get_width()) if selection >= 0 else 1
	if region and selection>=0:
		scale_factor = mini(scale_factor,116/minimap.get_height())
	var extent := minimap.get_size() * scale_factor
	var origin := Vector2(112, 121) - extent/2 if selection >= 0 else Vector2(468 - extent.x, 12)
	if selection >= 0:
		draw_rect(Rect2i(0, 0, 480, 270), Color("051126df"))
		label(36, 30, room.room_name, WHITE, 14)
		if region:
			label(36,208,"LT + L3   Requests     Pink markers" if controller else bindings.label("requests")+"   Requests     Pink markers",AQUA,9)
			label(36,225,"L3   Sage    Right   Party" if controller else "%s   Sage    %s   Party"%[bindings.label("sage"),bindings.label("party")],GOLD,9)
			label(36,242,"LT + Down   Item     LT + Up   Diary" if controller else "%s   Quick item     %s   Diary"%[bindings.label("medicine"),bindings.label("diary")],WHITE,9)
		elif battle.boss:
			label(36, 200, "Pit serpent", GOLD)
			label(36, 219, "Step out of the red lane.")
			label(36, 235, "Strike after the lunge.", AQUA)
			label(36, 251, "Avoid the green pools.")
		else:
			label(36, 207, "Pink      You", Color("ff92a9"))
			label(36, 221, "Gold     Echo stone", GOLD)
			label(36, 236, "Aqua    Checkpoint", AQUA)
			label(36, 251, "White   Passage")
		label(245, 43, "STORY   /   0%d"%campaign_slot if region else "COMPANIONS" if battle.partner else "CHAPTER 1    /    0%d"%campaign_slot if campaign_slot else "SERPENT TRIAL" if battle.boss else "CAVE SURVEY", GOLD, 14)
		if campaign_slot:
			label(36,48,objective,AQUA,9)
			label(36,186,journal,GOLD,9)
		label(245, 65, "Difficulty     " + Settings.LEVELS[battle.level])
		label(245, 81, "Anchor     " + checkpoint, AQUA)
		for i in 3:
			if selection == i:
				draw_rect(Rect2i(240, 97 + i*23, 177, 21), Color("22516a"))
			label(248, 112 + i*23, ["Resume", "Reload checkpoint" if campaign_slot else "Restart trial" if battle.boss else "Return to anchor", "Leave for title"][i], GOLD if selection == i else WHITE)
		label(245, 186, "X attack   Hold Y to charge" if controller else "%s / LMB attack    Hold %s / RMB to charge" % [Settings.key_label("light"), Settings.key_label("heavy")], GOLD, 9)
		label(245, 201, "B dodge    LB guard    R3 lock" if controller else "%s dodge    %s guard    %s lock" % [Settings.key_label("dodge"), Settings.key_label("guard"), Settings.key_label("target")], GOLD, 9)
		label(245, 218, "Left stick    RB run    A interact" if controller else "WASD   Shift run   Enter interact")
		label(245, 233, "D-pad    A select    B close" if controller else "↑ ↓   Enter select    Esc close")
		label(245, 251, "R3    Field guide" if controller else Settings.key_label("target") + "    Field guide", AQUA)
	draw_rect(Rect2(origin - Vector2(3,3), extent + Vector2(6,6)), PANEL)
	draw_texture_rect(minimap, Rect2(origin, extent), false)
	for mark: String in room.points:
		if mark != "E":
			var point := origin + room.points[mark] / 16 * scale_factor
			var color := AQUA if mark == "+" else GOLD if mark == "*" else WHITE
			var radius := 3 if selection >= 0 else 1
			draw_rect(Rect2(point-Vector2.ONE*radius, Vector2.ONE*(2*radius+1)), color)
	if focus_marker!=Vector2.ZERO:
		var mark_pos := (origin+focus_marker/16*scale_factor).round()
		draw_circle(mark_pos,5 if selection>=0 else 2,Color("bbff70"))
	if region and room is Trail:
		for at: Vector2 in request_marks:
			draw_circle((origin+at/16*scale_factor).round(),4 if selection>=0 else 2,Color("ffc3ee"))
	var here := (origin + player.position / 16 * scale_factor).round()
	draw_circle(here, 4 if selection >= 0 else 2, Color("10172c"))
	draw_circle(here, 3 if selection >= 0 else 1, Color("ff7993"))
	if selection < 0:
		var text := hint
		if battle.hero.hp <= 0 or battle.won:
			draw_rect(Rect2i(115, 94, 250, 76), PANEL)
			label(152, 124, "   Serpent beaten" if battle.won and campaign_slot else "     Trial cleared" if battle.won else "      Defeated", GOLD, 17)
			label(161, 149, "A    Retry      B    Title" if controller else "Enter    Retry      Esc    Title", AQUA, 11)
			text = "Retry    /    "+checkpoint if region else "Return to Mirror Pool" if battle.boss and campaign_slot else "Trial resets on retry" if battle.boss else "Return to " + checkpoint if checkpoint else "Return to anchor"
		if text.is_empty():
			text = "L3   Great Sage      Down   Predator      Back   Map" if controller else (
				bindings.label("sage")+"   Great Sage      "+bindings.label("absorb")+"   Predator      M   Map")
			if battle.partner:
				text = "Right   Party     Left   Support     LT + Left   Order     Up   Form     LT + Right   Ride" if controller else (
					"%s   Party      %s   Support      %s   Order      %s   Form      %s   Ride      M   Map"%[
					bindings.label("party"),bindings.label("call"),bindings.label("order"),bindings.label("form"),bindings.label("ride")])
			elif campaign_slot:
				text += "   Right   Style    LT+R3   Gear" if controller else "    "+bindings.label("party")+"   Style    "+bindings.label("gear")+"   Gear"
		var w := ceili(ThemeDB.fallback_font.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, 9).x) + 16
		draw_rect(Rect2i((480-w)/2,220,w,16), PANEL)
		label((480-w)/2+8,232,text,WHITE if hint.is_empty() else GOLD,9)
		_skill_slots()
	if fade > 0:
		draw_rect(Rect2i(0, 0, 480, 270), Color(0.04, 0.07, 0.14, fade))


func _partner_bar() -> void:
	var ally := battle.partner
	var model := ally.party
	if ally.member<0:
		return
	var x := 9 if region and battle.boss else 308 if battle.boss else 156
	var y := 178 if region and battle.boss else 49 if battle.boss else 8
	var ink := Color(PartyBook.COLORS[ally.member])
	draw_rect(Rect2i(x,y,158,37),PANEL)
	draw_rect(Rect2i(x,y,2,37),ink)
	label(x+8,y+13,PartyBook.NAMES[ally.member],ink)
	label(x+73,y+13,"Riding" if model.mounted else PartyBook.ORDERS[model.order],WHITE,9)
	label(x+130,y+13,str(ally.hp),ink,9)
	draw_rect(Rect2i(x+8,y+17,140,2),Color("493449"))
	draw_rect(Rect2i(x+8,y+17,roundi(140.0*ally.hp/60),2),ink)
	var move: String = "Rescue" if not ally.hp else PartyBook.MOVES[ally.member]
	var state := "%.1f s"%model.cooldown if model.cooldown>0 else "Link!" if ally.window>0 else "Ready"
	label(x+8,y+31,move,AQUA,9)
	label(x+108,y+31,"Off" if model.mounted else state,GOLD,9)


func _bars() -> void:
	var hero := battle.hero
	draw_rect(Rect2i(9,41,143,29), PANEL)
	draw_rect(Rect2i(9,41,143,29), BORDER, false, 1.0)
	draw_rect(Rect2i(18,44,94,5), Color("2a1a2e"))
	draw_rect(Rect2i(18,44,roundi(94.0*hero.hp/hero.max_hp()),5), Color("f43f5e"))
	draw_rect(Rect2i(18,44,roundi(94.0*hero.hp/hero.max_hp()),2), Color("fda4af"))
	if hero.stats.is_empty():
		draw_rect(Rect2i(18,52,roundi(94*(1-hero.cooldown/HeroCombat.COOLDOWN)),2), AQUA)
	label(120,52,str(hero.hp), WHITE, 9)
	draw_rect(Rect2i(18,59,94,5),Color("1a1e38"))
	draw_rect(Rect2i(18,59,roundi(battle.skills.book.mp*94/battle.skills.book.max_mp),5),VIOLET)
	draw_rect(Rect2i(18,59,roundi(battle.skills.book.mp*94/battle.skills.book.max_mp),2),Color("c4b5fd"))
	label(120,65,str(int(battle.skills.book.mp)),Color("acd9ff"),9)
	if not hero.stats.is_empty():
		var st_ratio: float = hero.stamina/maxf(1.0,hero.stats.max_stamina)
		var st_col := Color("ff9f43") if st_ratio < 0.25 else Color("90e68e")
		draw_rect(Rect2i(18,55,roundi(94*st_ratio),2),st_col)
		if hero.poisoned<=0 and hero.slow<=0:
			var p := battle.flow.p
			draw_rect(Rect2i(9,70,143,15),PANEL)
			label(18,81,"Lv %d    %d XP    %d S"%[p.level,p.xp,p.coins],GOLD,8)
		if battle.flow.combo_hits>=2:
			draw_rect(Rect2i(392,50,76,20),PANEL)
			draw_rect(Rect2i(392,50,2,20),VIOLET)
			label(399,64,"%d HIT!  +%d MP"%[battle.flow.combo_hits,mini(4,battle.flow.combo_hits/3)],GOLD,9)
		if battle.flow.toast_time>0:
			draw_rect(Rect2i(93,191,294,18),PANEL)
			draw_rect(Rect2i(93,191,2,18),VIOLET)
			label(101,204,battle.flow.toast,GOLD,9)
	if hero.poisoned > 0 or hero.slow > 0:
		var hc := Settings.color_access == 1
		draw_rect(Rect2i(9,70,84 if hc else 70,16), Color.BLACK if hc else PANEL)
		if hc:
			draw_rect(Rect2i(9,70,84,16), WHITE, false, 1.0)
		var tag := ("[PSN] POISON" if hero.poisoned > 0 else "[WEB] WEBBED") if hc else ("POISON" if hero.poisoned > 0 else "WEBBED")
		label(14 if hc else 18,82, tag, Color.WHITE if hc else GOLD, 9)
	if battle.boss:
		var boss := battle.boss
		for i in (0 if region else 3):
			var color := GOLD if i < battle.skills.book.charge_sources.size() else Color("364565")
			draw_rect(Rect2i(204+i*35,40,31,3),color)
		draw_rect(Rect2i(165,8,182,32), PANEL)
		label(174,21,Adversary.PROFILES[boss.role][0].to_upper() if boss is Adversary else "PIT SERPENT", GOLD, 9)
		label(291,21,"Phase %d" % boss.phase, WHITE, 9)
		draw_rect(Rect2i(174,27,164,6), Color("42243d"))
		draw_rect(Rect2i(174,27,roundi(164.0*boss.hp/boss.maximum),6), Color("ec6958"))
		for threshold in [0.35,0.7]:
			draw_rect(Rect2i(174+roundi(164*threshold),26,1,8), WHITE)


func _field_guide() -> void:
	draw_rect(Rect2i(0, 0, 480, 270), Color("051126f5"))
	label(35, 37, "JURA FIELD GUIDE" if region else "CAVE FIELD GUIDE", GOLD, 15)
	var entries := [
		["Amber beetle", "Its shell resists light hits while chasing. Charge a heavy blow."],
		["Web spider", "Sidestep the web. A hit slows you for a short time."],
		["Brood keeper", "The gold bar marks an elite. It calls one hatchling when hurt."],
		["Pit serpent", "Leave the red lane. Punish the lunge and avoid the poison trail."]]
	if region:
		var cave := entries
		entries = []
		for foe in battle.foes:
			var rare_entry := RareFoes.guide_entry(foe.uid)
			var entry: Array = rare_entry if not rare_entry.is_empty() else (Adversary.PROFILES[foe.role] if foe is Adversary else cave[int(foe.kind=="spider")])
			var row := [entry[0],entry.back()]
			if row not in entries:
				entries.append(row)
		if not entries:
			entries.append(["Field notes","Follow the green marker. Blue speech bubbles are optional."])
	for i in entries.size():
		label(35, 62+i*39, entries[i][0], AQUA, 11)
		label(35, 77+i*39, entries[i][1])
	label(35, 215, "Time a guard or dodge just before impact for a critical counter.", GOLD)
	label(35, 232, "Select a quick item in the village bag before setting out." if region else "Break green crystals to restore up to 15 HP.")
	label(35, 252, "B    Back" if controller else "Esc    Back", AQUA)


func _skill_slots() -> void:
	var book := battle.skills.book
	for i in book.bar().size():
		var id: String = book.bar()[i]
		var x := 101+i*56
		draw_rect(Rect2i(x,238,52,25),PANEL)
		var key: String = ["RT X","RT Y","RT A","RT B","RT RB"][i] if controller else bindings.label("slot%d"%i)
		label(x+5,254,key,AQUA,8 if controller else 10)
		if id == "":
			label(x+33,254,"–",Color("7288a1"))
		elif book.cooldowns.has(id):
			label(x+29,254,"%.1f"%book.cooldowns[id],GOLD,9)
		else:
			SkillArt.glyph(self,Vector2(x+33,246),id)
		if id != "":
			var enough := book.mp >= battle.skills.mana_cost(id)
			draw_rect(Rect2i(x,261,52,2),Color(SkillRunner.COLORS[id]) if enough else Color("844e65"))
	if battle.skills.barrier > 0:
		var shield_text := "[SHD] Shield %d"%battle.skills.barrier if Settings.color_access == 1 else "Shield %d"%battle.skills.barrier
		label(156,54,shield_text,Color.WHITE if Settings.color_access == 1 else AQUA,9)
