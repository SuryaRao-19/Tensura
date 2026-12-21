class_name PartyArt
extends RefCounted
## Native-pixel four-facing proofs from the supplied kit. No edits to imported atlas data.

const DYES := ["5793ec","59458d","ce453d","339574","caddea","ae65c8","ff985c","27b9bf","8892ed","d1aa44"]
const TRIM := ["f1ce94","f26053","86f6d2","d0c5ff","fff6d6","8cc5f9"]
const AURAS := ["000000","69dcff","ff8c59","c899ff","82f9ad"]
const STEEL := ["e3efff","75eaff","ffa655","ff91a7","abf4aa"]
var atlas := StudyCatalog.new()
var texture: ImageTexture
var key := ""


static func direction(face: Vector2) -> int:
	return (1 if face.x<0 else 3) if absf(face.x)>absf(face.y) else (2 if face.y<0 else 0)


func portrait(c: CanvasItem, rect: Rect2, index: int, mood := 0) -> void:
	c.draw_texture_rect_region(atlas.HEADS,rect,atlas.portrait(atlas.data.studies[index],mood))


func companion(c: CanvasItem, p: Vector2, i: int, facing: int, zoom := 1, tint := Color.WHITE) -> void:
	var row: Dictionary = atlas.data.studies[PartyBook.STUDIES[i]]
	var src := atlas.view(row,facing)
	var size := Vector2(src.size)*zoom
	var dest := Rect2((p-Vector2(size.x/2,size.y)).round(),size)
	c.draw_texture_rect_region(atlas.TURNS,dest,src,tint)
	c.draw_texture_rect_region(atlas.GEAR,dest,src,tint)


func prepare(look: Dictionary, human: bool) -> void:
	var signature := str([human,look.coat,look.trim,look.scarf])
	if key==signature:
		return
	key = signature
	var row: Dictionary = atlas.data.studies[int(human)]
	var rect := atlas.view(row,0)
	rect.size.x *= 4
	var img := atlas.TURNS.get_image().get_region(rect)
	var replacements := {}
	if look.coat:
		var ramp := ["11142a","1c243f","343f62","506589"] if human else [
			"133b9e","124697","1960c8","248be8","46bbfc","3ac8ff","5ad9ff","8feaff","90f5ff","c0faff"]
		for i in ramp.size():
			var value := float(i)/(ramp.size()-1)
			var color := Color(DYES[look.coat])
			replacements[Color(ramp[i]).to_rgba32()] = color.darkened(0.70-value) if value<0.7 else color.lightened((value-0.7)*2.1)
	if human and (look.trim or look.scarf):
		for i in 3:
			var shade := Color(TRIM[look.trim]).darkened(0.22*(2-i))
			replacements[Color(["855449","c38c5d","f1ce94"][i]).to_rgba32()] = shade
	for y in img.get_height():
		for x in img.get_width():
			var code := img.get_pixel(x,y).to_rgba32()
			if replacements.has(code):
				var tint: Color = replacements[code]
				if human and look.scarf and y<31 and code in [Color("855449").to_rgba32(),Color("c38c5d").to_rgba32(),Color("f1ce94").to_rgba32()]:
					tint = Color(TRIM[look.scarf]).darkened(0.28 if code==Color("855449").to_rgba32() else 0.0)
				img.set_pixel(x,y,tint)
	texture = ImageTexture.create_from_image(img)


func player(c: CanvasItem, at: Vector2, book: PartyBook, human: bool, facing: int, zoom := 1) -> void:
	var look := book.look
	prepare(look,human)
	var row: Dictionary = atlas.data.studies[int(human)]
	var src := atlas.view(row,facing)
	var size := Vector2(src.size)
	c.draw_set_transform(at.round(),0,Vector2.ONE*zoom)
	if look.aura:
		var ink := Color(AURAS[look.aura])
		for i in 14:
			var v := Vector2.from_angle(TAU*i/14)
			var a := (v*Vector2(17,6)).round()
			c.draw_rect(Rect2(a,Vector2(3,1)),ink)
			if i%3==0:
				c.draw_rect(Rect2(a-Vector2(0,8+i%5),Vector2(1,3)),ink)
	var dest := Rect2(Vector2(-size.x/2,-size.y),size)
	if human and look.cloak:
		var fabric := Color(["000000","234567","922e45","3b7762"][look.cloak])
		for n in 19:
			var w := 7+int(n/3)
			c.draw_rect(Rect2(-w,-26+n,w*2,1),fabric.darkened(0.25 if n%5==0 else 0.0))
			c.draw_rect(Rect2(-w,-26+n,1,1),fabric.lightened(0.33))
			c.draw_rect(Rect2(w-1,-26+n,1,1),fabric.lightened(0.33))
	c.draw_texture_rect_region(texture,dest,Rect2(Vector2(src.position.x,0),size))
	if human and look.mask:
		c.draw_texture_rect_region(atlas.GEAR,dest,src)
	if human and (book.gear[0] or look.sword or (book.town and book.town.outfit[0]!="")):
		var x := [-10,-6,10,6][facing] as int
		var blade := Color(STEEL[look.sword])
		c.draw_rect(Rect2(x-2,-21,4,18),Color("10152c"))
		c.draw_rect(Rect2(x-1,-16,2,12),blade)
		c.draw_rect(Rect2(x,-15,1,11),blade.darkened(0.35))
		c.draw_rect(Rect2(x-3,-18,7,2),Color(TRIM[look.trim]))
	c.draw_set_transform(Vector2.ZERO)
