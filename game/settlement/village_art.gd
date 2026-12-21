class_name VillageArt
extends RefCounted
## Original native pixel scenery. Bake once per change, never paint the map in the frame loop.
const DARK := 0x30283b
const LOG := 0x703b32
const BARK := 0xa36038
const LIT := 0xe0a75d
const SUN := 0xffdf8b
const MOSS := 0x497843
const TILES := [[0x24384a,0x285663,0x397976,0x64a58a],
	[0x622e39,0x954139,0xc8633f,0xf58b4c],[0x633c32,0x9e6135,0xd89943,0xf8cb69]]
var img: Image
var rng := RandomNumberGenerator.new()


func canvas(w: int,h: int,seed_value: int) -> void:
	img = Image.create_empty(w,h,false,Image.FORMAT_RGBA8)
	rng.seed = seed_value


func r(x: int,y: int,w: int,h: int,ink: int) -> void:
	var rect := Rect2i(x,y,w,h).intersection(Rect2i(Vector2i.ZERO,img.get_size()))
	if rect.has_area():
		img.fill_rect(rect,Color.hex((ink<<8)|255))


func oval(x: int,y: int,w: int,h: int,ink: int) -> void:
	for i in range(-h,h+1):
		var dx := roundi(sqrt(1.0-pow(float(i)/(h+0.3),2))*w)
		r(x-dx,y+i,2*dx+1,1,ink)


func pick(a: Array) -> int:
	return a[rng.randi()%a.size()]


func tree(x: int,y: int,s: int) -> void:
	oval(x+4,y,s,7,0x406745)
	r(x-4,y-19,9,19,DARK)
	r(x-3,y-18,6,16,LOG)
	r(x-3,y-15,2,13,BARK)
	for i in 4:
		var radius := s-i*3
		var base := y-11-i*10
		for row in 17:
			var k := roundi(radius*(row+3)/19.0)
			r(x-k,base-17+row,k*2+1,3,0x233e40)
			r(x-k+1,base-17+row,k*2-2,1,0x296050)
			r(x-k+1,base-17+row,k+2,1,0x3b8050)
			if row%2==0:
				r(x-k+1,base-17+row,3,1,0x82af51)
		for j in 8:
			var dx := rng.randi_range(-radius+2,radius-2)
			r(x+dx,base-4,2,rng.randi_range(2,6),0x264b46 if dx>0 else 0x366d45)
	r(x-1,y-61,2,5,0xaccc64)


func flowers(x: int,y: int) -> void:
	oval(x,y,9,3,0x46753d)
	for i in 5:
		var a := x+rng.randi_range(-8,6)
		var b := y-rng.randi_range(2,7)
		r(a,b,2,y-b+1,0x366842)
		r(a-2,b+2,3,2,0x99c649)
		r(a-1,b,4,2,pick([0xffb355,0xffdb91,0xff8c71,0xfff2bc]))
		r(a,b-1,2,2,0xfff7cb)


func road(x: int,y: int,w: int,h: int) -> void:
	r(x-2,y-2,w+4,h+4,0xb6af59)
	r(x,y,w,h,0xdca75e)
	r(x+4,y+4,w-8,h-8,0xe7b870)
	for i in int(w*h/21):
		var a := rng.randi_range(x,x+w)
		var b := rng.randi_range(y,y+h)
		r(a,b,rng.randi_range(1,6),2,pick([0xd9a95e,0xf4c77e,0xe3ac60]))
		if i%7==0:
			r(a,b,4,1,0xbe8950)
			r(a,b-1,3,1,0xffd88b)


func terrain() -> ImageTexture:
	canvas(1024,768,831)
	r(0,0,1024,768,0x89b952)
	for i in 3900:
		oval(rng.randi()%1024,rng.randi()%768,9+rng.randi()%17,3+rng.randi()%8,
			pick([0x83b34e,0x91bc51,0x79ab4d,0x96bd56]))
	for i in 18000:
		var x := rng.randi_range(0,1023)
		var y := rng.randi_range(0,767)
		r(x,y,3,1,pick([0x649949,0xb3d65f,0x6ca74a]))
		if i%3==0:
			r(x+2,y-2,1,2,0x598d45)
			r(x+4,y-1,1,2,0xc2d962)
	for y in [248,408,568]:
		road(97,y,830,32)
	for x in [160,496,832]:
		road(x,116,32,515)
	for x in [256,432,592,768]:
		for y in [224,384,544]:
			road(x-17,y-6,34,40)
			flowers(x-44,y+5)
			flowers(x+47,y+9)
			for i in 6:
				r(x-14,y+i*4,29,3,0xbc874e)
				r(x-13,y+i*4,28,2,0xf4d18a)
	for y in [112,316,476,626]:
		for x in [212,320,666,766]:
			tree(x,y,22)
			tree(x+20,y+6,17)
			flowers(x+8,y+11)
	for i in 5:
		for x in range(0,1060,23):
			tree(x+rng.randi()%9,30+i*19+rng.randi()%8,21)
	for y in range(50,755,24):
		for x in [5,34,60,960,987,1015]:
			tree(x+rng.randi()%12,y+rng.randi()%13,21)
		for x in [100,920]:
			if rng.randi()%3==0:
				flowers(x,y)
	road(494,690,36,78)
	for y in range(633,695):
		var ink := 0x387d82 if y<640 or y>689 else 0x52aab1 if y%6==0 else 0x469dac
		r(0,y,1024,1,ink)
	for i in 800:
		r(rng.randi()%1024,636+rng.randi()%57,2+rng.randi()%11,1,pick([0x7ccabf,0xabe5ca,0x3d8f9b]))
	for i in 15:
		r(489,623+i*6,46,6,DARK)
		r(490,623+i*6,44,5,BARK)
		r(490,623+i*6,44,2,LIT)
	for x in [488,533]:
		r(x,618,4,92,LOG)
		for i in 5:
			r(x-1,616+i*20,6,12,DARK)
			r(x,617+i*20,4,10,BARK)
			r(x,617+i*20,4,3,SUN)
	for x in range(2,1024,21):
		if abs(x-512)>48:
			tree(x,749+rng.randi()%15,24)
	return ImageTexture.create_from_image(img)


func post(x: int,y: int,h: int) -> void:
	r(x,y,6,h,DARK)
	r(x+1,y+1,4,h-2,BARK)
	r(x+1,y+1,1,h-2,LIT)
	r(x+1,y+3,4,2,LOG)


func lamp(x: int,y: int) -> void:
	r(x,y,1,5,DARK)
	r(x-3,y+4,7,10,DARK)
	r(x-4,y+6,9,6,0xc8442e)
	r(x-2,y+5,5,8,0xff8941)
	r(x-1,y+6,2,5,SUN)
	r(x,y+14,1,3,0xe04b35)


func tent(i: int) -> void:
	var colors: Array = TILES[2 if i%3 else 1]
	for y in 45:
		var width := 3+int(y*0.79)
		r(56-width,31+y,width*2,3,DARK)
		r(57-width,31+y,width*2-2,1,colors[2])
		r(58-width,31+y,width,1,colors[3])
		r(56+int(width*0.66),31+y,int(width*0.30),1,colors[1])
		if y>14:
			var gap := int((y-14)*0.35)
			r(56-gap,31+y,gap*2+1,1,DARK)
			r(55-gap,31+y,2,1,LOG)
			r(57+gap,31+y,2,1,BARK)
	r(51,27,3,8,LOG)
	r(57,26,3,9,LOG)
	r(50,32,12,3,0x814337)
	for x in [12,96]:
		post(x,68,10)
		for n in 31:
			r(x+2+int((54-x)*n/31.0),70-n,2,1,LOG)


func house(site: String,i: int) -> void:
	var colors: Array = TILES[[2,2,2,1,0,1,0,0,2,0,1,0][i]]
	r(10,39,92,37,DARK)
	r(13,43,86,29,0xf1c073)
	for y in range(48,73,5):
		r(13,y,86,1,0xd49554)
	for x in [11,37,69,95]:
		post(x,41,33)
	for x in [19,78]:
		r(x-1,50,16,16,LOG)
		r(x,51,14,13,DARK)
		for k in 2:
			for j in 2:
				r(x+2+j*6,52+k*6,4,5,SUN if j==0 else 0xffac4e)
		r(x-2,65,18,2,BARK)
	r(43,47,26,30,LOG)
	r(46,49,20,27,DARK)
	for n in 4:
		r(48+n*4,52,3,22,BARK)
		r(48+n*4,52,1,20,LIT)
	r(47,56,18,2,LOG)
	r(47,69,18,2,LOG)
	r(59,63,3,2,SUN)
	if site in ["smithy","tavern","workshop"]:
		r(78,3,14,24,DARK)
		for j in 5:
			r(79,5+j*4,12,3,0xa05642)
			r(82+j%2*5,5+j*4,1,3,LOG)
		r(76,2,18,4,0x4d4052)
		r(77,2,16,1,LIT)
	for y in 32:
		var width := 27+int(y*0.76)
		r(55-width,12+y,width*2+2,5,DARK)
		r(56-width,12+y,width*2,1,colors[1 if y%6==5 else 2])
		r(56-width,12+y,width*2/3,1,colors[3 if y%6!=5 else 1])
		for x in range(57-width+(y/6%2)*4,54+width,9):
			if y%6!=5:
				r(x,12+y,1,1,colors[1])
				r(x+1,12+y,1,1,colors[3])
	r(25,9,62,6,DARK)
	r(27,10,58,2,colors[3])
	r(4,43,104,2,LOG)
	r(5,43,102,1,LIT)
	if site in ["market","tavern"]:
		for j in 12:
			r(8+j*8,42,8,10,0xffe6ab if j%2 else 0xc4413c)
			r(9+j*8,51,6,3,0xe4b572 if j%2 else 0x9c3436)
	elif site=="infirmary":
		r(48,19,16,16,0xfff1bf)
		r(54,21,4,12,0xb5453d)
		r(50,25,12,4,0xb5453d)
	elif site=="council":
		for y in 15:
			r(55-y,3+y,2+y*2,2,SUN)
		r(50,14,12,13,0x226277)
		r(55,16,2,9,SUN)
	lamp(39,43)
	lamp(72,43)


func building(site: String,i: int,done: bool,festival: bool,deco: int) -> ImageTexture:
	canvas(112,88,180+i)
	oval(56,74,53,10,0x557e43)
	if done:
		house(site,i)
	else:
		tent(i)
	if done and site in ["stable","training","farm","residence"]:
		for x in [4,74]:
			for y in [68,74]:
				r(x,y,34,3,LOG)
				r(x,y,34,1,LIT)
			for j in 4:
				post(x+j*9,64,16)
	if done and site=="stable":
		r(34,48,44,28,DARK)
		r(36,52,40,24,0x513138)
		for n in 9:
			r(36+n*4,70+n%3,4,6,0xd99941)
		for n in 8:
			r(26+n*8,38,6,6,0x488d8b)
	elif done and site=="training":
		for radius in [11,8,5,2]:
			oval(56,61,radius,radius,0xc34832 if radius%2 else SUN)
	elif done and site=="research":
		oval(56,29,10,10,DARK)
		oval(56,29,8,8,0x468591)
		for k in 8:
			r(56-k/2,22+k,1+k,1,0x87fcd5)
			r(56-k/2,36-k,1+k,1,0x48c5d6)
	elif done and site=="storage":
		for n in 2:
			var a := 9+n*14
			r(a,64,15,14,DARK)
			r(a+1,65,13,12,BARK)
			for j in 11:
				r(a+2+j,66+j,2,2,LIT)
	if done and site=="farm":
		for x in [6,78]:
			for j in 6:
				r(x+j*5,63,2,15,0xa1a533)
				r(x+j*5,60+j%3,3,6,SUN)
	if done and site=="smithy":
		r(7,61,26,7,DARK)
		r(14,67,11,9,DARK)
		r(7,60,26,2,0x9db2ac)
		r(10,76,20,3,0x453240)
	if done and site=="market":
		for x in [7,77]:
			r(x,70,27,9,LOG)
			r(x,71,27,4,BARK)
			for j in 5:
				oval(x+3+j*5,68+j%2,2,2,0xea5134 if x==7 else 0xeac24a)
	if site=="residence" and deco:
		match deco:
			1:
				for x in [7,16,25,34]:
					post(x,57,20)
			2:
				post(5,34,45)
				r(11,36,17,10,0x414588)
				r(12,40,10,2,SUN)
			3:
				post(6,41,38)
				r(7,40,19,3,LOG)
				lamp(23,43)
			4:
				oval(20,73,8,8,0xae4537)
				flowers(20,66)
			5:
				for x in range(8,105,10):
					flowers(x,43)
	if festival:
		for x in range(9,105,8):
			var y := 22+roundi(6*sin(PI*(x-9)/96.0))
			r(x,y,8,1,DARK)
			for n in 6:
				r(x+n/2,y+1+n,6-n,1,pick([SUN,0xff7350]) if x%16==9 else 0x93f3e7)
	return ImageTexture.create_from_image(img)
