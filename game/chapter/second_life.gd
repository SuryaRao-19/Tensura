extends Control
## First-person memory. Only the weather, lights and train move.

const NIGHT := "PROLOGUE     /     SECOND LIFE"
const OPENING := [
	["Friday   •   18:42","I bought two hot coffees at the station. Habit. There's always someone at work who stays later than they should."],
	["Friday   •   18:44","Tonight somebody actually made plans for me. A junior from the office wants me to meet the woman he's going to marry."],
	["Messages","My phone lights up again. I've got a minute before they get here."]]
const CROSSING := [
	["Under the tracks","They find me by the crossing. He takes her hand to introduce us. I've never seen him look so terrified. Or so happy."],
	["Under the tracks","I start to tease him. Then a shout cuts across the traffic. A stranger is running straight at them. There's a blade in his hand."],
	["One step","I have time to push my friend out of the way. The coffees hit the pavement. For some reason, I notice that before the pain."],
	["A voice close by","“Stay with me. The ambulance is coming.” His jacket is under my head. He's getting soaked."],
	["One last thought","He's alive. Good. I want to tell him to take her home. I can't seem to get enough air."],
	["Somewhere quiet","First the pain goes. Then the cold. The last sound I hear is rain ticking against the lid of a cup."],
	["Somewhere quiet","I thought that would be the end. So why am I still counting the drops?"]]
const AWAKEN := [
	["A little later","No light. No breathing. I try to count my fingers. That's when I discover a fairly serious shortage of fingers."],
	["A little later","Something brushes against me. Stone, I think. My whole body folds around it, then springs back into shape."],
	["Great Sage","Analysis complete. Your new body is a slime."],
	["Slime","A slime. Right. And the voice explaining this so calmly?",0,2],
	["Great Sage","Great Sage. I can answer questions and analyze what you take in. Predator lets you store it inside you."],
	["Slime","I try a drop of water. Then a mouthful. Then considerably more than a mouthful. I'm going to need a new unit of measurement.",0,1],
	["Great Sage","Stored water can be expelled under pressure. Water Blade is available."],
	["Slime","There's another sound under the dripping. A heartbeat, slow enough to miss. For now, I'll follow it.",0,0]]

var platform := StationPlatform.new()
var panel := StoryPanel.new()
var memories := {}
var elapsed := 0.0
var clock := 0.0
var changing := false


func _ready() -> void:
	add_child(platform)
	platform.memories = memories
	platform.inspect.connect(_inspect)
	platform.hide()
	add_child(panel)
	panel.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	panel.finished.connect(_answer)
	panel.advanced.connect(func(_key,_index): queue_redraw())
	panel.tell("intro",NIGHT,OPENING)


func _inspect(topic: String) -> void:
	platform.hide()
	match topic:
		"menu": panel.tell("menu",NIGHT,[["Station concourse","The crossing is at the far end of the platform."]],["Keep walking","Go to the crossing","Return to title"])
		"crossing": panel.tell("crossing",NIGHT,CROSSING)
		_:
			memories[topic] = true
			var calls := {
				"umbrella":[["Night clerk","You left your umbrella at the counter again. Shall I put your name on it this time?"],
					["Me","Give it to the next person who asks. I've got a roof all the way to the crossing."],
					["Night clerk","That's the third one this month. At this rate we'll have to name the umbrella stand after you."]],
				"dinner":[["Junior","I know you said somewhere quiet. Is the noodle shop with the loud owner all right?"],
					["Me","Perfect. If you get nervous, just let him do the talking."],
					["Junior","Thanks. You did that for me on my first day. I never did tell you how much it helped."]],
				"ticket":[["A worn return ticket","The ink has run in the rain. I can just make out the station where I grew up."],
					["A worn return ticket","Funny how a place can feel like home long after you've stopped going back."]]}
			panel.tell("memory",NIGHT,calls[topic])

func _answer(id: String,index: int) -> void:
	match id:
		"intro","memory": platform.show()
		"menu":
			match index:
				0: platform.show()
				1: _inspect("crossing")
				2: SceneRouter.go(&"title")
		"crossing": panel.tell("awake","PROLOGUE     /     AWAKENING",AWAKEN)
		"awake","retry":
			if id=="retry" and index==1:
				SceneRouter.go(&"title")
				return
			memories.awake = true
			var data := ChapterRecord.capture(SkillBook.new(),"cave_entry",memories,{},int(elapsed))
			data.rpg = GameState.state.get("rpg",PlayerProgression.initial()).duplicate(true)
			if SaveService.checkpoint(SaveService.active_slot,data)!=OK:
				panel.tell("retry",NIGHT,[["Save unavailable","The last checkpoint is intact. Check the save folder and try again."]],["Retry save","Return to title"])
				return
			changing = true
			SceneRouter.go(&"chapter")


func _input(event: InputEvent) -> void:
	if not changing:
		get_viewport().set_input_as_handled()
		if platform.visible:
			platform.handle(event)
		else:
			panel.handle(event)


func _process(delta: float) -> void:
	elapsed += delta
	if not Settings.reduced_motion:
		clock += delta
		queue_redraw()


func _box(x:int,y:int,w:int,h:int,c:String) -> void:
	draw_rect(Rect2i(x,y,w,h),Color(c))


func _draw() -> void:
	var dark := panel.key=="awake" or (panel.key=="crossing" and panel.line>=4)
	if dark:
		_box(0,0,480,270,"070f23")
		for i in 7:
			draw_circle(Vector2(240,103),101-13*i,Color("0c223d").lerp(Color("236080"),i/9.0))
		for i in 68:
			_box((i*117)%480,160-int(clock*9+i*71)%150,1+i%2,1,"71c9d7")
		for i in 4:
			draw_set_transform(Vector2(240,120),0,Vector2(1,0.19))
			draw_arc(Vector2.ZERO,24+fmod(clock*16+i*26,104),0,TAU,56,Color("519dba"),3)
		draw_set_transform(Vector2.ZERO)
		if panel.key=="awake" and panel.line>=2:
			draw_texture_rect_region(panel.catalog.TURNS,Rect2(204,52,72,72),panel.catalog.view(panel.catalog.data.studies[0],0))
		return
	for y in 130:
		draw_rect(Rect2i(0,y,480,1),Color("222756").lerp(Color("fb927d"),y/129.0))
	draw_circle(Vector2(314,68),23,Color("ffca91"))
	for i in 27:
		_box(i*83%480,28+(i*57)%51,10+i%9*4,1,"d18895")
	for layer in 2:
		for i in 26:
			var x := i*21-8+layer*11
			var top := 46+((i*173+44*layer)%61)+23*layer
			if x>265 and x<355:
				top += 26
			var ink := "574572" if layer==0 else "252850"
			_box(x,top,19,120,ink)
			_box(x+4,top-4,8,5,ink)
			for y in range(top+4,132,6):
				for j in 3:
					if (y*7+j*3+x)%11<6:
						_box(x+3+j*5,y,3,2,"ffbf85" if (y+j)%3 else "78b8ce")
	_box(0,126,480,90,"141b36")
	for i in 7:
		var x := int(clock*42+i*90)%630-90
		_box(x,108,89,18,"7a7691")
		_box(x,107,87,2,"e4a9a0")
		_box(x,121,89,3,"ce5064")
		for j in 7:
			_box(x+3+12*j,111,9,7,"252341")
			_box(x+4+12*j,112,7,5,"ffd18f")
	for x in [49,176,397]:
		_box(x,39,4,118,"101932")
		_box(x-8,44,24,3,"101932")
		_box(x+4,76,15,18,"192240")
		_box(x+6,78,11,14,"ff816b")
		_box(x+9,81,5,8,"ffdc93")
	for i in 2:
		for x in 480:
			var sag := 8*sin(PI*(x-49)/127.0) if x<176 else 13*sin(PI*(x-176)/221.0)
			_box(x,45+i*6+int(sag),1,1,"192344")
	for i in 96:
		var p := Vector2((i*139)%480,int(clock*144+i*93)%157)
		draw_line(p,p+Vector2(-2,5),Color("badaff59"))
