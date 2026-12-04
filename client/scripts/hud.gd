class_name Hud
extends Control
## In-match HUD, built in code. Motion: energetic (pops with overshoot ~150-250 ms, exits ease-in).

signal fill_bots_pressed
signal clear_bots_pressed
signal start_pressed
signal arena_picked(id: String)
signal leave_pressed

const BG := Color(0.05, 0.04, 0.09, 0.82)
const EDGE := Color(1, 1, 1, 0.08)
const TEXT_DIM := Color(0.75, 0.72, 0.85)

var timer_label: Label
var score_label: Label
var banner: Label
var sub_banner: Label
var hp_bar: ProgressBar
var mana_bar: ProgressBar
var hp_text: Label
var mana_text: Label
var dash_label: Label
var spell_slots: Array = []        # [{panel, icon, cd, key, style, id}]
var spell_info: Label
var spell_bar: HBoxContainer
var killfeed: VBoxContainer
var lobby_panel: PanelContainer
var lobby_title: Label
var lobby_list: VBoxContainer
var lobby_hint: Label
var btn_fill: Button
var btn_clear: Button
var btn_start: Button
var arena_name: Label
var arena_desc: Label
var btn_arena_prev: Button
var btn_arena_next: Button
var _arena_id := ""
var scoreboard: PanelContainer
var score_grid: GridContainer
var vignette: ColorRect
var shield_frame: Panel   # golden screen edge while your Barreira is up

var _selected := 0
var _last_phase := ""
var _last_count := -1
var _my_alive := true
var _lobby_sig := ""
var _score_sig := ""


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	_build_vignette()
	_build_top()
	_build_banner()
	_build_vitals()
	_build_spellbar()
	_build_killfeed()
	_build_lobby()
	_build_scoreboard()
	_build_controls_hint()


# ------------------------------------------------------------------ helpers

## Anchor `c` to one point of its parent (0..1 per axis) and lay out its rect relative to that
## point. Containers then grow from there to their minimum size.
static func place(c: Control, anchor: Vector2, offset: Vector2, size: Vector2) -> void:
	c.anchor_left = anchor.x
	c.anchor_right = anchor.x
	c.anchor_top = anchor.y
	c.anchor_bottom = anchor.y
	c.offset_left = offset.x
	c.offset_top = offset.y
	c.offset_right = offset.x + size.x
	c.offset_bottom = offset.y + size.y
	c.grow_horizontal = Control.GROW_DIRECTION_BOTH if anchor.x == 0.5 else (Control.GROW_DIRECTION_BEGIN if anchor.x == 1.0 else Control.GROW_DIRECTION_END)


func _panel_style(border: Color = EDGE, radius := 8) -> StyleBoxFlat:
	var sb := StyleBoxFlat.new()
	sb.bg_color = BG
	sb.border_color = border
	sb.set_border_width_all(1)
	sb.set_corner_radius_all(radius)
	sb.content_margin_left = 12
	sb.content_margin_right = 12
	sb.content_margin_top = 8
	sb.content_margin_bottom = 8
	return sb


func _label(text: String, size := 18, color := Color.WHITE) -> Label:
	var l := Label.new()
	l.text = text
	l.add_theme_font_size_override("font_size", size)
	l.add_theme_color_override("font_color", color)
	l.add_theme_constant_override("outline_size", 6 if size >= 22 else 0)
	l.add_theme_color_override("font_outline_color", Color(0, 0, 0, 0.8))
	l.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return l


func _bar(color: Color) -> ProgressBar:
	var b := ProgressBar.new()
	b.show_percentage = false
	b.custom_minimum_size = Vector2(300, 18)
	var bg := StyleBoxFlat.new()
	bg.bg_color = Color(0, 0, 0, 0.55)
	bg.set_corner_radius_all(4)
	var fill := StyleBoxFlat.new()
	fill.bg_color = color
	fill.set_corner_radius_all(4)
	b.add_theme_stylebox_override("background", bg)
	b.add_theme_stylebox_override("fill", fill)
	b.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return b


func _button(text: String, accent: Color) -> Button:
	var b := Button.new()
	b.text = text
	b.custom_minimum_size = Vector2(0, 40)
	b.add_theme_font_size_override("font_size", 17)
	for state in ["normal", "hover", "pressed", "disabled", "focus"]:
		var sb := _panel_style(accent if state != "disabled" else EDGE, 6)
		sb.bg_color = accent.darkened(0.6 if state == "normal" else 0.45 if state == "hover" else 0.75)
		if state == "focus":
			sb.draw_center = false
		b.add_theme_stylebox_override(state, sb)
	b.add_theme_color_override("font_disabled_color", Color(1, 1, 1, 0.35))
	return b


func _pop(c: Control, from := 0.6) -> void:
	c.pivot_offset = c.size * 0.5
	c.scale = Vector2.ONE * from
	c.modulate.a = 0.0
	var tw := c.create_tween().set_parallel(true)
	tw.tween_property(c, "scale", Vector2.ONE, 0.22).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
	tw.tween_property(c, "modulate:a", 1.0, 0.12)


# ------------------------------------------------------------------ build

func _build_vignette() -> void:
	vignette = ColorRect.new()
	vignette.set_anchors_preset(Control.PRESET_FULL_RECT)
	vignette.mouse_filter = Control.MOUSE_FILTER_IGNORE
	vignette.color = Color(0.9, 0.05, 0.1, 0.0)
	add_child(vignette)
	shield_frame = Panel.new()
	shield_frame.set_anchors_preset(Control.PRESET_FULL_RECT)
	shield_frame.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var sb := StyleBoxFlat.new()
	sb.draw_center = false
	sb.border_color = Color(1, 0.88, 0.5, 0.55)
	sb.set_border_width_all(10)
	sb.shadow_color = Color(1, 0.85, 0.4, 0.25)
	sb.shadow_size = 24
	shield_frame.add_theme_stylebox_override("panel", sb)
	shield_frame.visible = false
	add_child(shield_frame)


func set_shield(on: bool) -> void:
	if on == shield_frame.visible:
		return
	shield_frame.visible = on
	if on:
		shield_frame.modulate.a = 0.0
		shield_frame.create_tween().tween_property(shield_frame, "modulate:a", 1.0, 0.15)


func _build_top() -> void:
	var box := VBoxContainer.new()
	place(box, Vector2(0.5, 0), Vector2(-200, 12), Vector2(400, 0))
	box.alignment = BoxContainer.ALIGNMENT_CENTER
	box.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(box)
	timer_label = _label("--:--", 34)
	timer_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	box.add_child(timer_label)
	score_label = _label("", 20, TEXT_DIM)
	score_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	box.add_child(score_label)


func _build_banner() -> void:
	banner = _label("", 86)
	place(banner, Vector2(0.5, 0.5), Vector2(-450, -210), Vector2(900, 110))
	banner.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	banner.add_theme_constant_override("outline_size", 14)
	add_child(banner)
	sub_banner = _label("", 26, TEXT_DIM)
	place(sub_banner, Vector2(0.5, 0.5), Vector2(-450, -95), Vector2(900, 40))
	sub_banner.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	add_child(sub_banner)


func _build_vitals() -> void:
	var panel := PanelContainer.new()
	panel.add_theme_stylebox_override("panel", _panel_style())
	place(panel, Vector2(0, 1), Vector2(20, -20), Vector2(0, 0))
	panel.grow_vertical = Control.GROW_DIRECTION_BEGIN
	panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(panel)
	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 6)
	panel.add_child(v)
	var hp_row := HBoxContainer.new()
	hp_bar = _bar(Color("3ee07a"))
	hp_row.add_child(hp_bar)
	hp_text = _label("100", 16)
	hp_text.custom_minimum_size = Vector2(56, 0)
	hp_text.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	hp_row.add_child(hp_text)
	v.add_child(hp_row)
	var mana_row := HBoxContainer.new()
	mana_bar = _bar(Color("4f8dff"))
	mana_bar.custom_minimum_size.y = 12
	mana_row.add_child(mana_bar)
	mana_text = _label("100", 14, TEXT_DIM)
	mana_text.custom_minimum_size = Vector2(56, 0)
	mana_text.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	mana_row.add_child(mana_text)
	v.add_child(mana_row)
	dash_label = _label("Shift: avanço pronto", 13, TEXT_DIM)
	v.add_child(dash_label)


func _build_spellbar() -> void:
	var holder := VBoxContainer.new()
	place(holder, Vector2(0.5, 1), Vector2(-380, -22), Vector2(760, 0))
	holder.grow_vertical = Control.GROW_DIRECTION_BEGIN
	holder.mouse_filter = Control.MOUSE_FILTER_IGNORE
	holder.alignment = BoxContainer.ALIGNMENT_END
	add_child(holder)
	spell_info = _label("", 16, TEXT_DIM)
	spell_info.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	holder.add_child(spell_info)
	var bar := HBoxContainer.new()
	bar.alignment = BoxContainer.ALIGNMENT_CENTER
	bar.add_theme_constant_override("separation", 8)
	bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	holder.add_child(bar)
	spell_bar = bar
	refresh_spellbar()


## Rebuilds the eight slots from the equipped grimoire (it can change between matches).
func refresh_spellbar() -> void:
	for c in spell_bar.get_children():
		c.queue_free()
	spell_slots.clear()
	var bar := spell_bar
	for i in Data.equipped.size():
		var s: Dictionary = Data.equipped[i]
		var color := Color(s.color)
		var panel := Panel.new()
		panel.custom_minimum_size = Vector2(76, 76)
		panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
		var style := _panel_style(color.darkened(0.3), 10)
		style.bg_color = color.darkened(0.78)
		style.set_border_width_all(2)
		panel.add_theme_stylebox_override("panel", style)
		bar.add_child(panel)
		var icon := TextureRect.new()
		icon.texture = SpellArt.texture(s)
		icon.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
		icon.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
		icon.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
		icon.set_anchors_preset(Control.PRESET_FULL_RECT)
		icon.offset_left = 4
		icon.offset_top = 4
		icon.offset_right = -4
		icon.offset_bottom = -4
		# The painting already carries its element palette; avoid tinting it.
		if not SpellArt.has_illustration(s.id):
			icon.modulate = color.lightened(0.25)
		icon.mouse_filter = Control.MOUSE_FILTER_IGNORE
		panel.add_child(icon)
		var cd := ColorRect.new()
		cd.color = Color(0, 0, 0, 0.62)
		cd.set_anchors_preset(Control.PRESET_FULL_RECT)
		cd.anchor_top = 1.0
		cd.offset_left = 4
		cd.offset_right = -4
		cd.offset_bottom = -4
		cd.mouse_filter = Control.MOUSE_FILTER_IGNORE
		panel.add_child(cd)
		# Readable key badge and name plaque remain above the cooldown layer.
		var key_bg := ColorRect.new()
		key_bg.color = Color(0.035, 0.024, 0.05, 0.82)
		key_bg.position = Vector2(5, 5)
		key_bg.size = Vector2(18, 19)
		key_bg.mouse_filter = Control.MOUSE_FILTER_IGNORE
		panel.add_child(key_bg)
		var key := _label(str(i + 1), 13, Color.WHITE)
		key.set_anchors_preset(Control.PRESET_FULL_RECT)
		key.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		key.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
		key_bg.add_child(key)
		var name_bg := ColorRect.new()
		name_bg.color = Color(0.035, 0.024, 0.05, 0.84)
		name_bg.set_anchors_preset(Control.PRESET_BOTTOM_WIDE)
		name_bg.offset_left = 4
		name_bg.offset_right = -4
		name_bg.offset_top = -26
		name_bg.offset_bottom = -4
		name_bg.mouse_filter = Control.MOUSE_FILTER_IGNORE
		panel.add_child(name_bg)
		var name_l := _label(s.name, 10, Color(1, 1, 1, 0.9))
		name_l.set_anchors_preset(Control.PRESET_BOTTOM_WIDE)
		name_l.offset_top = -26
		name_l.offset_bottom = -4
		name_l.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		name_l.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
		name_l.add_theme_constant_override("line_spacing", -3)
		name_l.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		panel.add_child(name_l)
		spell_slots.append({"panel": panel, "icon": icon, "cd": cd, "style": style, "id": s.id, "color": color})
	set_selected(0)


func _build_killfeed() -> void:
	killfeed = VBoxContainer.new()
	place(killfeed, Vector2(1, 0), Vector2(-380, 16), Vector2(360, 0))
	killfeed.alignment = BoxContainer.ALIGNMENT_BEGIN
	killfeed.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(killfeed)


func _build_lobby() -> void:
	lobby_panel = PanelContainer.new()
	lobby_panel.add_theme_stylebox_override("panel", _panel_style(Color(1, 1, 1, 0.15), 12))
	place(lobby_panel, Vector2(0, 0.5), Vector2(24, 0), Vector2(330, 0))
	lobby_panel.grow_vertical = Control.GROW_DIRECTION_BOTH
	add_child(lobby_panel)
	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 8)
	lobby_panel.add_child(v)
	lobby_title = _label("Sala", 22)
	v.add_child(lobby_title)
	lobby_list = VBoxContainer.new()
	v.add_child(lobby_list)
	v.add_child(HSeparator.new())
	v.add_child(_label("Arena", 13, TEXT_DIM))
	var arena_row := HBoxContainer.new()
	arena_row.add_theme_constant_override("separation", 6)
	v.add_child(arena_row)
	btn_arena_prev = _button("‹", Color("8a7dff"))
	btn_arena_prev.custom_minimum_size = Vector2(44, 40)
	btn_arena_prev.add_theme_font_size_override("font_size", 24)
	btn_arena_prev.tooltip_text = "Arena anterior"
	btn_arena_prev.pressed.connect(_step_arena.bind(-1))
	arena_row.add_child(btn_arena_prev)
	arena_name = _label("", 18, Color("ffd27a"))
	arena_name.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	arena_name.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	arena_name.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	arena_row.add_child(arena_name)
	btn_arena_next = _button("›", Color("8a7dff"))
	btn_arena_next.custom_minimum_size = Vector2(44, 40)
	btn_arena_next.add_theme_font_size_override("font_size", 24)
	btn_arena_next.tooltip_text = "Próxima arena"
	btn_arena_next.pressed.connect(_step_arena.bind(1))
	arena_row.add_child(btn_arena_next)
	arena_desc = _label("", 13, TEXT_DIM)
	arena_desc.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	arena_desc.custom_minimum_size = Vector2(300, 54)
	v.add_child(arena_desc)
	v.add_child(HSeparator.new())
	lobby_hint = _label("", 14, TEXT_DIM)
	lobby_hint.autowrap_mode = TextServer.AUTOWRAP_WORD
	lobby_hint.custom_minimum_size = Vector2(300, 0)
	v.add_child(lobby_hint)
	btn_fill = _button("Completar com bots", Color("4f8dff"))
	btn_fill.pressed.connect(func(): fill_bots_pressed.emit())
	v.add_child(btn_fill)
	btn_clear = _button("Remover bots", Color("8a8aa8"))
	btn_clear.pressed.connect(func(): clear_bots_pressed.emit())
	v.add_child(btn_clear)
	btn_start = _button("Iniciar partida", Color("ff8a3d"))
	btn_start.pressed.connect(func(): start_pressed.emit())
	v.add_child(btn_start)
	var leave := _button("Sair da sala (Esc)", Color("ff4b6b"))
	leave.pressed.connect(func(): leave_pressed.emit())
	v.add_child(leave)


func _build_scoreboard() -> void:
	scoreboard = PanelContainer.new()
	scoreboard.add_theme_stylebox_override("panel", _panel_style(Color(1, 1, 1, 0.15), 12))
	place(scoreboard, Vector2(0.5, 0.5), Vector2(-250, 30), Vector2(500, 0))
	scoreboard.mouse_filter = Control.MOUSE_FILTER_IGNORE
	scoreboard.visible = false
	add_child(scoreboard)
	score_grid = GridContainer.new()
	score_grid.columns = 4
	score_grid.add_theme_constant_override("h_separation", 28)
	scoreboard.add_child(score_grid)


func _build_controls_hint() -> void:
	var l := _label("WASD mover · Mouse olhar · Clique lançar · 1-8 / Q E / roda trocar magia · Espaço pular · Shift avanço · Tab placar · Esc solta o mouse",
		13, Color(1, 1, 1, 0.45))
	place(l, Vector2(0, 0), Vector2(16, 10), Vector2(880, 22))
	add_child(l)


# ------------------------------------------------------------------ updates

func set_selected(i: int) -> void:
	_selected = i
	for j in spell_slots.size():
		var slot: Dictionary = spell_slots[j]
		var on := j == i
		slot.style.border_color = Color.WHITE if on else slot.color.darkened(0.3)
		slot.style.set_border_width_all(3 if on else 2)
		slot.panel.pivot_offset = slot.panel.size * 0.5
		var tw: Tween = slot.panel.create_tween()
		tw.tween_property(slot.panel, "scale", Vector2.ONE * (1.12 if on else 1.0), 0.15) \
			.set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
	var s: Dictionary = Data.equipped[i]
	spell_info.text = "%s · %d mana · %s" % [s.name, s.cost, s.desc]


func update_cooldowns(cooldowns: Dictionary, now: float, mana: float) -> void:
	for slot in spell_slots:
		var s: Dictionary = Data.spell(slot.id)
		var ready_at: float = cooldowns.get(slot.id, 0.0)
		var left := maxf(0.0, ready_at - now)
		slot.cd.anchor_top = 1.0 - clampf(left / float(s.cooldown), 0.0, 1.0)
		slot.icon.modulate.a = 1.0 if mana >= s.cost else 0.3


func update_dash(cooldown_left: float) -> void:
	dash_label.text = "Shift: avanço pronto" if cooldown_left <= 0.0 else "Shift: avanço em %.1fs" % cooldown_left


func update_state(s: Dictionary, my_id: String) -> void:
	var players: Dictionary = s.get("players", {})
	var me: Dictionary = players.get(my_id, {})
	var phase: String = s.get("phase", "lobby")
	var mode: String = s.get("mode", "ffa")
	var t: float = s.get("timeLeft", 0.0)

	if not me.is_empty():
		hp_bar.max_value = Data.player.maxHp
		hp_bar.value = me.hp
		hp_text.text = str(ceili(me.hp))
		mana_bar.max_value = Data.player.maxMana
		mana_bar.value = me.mana
		mana_text.text = str(floori(me.mana))
		if _my_alive and not me.alive:
			show_banner("", "Você caiu. Renascendo...", Color.WHITE, false)
		elif not _my_alive and me.alive:
			sub_banner.text = ""
		_my_alive = me.alive

	match phase:
		"lobby":
			timer_label.text = "Aquecimento"
		"countdown":
			timer_label.text = "Preparar"
			var n := ceili(t)
			if n != _last_count and n > 0:
				_last_count = n
				show_banner(str(n), "", Color("ffd27a"))
		"playing":
			timer_label.text = "%d:%02d" % [int(t) / 60, int(t) % 60]
		"ended":
			timer_label.text = "Fim"
	if phase != _last_phase:
		if phase == "playing":
			show_banner("LUTEM!", "", Color("ff8a3d"))
			_last_count = -1
		elif phase == "ended":
			show_banner(s.get("winner", ""), "venceu a partida!" if s.get("winner", "") != "Empate" else "", Color("ffd27a"))
		elif phase == "lobby" and _last_phase != "":
			banner.text = ""
			sub_banner.text = ""
		_last_phase = phase

	var target: int = s.get("targetScore", 10)
	if mode == "2v2":
		score_label.text = "Azul %d  ·  %d Vermelho   (meta %d)" % [s.get("scoreA", 0), s.get("scoreB", 0), target]
	else:
		var best := 0
		for p in players.values():
			best = maxi(best, p.kills)
		var mine: int = me.get("kills", 0)
		score_label.text = "Seus abates %d  ·  líder %d   (meta %d)" % [mine, best, target]

	lobby_panel.visible = phase == "lobby"
	if lobby_panel.visible:
		_update_lobby(s, players, my_id)
	scoreboard.visible = phase == "ended" or Input.is_action_pressed("scoreboard")
	if scoreboard.visible:
		_update_scoreboard(players, my_id, mode)


func _update_lobby(s: Dictionary, players: Dictionary, my_id: String) -> void:
	var is_host: bool = s.get("host", "") == my_id
	var mode: String = s.get("mode", "ffa")
	lobby_title.text = "Sala · %s" % ("2x2 em equipe" if mode == "2v2" else "Todos contra todos")
	_arena_id = s.get("arena", Data.DEFAULT_ARENA)
	var a: Dictionary = Data.arenas.get(_arena_id, {})
	arena_name.text = a.get("name", _arena_id)
	arena_desc.text = a.get("desc", "")
	btn_arena_prev.visible = is_host
	btn_arena_next.visible = is_host
	var sig := "%s|%s" % [s.get("host", ""), ",".join(players.keys().map(func(k): return "%s:%s:%d" % [k, players[k].name, players[k].team]))]
	if sig == _lobby_sig:
		return
	_lobby_sig = sig
	for c in lobby_list.get_children():
		c.queue_free()
	var bots := 0
	for id in players:
		var p: Dictionary = players[id]
		if p.bot:
			bots += 1
		var tag := " (você)" if id == my_id else (" (anfitrião)" if id == s.get("host", "") else "")
		var team_txt := ("  [Azul]" if p.team == 1 else "  [Vermelho]") if mode == "2v2" else ""
		lobby_list.add_child(_label("● %s%s%s" % [p.name, team_txt, tag], 16, Data.team_color(p.team).lightened(0.3)))
	btn_fill.visible = is_host
	btn_clear.visible = is_host
	btn_start.visible = is_host
	btn_fill.disabled = players.size() >= 4
	btn_clear.disabled = bots == 0
	btn_start.disabled = players.size() < 2
	lobby_hint.text = "Treine à vontade: no aquecimento nada conta no placar." if is_host \
		else "Aguardando o anfitrião iniciar a partida. Treine enquanto isso."


## Host only: the server switches the arena and respawns everyone on it.
func _step_arena(dir: int) -> void:
	var ids: Array = Data.arena_ids
	if ids.is_empty():
		return
	arena_picked.emit(ids[wrapi(ids.find(_arena_id) + dir, 0, ids.size())])


func _update_scoreboard(players: Dictionary, my_id: String, mode: String) -> void:
	var sig := ",".join(players.keys().map(func(k): return "%s:%d:%d" % [k, players[k].kills, players[k].deaths]))
	if sig == _score_sig:
		return
	_score_sig = sig
	for c in score_grid.get_children():
		c.queue_free()
	for h in ["Mago", "Time", "Abates", "Quedas"]:
		score_grid.add_child(_label(h, 15, TEXT_DIM))
	var ids := players.keys()
	ids.sort_custom(func(a, b): return players[a].kills > players[b].kills)
	for id in ids:
		var p: Dictionary = players[id]
		var col := Data.team_color(p.team).lightened(0.3)
		score_grid.add_child(_label(p.name + (" (você)" if id == my_id else ""), 17, col))
		score_grid.add_child(_label(("Azul" if p.team == 1 else "Vermelho") if mode == "2v2" else "-", 17, col))
		score_grid.add_child(_label(str(p.kills), 17))
		score_grid.add_child(_label(str(p.deaths), 17))


func show_banner(text: String, sub: String, color: Color, pop := true) -> void:
	banner.text = text
	banner.add_theme_color_override("font_color", color)
	sub_banner.text = sub
	if pop and text != "":
		_pop(banner, 1.6)
		var my_text := text
		get_tree().create_timer(1.1).timeout.connect(func():
			if banner.text == my_text and _last_phase != "ended":
				var tw := banner.create_tween()
				tw.tween_property(banner, "modulate:a", 0.0, 0.2).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
				tw.tween_callback(func(): banner.text = ""; banner.modulate.a = 1.0))


func add_kill(killer: String, killer_color: Color, victim: String, victim_color: Color, kind: String) -> void:
	var row := PanelContainer.new()
	row.add_theme_stylebox_override("panel", _panel_style(EDGE, 6))
	row.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var h := HBoxContainer.new()
	h.add_theme_constant_override("separation", 8)
	h.alignment = BoxContainer.ALIGNMENT_END
	row.add_child(h)
	if killer != "":
		h.add_child(_label(killer, 16, killer_color))
	var how := _verb(kind)
	if kind == "fall":
		how = "caiu da arena" if killer == "" else "derrubou"
	elif killer == "":
		how = "a lava derreteu" if kind == "lava" else "uma armadilha pegou"
	h.add_child(_label(how, 14, TEXT_DIM))
	h.add_child(_label(victim, 16, victim_color))
	killfeed.add_child(row)
	row.modulate.a = 0.0
	row.position.x = 40
	var tw := row.create_tween().set_parallel(true)
	tw.tween_property(row, "modulate:a", 1.0, 0.15)
	tw.chain().tween_interval(5.0)
	tw.chain().tween_property(row, "modulate:a", 0.0, 0.3).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	tw.chain().tween_callback(row.queue_free)
	while killfeed.get_child_count() > 5:
		killfeed.get_child(0).queue_free()


func _verb(kind: String) -> String:
	match Data.element_of(kind):
		"fire", "burn": return "incinerou"
		"lava": return "jogou na lava"
		"water": return "afogou"
		"thunder": return "eletrocutou"
		"rock": return "esmagou"
		"ice": return "congelou"
		"gravity": return "esmagou no vácuo"
		"wind": return "soprou"
		"crystal": return "explodiu um cristal em"
	return "derrotou"


func flash_damage(amount: float) -> void:
	vignette.color.a = clampf(0.1 + amount / 60.0, 0.1, 0.35)
	var tw := vignette.create_tween()
	tw.tween_property(vignette, "color:a", 0.0, 0.35).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
