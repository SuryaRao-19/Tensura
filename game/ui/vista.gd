extends Node2D
## An original, non-story title vista. Cache the terrain in the canvas draw list.

var rng := RandomNumberGenerator.new()


func block(x: int, y: int, w: int, h: int, ink: String) -> void:
	draw_rect(Rect2i(x, y, w, h), Color(ink))


func pine(x: int, base: int, h: int, ink: String) -> void:
	block(x, base - h, 1, h, ink)
	for i in range(1, h - 1):
		var width := int(i * 0.21 * (0.55 + float(i % 5) / 8.0))
		block(x - width, base - h + i, width * 2 + 1, 1, ink)


func _ridge(layer: int, ink: String, top: int, relief: int) -> void:
	var jitter := 0.0
	for x in range(480):
		jitter = clampf(jitter * 0.96 + rng.randf_range(-1.2, 1.2), -6, 6)
		var wave := sin(x * 0.027 + layer * 3) + 0.4 * cos(x * 0.074 + layer)
		var y := top + int(wave * relief + jitter + 10 * sin(x * 0.012 - 2))
		block(x, y, 1, 168 - y, ink)
		if layer > 0 and rng.randf() < 0.34:
			pine(x, y + 2, rng.randi_range(4, 4 + layer * 4), ink)


func _tower(x: int, y: int, radius: int) -> void:
	block(x - radius, y, radius * 2, 159 - y, "224169")
	block(x - radius, y, 2, 159 - y, "517e97")
	for i in range(radius * 3):
		var width := int(i / 3.0) + 1
		block(x - width, y - radius * 3 + i, width * 2, 1, "1a345d")
	block(x, y - radius * 3 - 7, 1, 8, "213965")
	block(x + 1, y - radius * 3 - 7, 6, 2, "ff8c77")
	for window in range(y + 3, 151, 7):
		block(x - 1, window, 1, 3, "ffdb8e")


func _crystal(x: int, y: int, h: int, slope: float) -> void:
	for i in range(h):
		var width := int(minf(h * 0.14, (h - i) * 0.38))
		var mid := x + int(slope * i)
		block(mid - width, y - i, width + 1, 1, "29aab7")
		block(mid + 1, y - i, width, 1, "34628e")
		block(mid - width, y - i, 1, 1, "afffea")
		if i > h * 0.67:
			block(mid, y - i, 1, 1, "7bf4df")


func _draw() -> void:
	rng.seed = 410
	for y in range(0, 168, 4):
		var sky := Color("111839").lerp(Color("51cbd1"), y / 124.0)
		if y > 124:
			sky = Color("51cbd1").lerp(Color("ffdc9f"), (y - 124) / 40.0)
		draw_rect(Rect2i(0, y, 480, 4), sky)
	for i in range(185):
		var x := rng.randi_range(20, 467)
		var y := rng.randi_range(5, 95)
		block(x, y, 1, 1, "b2eced")
		if i % 17 == 0:
			block(x - 1, y, 3, 1, "fff0bc")
			block(x, y - 2, 1, 5, "fff0bc")
	for radius in [58, 49, 42, 38, 34]:
		for v in range(-radius, radius + 1):
			var chord := int(sqrt(float(radius * radius - v * v)))
			block(344 - chord, 83 + v, chord * 2 + 1, 1, "ffefbe" if radius == 34 else "87ffe821")
	for i in range(40):
		var x := rng.randi_range(190, 475)
		var y := rng.randi_range(64, 132)
		block(x, y, rng.randi_range(6, 66), rng.randi_range(1, 3), "cdfbde60")
	_ridge(0, "6399aa", 115, 17)
	_ridge(1, "417799", 131, 13)
	_ridge(2, "2d597e", 143, 9)
	_tower(328, 133, 4)
	_tower(337, 124, 5)
	_tower(348, 112, 6)
	_tower(358, 131, 5)
	_tower(368, 139, 3)
	for x in range(286, 413):
		var y := 148 + int(pow((x - 349) / 16.0, 2)) + rng.randi_range(-1, 1)
		block(x, y, 1, 168 - y, "172e50")
		if x % 3 == 0 and abs(x - 348) > 18:
			pine(x, y + 2, rng.randi_range(6, 15), "172e50")
	for x in range(301, 387, 5):
		block(x, rng.randi_range(154, 162), 2, 1, "ffbd74")
	for y in range(168, 270, 3):
		draw_rect(Rect2i(0, y, 480, 3), Color("38879b").lerp(Color("0c2043"), (y - 168) / 96.0))
		for i in range(16):
			var x := rng.randi_range(180, 470)
			block(x, y + i % 3, rng.randi_range(2, 19), 1, "236485")
		for i in range(3):
			var x := 342 + int(rng.randfn(0, 8 + (y - 168) * 0.19))
			block(x, y + i, rng.randi_range(1, 10), 1, "ffda91" if y < 192 else "64c2bf")
	for side in [0, 1]:
		for i in range(190):
			var x := i + 155 if side == 0 else 480 - i
			var y := 156 + int(i * 0.23) + int(sin(i * 0.07) * 3)
			if i < 130:
				block(x, y, 1, 2, "143052")
				if i < 100 and i % 3 == 0:
					pine(x, y, rng.randi_range(9, 39) - i / 4, "102545")
	# Chisel the mouth of the cave and its stepped foreground ledge.
	for x in range(480):
		var left := clampf((x - 215) / 87.0, 0.0, 1.0)
		var right := maxf(0, (x - 398) / 77.0)
		var rough := int(4 * sin(x * 0.12) + 2 * sin(x * 0.57))
		var ceiling := clampi(43 - int(left * 60) + int(125 * right * right) + rough, 0, 270)
		var floor_y := 213 + int(34 * left) - int(55 * right) + rough
		block(x, 0, 1, ceiling, "0b1730")
		block(x, floor_y, 1, 270 - floor_y, "09142b")
		block(x, floor_y, 1, rng.randi_range(1, 5), "1e5063")
		if x % 5 == 0 and ceiling > 6:
			var tip := rng.randi_range(3, 30)
			for j in range(tip):
				block(x, ceiling + j - 4, 1 + int(7.0 * (tip - j) / tip), 1, "0b1730")
	for i in range(305):
		var alpha := 1.0 - smoothstep(150, 305, i)
		draw_rect(Rect2i(i, 0, 1, 270), Color(0.035, 0.078, 0.169, alpha))
	for crystal in [[431, 229, 30, -0.47], [445, 227, 61, 0.18], [450, 230, 36, 0.59],
			[264, 240, 28, -0.26], [267, 240, 17, 0.36], [405, 241, 17, -0.17]]:
		_crystal(crystal[0], crystal[1], crystal[2], crystal[3])
	for i in range(115):
		var x := rng.randi_range(197, 482)
		var y := 243 + int(7 * sin(x * 0.048)) + rng.randi_range(-4, 11)
		block(x, y, rng.randi_range(4, 23), 18, "09142b")
		block(x, y, rng.randi_range(1, 6), 1, "24425a")
