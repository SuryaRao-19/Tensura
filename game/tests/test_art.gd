extends GutTest

var catalog := StudyCatalog.new()


func test_all_actor_ids_stage_distinctions_and_pending_review() -> void:
	assert_eq(catalog.validate(),"")
	assert_eq(catalog.data.studies.size(),29)
	var stages := {}
	for row: Dictionary in catalog.data.studies:
		assert_eq(row.approval,"pending")
		stages.get_or_add(row.actor,[]).append(row.stage)
	assert_eq(stages.size(),21)
	assert_eq(stages.rigurd,["elder","named"])
	assert_eq(stages.geld_orc,["lord","disaster"])
	assert_eq(stages.geld_successor,["warrior"])
	for id in ["benimaru","shuna","shion","souei","hakurou","kurobe"]:
		assert_eq(stages[id],["ogre","named"])


func test_native_cells_palette_sizes_and_foot_line() -> void:
	var atlas := catalog.TURNS.get_image()
	var gear := catalog.GEAR.get_image()
	assert_false(atlas.has_mipmaps())
	for row: Dictionary in catalog.data.studies:
		var views := []
		for facing in 4:
			var rect := catalog.view(row,facing)
			var cell := atlas.get_region(rect)
			var bounds := cell.get_used_rect()
			assert_eq(bounds.end.y,rect.size.y-1,row.id)
			assert_gt(bounds.position.x,0,row.id)
			assert_lt(bounds.end.x,rect.size.x,row.id)
			assert_false(views.has(cell.get_data()),row.id)
			views.append(cell.get_data())
			if row.gear != "" and facing == 0:
				assert_false(gear.get_region(rect).get_used_rect().size == Vector2i.ZERO,row.id)
		var expected := Vector2i(32,48)
		match row.actor:
			"rimuru_slime": expected = Vector2i(24,24)
			"ranga", "geld_successor": expected = Vector2i(64,64)
			"veldora": expected = Vector2i(160,160)
			"geld_orc": expected = Vector2i(96,96) if row.stage=="lord" else Vector2i(112,112)
			"ifrit": expected = Vector2i(96,96)
		assert_eq(catalog.view(row,0).size,expected)


func test_five_distinct_portraits_and_mask_layers() -> void:
	var heads := catalog.HEADS.get_image()
	var masks := catalog.MASKS.get_image()
	for row: Dictionary in catalog.data.studies:
		var seen := []
		for mood in 5:
			var head := heads.get_region(catalog.portrait(row,mood))
			assert_eq(head.get_size(),Vector2i(128,128))
			assert_false(seen.has(head.get_data()),row.id)
			seen.append(head.get_data())
		var mask := masks.get_region(catalog.portrait(row,0))
		assert_eq(mask.get_used_rect().has_area(),row.mask)
		assert_eq(row.mask,row.actor in ["shizu","rimuru_human","gelmud"])


func test_sword_and_mask_do_not_flip_to_the_wrong_hip() -> void:
	var gear := catalog.GEAR.get_image()
	for row: Dictionary in catalog.data.studies:
		if row.actor not in ["shizu","shion","benimaru"]:
			continue
		var front := gear.get_region(catalog.view(row,0))
		var back := gear.get_region(catalog.view(row,2))
		var low := Rect2i(0,27,32,21)
		assert_gt(front.get_region(low).get_used_rect().position.x,16)
		assert_lt(back.get_region(low).get_used_rect().end.x,16)
		var left := gear.get_region(catalog.view(row,1))
		var right := gear.get_region(catalog.view(row,3))
		assert_ne(left.get_data(),right.get_data())


func test_invalid_metadata_does_not_pass_review() -> void:
	var row: Dictionary = catalog.data.studies[0]
	var original: Array = row.pivot
	row.pivot = [0.0,0.0]
	assert_eq(catalog.validate(),"Invalid foot pivot")
	row.pivot = original
	row.approval = "approved"
	assert_eq(catalog.validate(),"Review-only catalog")
	row.approval = "pending"
	assert_eq(catalog.validate(),"")


func test_authoring_track_and_active_marker_agree_with_simulation() -> void:
	var clips: Dictionary = catalog.data.clips
	assert_eq(clips.idle,[4.0,6.0])
	assert_eq(clips.walk,[6.0,10.0])
	assert_eq(clips.run,[6.0,14.0])
	assert_eq(clips.attack,[8.0,12.0])
	assert_eq(clips.cast[0],6.0)
	assert_eq(clips.hurt[0],3.0)
	assert_eq(clips.defeat[0],6.0)
	assert_eq(catalog.data.attack_active,[float(PoseClock.ACTIVE_START),float(PoseClock.ACTIVE_END)])
	for timing: Vector3 in Strike.LIGHT + [Vector3(0.20,0.15,0.32),Vector3(0.10,0.15,0.32)]:
		for rate in [30,60]:
			var strike := Strike.new(1,&"test",Vector2.RIGHT,timing,1,20)
			var previous := 0
			while strike.phase != Strike.Phase.DONE:
				var pose := PoseClock.frame(strike)
				assert_gte(pose,previous)
				assert_eq(pose in [2,3],strike.phase == Strike.Phase.ACTIVE)
				previous = pose
				strike.advance(1.0/rate)
			assert_eq(PoseClock.frame(strike),7)
			assert_true(strike.victims.is_empty())


func test_gallery_input_never_unlocks_campaign_content() -> void:
	var state := GameState.state.duplicate(true)
	var viewer := preload("res://art/gallery.tscn").instantiate()
	add_child_autofree(viewer)
	assert_eq(viewer.texture_filter,CanvasItem.TEXTURE_FILTER_NEAREST)
	viewer.change(-1)
	assert_eq(viewer.index,28)
	viewer.change(4)
	assert_true(viewer.equipped)
	viewer._cycle_expression()
	assert_false(viewer.equipped)
	viewer._cycle_expression()
	assert_eq(viewer.expression,1)
	var pad := InputEventJoypadButton.new()
	pad.pressed = true
	pad.button_index = JOY_BUTTON_Y
	viewer._input(pad)
	assert_true(viewer.silhouette)
	viewer._click(Vector2(24,250))
	assert_true(viewer.native)
	viewer._click(Vector2(185,100))
	assert_eq(viewer.facing,2)
	assert_eq(GameState.state,state)


func test_finish_is_isolated_and_keeps_native_coverage() -> void:
	var viewer := preload("res://art/gallery.tscn").instantiate()
	add_child_autofree(viewer)
	viewer.change(9)
	viewer._finish()
	assert_true(viewer.alternate)
	var rect := catalog.view(catalog.data.studies[9],0)
	rect.size.x *= 4
	var base := catalog.GEAR.get_image().get_region(rect)
	var finish: Image = viewer.finishes[9].get_image()
	assert_eq(finish.get_used_rect(),base.get_used_rect())
	assert_ne(finish.get_data(),base.get_data())
	assert_eq(catalog.GEAR.get_image().get_region(rect).get_data(),base.get_data())
	viewer.change(-9)
	viewer._finish()
	assert_false(viewer.alternate)
