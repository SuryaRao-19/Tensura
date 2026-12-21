class_name Hd2dSprite
extends Sprite3D
## Multi-frame animated 2.5D HD-2D sprite sheet player for game/assets/hd2d_cast/.

static var _manifest: Dictionary = {}
static var _textures: Dictionary = {}

var cast_id := ""
var clip := "idle"
var frame_size := Vector2i(64, 64)
var clips: Dictionary = {}
var anim_time := 0.0
var cur_frame := 0
var one_shot_left := 0.0
var return_clip := "idle"


static func _ensure_manifest() -> void:
	if _manifest.is_empty():
		var raw := FileAccess.get_file_as_string("res://assets/hd2d_cast/manifest.json")
		if raw != "":
			var parsed: Variant = JSON.parse_string(raw)
			if parsed is Dictionary:
				_manifest = parsed


static func has_cast(id: String) -> bool:
	_ensure_manifest()
	return _manifest.has(id)


static func cast_ids() -> Array:
	_ensure_manifest()
	return _manifest.keys()


func setup(id: String, psize := 0.036) -> bool:
	_ensure_manifest()
	if not _manifest.has(id):
		return false
	cast_id = id
	var info: Dictionary = _manifest[id]
	var f: Array = info.frame
	frame_size = Vector2i(int(f[0]), int(f[1]))
	clips = info.clips
	var path := "res://assets/hd2d_cast/" + String(info.file)
	if not _textures.has(path):
		_textures[path] = load(path)
	texture = _textures[path]
	pixel_size = psize
	billboard = BaseMaterial3D.BILLBOARD_FIXED_Y
	texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
	shaded = false
	alpha_cut = SpriteBase3D.ALPHA_CUT_DISCARD
	cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
	region_enabled = true
	var first_clip := String(clips.keys()[0])
	play(first_clip)
	return true


func play(next_clip: String, force := false) -> void:
	if not clips.has(next_clip):
		return
	if clip == next_clip and not force:
		return
	clip = next_clip
	anim_time = 0.0
	cur_frame = 0
	_apply_region()


func play_once(next_clip: String, fallback := "idle") -> void:
	if not clips.has(next_clip):
		return
	var meta: Array = clips[next_clip]
	var count := int(meta[1])
	var fps := float(meta[2])
	return_clip = fallback
	one_shot_left = float(count) / maxf(1.0, fps)
	play(next_clip, true)


func _process(delta: float) -> void:
	if clips.is_empty() or not clips.has(clip):
		return
	var meta: Array = clips[clip]
	var count := int(meta[1])
	var fps := float(meta[2])
	if one_shot_left > 0.0:
		one_shot_left -= delta
		if one_shot_left <= 0.0:
			play(return_clip)
			return
	anim_time += delta * fps
	var f := int(anim_time) % maxi(1, count)
	if f != cur_frame:
		cur_frame = f
		_apply_region()


func _apply_region() -> void:
	if not clips.has(clip):
		return
	var row := int(clips[clip][0])
	region_rect = Rect2(cur_frame * frame_size.x, row * frame_size.y, frame_size.x, frame_size.y)
