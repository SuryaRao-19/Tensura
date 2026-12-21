extends "res://ui/vista.gd"
## Forest-edge recap. A fixed composition, independent of the next map.


func _draw() -> void:
	rng.seed = 713
	for y in 165:
		draw_rect(Rect2i(0,y,480,1),Color("417fbc").lerp(Color("ffe2a0"),y/165.0))
	for j in 5:
		draw_circle(Vector2(270,76),60-10*j,Color("ffe8a322"))
	draw_circle(Vector2(270,76),19,Color("ffefba"))
	for i in 44:
		var cloud := rng.randi_range(6,474)
		var high := rng.randi_range(36,96)
		for j in 3:
			block(cloud-j*7,high+j*2,13+13*j,2,"ffecc687")
	_ridge(0,"659dad",84,13)
	_ridge(1,"477e87",110,16)
	_ridge(2,"286565",122,12)
	for x in range(0,480,4):
		var y := 133+int(13*cos(x*0.024))
		pine(x,y,rng.randi_range(8,25),"17504e")
		block(x,y,4,165-y,"16474b")
	for edge in [0,480]:
		for i in 32:
			var off := rng.randi_range(2,116)
			var x := absi(edge-off)
			pine(x,160,rng.randi_range(80,180)-off/2,"0b2637")
	for x in 480:
		var side := pow(absf(x-240)/230,3)
		var lip := 140-int(29*side)+int(4*sin(x*0.041))+rng.randi_range(-2,1)
		block(x,lip,1,165-lip,"101d31")
		block(x,lip-3,1,3,"76ba70")
		if x%5==0:
			block(x,lip-rng.randi_range(4,8),1,5,"9bd076")
	for i in 6:
		var x := 188+i*12
		var y := 72-int(sin(i*0.7)*12)
		draw_polyline(PackedVector2Array([Vector2(x-4,y-2),Vector2(x,y),Vector2(x+4,y-3)]),Color("344468"))
	var art := StudyCatalog.new()
	draw_texture_rect_region(art.TURNS,Rect2(220,96,48,48),art.view(art.data.studies[0],2))
