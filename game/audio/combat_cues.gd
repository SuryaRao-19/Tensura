class_name CombatCues
extends Node

const CUES := {
	"swing": [385, 85, 0.08, 0.28], "impact": [182, 48, 0.11, 0.4],
	"parry": [815, 1630, 0.18, 0.05], "warning": [156, 321, 0.34, 0.08],
	"dodge": [510, 155, 0.14, 0.35], "mend": [515, 790, 0.28, 0.0],
	"absorb": [360, 960, 0.26, 0.04], "levelup": [440, 880, 0.44, 0.0],
	"coin": [1180, 1580, 0.12, 0.0], "synergy": [240, 1020, 0.22, 0.18],
	"guard": [220, 110, 0.10, 0.22]
}
const RATE := 22050
var streams := {}
var players: Array[AudioStreamPlayer] = []
var index := 0


func _ready() -> void:
	for i in 4:
		var channel := AudioStreamPlayer.new()
		channel.bus = "SFX"
		channel.volume_db = -11
		add_child(channel)
		players.append(channel)
	for id: String in CUES:
		streams[id] = synthesize(CUES[id])


func play(id: String) -> void:
	var channel := players[index]
	index = (index + 1) % players.size()
	channel.stream = streams[id]
	channel.play()


static func synthesize(params: Array) -> AudioStreamWAV:
	var wav := AudioStreamWAV.new()
	wav.mix_rate = RATE
	wav.format = AudioStreamWAV.FORMAT_16_BITS
	var frames := int(params[2] * RATE)
	var samples := PackedByteArray()
	samples.resize(frames*2)
	var phase := 0.0
	var noise := RandomNumberGenerator.new()
	noise.seed = 118
	for i in frames:
		var t := float(i)/frames
		var amplitude := minf(1, t*25) * (1-t)*(1-t)
		phase += TAU * lerpf(params[0], params[1], t) / RATE
		var value := lerpf(sin(phase), noise.randf_range(-1,1), params[3])
		samples.encode_s16(i*2, roundi(amplitude * value * 31000))
	wav.data = samples
	return wav
