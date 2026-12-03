class_name ArcaneAudio
extends Node
## Client-only audio layer. It has no effect on networking or spell timings.
## Reusable voices are bounded; background wind is specific to the island profile.
const PATH := "res://assets/art/citadel/audio/"
const VOICES := 12
var _ambience: AudioStreamPlayer
var _caster: AudioStreamPlayer
var _bank: Dictionary = {}
var _voices: Array[AudioStreamPlayer3D] = []
var _cursor := 0

func _ready() -> void:
	for key in ["wind", "cast", "impact", "fracture", "crystal"]:
		_bank[key] = load(PATH + key + ".wav") as AudioStream
	_ambience = AudioStreamPlayer.new()
	_ambience.volume_db = -18.0
	var clip := (_bank.wind as AudioStreamWAV).duplicate() as AudioStreamWAV
	clip.loop_mode = AudioStreamWAV.LOOP_FORWARD
	clip.loop_begin = 0
	clip.loop_end = roundi(clip.get_length() * clip.mix_rate)
	_ambience.stream = clip
	add_child(_ambience)
	_caster = AudioStreamPlayer.new()
	_caster.stream = _bank.cast
	_caster.volume_db = -10.0
	add_child(_caster)
	for i in VOICES:
		var player := AudioStreamPlayer3D.new()
		player.unit_size = 7.0
		player.max_distance = 55.0
		player.volume_db = -7.0
		add_child(player)
		_voices.append(player)

func set_arena(id: String) -> void:
	if id == "island":
		if not _ambience.playing:
			_ambience.play()
	else:
		_ambience.stop()
	for player in _voices:
		player.stop()

func cast() -> void:
	_caster.pitch_scale = randf_range(0.94, 1.08)
	_caster.play()

func world(key: String, pos: Vector3) -> void:
	if not _bank.has(key):
		return
	var player := _voices[_cursor]
	for i in VOICES:
		var candidate := _voices[(_cursor + i) % VOICES]
		if not candidate.playing:
			player = candidate
			break
	_cursor = (_cursor + 1) % VOICES
	player.stop()
	player.stream = _bank[key]
	player.global_position = pos
	player.pitch_scale = randf_range(0.89, 1.1)
	player.play()

func _exit_tree() -> void:
	# Release playback references explicitly before the audio server shuts down.
	if is_instance_valid(_ambience):
		_ambience.stop()
		_ambience.stream = null
	if is_instance_valid(_caster):
		_caster.stop()
		_caster.stream = null
	for player in _voices:
		if is_instance_valid(player):
			player.stop()
			player.stream = null
	_voices.clear()
	_bank.clear()
