extends Node
## Manages audio buses, lush multi-layer procedural JRPG themes (1s crossfade), and Sage tone.

const RATE := 22050
const CROSSFADE := 1.0
# Rich chord progressions + melody + tempo + timbre mix (100% original offline synthesis).
const THEMES := {
	"title": [
		[[220.0, 261.6, 329.6], [196.0, 246.9, 293.7], [174.6, 220.0, 261.6], [164.8, 246.9, 329.6]],
		[440.0, 523.3, 493.9, 392.0, 349.2, 440.0, 493.9, 659.3],
		0.62, 0.25
	],
	"cave": [
		[[146.8, 174.6, 220.0], [130.8, 164.8, 196.0], [116.5, 146.8, 174.6], [110.0, 164.8, 220.0]],
		[293.7, 349.2, 329.6, 261.6, 233.1, 293.7, 329.6, 220.0],
		0.72, 0.15
	],
	"forest": [
		[[261.6, 329.6, 392.0], [220.0, 261.6, 329.6], [174.6, 220.0, 261.6], [196.0, 246.9, 293.7]],
		[523.3, 659.3, 587.3, 440.0, 349.2, 440.0, 493.9, 392.0],
		0.56, 0.32
	],
	"village": [
		[[293.7, 370.0, 440.0], [246.9, 293.7, 370.0], [196.0, 246.9, 293.7], [220.0, 277.2, 329.6]],
		[587.3, 740.0, 659.3, 587.3, 493.9, 587.3, 659.3, 554.4],
		0.50, 0.42
	],
	"dwargon": [
		[[196.0, 246.9, 293.7], [174.6, 220.0, 261.6], [146.8, 196.0, 246.9], [164.8, 220.0, 261.6]],
		[392.0, 493.9, 440.0, 349.2, 293.7, 392.0, 440.0, 523.3],
		0.48, 0.50
	],
	"battle": [
		[[164.8, 196.0, 246.9], [146.8, 174.6, 220.0], [130.8, 164.8, 196.0], [123.5, 164.8, 196.0]],
		[329.6, 392.0, 493.9, 349.2, 392.0, 523.3, 493.9, 659.3],
		0.30, 0.72
	],
	"boss": [
		[[130.8, 155.6, 196.0], [123.5, 146.8, 185.0], [116.5, 146.8, 174.6], [110.0, 146.8, 196.0]],
		[261.6, 311.1, 392.0, 369.9, 349.2, 293.7, 311.1, 466.2],
		0.26, 0.82
	],
	"finale": [
		[[261.6, 329.6, 392.0], [220.0, 261.6, 329.6], [246.9, 293.7, 392.0], [293.7, 370.0, 440.0]],
		[523.3, 659.3, 784.0, 659.3, 587.3, 659.3, 784.0, 880.0],
		0.52, 0.30
	]
}
var decks: Array[AudioStreamPlayer] = []
var ui_player: AudioStreamPlayer
var active_deck := 0
var current_theme := ""
var themes := {}
var _fade: Tween


func _ready() -> void:
	for bus: String in ["Music", "SFX", "UI"]:
		if AudioServer.get_bus_index(bus) < 0:
			AudioServer.add_bus()
			AudioServer.set_bus_name(AudioServer.bus_count - 1, bus)
	for i in 2:
		var deck := AudioStreamPlayer.new()
		deck.bus = "Music"
		deck.volume_db = -80.0
		add_child(deck)
		decks.append(deck)
	ui_player = AudioStreamPlayer.new()
	ui_player.bus = "UI"
	ui_player.volume_db = -14.0
	add_child(ui_player)
	EventBus.volume_changed.connect(_sync_master)
	EventBus.presentation_changed.connect(_sync_channels)
	_sync_master(Settings.volume)
	_sync_channels()


func _exit_tree() -> void:
	if _fade and _fade.is_running():
		_fade.kill()
	for deck in decks:
		deck.stop()
		deck.stream = null
	if ui_player:
		ui_player.stop()
		ui_player.stream = null
	themes.clear()


func _sync_master(percent: int) -> void:
	AudioServer.set_bus_mute(0, percent == 0)
	AudioServer.set_bus_volume_linear(0, clampf(percent / 100.0, 0.0, 1.0))


func _sync_channels() -> void:
	var levels := {"Music": Settings.music_volume, "SFX": Settings.sfx_volume, "UI": Settings.ui_volume}
	for bus_name: String in levels:
		var idx := AudioServer.get_bus_index(bus_name)
		if idx >= 0:
			var v: int = levels[bus_name]
			AudioServer.set_bus_mute(idx, v == 0)
			AudioServer.set_bus_volume_linear(idx, clampf(v / 100.0, 0.0, 1.0))


func _ensure_theme(id: String) -> AudioStreamWAV:
	if not themes.has(id):
		themes[id] = synthesize_loop(THEMES[id])
	return themes[id]


func play_theme(id: String, instant := false) -> void:
	if id not in THEMES or id == current_theme:
		return
	current_theme = id
	var next_index := 1 - active_deck
	var incoming := decks[next_index]
	var outgoing := decks[active_deck]
	incoming.stream = _ensure_theme(id)
	incoming.volume_db = -11.0 if instant else -48.0
	var live_audio := AudioServer.get_driver_name() != "Dummy"
	if live_audio:
		incoming.play()
	if _fade and _fade.is_running():
		_fade.kill()
	if instant or not outgoing.playing or not live_audio or DisplayServer.get_name() == "headless":
		outgoing.stop()
		incoming.volume_db = -11.0
	else:
		_fade = create_tween().set_parallel(true)
		_fade.tween_property(incoming, "volume_db", -11.0, CROSSFADE)
		_fade.tween_property(outgoing, "volume_db", -60.0, CROSSFADE)
		_fade.chain().tween_callback(outgoing.stop)
	active_deck = next_index


func play_sage_tone() -> void:
	if AudioServer.get_driver_name() == "Dummy":
		return
	ui_player.stream = CombatCues.synthesize([880, 1320, 0.16, 0.0])
	ui_player.play()


func play_ui_confirm() -> void:
	if AudioServer.get_driver_name() == "Dummy":
		return
	ui_player.stream = CombatCues.synthesize([660, 990, 0.075, 0.0])
	ui_player.play()


static func theme_for_map(map_id: String, is_boss := false, in_combat := false) -> String:
	if is_boss:
		return "boss"
	if in_combat:
		return "battle"
	if map_id in ["cave_entry", "cave_pool", "cave_depths", "veldora_chamber", "serpent_pit"]:
		return "cave"
	if map_id in ["goblin_village"]:
		return "village"
	if map_id in ["dwargon_gate", "dwargon_market", "smithy"]:
		return "dwargon"
	if map_id in ["council", "modern_world"]:
		return "finale" if map_id == "council" else "title"
	return "forest"


static func synthesize_loop(spec: Array) -> AudioStreamWAV:
	var chords: Array = spec[0]
	var melody: Array = spec[1]
	var step_sec: float = spec[2]
	var tri_mix: float = spec[3]
	var step_frames := int(step_sec * RATE)
	var total := step_frames * melody.size()
	var data := PackedByteArray()
	data.resize(total * 2)
	var pad_p0 := 0.0
	var pad_p1 := 0.0
	var pad_p2 := 0.0
	var lead_p := 0.0
	var bass_p := 0.0
	var delay_buf := PackedFloat32Array()
	var delay_len := int(RATE * 0.22)
	delay_buf.resize(delay_len)
	var delay_idx := 0
	for n in melody.size():
		var chord: Array = chords[(n / 2) % chords.size()]
		var f0: float = chord[0]
		var f1: float = chord[1]
		var f2: float = chord[2]
		var m_freq: float = melody[n]
		var b_freq: float = f0 * 0.5
		for i in step_frames:
			var t := float(i) / step_frames
			var lead_env := minf(1.0, t * 24.0) * pow(1.0 - t, 1.35)
			var pad_env := 0.72 + 0.28 * sin(TAU * (float(n * step_frames + i) / total))
			pad_p0 += TAU * f0 / RATE
			pad_p1 += TAU * (f1 * 1.003) / RATE
			pad_p2 += TAU * (f2 * 0.997) / RATE
			lead_p += TAU * m_freq / RATE
			bass_p += TAU * b_freq / RATE
			var pad := (sin(pad_p0) + sin(pad_p1) * 0.8 + sin(pad_p2) * 0.7) * 0.16 * pad_env
			var s_lead := sin(lead_p)
			var tri_lead := 2.0 * absf(fposmod(lead_p / TAU, 1.0) * 2.0 - 1.0) - 1.0
			var lead := lerpf(s_lead, tri_lead, tri_mix) * 0.34 * lead_env
			var bass := sin(bass_p) * 0.24 * (0.65 + 0.35 * (1.0 - t))
			var wet := delay_buf[delay_idx] * 0.28
			var sample := pad + lead + bass + wet
			delay_buf[delay_idx] = lead + pad * 0.35 + wet * 0.45
			delay_idx = (delay_idx + 1) % delay_len
			data.encode_s16((n * step_frames + i) * 2, roundi(clampf(sample, -1.0, 1.0) * 21000))
	var wav := AudioStreamWAV.new()
	wav.mix_rate = RATE
	wav.format = AudioStreamWAV.FORMAT_16_BITS
	wav.loop_mode = AudioStreamWAV.LOOP_FORWARD
	wav.loop_begin = 0
	wav.loop_end = total
	wav.data = data
	return wav
