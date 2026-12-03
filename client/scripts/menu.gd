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


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var shade := ColorRect.new()
	shade.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	shade.color = Color(0.03, 0.02, 0.07, 0.45)
	shade.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(shade)

	card = PanelContainer.new()
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color(0.06, 0.05, 0.11, 0.9)
	sb.border_color = Color(1, 1, 1, 0.12)
	sb.set_border_width_all(1)
	sb.set_corner_radius_all(14)
	sb.content_margin_left = 32
	sb.content_margin_right = 32
	sb.content_margin_top = 28
	sb.content_margin_bottom = 28
	card.add_theme_stylebox_override("panel", sb)
	Hud.place(card, Vector2(0, 0.5), Vector2(90, 0), Vector2(420, 0))
	card.grow_vertical = Control.GROW_DIRECTION_BOTH
	add_child(card)

	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 12)
	card.add_child(v)

	var title := Label.new()
	title.text = "BRAWL ARCANO"
	title.add_theme_font_size_override("font_size", 44)
	title.add_theme_color_override("font_color", Color("ffd27a"))
	title.add_theme_constant_override("outline_size", 10)
	title.add_theme_color_override("font_outline_color", Color(0.3, 0.1, 0.0, 0.9))
	v.add_child(title)
	var tag := Label.new()
	tag.text = "Oito elementos, quatro magos, uma ilha pequena demais."
	tag.add_theme_color_override("font_color", Color(0.78, 0.75, 0.9))
	tag.autowrap_mode = TextServer.AUTOWRAP_WORD
	v.add_child(tag)
	v.add_child(HSeparator.new())

	v.add_child(_caption("Seu nome"))
	name_edit = LineEdit.new()
	name_edit.max_length = 14
	name_edit.text = "Mago%d" % (randi() % 900 + 100)
	v.add_child(name_edit)

	v.add_child(_caption("Modo"))
	mode_select = OptionButton.new()
	mode_select.add_item("Todos contra todos (4 magos)", 0)
	mode_select.add_item("2x2 em equipe", 1)
	v.add_child(mode_select)

	v.add_child(_caption("Servidor"))
	server_edit = LineEdit.new()
	server_edit.text = "ws://localhost:2567"
	v.add_child(server_edit)

	join_button = Button.new()
	join_button.text = "Entrar na arena"
	join_button.custom_minimum_size = Vector2(0, 48)
	join_button.add_theme_font_size_override("font_size", 20)
	var bsb := StyleBoxFlat.new()
	bsb.bg_color = Color("c4561c")
	bsb.set_corner_radius_all(8)
	var bsb_hover := bsb.duplicate()
	bsb_hover.bg_color = Color("e06a28")
	join_button.add_theme_stylebox_override("normal", bsb)
	join_button.add_theme_stylebox_override("hover", bsb_hover)
	join_button.add_theme_stylebox_override("pressed", bsb)
	join_button.pressed.connect(_on_join)
	v.add_child(join_button)
	name_edit.text_submitted.connect(func(_t): _on_join())

	status = Label.new()
	status.add_theme_color_override("font_color", Color("ff9a8a"))
	status.autowrap_mode = TextServer.AUTOWRAP_WORD
	v.add_child(status)

	_build_grimoire()


func _card_style() -> StyleBoxFlat:
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color(0.06, 0.05, 0.11, 0.9)
	sb.border_color = Color(1, 1, 1, 0.12)
	sb.set_border_width_all(1)
	sb.set_corner_radius_all(14)
	sb.content_margin_left = 24
	sb.content_margin_right = 24
	sb.content_margin_top = 22
	sb.content_margin_bottom = 22
	return sb


func _build_grimoire() -> void:
	grimoire = PanelContainer.new()
	grimoire.add_theme_stylebox_override("panel", _card_style())
	Hud.place(grimoire, Vector2(1, 0.5), Vector2(-90 - 620, 0), Vector2(620, 0))
	grimoire.grow_vertical = Control.GROW_DIRECTION_BOTH
	add_child(grimoire)

	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 6)
	grimoire.add_child(v)
	var title := Label.new()
	title.text = "Grimório"
	title.add_theme_font_size_override("font_size", 26)
	title.add_theme_color_override("font_color", Color("ffd27a"))
	v.add_child(title)
	var sub := _caption("Leve um feitiço de cada elemento. Teclas 1 a 8 na partida.")
	v.add_child(sub)
	var gap := Control.new()
	gap.custom_minimum_size = Vector2(0, 4)
	v.add_child(gap)

	for i in Data.elements.size():
		var el: String = Data.elements[i]
		var options: Array = Data.spells_by_element[el]
		var color := Data.spell_color(options[0].id)
		var row := HBoxContainer.new()
		row.add_theme_constant_override("separation", 6)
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
			b.custom_minimum_size = Vector2(160, 40)
			b.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			b.clip_text = true
			b.focus_mode = Control.FOCUS_NONE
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

	v.add_child(HSeparator.new())
	# Fixed height: hovering through spells must not make the card jump.
	spell_detail = Label.new()
	spell_detail.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	spell_detail.custom_minimum_size = Vector2(0, 62)
	spell_detail.vertical_alignment = VERTICAL_ALIGNMENT_TOP
	spell_detail.add_theme_font_size_override("font_size", 14)
	spell_detail.add_theme_color_override("font_color", Color(0.82, 0.8, 0.92))
	v.add_child(spell_detail)
	refresh_grimoire()


func _choice_style(color: Color, on: bool, hover: bool) -> StyleBoxFlat:
	var sb := StyleBoxFlat.new()
	sb.bg_color = color.darkened(0.55 if on else 0.86)
	if hover:
		sb.bg_color = sb.bg_color.lightened(0.08)
	sb.border_color = color if on else Color(1, 1, 1, 0.1 if not hover else 0.22)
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
	l.add_theme_color_override("font_color", Color(0.7, 0.68, 0.82))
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
