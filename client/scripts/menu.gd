class_name Menu
extends Control
## Join screen over the orbiting arena, with the grimoire: pick one of three spells per element.

signal join_requested(server_url: String, player_name: String, mode: String)

var name_edit: LineEdit
var server_edit: LineEdit
var mode_select: OptionButton
var join_button: Button
var status: Label
var card: PanelContainer
var grimoire: PanelContainer
var spell_detail: Label
var spell_preview: TextureRect
var spell_preview_title: Label
var spell_preview_meta: Label
var spell_preview_stats: Label
var _preview_border: StyleBoxFlat
var _preview_spell_id := ""
## element -> [{button, spell}]; the pressed one is the equipped spell.
var _choice_buttons: Dictionary = {}
signal exit_requested
signal motion_changed(paused: bool)
signal visual_settings_changed(textured: bool, smooth_edges: bool)

const TITLE = preload("res://arcano_menu/scenes/ArcaneTitle.tscn")
const ATMOSPHERE = preload("res://arcano_menu/shaders/atmosphere.gdshader")
const MARK = preload("res://arcano_menu/assets/arcane_mark.svg")
const HOVER = preload("res://arcano_menu/assets/arcane_hover.wav")
const CONFIRM = preload("res://arcano_menu/assets/arcane_confirm.wav")
const INK := Color("110b20")
const GOLD := Color("e3bf7b")
const IVORY := Color("fff1ba")
const MUTED := Color("c7a4ea")
const TEAL := Color("c7a4ea")
var _heading_font: Font
var preferences := MenuPreferences.new()
var preferences_path := MenuPreferences.DEFAULT_PATH
var arcane_title: Control
var _shade: ColorRect
var _atmosphere: ShaderMaterial
var _content: VBoxContainer
var _clock := 0.0
var _active := true
var _sfx: AudioStreamPlayer
var _hover_tick := -1000
var _entry_tween: Tween
var _loader: TextureRect
var settings_button: Button
var exit_button: Button
var _modal: Control
var _modal_return_focus: Control
var _locked_focus: Dictionary = {}
var _modal_kind := ""
var _save_pending := false
var _exiting := false

func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	preferences.read(preferences_path)
	theme = ArcaneTheme.interface_theme()
	_heading_font = ArcaneTheme.DISPLAY
	_shade = ColorRect.new()
	_shade.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_shade.color = Color.WHITE
	_shade.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_atmosphere = ShaderMaterial.new()
	_atmosphere.shader = ATMOSPHERE
	_atmosphere.set_shader_parameter("opacity", 0.68)
	_shade.material = _atmosphere
	add_child(_shade)

	_sfx = AudioStreamPlayer.new()
	_sfx.bus = _sfx_bus()
	add_child(_sfx)

	# A single centered composition adapts to the logical viewport, with all existing
	# connection controls and 24 choices visible at desktop aspect ratios.
	var center := CenterContainer.new()
	center.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	center.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(center)
	_content = VBoxContainer.new()
	_content.custom_minimum_size.x = 1484
	_content.add_theme_constant_override("separation", 6)
	_content.mouse_filter = Control.MOUSE_FILTER_IGNORE
	center.add_child(_content)
	var hero := Control.new()
	hero.custom_minimum_size.y = 312
	hero.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_content.add_child(hero)
	arcane_title = TITLE.instantiate()
	arcane_title.custom_minimum_size = Vector2.ZERO
	arcane_title.economy_mode = preferences.economy_mode
	arcane_title.reduced_motion = preferences.reduced_motion
	arcane_title.effects_strength = 0.67
	arcane_title.float_pixels = 4.0
	arcane_title.parallax_pixels = 5.5
	arcane_title.particle_count = 32
	arcane_title.play_intro_sound = preferences.sound_enabled
	arcane_title.sound_level = preferences.sound_level
	arcane_title.audio_bus = _sfx_bus()
	hero.add_child(arcane_title)
	arcane_title.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)

	var tag := _caption("O I T O  E L E M E N T O S     ·     Q U A T R O  M A G O S     ·     U M  D U E L O")
	tag.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	tag.add_theme_font_size_override("font_size", 13)
	tag.add_theme_color_override("font_color", GOLD)
	_content.add_child(tag)
	var cards := HBoxContainer.new()
	cards.add_theme_constant_override("separation", 26)
	_content.add_child(cards)
	card = PanelContainer.new()
	card.custom_minimum_size.x = 390
	card.add_theme_stylebox_override("panel", _card_style(20))
	cards.add_child(card)
	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 8)
	card.add_child(v)
	var section := _heading("Preparar duelo", 28)
	v.add_child(section)
	v.add_child(_caption("Entre na arena com seu grimório equipado."))
	v.add_child(_divider())

	v.add_child(_caption("Seu nome"))
	name_edit = LineEdit.new()
	name_edit.max_length = 14
	name_edit.text = "Mago%d" % (randi() % 900 + 100)
	_style_field(name_edit)
	v.add_child(name_edit)

	v.add_child(_caption("Modo"))
	mode_select = OptionButton.new()
	mode_select.add_item("Todos contra todos (4 magos)", 0)
	mode_select.add_item("2x2 em equipe", 1)
	_style_button(mode_select, false)
	mode_select.custom_minimum_size.y = 40
	_style_popup(mode_select.get_popup())
	_wire_feedback(mode_select, false)
	mode_select.item_selected.connect(func(_index): _play_sfx(CONFIRM))
	v.add_child(mode_select)

	v.add_child(_caption("Servidor"))
	server_edit = LineEdit.new()
	server_edit.text = "ws://localhost:2567"
	_style_field(server_edit)
	v.add_child(server_edit)

	var spacer := Control.new()
	spacer.size_flags_vertical = Control.SIZE_EXPAND_FILL
	v.add_child(spacer)
	join_button = Button.new()
	join_button.text = "Entrar na arena"
	join_button.custom_minimum_size = Vector2(0, 53)
	_style_button(join_button, true)
	_wire_feedback(join_button, false)
	join_button.pressed.connect(_on_join)
	v.add_child(join_button)
	name_edit.text_submitted.connect(func(_t): _on_join())

	var status_row := HBoxContainer.new()
	status_row.custom_minimum_size.y = 33
	status_row.add_theme_constant_override("separation", 9)
	v.add_child(status_row)
	_loader = _mark_icon(Vector2(23, 23))
	_loader.visible = false
	status_row.add_child(_loader)
	status = Label.new()
	status.add_theme_color_override("font_color", MUTED)
	status.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	status.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	status.add_theme_font_size_override("font_size", 13)
	status_row.add_child(status)

	_build_grimoire(cards)
	var footer := HBoxContainer.new()
	footer.alignment = BoxContainer.ALIGNMENT_END
	footer.add_theme_constant_override("separation", 12)
	# Utility actions are anchored to the top right, leaving the entire grimoire in view.
	Hud.place(footer, Vector2(1.0, 0.0), Vector2(-414, 28), Vector2(382, 40))
	add_child(footer)
	var footer_mark := _mark_icon(Vector2(27, 27))
	footer_mark.modulate.a = 0.8
	footer.add_child(footer_mark)
	settings_button = _small_action("Configurações")
	footer.add_child(settings_button)
	settings_button.pressed.connect(_open_settings)
	exit_button = _small_action("Sair")
	footer.add_child(exit_button)
	exit_button.pressed.connect(_open_exit)
	_update_presentation(false)
	visibility_changed.connect(_on_visibility_changed)
	call_deferred("_animate_entry")
	call_deferred("_focus_join")


func _heading(text: String, font_size: int) -> Label:
	var label := Label.new()
	label.text = text
	label.add_theme_font_override("font", _heading_font)
	label.add_theme_font_size_override("font_size", font_size)
	label.add_theme_color_override("font_color", IVORY)
	return label


func _mark_icon(min_size: Vector2) -> TextureRect:
	var mark := TextureRect.new()
	mark.texture = MARK
	mark.custom_minimum_size = min_size
	mark.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	mark.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	mark.mouse_filter = Control.MOUSE_FILTER_IGNORE
	mark.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	return mark


func _small_action(text: String) -> Button:
	var button := Button.new()
	button.text = text
	button.custom_minimum_size = Vector2(154, 39)
	_style_button(button, false)
	button.add_theme_font_size_override("font_size", 15)
	_wire_feedback(button)
	return button


func _card_style(padding := 24) -> StyleBoxFlat:
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color(0.065,0.041,0.104,0.96)
	sb.border_color = Color(0.61,0.43,0.32,0.83)
	sb.set_border_width_all(1)
	sb.set_corner_radius_all(8)
	sb.shadow_color = Color(0,0,0,0.48)
	sb.shadow_size = 10
	sb.content_margin_left = padding
	sb.content_margin_right = padding
	sb.content_margin_top = padding - 2
	sb.content_margin_bottom = padding - 2
	return sb


func _divider() -> Control:
	var separator := HSeparator.new()
	var line := StyleBoxLine.new()
	line.color = Color(0.89,0.75,0.48,0.27)
	line.thickness = 1
	separator.add_theme_stylebox_override("separator", line)
	separator.custom_minimum_size.y = 5
	return separator


func _field_style(bg: Color, border: Color, width := 1) -> StyleBoxFlat:
	var sb := StyleBoxFlat.new()
	sb.bg_color = bg
	sb.border_color = border
	sb.set_border_width_all(width)
	sb.set_corner_radius_all(6)
	sb.content_margin_left = 13
	sb.content_margin_right = 13
	sb.content_margin_top = 9
	sb.content_margin_bottom = 9
	return sb


func _style_field(field: LineEdit) -> void:
	field.custom_minimum_size.y = 40
	field.add_theme_stylebox_override("normal", _field_style(Color("211331"), Color("62418e")))
	field.add_theme_stylebox_override("focus", _field_style(Color("211331"), TEAL, 2))
	field.add_theme_color_override("font_color", IVORY)
	field.add_theme_color_override("caret_color", TEAL)
	field.add_theme_color_override("font_placeholder_color", MUTED)
	field.add_theme_font_size_override("font_size", 16)


func _style_button(button: BaseButton, primary: bool) -> void:
	var normal := GOLD if primary else Color("211331")
	var hover := Color("ffe3a8") if primary else Color("3b2158")
	button.add_theme_stylebox_override("normal", _field_style(normal, Color("fff1ba") if primary else Color("62418e")))
	button.add_theme_stylebox_override("hover", _field_style(hover, GOLD))
	button.add_theme_stylebox_override("pressed", _field_style(normal.darkened(.16), GOLD, 2))
	button.add_theme_stylebox_override("disabled", _field_style(Color("322a38"), Color("594863")))
	var focus := _field_style(Color(0,0,0,0), TEAL, 2)
	button.add_theme_stylebox_override("focus", focus)
	button.add_theme_color_override("font_color", INK if primary else Color("f0e3f9"))
	button.add_theme_color_override("font_hover_color", INK if primary else Color.WHITE)
	button.add_theme_color_override("font_pressed_color", INK if primary else IVORY)
	button.add_theme_color_override("font_focus_color", INK if primary else IVORY)
	button.add_theme_color_override("font_disabled_color", Color("a694b0"))
	button.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
	button.add_theme_font_size_override("font_size", 17 if not primary else 20)


func _animate_entry() -> void:
	if not _active or preferences.reduced_motion:
		return
	_stop_entry()
	_entry_tween = create_tween().set_parallel(true)
	for panel in [card, grimoire]:
		panel.pivot_offset = panel.size * 0.5
		panel.scale = Vector2.ONE * 0.988
		panel.modulate.a = 0.0
		_entry_tween.tween_property(panel, "modulate:a", 1.0, 0.38).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
		_entry_tween.tween_property(panel, "scale", Vector2.ONE, 0.44).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)


func _stop_entry() -> void:
	if _entry_tween and _entry_tween.is_valid():
		_entry_tween.kill()
	_entry_tween = null
	for panel in [card, grimoire]:
		if is_instance_valid(panel):
			panel.scale = Vector2.ONE
			panel.modulate.a = 1.0


func _build_grimoire(parent: HBoxContainer) -> void:
	grimoire = PanelContainer.new()
	grimoire.custom_minimum_size.x = 1068
	grimoire.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	grimoire.add_theme_stylebox_override("panel", _card_style(20))
	parent.add_child(grimoire)

	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 5)
	grimoire.add_child(v)
	var title := Label.new()
	title.text = "Grimório arcano"
	title.add_theme_font_override("font", _heading_font)
	title.add_theme_font_size_override("font_size", 31)
	title.add_theme_color_override("font_color", IVORY)
	v.add_child(title)
	var sub := _caption("Escolha um feitiço por elemento · Passe o cursor para explorar · Teclas 1–8 no duelo")
	v.add_child(sub)
	var gap := Control.new()
	gap.custom_minimum_size = Vector2(0, 4)
	v.add_child(gap)

	var spread := HBoxContainer.new()
	spread.add_theme_constant_override("separation", 16)
	v.add_child(spread)
	var choices := VBoxContainer.new()
	choices.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	choices.add_theme_constant_override("separation", 5)
	spread.add_child(choices)

	for i in Data.elements.size():
		var el: String = Data.elements[i]
		var options: Array = Data.spells_by_element[el]
		var color := Data.spell_color(options[0].id)
		var row := HBoxContainer.new()
		row.add_theme_constant_override("separation", 7)
		choices.add_child(row)

		var key := Label.new()
		key.text = str(i + 1)
		key.custom_minimum_size = Vector2(16, 0)
		key.add_theme_font_size_override("font_size", 13)
		key.add_theme_color_override("font_color", Color(1, 1, 1, 0.45))
		key.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
		row.add_child(key)
		var icon := TextureRect.new()
		icon.texture = load("res://assets/icons/%s.svg" % el)
		icon.custom_minimum_size = Vector2(25, 25)
		icon.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
		icon.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
		icon.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		icon.modulate = color.lightened(0.25)
		row.add_child(icon)

		var group := ButtonGroup.new()
		var entries: Array = []
		for sp in options:
			var b := Button.new()
			b.text = sp.name
			b.toggle_mode = true
			b.button_group = group
			b.custom_minimum_size = Vector2(188, 43)
			b.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			b.icon = SpellArt.texture(sp)
			b.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
			b.icon_alignment = HORIZONTAL_ALIGNMENT_LEFT
			b.expand_icon = true
			b.alignment = HORIZONTAL_ALIGNMENT_LEFT
			b.add_theme_constant_override("icon_max_width", 37)
			b.add_theme_constant_override("h_separation", 8)
			b.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
			b.clip_text = true
			b.focus_mode = Control.FOCUS_ALL
			b.add_theme_stylebox_override("focus", _field_style(Color(0,0,0,0), TEAL, 2))
			b.add_theme_font_size_override("font_size", 15)
			b.add_theme_stylebox_override("normal", _choice_style(color, false, false))
			b.add_theme_stylebox_override("hover", _choice_style(color, false, true))
			b.add_theme_stylebox_override("pressed", _choice_style(color, true, false))
			b.add_theme_stylebox_override("hover_pressed", _choice_style(color, true, true))
			b.add_theme_color_override("font_color", Color("e3d7f0"))
			b.add_theme_color_override("font_hover_color", Color.WHITE)
			b.add_theme_color_override("font_pressed_color", Color.WHITE)
			b.add_theme_color_override("font_hover_pressed_color", Color.WHITE)
			b.toggled.connect(_on_choice.bind(sp))
			b.mouse_entered.connect(func(): _show_detail(sp))
			b.focus_entered.connect(func(): _show_detail(sp))
			_wire_feedback(b, false)
			b.mouse_exited.connect(func(): _show_detail(_equipped_of(el)))
			row.add_child(b)
			entries.append({"button": b, "spell": sp})
		_choice_buttons[el] = entries

	# A focused full illustration and live spell data. The 24 choices stay visible
	# and the preview never opens a modal or interferes with keyboard/controller input.
	_build_spell_preview(spread)
	refresh_grimoire()


func _build_spell_preview(parent: HBoxContainer) -> void:
	var frame := PanelContainer.new()
	frame.custom_minimum_size.x = 274
	frame.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var frame_style := _field_style(Color("100c1b"), Color("6d5145"))
	frame_style.content_margin_left = 11
	frame_style.content_margin_right = 11
	frame_style.content_margin_top = 9
	frame_style.content_margin_bottom = 9
	frame.add_theme_stylebox_override("panel", frame_style)
	parent.add_child(frame)
	var column := VBoxContainer.new()
	column.add_theme_constant_override("separation", 5)
	frame.add_child(column)
	spell_preview_meta = Label.new()
	spell_preview_meta.add_theme_font_size_override("font_size", 12)
	spell_preview_meta.add_theme_color_override("font_color", GOLD)
	spell_preview_meta.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	column.add_child(spell_preview_meta)

	var art_frame := PanelContainer.new()
	art_frame.custom_minimum_size = Vector2(244, 244)
	art_frame.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_preview_border = _field_style(Color("130e1f"), GOLD)
	_preview_border.set_corner_radius_all(3)
	_preview_border.content_margin_left = 2
	_preview_border.content_margin_right = 2
	_preview_border.content_margin_top = 2
	_preview_border.content_margin_bottom = 2
	art_frame.add_theme_stylebox_override("panel", _preview_border)
	column.add_child(art_frame)
	spell_preview = TextureRect.new()
	spell_preview.custom_minimum_size = Vector2(240, 240)
	spell_preview.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	spell_preview.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
	spell_preview.mouse_filter = Control.MOUSE_FILTER_IGNORE
	art_frame.add_child(spell_preview)
	spell_preview_title = Label.new()
	spell_preview_title.add_theme_font_override("font", _heading_font)
	spell_preview_title.add_theme_font_size_override("font_size", 20)
	spell_preview_title.add_theme_color_override("font_color", IVORY)
	spell_preview_title.clip_text = true
	column.add_child(spell_preview_title)
	spell_preview_stats = Label.new()
	spell_preview_stats.add_theme_font_size_override("font_size", 13)
	spell_preview_stats.add_theme_color_override("font_color", GOLD)
	spell_preview_stats.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	spell_preview_stats.custom_minimum_size.y = 35
	column.add_child(spell_preview_stats)
	spell_detail = Label.new()
	spell_detail.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	spell_detail.custom_minimum_size = Vector2(0, 70)
	spell_detail.vertical_alignment = VERTICAL_ALIGNMENT_TOP
	spell_detail.add_theme_font_size_override("font_size", 14)
	spell_detail.add_theme_color_override("font_color", Color("e6d8eb"))
	column.add_child(spell_detail)


func _choice_style(color: Color, on: bool, hover: bool) -> StyleBoxFlat:
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color("211331").lerp(color, 0.14 if on else 0.025)
	if hover:
		sb.bg_color = sb.bg_color.lightened(0.08)
	sb.border_color = color.lightened(0.08) if on else Color(0.73,0.65,0.53,0.14 if not hover else 0.32)
	sb.set_border_width_all(2 if on else 1)
	sb.set_corner_radius_all(8)
	sb.content_margin_left = 5
	sb.content_margin_right = 7
	sb.content_margin_top = 3
	sb.content_margin_bottom = 3
	return sb


func _equipped_of(el: String) -> Dictionary:
	return Data.equipped[Data.elements.find(el)]


func _on_choice(on: bool, sp: Dictionary) -> void:
	if on:
		_play_sfx(CONFIRM)
		_equip(sp)


func _equip(sp: Dictionary) -> void:
	var ids := Data.loadout_ids()
	ids[Data.elements.find(sp.element)] = sp.id
	Data.set_loadout(ids)
	Data.save_loadout()
	_show_detail(sp)


func _show_detail(sp: Dictionary) -> void:
	var parts: Array = ["%d mana" % int(sp.cost), "recarga %s s" % str(snappedf(sp.cooldown, 0.01)).replace(".", ",")]
	if sp.get("damage", 0) > 0:
		parts.append("dano %d" % int(sp.damage))
	var elements := {"fire":"FOGO", "water":"ÁGUA", "thunder":"RAIO", "rock":"TERRA", "ice":"GELO", "gravity":"GRAVIDADE", "wind":"VENTO", "light":"LUZ"}
	var types := {"projectile":"PROJÉTIL", "lob":"ARREMESSO", "nova":"ÁREA", "self":"AURA", "leap":"MOBILIDADE"}
	var kind: String = types.get(sp.type, "FEITIÇO")
	if sp.has("zone"):
		kind = "ZONA" if sp.type != "self" else "AURA"
	_preview_spell_id = str(sp.id)
	spell_preview.texture = SpellArt.texture(sp)
	spell_preview.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	spell_preview_title.text = sp.name
	spell_preview_meta.text = "%s   /   %s" % [elements.get(sp.element, str(sp.element).to_upper()), kind]
	var accent := Data.spell_color(sp.id).lightened(0.18)
	_preview_border.border_color = accent
	spell_preview_meta.add_theme_color_override("font_color", accent)
	spell_preview_stats.text = "  ·  ".join(parts)
	spell_detail.text = sp.desc


## Presses the button of each equipped spell (after loading the saved grimoire or --loadout).
func refresh_grimoire() -> void:
	for el in _choice_buttons:
		var current := _equipped_of(el)
		for e in _choice_buttons[el]:
			e.button.set_pressed_no_signal(e.spell.id == current.id)
	_show_detail(Data.equipped[0])


func _caption(text: String) -> Label:
	var l := Label.new()
	l.text = text
	l.add_theme_font_size_override("font_size", 14)
	l.add_theme_color_override("font_color", MUTED)
	return l


func _on_join() -> void:
	if join_button.disabled or not _active or is_instance_valid(_modal):
		return
	_play_sfx(CONFIRM)
	_loader.show()
	status.add_theme_color_override("font_color", MUTED)
	status.text = "Conectando..."
	join_button.disabled = true
	join_requested.emit(server_edit.text.strip_edges(), name_edit.text.strip_edges(),
		"2v2" if mode_select.selected == 1 else "ffa")


func show_error(msg: String) -> void:
	_loader.hide()
	status.add_theme_color_override("font_color", Color("ff9a8a"))
	status.text = msg
	join_button.disabled = false


func reset() -> void:
	_loader.hide()
	status.text = ""
	join_button.disabled = false


# ---------------------------------------------------------------- presentation, audio and modal navigation
func _sfx_bus() -> StringName:
	return &"SFX" if AudioServer.get_bus_index(&"SFX") >= 0 else &"Master"


func _play_sfx(stream: AudioStream, hover := false) -> void:
	if not _active or not is_visible_in_tree() or not preferences.sound_enabled or preferences.sound_level <= 0.0:
		return
	if not is_instance_valid(_sfx):
		return
	var now := Time.get_ticks_msec()
	if hover:
		if now - _hover_tick < 110 or (_sfx.playing and _sfx.stream == CONFIRM):
			return
		_hover_tick = now
	_sfx.stream = stream
	_sfx.volume_db = (-23.0 if hover else -17.0) + linear_to_db(maxf(preferences.sound_level, 0.001))
	_sfx.play()


func _wire_feedback(button: BaseButton, confirm := true) -> void:
	button.mouse_entered.connect(func(): _play_sfx(HOVER, true))
	button.focus_entered.connect(func(): _play_sfx(HOVER, true))
	if confirm:
		button.pressed.connect(func(): _play_sfx(CONFIRM))


func _style_popup(popup: PopupMenu) -> void:
	popup.add_theme_font_override("font", ArcaneTheme.BODY)
	popup.add_theme_stylebox_override("panel", _card_style(12))
	popup.add_theme_stylebox_override("hover", _field_style(Color("3b2158"), GOLD))
	popup.add_theme_color_override("font_color", Color("f0e3f9"))
	popup.add_theme_color_override("font_hover_color", IVORY)
	popup.add_theme_font_size_override("font_size", 16)


func _process(delta: float) -> void:
	_clock += delta
	_atmosphere.set_shader_parameter("clock", _clock)
	if _loader.visible:
		_loader.pivot_offset = _loader.size * 0.5
		_loader.rotation = _clock * 1.25


## Apply presentation preferences only; simulation and network data remain unchanged.
func _update_presentation(save := true) -> void:
	if not is_instance_valid(arcane_title):
		return
	var visible_menu := _active and is_visible_in_tree()
	var modal_open := is_instance_valid(_modal)
	arcane_title.set_economy_mode(preferences.economy_mode)
	arcane_title.set_reduced_motion(preferences.reduced_motion)
	arcane_title.set_sound_enabled(preferences.sound_enabled)
	arcane_title.set_sound_level(preferences.sound_level)
	arcane_title.set_suspended(not visible_menu or modal_open)
	_shade.material = null if preferences.economy_mode else _atmosphere
	_shade.color = Color(0.046, 0.025, 0.088, 0.68) if preferences.economy_mode else Color.WHITE
	if preferences.reduced_motion:
		_clock = 0.0
		_atmosphere.set_shader_parameter("clock", 0.0)
		_loader.rotation = 0.0
		_stop_entry()
	if not visible_menu or modal_open:
		_stop_entry()
	if not visible_menu or not preferences.sound_enabled or preferences.sound_level <= 0.0:
		_sfx.stop()
	set_process(visible_menu and not modal_open and not preferences.reduced_motion and not preferences.economy_mode)
	motion_changed.emit(visible_menu and (preferences.reduced_motion or modal_open))
	visual_settings_changed.emit(preferences.textured_world, preferences.smooth_edges)
	if save:
		_save_pending = true


func _save_preferences() -> void:
	if _save_pending:
		var err := preferences.write(preferences_path)
		if err != OK:
			push_warning("Não foi possível salvar as preferências do menu: %s" % error_string(err))
		else:
			_save_pending = false


func _on_visibility_changed() -> void:
	_update_presentation(false)


## Main calls this explicitly when switching between the existing menu and game.
func set_menu_active(active: bool) -> void:
	_active = active
	if not active and is_instance_valid(_modal):
		_close_modal()
	visible = active
	_update_presentation(false)
	if active:
		# Return from a match: resume the title, no repeated chime or duplicated tweens.
		call_deferred("_focus_join")


func _focus_join() -> void:
	if _active and is_visible_in_tree() and not is_instance_valid(_modal) and not join_button.disabled:
		_hover_tick = Time.get_ticks_msec()
		join_button.grab_focus()


func _begin_modal(kind: String, caption: String, trigger: Control) -> VBoxContainer:
	if is_instance_valid(_modal):
		return null
	_modal_kind = kind
	_modal_return_focus = trigger
	# Prevent a controller/Tab key from navigating underneath the modal.
	for node in find_children("*", "Control", true, false):
		var control := node as Control
		if control.focus_mode != Control.FOCUS_NONE:
			_locked_focus[control] = control.focus_mode
			control.focus_mode = Control.FOCUS_NONE
	_modal = Control.new()
	_modal.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_modal.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(_modal)
	var dim := ColorRect.new()
	dim.color = Color(0.025,0.012,0.045,0.84)
	dim.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	dim.mouse_filter = Control.MOUSE_FILTER_STOP
	_modal.add_child(dim)
	var center := CenterContainer.new()
	center.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_modal.add_child(center)
	var panel := PanelContainer.new()
	panel.custom_minimum_size.x = 590
	panel.add_theme_stylebox_override("panel", _card_style(30))
	center.add_child(panel)
	var list := VBoxContainer.new()
	list.add_theme_constant_override("separation", 8)
	panel.add_child(list)
	var title_row := HBoxContainer.new()
	title_row.add_theme_constant_override("separation", 13)
	list.add_child(title_row)
	title_row.add_child(_mark_icon(Vector2(37,37)))
	title_row.add_child(_heading(caption, 30))
	list.add_child(_divider())
	_update_presentation(false)
	return list


func _option(list: VBoxContainer, label: String, description: String, pressed: bool, action: Callable) -> CheckButton:
	var check := CheckButton.new()
	check.text = label
	check.custom_minimum_size.y = 38
	_style_button(check, false)
	check.set_pressed_no_signal(pressed)
	_wire_feedback(check, false)
	check.toggled.connect(func(enabled): action.call(enabled); _play_sfx(CONFIRM))
	list.add_child(check)
	var detail := _caption(description)
	detail.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	list.add_child(detail)
	return check


func _open_settings() -> void:
	var list := _begin_modal("settings", "Configurações", settings_button)
	if not list:
		return
	var motion := _option(list, "Reduzir movimento", "Pausa o título, o fundo animado e a câmera do menu.", preferences.reduced_motion, func(value):
		preferences.reduced_motion = value
		_update_presentation())
	_option(list, "Qualidade econômica", "Logo leve, menos partículas e sem parallax ou névoa procedural.", preferences.economy_mode, func(value):
		preferences.economy_mode = value
		_update_presentation())
	_option(list, "Acabamento texturizado", "Grão e pigmento suave no cenário 3D; não desfoca a interface.", preferences.textured_world, func(value):
		preferences.textured_world = value
		_update_presentation())
	_option(list, "Suavizar contornos", "SMAA no cenário, além do MSAA; desligue se precisar de desempenho.", preferences.smooth_edges, func(value):
		preferences.smooth_edges = value
		_update_presentation())
	_option(list, "Sons da interface", "Entrada, foco, hover e confirmação; não altera o áudio da arena.", preferences.sound_enabled, func(value):
		preferences.sound_enabled = value
		_update_presentation())
	var volume_row := HBoxContainer.new()
	list.add_child(volume_row)
	var volume_text := _caption("Volume da interface")
	volume_text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	volume_row.add_child(volume_text)
	var percentage := _caption("%d%%" % roundi(preferences.sound_level*100.0))
	volume_row.add_child(percentage)
	var slider := HSlider.new()
	slider.min_value = 0.0
	slider.max_value = 1.0
	slider.step = 0.05
	slider.value = preferences.sound_level
	slider.custom_minimum_size.y = 32
	slider.focus_mode = Control.FOCUS_ALL
	slider.add_theme_stylebox_override("slider", _field_style(Color("211331"), Color("62418e")))
	slider.add_theme_stylebox_override("grabber_area", _field_style(Color("9250df"), GOLD))
	slider.add_theme_stylebox_override("grabber_area_highlight", _field_style(Color("b17cfa"), GOLD))
	slider.value_changed.connect(func(value):
		preferences.sound_level = value
		percentage.text = "%d%%" % roundi(value*100.0)
		_update_presentation())
	list.add_child(slider)
	list.add_child(_divider())
	var back := _small_action("Salvar e voltar")
	_style_button(back, true)
	back.pressed.connect(_close_modal)
	list.add_child(back)
	motion.grab_focus()


func _open_exit() -> void:
	var list := _begin_modal("exit", "Encerrar o jogo?", exit_button)
	if not list:
		return
	var message := _caption("Seu grimório e as preferências são mantidos.")
	list.add_child(message)
	var actions := HBoxContainer.new()
	actions.alignment = BoxContainer.ALIGNMENT_END
	actions.add_theme_constant_override("separation", 12)
	list.add_child(actions)
	var cancel := _small_action("Voltar")
	cancel.pressed.connect(_close_modal)
	actions.add_child(cancel)
	var yes := _small_action("Sair do jogo")
	_style_button(yes, true)
	yes.pressed.connect(_confirm_exit)
	actions.add_child(yes)
	cancel.grab_focus()


func _confirm_exit() -> void:
	if _exiting:
		return
	_exiting = true
	_save_preferences()
	arcane_title.set_suspended(true)
	# Let the confirmation chime resolve before releasing its native playback.
	if preferences.sound_enabled and preferences.sound_level > 0.0:
		await get_tree().create_timer(0.20).timeout
	_sfx.stop()
	_sfx.stream = null
	await get_tree().process_frame
	exit_requested.emit()


func _close_modal() -> void:
	if not is_instance_valid(_modal):
		return
	_save_preferences()
	_modal.hide()
	_modal.queue_free()
	_modal = null
	_modal_kind = ""
	for control in _locked_focus:
		if is_instance_valid(control):
			control.focus_mode = _locked_focus[control]
	_locked_focus.clear()
	_update_presentation(false)
	if _active and is_instance_valid(_modal_return_focus):
		_modal_return_focus.grab_focus()
	_modal_return_focus = null


func _unhandled_input(event: InputEvent) -> void:
	if _active and is_instance_valid(_modal) and event.is_action_pressed("ui_cancel"):
		_close_modal()
		get_viewport().set_input_as_handled()


func _exit_tree() -> void:
	_save_preferences()
	_stop_entry()
	if is_instance_valid(_sfx):
		_sfx.stop()
		_sfx.stream = null
