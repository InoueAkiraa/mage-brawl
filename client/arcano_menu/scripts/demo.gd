extends Control
## Standalone showcase. Not intended to replace the actual game's menu logic.
const TITLE = preload("res://arcano_menu/scenes/ArcaneTitle.tscn")
const ATMOS = preload("res://arcano_menu/shaders/atmosphere.gdshader")
const HOVER = preload("res://arcano_menu/assets/arcane_hover.wav")
const CONFIRM = preload("res://arcano_menu/assets/arcane_confirm.wav")
const MARK = preload("res://arcano_menu/assets/arcane_mark.svg")
var _title: Control
var _bg: ShaderMaterial
var _clock: float = 0.0
var _sfx: AudioStreamPlayer
var _status: Label
var _buttons: Array[Button] = []
var _reduce := false
var _mute := false
var _ornament: Control

func _ready() -> void:
	var bg := ColorRect.new()
	bg.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	bg.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_bg = ShaderMaterial.new()
	_bg.shader = ATMOS
	bg.material = _bg
	add_child(bg)
	_ornament = Control.new()
	_ornament.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_ornament.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(_ornament)
	_ornament.draw.connect(_draw_ornament)
	var panel := VBoxContainer.new()
	panel.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	panel.alignment = BoxContainer.ALIGNMENT_CENTER
	panel.add_theme_constant_override("separation", 10)
	add_child(panel)
	var overline := Label.new()
	overline.text = "✦  O  C H A M A D O  D A  M A G I A  ✦"
	overline.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	overline.add_theme_font_size_override("font_size", 15)
	overline.add_theme_color_override("font_color", Color("#c7a4ea"))
	panel.add_child(overline)
	_title = TITLE.instantiate()
	_title.custom_minimum_size = Vector2(0, 355)
	_title.play_intro_sound = false
	panel.add_child(_title)
	var box := VBoxContainer.new()
	box.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	box.custom_minimum_size.x = 330
	box.add_theme_constant_override("separation", 10)
	panel.add_child(box)
	_add_button(box, "JOGAR", true, "Ação demonstrativa · conecte ao fluxo de jogo existente.")
	_add_button(box, "CONFIGURAÇÕES", false, "Ação demonstrativa · conecte às configurações reais.")
	_add_button(box, "SAIR", false, "Ação demonstrativa · conecte à confirmação de saída.")
	var controls := HBoxContainer.new()
	controls.alignment = BoxContainer.ALIGNMENT_CENTER
	controls.add_theme_constant_override("separation", 10)
	panel.add_child(controls)
	var replay := _small_button("Repetir entrada")
	replay.pressed.connect(func(): _title.replay_intro(); _notify("Animação de entrada"))
	controls.add_child(replay)
	var motion := _small_button("Reduzir movimento")
	motion.toggle_mode = true
	motion.toggled.connect(func(enabled: bool): _reduce = enabled; _title.set_reduced_motion(enabled); _notify("Movimento reduzido" if enabled else "Movimento ativado"))
	controls.add_child(motion)
	var mute := _small_button("Silenciar")
	mute.toggle_mode = true
	mute.toggled.connect(func(enabled: bool): _mute = enabled; _title.set_sound_enabled(not enabled); _sfx.stop())
	controls.add_child(mute)
	_status = Label.new()
	_status.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_status.text = "DEMONSTRAÇÃO INTERATIVA  /  ASSET KIT 01"
	_status.add_theme_color_override("font_color", Color("#826d9e"))
	_status.add_theme_font_size_override("font_size", 12)
	panel.add_child(_status)
	_sfx = AudioStreamPlayer.new()
	_sfx.volume_db = -18.0
	add_child(_sfx)
	_title.play_intro_sound = true
	resized.connect(_resize)
	_resize()
	_buttons[0].grab_focus()

func _exit_tree() -> void:
	if is_instance_valid(_sfx):
		_sfx.stop()

func _resize() -> void:
	if is_instance_valid(_title):
		_title.custom_minimum_size.y = clampf(size.y * 0.49, 165.0, 430.0)
	if is_instance_valid(_ornament):
		_ornament.queue_redraw()

func _process(delta: float) -> void:
	if not _reduce:
		_clock += delta
		_bg.set_shader_parameter("clock", _clock)

func _draw_ornament() -> void:
	var s := _ornament.size
	var col := Color(0.71, 0.51, 0.93, 0.24)
	var dim := Color(0.71, 0.51, 0.93, 0.09)
	var c := s * Vector2(0.5, 0.43)
	for r in [0.29, 0.34, 0.395]:
		_ornament.draw_arc(c, s.y * r, 0.0, TAU, 120, dim, 1.0, true)
	for i in range(48):
		var a := i * TAU / 48.0
		var v := Vector2(cos(a),sin(a))
		_ornament.draw_line(c + v*s.y*0.395, c + v*s.y*(0.411 if i%4==0 else 0.402), col, 1.0, true)
	for corner in [Vector2(1,1),Vector2(-1,1),Vector2(1,-1),Vector2(-1,-1)]:
		var p: Vector2 = s/2.0 - corner*(s/2.0 - Vector2(25,25))
		_ornament.draw_line(p, p+Vector2(corner.x*65,0),col,1,true)
		_ornament.draw_line(p, p+Vector2(0,corner.y*65),col,1,true)
		_ornament.draw_texture_rect(MARK,Rect2(p+corner*Vector2(13,13)-Vector2(8,8),Vector2(16,16)),false,Color(1,1,1,.65))

func _style(fill: Color, stroke: Color, thickness: int = 1) -> StyleBoxFlat:
	var style := StyleBoxFlat.new()
	style.bg_color = fill
	style.border_color = stroke
	style.set_border_width_all(thickness)
	style.set_corner_radius_all(5)
	style.content_margin_left = 14
	style.content_margin_right = 14
	style.content_margin_top = 7
	style.content_margin_bottom = 7
	return style

func _add_button(parent: Control, caption: String, primary: bool, action: String) -> void:
	var b := Button.new()
	b.text = "✦   " + caption + "   ✦" if primary else caption
	b.custom_minimum_size = Vector2(330, 49)
	b.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
	b.add_theme_font_size_override("font_size", 19)
	b.add_theme_color_override("font_color", Color("#24112e") if primary else Color("#f0e3f9"))
	b.add_theme_color_override("font_hover_color", Color("#24112e") if primary else Color("#ffffff"))
	b.add_theme_color_override("font_pressed_color", Color("#24112e") if primary else Color("#ffffff"))
	b.add_theme_color_override("font_focus_color", Color("#24112e") if primary else Color("#ffffff"))
	b.add_theme_stylebox_override("normal", _style(Color("#e3bf7b") if primary else Color("#211331"), Color("#fff1ba") if primary else Color("#62418e")))
	b.add_theme_stylebox_override("hover", _style(Color("#ffe3a8") if primary else Color("#3b2158"), Color("#ffecc9") if primary else Color("#b17cfa")))
	b.add_theme_stylebox_override("pressed", _style(Color("#b18c51") if primary else Color("#4b2d6a"), Color("#ffd88c")))
	b.add_theme_stylebox_override("focus", _style(Color(0,0,0,0),Color("#ffde99"),2))
	b.pressed.connect(func(): _play(CONFIRM); _notify(action))
	b.mouse_entered.connect(func(): _play(HOVER))
	parent.add_child(b)
	_buttons.append(b)

func _small_button(caption: String) -> Button:
	var b := Button.new()
	b.text = caption
	b.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
	b.add_theme_font_size_override("font_size", 12)
	b.add_theme_stylebox_override("normal", _style(Color("#140e21"),Color("#432b60")))
	b.add_theme_stylebox_override("hover", _style(Color("#32204c"),Color("#8762b8")))
	b.add_theme_stylebox_override("pressed", _style(Color("#4a2b70"),Color("#bda0ef")))
	return b

func _play(stream: AudioStream) -> void:
	if not _mute and is_instance_valid(_sfx):
		_sfx.stream = stream
		_sfx.play()

func _notify(message: String) -> void:
	_status.text = message
