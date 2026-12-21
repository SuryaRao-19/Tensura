extends RefCounted
## StoryPanel owns focus. No quest transaction takes place while browsing.
const INK := Color("ffc3ee")
var task := preload("res://quests/field_tasks.gd").new()
var page := 0
var shown := []
var selected := ""
var pages := 1


func open(game: Node) -> void:
	var c: Chronicle = game.c
	var ids := c.requests.available(c.history)
	if ids.is_empty():
		game._tell("note",[["Requests","The first letters arrive after the wolf pact."]])
		return
	pages = ceili(ids.size()/3.0)
	page %= pages
	shown = ids.slice(page*3,page*3+3)
	var options := []
	for id: String in shown:
		var q := Registry.lookup("quests",id)
		var badge: String = {"inactive":"New","active":"Find","completed":"Claim","claimed":"Read"}[c.requests.stage(id)]
		options.append(badge+"   /   "+q.field("title"))
	if pages>1:
		options.append("Next page")
	options.append("Close")
	game._tell("requests",[["Requests    %d / %d"%[page+1,pages],
		"Read a letter to accept it. Look for pink markers on your travels. Claim rewards here."]],options)


func destination(c: Chronicle,id: String) -> String:
	var target: String = Registry.lookup("quests",id).field("map")
	return "jura_path" if target=="secret_grove" and not c.grove else target


func detail(game: Node) -> void:
	var c: Chronicle = game.c
	var q := Registry.lookup("quests",selected)
	var speaker: String = Registry.lookup("characters",q.field("speaker")).field("name")
	var state := c.requests.stage(selected)
	var reward := Goods.label(q.field("reward"))
	var location: String = q.field("map").capitalize()
	var lines := [[speaker,q.field("opening")]]
	if selected=="roots" and not c.grove:
		lines.append(["Scout's directions","From Jura Path head south off the road near the first third of the trail. Look for a gold marker."])
	var options := ["Back"]
	if state in ["completed","claimed"]:
		var answer: int = c.requests.rows[selected].answer
		lines.append([q.field("title"),q.field("outcomes")[answer]])
		if state=="completed":
			options.push_front("Claim   /   "+reward)
	else:
		lines.append([location,q.field("hint")+"   /   "+reward])
		if state=="inactive":
			options.push_front("Accept")
		elif game.host and c.can_visit(destination(c,selected)):
			options.push_front("Travel to "+destination(c,selected).capitalize())
		elif game.anchor!=q.field("map"):
			lines.append(["Travel","Visit the area in the story first. Reopen this letter at the village to travel there."])
	game._tell("request_detail",lines,options)


func handle(game: Node,key: String,choice: int) -> bool:
	var c: Chronicle = game.c
	match key:
		"requests":
			if choice<shown.size():
				selected = shown[choice]
				detail(game)
			elif choice==shown.size() and pages>1:
				page += 1
				open(game)
		"request_detail":
			var state := c.requests.stage(selected)
			var target := destination(c,selected)
			if choice==0 and state=="active" and game.host and c.can_visit(target):
				c.visit = target
				game._save_and_go()
			elif choice>0 or state in ["active","claimed"]:
				open(game)
			else:
				var error := c.request(selected,"claim" if state=="completed" else "accept")
				if error!="":
					game._tell("note",[["Requests",error]])
				else:
					var q := Registry.lookup("quests",selected)
					var message: String = "Received "+Goods.label(q.field("reward"))+"   /   Bond +1" if state=="completed" else q.field("map").capitalize()+"   /   "+q.field("hint")
					game._tell("note",[[q.field("title"),message]])
					game.signs.queue_redraw()
		"field_task":
			if task.respond(game,selected,choice):
				_decide(game)
		"field_retry":
			if choice==0:
				task.prompt(game,selected)
		"request_choice":
			var q := Registry.lookup("quests",selected)
			var error := c.request(selected,q.field("action"),choice)
			game._tell("note",[[q.field("title"),error if error else q.field("outcomes")[choice]]])
			game.signs.queue_redraw()
		_:
			return false
	return true


func nearby(game: Node) -> String:
	for id: String in game.c.requests.active_at(game.anchor):
		if game.player.position.distance_to(task.point(game.room,id))<=26:
			return id
	return ""


func investigate(game: Node,id: String) -> void:
	selected = id
	var q := Registry.lookup("quests",id)
	if task.follow(game,id):
		return
	if id in task.TESTS:
		task.step = 0
		task.prompt(game,id)
		return
	if q.field("action")=="slip" and (game.player.human or game.party.mounted):
		game._tell("note",[["Great Sage","Use unmounted slime form to slip through the roots."]])
		return
	_decide(game)


func _decide(game: Node) -> void:
	var q := Registry.lookup("quests",selected)
	game._tell("request_choice",[[q.field("title"),q.field("hint")]],q.field("choices"))
