class_name RoadArt
extends VillageArt
## Small hand-built motifs on fixed routes. Seeded texture only, no random collision layout.
const PALETTES := {
	"jura":[0x73a352,0x87b855,0x62974b,0xb7d86e,0x365442],
	"fire":[0x693946,0x814248,0x543549,0xf19b56,0x2b2334],
	"forge":[0x586478,0x788193,0x4d596b,0xb3ad9c,0x21293e],
	"marsh":[0x408481,0x549885,0x337175,0x9ec97a,0x183b4a],
	"ash":[0x705451,0x82624e,0x543f45,0xb88655,0x2b2639],
	"hall":[0x935339,0xa66543,0x7f4534,0xe7b568,0x412c36]
}


func torch(x: int,y: int) -> void:
	oval(x,y,11,4,0x462e38)
	r(x-3,y-22,6,23,DARK)
	r(x-2,y-22,2,21,LIT)
	r(x-8,y-25,16,7,DARK)
	r(x-6,y-24,12,2,LIT)
	for i in 15:
		var k := 1+int(i*0.43)
		r(x-k+int(sin(i*.6)*2),y-40+i,k*2,1,0xe34d32)
		r(x-k/2,y-35+i*2/3,k,1,SUN)


func arch(x: int,y: int) -> void:
	for side in [-1,1]:
		var a: int = x+side*43
		r(a-15,y-83,30,84,DARK)
		for i in 7:
			r(a-13,y-i*11-11,26,10,0x63748a)
			r(a-11,y-i*11-10,7,9,0x8591a0)
		r(a-17,y-84,34,10,DARK)
		r(a-16,y-81,32,3,LIT)
		r(a-7,y-68,14,34,0x992f3e)
		r(a-1,y-63,2,22,SUN)
		torch(a,y+2)
	r(x-33,y-82,66,71,DARK)
	for i in 14:
		r(x-32+i*5,y-76,2,62,0x423e51)
	for i in 3:
		r(x-34,y-77+i*23,68,4,0x676274)
	r(x-54,y-94,108,15,DARK)
	r(x-53,y-92,106,4,LIT)
	for j in 11:
		r(x-j,y-104+j,2*j+1,2,SUN)


func paving(x: int,y: int,c: Array) -> void:
	for n in 4:
		for i in 2:
			r(x+i*16,y+n*8,16,8,c[2])
			r(x+i*16+1,y+n*8+1,15,7,c[0])
			r(x+i*16+1,y+n*8+1,15,1,c[1])


static func bend(x: int) -> int:
	# Gentle curves ease out at the entry marker. The central corridor stays clear.
	return roundi(sin((x-80)*0.018)*15 + sin((x-80)*0.037)*6)


func paint(plan: PackedStringArray,theme: String,id: String) -> ImageTexture:
	var w := plan[0].length()*32
	var h := plan.size()*32
	var y0 := int(h/64)*32+16
	canvas(w,h,absi(id.hash()))
	var c: Array = PALETTES[theme]
	r(0,0,w,h,c[0])
	for i in int(w*h/90):
		oval(rng.randi()%w,rng.randi()%h,3+rng.randi()%11,1+rng.randi()%4,pick([c[1],c[2]]))
	for i in int(w*h/32):
		r(rng.randi()%w,rng.randi()%h,1+rng.randi()%5,1,pick([c[1],c[2],c[3]]))
	if theme=="jura":
		for x in range(32,w-32,2):
			var y := y0+bend(x)
			var half := 18+int(3*cos(x*0.077))+rng.randi_range(0,2)
			r(x,y-half-2,2,half*2+4,0xb6af59)
			r(x,y-half,2,half*2,0xdca75e)
			r(x,y-half+4,2,half*2-8,0xe7b870)
			for dot in 3:
				r(x,y+rng.randi_range(-half,half),rng.randi_range(2,5),1,pick([0xd9a95e,0xf4c77e,0xe3ac60]))
			if x%18==0:
				r(x,y-8,5,2,0xc89158)
				r(x+7,y+8,5,2,0xc89158)
		for x in range(70,w-48,82):
			flowers(x,y0+bend(x)-25)
			flowers(x+28,y0+bend(x+28)+29)
	if theme=="marsh":
		for x in range(32,w-32,12):
			var center := y0+bend(x)
			r(x,center-25,11,51,LOG)
			r(x+1,center-24,9,49,BARK)
			r(x+1,center-24,2,49,LIT)
			for y in [center-20,center+20]:
				r(x+4,y,2,2,DARK)
	if theme in ["fire","ash"]:
		for i in 4:
			var radius := 46+i*23
			for n in 300:
				var a := Vector2.from_angle(n*TAU/300)
				r(w/2+roundi(a.x*radius),y0+roundi(a.y*radius*.72),3,2,c[3])
	for j in plan.size():
		for i in plan[j].length():
			var x := 32*i
			var y := 32*j
			var mark := plan[j][i]
			if theme in ["hall","forge"]:
				paving(x,y,c)
				if abs(y+16-y0)<=32:
					r(x,y,32,32,0x813544)
					if abs(y+16-y0)==32:
						r(x,y+15,32,2,LIT)
						r(x+12,y+12,8,8,SUN)
			if mark=="g":
				post(x+6,y+29,26)
				for k in 4:
					r(x+18,y+k*8,12,2,0xc0f0a5)
			if mark=="~":
				r(x,y,32,32,0x265d74 if theme!="fire" else 0xe84d28)
				for k in 10:
					r(x+rng.randi()%22,y+rng.randi()%32,9,2,pick([0x43869a,0x7bc0b5]) if theme!="fire" else pick([0xff9042,SUN]))
			if mark in ["#","C"]:
				if theme in ["jura","marsh"]:
					tree(x+15,y+30,18+rng.randi()%6)
				else:
					r(x,y,32,32,c[4])
					r(x+1,y+1,30,23,c[2])
					r(x+1,y+1,30,8,c[1])
					r(x+1,y+1,30,2,c[3])
					if i%4==1:
						torch(x+16,y+25)
			elif mark=="B":
				var site := "market" if id=="dwargon_market" else "smithy" if theme=="forge" else "residence"
				var tex := VillageArt.new().building(site,6,true,false,0) if theme in ["forge","hall"] else VillageArt.new().building(site,1,false,false,0)
				var src := tex.get_image()
				img.blend_rect(src,Rect2i(0,0,112,88),Vector2i(x-40,y-48))
			elif mark=="F":
				torch(x+16,y+25)
			elif mark=="A":
				arch(x+16,y+32)
			elif mark=="X":
				for k in 7:
					post(x+k*4,y+10+k%3*3,18)
				r(x,y+21,32,4,BARK)
	return ImageTexture.create_from_image(img)
