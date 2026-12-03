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
## element -> [{button, spell}]; the pressed one is the equipped spell.
var _choice_buttons: Dictionary = {}
const INK := Color("11151d")
const GOLD := Color("bd9258")
const IVORY := Color("eee4d1")
const MUTED := Color("b7b6bc")
const TEAL := Color("78c3b8")
var _heading_font: SystemFont

## Neutral base artwork for the menu; the supplied MenuKit/logo can replace these visuals
## without touching connection, loadout selection or input logic.
class ArcaneMark extends Control:
	func _draw() -> void:
		var c := size * 0.5
		var r := minf(size.x, size.y) * 0.41
		var gold := Color("ba945f")
		var line := Color(0.77,0.64,0.41,0.75)
		draw_arc(c,r,0,TAU,48,line,1.5,true)
		draw_arc(c,r*.76,0,TAU,36,Color(0.43,0.72,0.66,0.85),1.5,true)
		for i in 8:
			var a := TAU * i / 8.0
			draw_line(c+Vector2.from_angle(a)*r*.80,c+Vector2.from_angle(a)*r*1.15,gold,1.3,true)
		var pts := PackedVector2Array([c+Vector2.UP*r*.64,c+Vector2.RIGHT*r*.35,c+Vector2.DOWN*r*.64,c+Vector2.LEFT*r*.35,c+Vector2.UP*r*.64])
		draw_polyline(pts,gold,1.6,true)
		draw_circle(c,2.7,Color("86d1c8"))


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_heading_font = SystemFont.new()
	_heading_font.font_names = PackedStringArray(["Georgia", "DejaVu Serif", "serif"])
	_heading_font.font_weight = 600
	var shade := ColorRect.new()
	shade.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	shade.color = Color.WHITE
	shade.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var atmosphere := ShaderMaterial.new()
	atmosphere.shader = preload("res://shaders/menu_atmosphere.gdshader")
	shade.material = atmosphere
	add_child(shade)

	card = PanelContainer.new()
	card.add_theme_stylebox_override("panel", _card_style(30))
	Hud.place(card, Vector2(0, 0.5), Vector2(64, 0), Vector2(446, 0))
	card.grow_vertical = Control.GROW_DIRECTION_BOTH
	add_child(card)
	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 11)
	card.add_child(v)

	var brand := HBoxContainer.new()
	brand.add_theme_constant_override("separation", 13)
	v.add_child(brand)
	var mark := ArcaneMark.new()
	mark.custom_minimum_size = Vector2(55, 55)
	brand.add_child(mark)
	var title_stack := VBoxContainer.new()
	title_stack.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	title_stack.add_theme_constant_override("separation", 3)
	brand.add_child(title_stack)
	var eyebrow := Label.new()
	eyebrow.text = "D U E L O   A R C A N O"
	eyebrow.add_theme_font_size_override("font_size", 12)
	eyebrow.add_theme_color_override("font_color", GOLD)
	title_stack.add_child(eyebrow)
	var title := Label.new()
	title.text = "BRAWL ARCANO"
	title.add_theme_font_override("font", _heading_font)
	title.add_theme_font_size_override("font_size", 33)
	title.add_theme_color_override("font_color", IVORY)
	title_stack.add_child(title)
	var tag := Label.new()
	tag.text = "Oito elementos. Quatro magos.
Uma arena suspensa sobre o abismo."
	tag.add_theme_font_size_override("font_size", 15)
	tag.add_theme_color_override("font_color", MUTED)
	tag.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	v.add_child(tag)
	v.add_child(_divider())
	var section := Label.new()
	section.text = "Preparar duelo"
	section.add_theme_font_override("font", _heading_font)
	section.add_theme_font_size_override("font_size", 23)
	section.add_theme_color_override("font_color", IVORY)
	v.add_child(section)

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
	mode_select.custom_minimum_size.y = 43
	v.add_child(mode_select)

	v.add_child(_caption("Servidor"))
	server_edit = LineEdit.new()
	server_edit.text = "ws://localhost:2567"
	_style_field(server_edit)
	v.add_child(server_edit)

	join_button = Button.new()
	join_button.text = "Entrar na arena"
	join_button.custom_minimum_size = Vector2(0, 54)
	join_button.add_theme_font_size_override("font_size", 20)
	_style_button(join_button, true)
	join_button.pressed.connect(_on_join)
	v.add_child(join_button)
	name_edit.text_submitted.connect(func(_t): _on_join())

	status = Label.new()
	status.add_theme_color_override("font_color", Color("ffb0a2"))
	status.custom_minimum_size.y = 22
	status.autowrap_mode = TextServer.AUTOWRAP_WORD
	v.add_child(status)

	_build_grimoire()
	call_deferred("_animate_entry")


func _card_style(padding := 24) -> StyleBoxFlat:
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color(0.045,0.055,0.075,0.96)
	sb.border_color = Color(0.69,0.52,0.31,0.66)
	sb.set_border_width_all(1)
	sb.set_corner_radius_all(10)
	sb.shadow_color = Color(0,0,0,0.48)
	sb.shadow_size = 13
	sb.content_margin_left = padding
	sb.content_margin_right = padding
	sb.content_margin_top = padding - 2
	sb.content_margin_bottom = padding - 2
	return sb


func _divider() -> Control:
	var separator := HSeparator.new()
	var line := StyleBoxLine.new()
	line.color = Color(0.78,0.61,0.38,0.35)
	line.thickness = 1
	separator.add_theme_stylebox_override("separator", line)
	separator.custom_minimum_size.y = 10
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
	field.custom_minimum_size.y = 43
	field.add_theme_stylebox_override("normal", _field_style(Color("171c27"), Color("414652")))
	field.add_theme_stylebox_override("focus", _field_style(Color("171c27"), TEAL, 2))
	field.add_theme_color_override("font_color", IVORY)
	field.add_theme_color_override("caret_color", TEAL)
	field.add_theme_color_override("font_placeholder_color", MUTED)
	field.add_theme_font_size_override("font_size", 16)


func _style_button(button: BaseButton, primary: bool) -> void:
	var normal := Color("99713c") if primary else Color("19212d")
	var hover := Color("bd9355") if primary else Color("283340")
	button.add_theme_stylebox_override("normal", _field_style(normal, GOLD if primary else Color("48505e")))
	button.add_theme_stylebox_override("hover", _field_style(hover, GOLD))
	button.add_theme_stylebox_override("pressed", _field_style(normal.darkened(.16), GOLD, 2))
	button.add_theme_stylebox_override("disabled", _field_style(Color("292821"), Color("46443f")))
	var focus := _field_style(Color(0,0,0,0), TEAL, 2)
	button.add_theme_stylebox_override("focus", focus)
	button.add_theme_color_override("font_color", IVORY)
	button.add_theme_color_override("font_hover_color", Color.WHITE)
	button.add_theme_color_override("font_pressed_color", IVORY)
	button.add_theme_font_size_override("font_size", 17 if not primary else 20)


func _animate_entry() -> void:
	for panel in [card, grimoire]:
		panel.pivot_offset = panel.size * 0.5
		panel.scale = Vector2.ONE * 0.988
		panel.modulate.a = 0.0
		var tween: Tween = panel.create_tween().set_parallel(true)
		tween.tween_property(panel, "modulate:a", 1.0, 0.38).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)
		tween.tween_property(panel, "scale", Vector2.ONE, 0.44).set_trans(Tween.TRANS_CUBIC).set_ease(Tween.EASE_OUT)


func _build_grimoire() -> void:
	grimoire = PanelContainer.new()
	grimoire.add_theme_stylebox_override("panel", _card_style())
	Hud.place(grimoire, Vector2(1, 0.5), Vector2(-64 - 696, 0), Vector2(696, 0))
	grimoire.grow_vertical = Control.GROW_DIRECTION_BOTH
	add_child(grimoire)

	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 8)
	grimoire.add_child(v)
	var title := Label.new()
	title.text = "Grimório arcano"
	title.add_theme_font_override("font", _heading_font)
	title.add_theme_font_size_override("font_size", 31)
	title.add_theme_color_override("font_color", IVORY)
	v.add_child(title)
	var sub := _caption("Escolha um feitiço por elemento · Teclas 1–8 durante o duelo")
	v.add_child(sub)
	var gap := Control.new()
	gap.custom_minimum_size = Vector2(0, 4)
	v.add_child(gap)

	for i in Data.elements.size():
		var el: String = Data.elements[i]
		var options: Array = Data.spells_by_element[el]
		var color := Data.spell_color(options[0].id)
		var row := HBoxContainer.new()
		row.add_theme_constant_override("separation", 8)
		v.add_child(row)

		var key := Label.new()
		key.text = str(i + 1)
		key.custom_minimum_size = Vector2(16, 0)
		key.add_theme_font_size_override("font_size", 13)
		key.add_theme_color_override("font_color", Color(1, 1, 1, 0.45))
		key.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
		row.add_child(key)
		var icon := TextureRect.new()
		icon.texture = load("res://assets/icons/%s.svg" % el)
		icon.custom_minimum_size = Vector2(30, 30)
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
			b.custom_minimum_size = Vector2(170, 42)
			b.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			b.clip_text = true
			b.focus_mode = Control.FOCUS_ALL
			b.add_theme_stylebox_override("focus", _field_style(Color(0,0,0,0), TEAL, 2))
			b.add_theme_font_size_override("font_size", 14)
			b.add_theme_stylebox_override("normal", _choice_style(color, false, false))
			b.add_theme_stylebox_override("hover", _choice_style(color, false, true))
			b.add_theme_stylebox_override("pressed", _choice_style(color, true, false))
			b.add_theme_stylebox_override("hover_pressed", _choice_style(color, true, true))
			b.add_theme_color_override("font_color", Color(0.8, 0.78, 0.9))
			b.add_theme_color_override("font_hover_color", Color.WHITE)
			b.add_theme_color_override("font_pressed_color", Color.WHITE)
			b.add_theme_color_override("font_hover_pressed_color", Color.WHITE)
			b.toggled.connect(_on_choice.bind(sp))
			b.mouse_entered.connect(func(): _show_detail(sp))
			b.mouse_exited.connect(func(): _show_detail(_equipped_of(el)))
			row.add_child(b)
			entries.append({"button": b, "spell": sp})
		_choice_buttons[el] = entries

	v.add_child(_divider())
	# Fixed height: hovering through spells must not make the card jump.
	spell_detail = Label.new()
	spell_detail.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	spell_detail.custom_minimum_size = Vector2(0, 62)
	spell_detail.vertical_alignment = VERTICAL_ALIGNMENT_TOP
	spell_detail.add_theme_font_size_override("font_size", 14)
	spell_detail.add_theme_color_override("font_color", IVORY)
	v.add_child(spell_detail)
	refresh_grimoire()


func _choice_style(color: Color, on: bool, hover: bool) -> StyleBoxFlat:
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color("18202b").lerp(color, 0.14 if on else 0.025)
	if hover:
		sb.bg_color = sb.bg_color.lightened(0.08)
	sb.border_color = color.lightened(0.08) if on else Color(0.73,0.65,0.53,0.14 if not hover else 0.32)
	sb.set_border_width_all(2 if on else 1)
	sb.set_corner_radius_all(8)
	sb.content_margin_left = 10
	sb.content_margin_right = 10
	return sb


func _equipped_of(el: String) -> Dictionary:
	return Data.equipped[Data.elements.find(el)]


func _on_choice(on: bool, sp: Dictionary) -> void:
	if on:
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
	spell_detail.text = "%s  ·  %s\n%s" % [sp.name, "  ·  ".join(parts), sp.desc]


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
	status.add_theme_color_override("font_color", Color(0.8, 0.8, 0.9))
	status.text = "Conectando..."
	join_button.disabled = true
	join_requested.emit(server_edit.text.strip_edges(), name_edit.text.strip_edges(),
		"2v2" if mode_select.selected == 1 else "ffa")


func show_error(msg: String) -> void:
	status.add_theme_color_override("font_color", Color("ff9a8a"))
	status.text = msg
	join_button.disabled = false


func reset() -> void:
	status.text = ""
	join_button.disabled = false
