extends Node
## Manages audio buses, original procedural regional themes with 1s crossfade, and Sage tone.

const RATE := 11025
const CROSSFADE := 1.0
# Original harmonic progressions (Hz, step seconds, waveform mix 0=sine 1=triangle).
const THEMES := {
	"title": [[220.0, 261.6, 329.6, 392.0, 329.6, 261.6, 196.0, 246.9], 0.52, 0.25],
	"cave": [[146.8, 174.6, 220.0, 174.6, 130.8, 164.8, 196.0, 164.8], 0.65, 0.15],
	"forest": [[261.6, 329.6, 392.0, 329.6, 293.7, 349.2, 440.0, 349.2], 0.48, 0.35],
	"village": [[293.7, 370.0, 440.0, 370.0, 329.6, 392.0, 493.9, 392.0], 0.44, 0.45],
	"dwargon": [[196.0, 246.9, 293.7, 246.9, 174.6, 220.0, 261.6, 293.7], 0.42, 0.55],
	"battle": [[164.8, 196.0, 246.9, 196.0, 185.0, 220.0, 277.2, 220.0], 0.28, 0.7],
	"boss": [[130.8, 155.6, 196.0, 155.6, 123.5, 146.8, 185.0, 233.1], 0.25, 0.8],
	"finale": [[261.6, 329.6, 392.0, 523.3, 392.0, 440.0, 523.3, 587.3], 0.46, 0.3]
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
	incoming.volume_db = -12.0 if instant else -48.0
	var live_audio := AudioServer.get_driver_name() != "Dummy"
	if live_audio:
		incoming.play()
	if _fade and _fade.is_running():
		_fade.kill()
	if instant or not outgoing.playing or not live_audio or DisplayServer.get_name() == "headless":
		outgoing.stop()
		incoming.volume_db = -12.0
	else:
		_fade = create_tween().set_parallel(true)
		_fade.tween_property(incoming, "volume_db", -12.0, CROSSFADE)
		_fade.tween_property(outgoing, "volume_db", -60.0, CROSSFADE)
		_fade.chain().tween_callback(outgoing.stop)
	active_deck = next_index


func play_sage_tone() -> void:
	if AudioServer.get_driver_name() == "Dummy":
		return
	ui_player.stream = CombatCues.synthesize([880, 1320, 0.16, 0.0])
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
	var notes: Array = spec[0]
	var step_sec: float = spec[1]
	var tri_mix: float = spec[2]
	var step_frames := int(step_sec * RATE)
	var total := step_frames * notes.size()
	var data := PackedByteArray()
	data.resize(total * 2)
	var phase := 0.0
	var bass_phase := 0.0
	for n in notes.size():
		var freq: float = notes[n]
		var bass: float = notes[(n / 2) * 2] * 0.5
		for i in step_frames:
			var t := float(i) / step_frames
			var env := minf(1.0, t * 18.0) * minf(1.0, (1.0 - t) * 10.0) * 0.55 + 0.12
			phase += TAU * freq / RATE
			bass_phase += TAU * bass / RATE
			var s := sin(phase)
			var tri := 2.0 * absf(fposmod(phase / TAU, 1.0) * 2.0 - 1.0) - 1.0
			var lead := lerpf(s, tri, tri_mix)
			var sample := (lead * 0.65 + sin(bass_phase) * 0.35) * env
			data.encode_s16((n * step_frames + i) * 2, roundi(clampf(sample, -1.0, 1.0) * 18000))
	var wav := AudioStreamWAV.new()
	wav.mix_rate = RATE
	wav.format = AudioStreamWAV.FORMAT_16_BITS
	wav.loop_mode = AudioStreamWAV.LOOP_FORWARD
	wav.loop_begin = 0
	wav.loop_end = total
	wav.data = data
	return wav
