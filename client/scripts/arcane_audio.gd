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
var _steps: AudioStreamPlayer
var _ritual: AudioStreamPlayer
var _step_variant := 0

func _ready() -> void:
	for key in ["wind", "cast", "impact", "fracture", "crystal", "footstep_1", "footstep_2", "landing", "hit_fire", "hit_water", "hit_thunder", "hit_rock", "hit_ice", "hit_gravity", "hit_wind", "hit_light", "ritual_meteorfall", "ritual_astral_shift", "ritual_frost_age"]:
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
	_steps = AudioStreamPlayer.new()
	add_child(_steps)
	_ritual=AudioStreamPlayer.new()
	_ritual.volume_db=-10.0
	add_child(_ritual)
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
	stop_feedback()

func stop_feedback() -> void:
	_ritual.stop()
	_steps.stop()
	_caster.stop()
	for player in _voices:
		player.stop()

func cast() -> void:
	_caster.pitch_scale = randf_range(0.94, 1.08)
	_caster.play()

## A dedicated quiet local voice cannot steal a spell's spatial impact channel.
func footstep() -> void:
	_step_variant = 1 - _step_variant
	_steps.stream = _bank["footstep_1" if _step_variant == 0 else "footstep_2"]
	_steps.volume_db = -20.0
	_steps.pitch_scale = randf_range(0.94, 1.07)
	_steps.play()

func landing(strength: float) -> void:
	_steps.stream = _bank.landing
	_steps.volume_db = lerpf(-22.0, -14.0, clampf(strength, 0.0, 1.0))
	_steps.pitch_scale = 1.0
	_steps.play()

func ritual(id:String) -> void:
	var key:="ritual_"+id
	if _bank.has(key):
		_ritual.stream=_bank[key]
		_ritual.play()


func spell_impact(id:String,pos:Vector3) -> void:
	var key:="hit_"+Data.element_of(id)
	var spell:=Data.spell(id)
	var small:=spell.has("multi") or id=="wind_gust"
	var large: bool=id=="fire_meteor" or spell.get("type","")=="nova"
	world(key if _bank.has(key) else "impact",pos,-12.0 if small else -5.0 if large else -8.5,1.15 if small else 0.86 if large else 1.0)


func world(key: String, pos: Vector3, gain:float=-7.0, pitch:float=1.0) -> void:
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
	player.volume_db=gain
	player.pitch_scale = randf_range(0.94, 1.06)*pitch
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
	if is_instance_valid(_steps):
		_steps.stop()
		_steps.stream = null
	if is_instance_valid(_ritual):
		_ritual.stop()
		_ritual.stream=null
	_voices.clear()
	_bank.clear()
