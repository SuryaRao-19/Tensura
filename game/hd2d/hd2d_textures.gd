class_name Hd2dTextures
extends RefCounted
## Procedural crisp pixel-art PBR textures (albedo + normal map) and character billboards.


static func stone_floor() -> Dictionary:
	var size := 64
	var alb := Image.create_empty(size, size, false, Image.FORMAT_RGBA8)
	var nrm := Image.create_empty(size, size, false, Image.FORMAT_RGBA8)
	var rng := RandomNumberGenerator.new()
	rng.seed = 2026
	for y in size:
		for x in size:
			var mortar := (y % 16 == 0) or ((x + ((y / 16) % 2) * 16) % 32 == 0)
			var bevel_t := (y % 16 == 1)
			var bevel_b := (y % 16 == 15)
			var n := rng.randf_range(-0.045, 0.045)
			var col := Color(0.11 + n, 0.13 + n, 0.19 + n, 1.0)
			var nv := Vector3(0.0, 0.0, 1.0)
			if mortar:
				col = Color(0.045, 0.055, 0.085, 1.0)
				nv = Vector3(0.0, -0.35, 0.9)
			elif bevel_t:
				col = col.lightened(0.18)
				nv = Vector3(0.0, -0.5, 0.85)
			elif bevel_b:
				col = col.darkened(0.18)
				nv = Vector3(0.0, 0.5, 0.85)
			elif rng.randf() < 0.028:
				col = col.lerp(Color(0.28, 0.24, 0.45), 0.35)
			alb.set_pixel(x, y, col)
			nv = nv.normalized()
			nrm.set_pixel(x, y, Color(nv.x * 0.5 + 0.5, nv.y * 0.5 + 0.5, nv.z * 0.5 + 0.5, 1.0))
	return {
		"albedo": ImageTexture.create_from_image(alb),
		"normal": ImageTexture.create_from_image(nrm)
	}


static func cliff_wall() -> Dictionary:
	var size := 64
	var alb := Image.create_empty(size, size, false, Image.FORMAT_RGBA8)
	var nrm := Image.create_empty(size, size, false, Image.FORMAT_RGBA8)
	var rng := RandomNumberGenerator.new()
	rng.seed = 4049
	for y in size:
		var band := sin(y * 0.38) * 0.04
		for x in size:
			var crack := ((x + int(sin(y * 0.3) * 3.0)) % 24 == 0) and y > 6 and y < 56
			var grain := rng.randf_range(-0.04, 0.04) + band
			var col := Color(0.09 + grain, 0.11 + grain, 0.17 + grain * 1.1, 1.0)
			var nv := Vector3(sin(x * 0.4) * 0.18, cos(y * 0.35) * 0.24, 0.95).normalized()
			if crack:
				col = Color(0.03, 0.04, 0.07, 1.0)
				nv = Vector3(-0.6, 0.0, 0.8).normalized()
			elif y < 8:
				col = col.lerp(Color(0.16, 0.32, 0.30), 0.35)
			alb.set_pixel(x, y, col)
			nrm.set_pixel(x, y, Color(nv.x * 0.5 + 0.5, nv.y * 0.5 + 0.5, nv.z * 0.5 + 0.5, 1.0))
	return {
		"albedo": ImageTexture.create_from_image(alb),
		"normal": ImageTexture.create_from_image(nrm)
	}


static func slime_sprite() -> ImageTexture:
	var w := 32
	var h := 28
	var img := Image.create_empty(w, h, false, Image.FORMAT_RGBA8)
	for y in h:
		for x in w:
			var nx := (float(x) - 15.5) / 11.5
			var ny := (float(y) - 18.0) / 8.8
			# Classic rounded glossy slime dome.
			var rx := nx * (1.0 + maxf(0.0, -ny) * 0.22)
			var d := rx * rx + ny * ny
			if ny > 0.72 or d > 1.08:
				continue
			if d > 0.89 or (ny > 0.62 and d > 0.55):
				img.set_pixel(x, y, Color("0c203f"))
			else:
				var rim := smoothstep(0.55, 0.92, d)
				var base := Color("2ca6f4").lerp(Color("66e8ff"), clampf(0.65 - ny * 0.45, 0.0, 1.0))
				base = base.lerp(Color("164d94"), rim * 0.65)
				# Bottom inner violet bounce.
				if ny > 0.25:
					base = base.lerp(Color("5d6df5"), (ny - 0.25) * 0.55)
				# Specular shine oval.
				var sx := (nx + 0.36) / 0.28
				var sy := (ny + 0.42) / 0.18
				if sx * sx + sy * sy < 1.0:
					base = Color("e8fbff")
				# Cute crisp slime eyes.
				if (absf(nx + 0.24) < 0.095 or absf(nx - 0.24) < 0.095) and absf(ny + 0.05) < 0.065:
					base = Color("0a1830")
				img.set_pixel(x, y, base)
	return ImageTexture.create_from_image(img)


static func soft_dot(color := Color.WHITE) -> ImageTexture:
	var size := 16
	var img := Image.create_empty(size, size, false, Image.FORMAT_RGBA8)
	for y in size:
		for x in size:
			var dx := (float(x) - 7.5) / 7.5
			var dy := (float(y) - 7.5) / 7.5
			var a := clampf(1.0 - sqrt(dx * dx + dy * dy), 0.0, 1.0)
			img.set_pixel(x, y, Color(color.r, color.g, color.b, a * a))
	return ImageTexture.create_from_image(img)
