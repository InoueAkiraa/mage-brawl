extends Control
## Reusable decorative title. Put inside any existing menu or Container.
## No input interception, external dependencies or autoloads.

@export var logo_texture: Texture2D
@export var economy_mode: bool = false
@export var audio_bus: StringName = &"Master"
@export_range(0.0, 1.0) var sound_level: float = 0.8
@export_range(0.0, 20.0) var float_pixels: float = 5.0
@export_range(0.0, 24.0) var parallax_pixels: float = 8.0
@export_range(0, 70) var particle_count: int = 34
@export_range(0.0, 1.0) var effects_strength: float = 0.8
@export var reduced_motion: bool = false
@export var play_intro: bool = true
@export var play_intro_sound: bool = false
@export var show_aura: bool = true
@export var enable_sheen: bool = true

const SHEEN = preload("res://arcano_menu/shaders/gold_sheen.gdshader")
const AURA = preload("res://arcano_menu/assets/aura.png")
const LOGO_FULL = "res://arcano_menu/assets/logo.png"
const LOGO_LITE = "res://arcano_menu/assets/logo_lite.png"
const CHIME = preload("res://arcano_menu/assets/arcane_intro.wav")
var _logo: TextureRect
var _material: ShaderMaterial
var _sound: AudioStreamPlayer
var _clock: float = 0.0
var _entrance: float = 1.0
var _tween: Tween
var _offset: Vector2
var _seeds: Array[Vector4] = []
var _suspended := false
var _normal_particle_count := 34
var _normal_parallax := 8.0
var _normal_sheen := true
var _custom_logo: Texture2D

func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_logo = $Logo
	_custom_logo = logo_texture
	_normal_particle_count = particle_count
	_normal_parallax = parallax_pixels
	_normal_sheen = enable_sheen
	_apply_quality()
	_logo.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	_logo.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	_logo.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_logo.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR
	_material = ShaderMaterial.new()
	_material.shader = SHEEN
	_logo.material = _material
	_sound = AudioStreamPlayer.new()
	_sound.stream = CHIME
	_sound.bus = audio_bus if AudioServer.get_bus_index(audio_bus) >= 0 else &"Master"
	_sound.volume_db = -15.0 + linear_to_db(maxf(sound_level, 0.001))
	add_child(_sound)
	var rng := RandomNumberGenerator.new()
	rng.seed = 468913
	for i in range(70):
		_seeds.append(Vector4(rng.randf(), rng.randf(), rng.randf(), rng.randf()))
	resized.connect(_layout)
	visibility_changed.connect(_visibility_updated)
	_layout()
	if play_intro:
		replay_intro()
	_visibility_updated()

func _exit_tree() -> void:
	if _tween and _tween.is_valid():
		_tween.kill()
	_tween = null
	if is_instance_valid(_sound):
		_sound.stop()
		_sound.stream = null

func _visibility_updated() -> void:
	var active := is_visible_in_tree() and not _suspended
	set_process(active and not reduced_motion)
	if not active:
		_finish_intro()
		if is_instance_valid(_sound):
			_sound.stop()


func _finish_intro() -> void:
	if _tween and _tween.is_valid():
		_tween.kill()
	_tween = null
	_entrance = 1.0
	_layout()


func set_suspended(enabled: bool) -> void:
	_suspended = enabled
	_visibility_updated()


func set_reduced_motion(enabled: bool) -> void:
	reduced_motion = enabled
	if enabled:
		_offset = Vector2.ZERO
		_clock = 0.0
		_finish_intro()
	_visibility_updated()


func _apply_quality() -> void:
	if economy_mode:
		logo_texture = load(LOGO_LITE)
		particle_count = mini(_normal_particle_count, 14)
		parallax_pixels = 0.0
		enable_sheen = false
	else:
		logo_texture = _custom_logo if _custom_logo else load(LOGO_FULL)
		particle_count = _normal_particle_count
		parallax_pixels = _normal_parallax
		enable_sheen = _normal_sheen
	_logo.texture = logo_texture


func set_economy_mode(enabled: bool) -> void:
	economy_mode = enabled
	if is_instance_valid(_logo):
		_apply_quality()
		_layout()


func set_sound_level(level: float) -> void:
	sound_level = clampf(level, 0.0, 1.0)
	if is_instance_valid(_sound):
		_sound.volume_db = -15.0 + linear_to_db(maxf(sound_level, 0.001))
		if sound_level <= 0.0:
			_sound.stop()


func set_sound_enabled(enabled: bool) -> void:
	play_intro_sound = enabled
	if not enabled and is_instance_valid(_sound):
		_sound.stop()

func replay_intro() -> void:
	if not is_node_ready():
		return
	if _tween and _tween.is_valid():
		_tween.kill()
	_clock = 0.0
	if reduced_motion or _suspended or not is_visible_in_tree():
		_entrance = 1.0
		_layout()
		return
	_entrance = 0.0
	_set_entrance(0.0)
	_tween = create_tween()
	_tween.tween_method(_set_entrance, 0.0, 1.0, 0.95).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
	if play_intro_sound and sound_level > 0.0:
		_sound.play()

func _set_entrance(value: float) -> void:
	_entrance = value
	_layout()

func _process(delta: float) -> void:
	if reduced_motion:
		return
	if not reduced_motion:
		_clock += delta
		var viewport_size := get_viewport_rect().size
		var pointer := get_viewport().get_mouse_position()
		var relative := ((pointer - viewport_size * 0.5) / (viewport_size * 0.5).max(Vector2.ONE)).clamp(-Vector2.ONE, Vector2.ONE)
		var target := relative * parallax_pixels
		target.y += sin(_clock * 1.45) * float_pixels
		_offset = _offset.lerp(target, 1.0 - exp(-delta * 4.0))
	else:
		_offset = Vector2.ZERO
	_layout()

func _layout() -> void:
	if not is_instance_valid(_logo) or not is_instance_valid(_material):
		return
	var bounds := size * 0.86
	var ratio := logo_texture.get_size().aspect() if logo_texture else 1.65
	var w := minf(bounds.x, bounds.y * ratio)
	var logo_size := Vector2(w, w / ratio)
	var factor := lerpf(0.91, 1.0, _entrance)
	_logo.size = logo_size
	_logo.pivot_offset = logo_size * 0.5
	_logo.scale = Vector2.ONE * factor
	_logo.position = (size - logo_size) * 0.5 + _offset + Vector2(0.0, (1.0 - _entrance) * 19.0)
	_logo.modulate.a = _entrance
	var cyc := fmod(_clock + 1.4, 6.5)
	var phase := -0.25 + ((cyc - 3.9) / 1.6) * 1.6
	var intensity := 0.0
	if enable_sheen and not reduced_motion and not _suspended and cyc > 3.9 and cyc < 5.5:
		intensity = sin((cyc - 3.9) / 1.6 * PI) * effects_strength * 0.75
	_material.set_shader_parameter("phase", phase)
	_material.set_shader_parameter("strength", intensity)
	queue_redraw()

func _draw() -> void:
	if not show_aura or not is_instance_valid(_logo):
		return
	var center := size * 0.5 + _offset * 0.35
	var half := _logo.size * 0.5
	var alpha := _entrance * effects_strength
	var unit := minf(size.x / 760.0, size.y / 480.0)
	# Soft precomputed halo; one textured draw call, no HDR required.
	var radius := half * Vector2(1.55, 1.6)
	draw_texture_rect(AURA, Rect2(center - radius, radius * 2.0), false, Color(1, 1, 1, alpha))
	var radii := half * Vector2(1.10, 1.06)
	for ring in range(2):
		var rr := radii * (1.0 + ring * 0.08)
		var points := PackedVector2Array()
		for j in range(81):
			var a := TAU * float(j) / 80.0
			points.append(center + Vector2(cos(a), sin(a)) * rr)
		draw_polyline(points, Color(0.66, 0.35, 0.94, (0.11 - ring * 0.04) * alpha), maxf(0.7, unit), true)
	for i in range(mini(particle_count, _seeds.size())):
		var s := _seeds[i]
		var a := s.x * TAU + _clock * (0.055 + s.w * 0.12)
		var radial := 0.95 + s.y * 0.31
		var point := center + Vector2(cos(a), sin(a)) * radii * radial
		point.y += sin(_clock * 1.0 + s.x * TAU) * 8.0 * unit
		var pulse := 0.35 + 0.65 * pow(0.5 + 0.5 * sin(_clock * (0.7 + s.w) + s.z * TAU), 2.0)
		var col := Color(0.82, 0.55, 1.0, pulse * alpha * 0.75) if s.z > 0.32 else Color(1.0, 0.83, 0.47, pulse * alpha * 0.80)
		var r := maxf(0.8, (0.8 + s.w * 2.1) * unit)
		draw_circle(point, r * 4.0, Color(col.r, col.g, col.b, col.a * 0.055))
		if i % 5 == 0:
			draw_colored_polygon(PackedVector2Array([point + Vector2(0,-r*2.4), point + Vector2(r,0), point + Vector2(0,r*2.4), point + Vector2(-r,0)]), col)
		else:
			draw_circle(point, r, col)
