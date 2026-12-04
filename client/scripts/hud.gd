class_name Hud
extends Control
## In-match HUD, built in code. Motion: energetic (pops with overshoot ~150-250 ms, exits ease-in).

signal fill_bots_pressed
signal clear_bots_pressed
signal start_pressed
signal arena_picked(id: String)
signal leave_pressed

const BG := Color(0.055, 0.044, 0.051, 0.88)
const EDGE := Color(0.56, 0.42, 0.25, 0.52)
const TEXT_DIM := Color("ded2b8")
const IVORY := Color("fff0cf")
const BRASS := Color("c9a56b")
const HUD_ART := "res://assets/art/hud/"

var timer_label: Label
var score_label: Label
var banner: Label
var sub_banner: Label
var hp_bar: ArcaneReservoir
var mana_bar: ArcaneReservoir
var hp_text: Label
var mana_text: Label
var dash_label: Label
var spell_slots: Array = []        # [{panel, medal, icon, frame, material, key, id}]
var spell_info: Label
var spell_tip: Label
var _tip_tween: Tween
var controls_hint: Label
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
var shield_frame: ColorRect   # subtle golden edge while Barreira is up

var ritual_label: Label
var weather_label: Label
var status_label: Label
var ritual_notice_label: Label
var _notice_tween: Tween
var _selected := 0
var _last_phase := ""
var _last_count := -1
var _my_alive := true
var _lobby_sig := ""
var _score_sig := ""


func _ready() -> void:
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	theme = ArcaneTheme.interface_theme()
	_build_vignette()
	_build_top()
	_build_banner()
	_build_vitals()
	_build_spellbar()
	_build_ritual()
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
	l.add_theme_constant_override("outline_size", 4 if size >= 22 else 2)
	l.add_theme_color_override("font_outline_color", Color(0.025, 0.017, 0.03, 0.88))
	l.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return l


func _art_texture(asset: String, at: Vector2, extent: Vector2) -> TextureRect:
	var art := TextureRect.new()
	art.texture = load(HUD_ART + asset + ".png") as Texture2D
	art.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	art.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	art.position = at
	art.size = extent
	art.mouse_filter = Control.MOUSE_FILTER_IGNORE
	art.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	return art


func _relic_number(text: String, at: Vector2, extent: Vector2, parent: Control) -> Label:
	var label := _label(text, 23, IVORY)
	label.add_theme_font_override("font", ArcaneTheme.DISPLAY)
	label.add_theme_constant_override("outline_size", 5)
	label.position = at
	label.size = extent
	label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	parent.add_child(label)
	return label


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
	vignette.color = Color(0.72, 0.025, 0.04, 0.0)
	var fade := ShaderMaterial.new()
	fade.shader = preload("res://shaders/arcane_damage_edge.gdshader")
	vignette.material = fade
	add_child(vignette)
	shield_frame = ColorRect.new()
	shield_frame.set_anchors_preset(Control.PRESET_FULL_RECT)
	shield_frame.mouse_filter = Control.MOUSE_FILTER_IGNORE
	shield_frame.color = Color(1.0, 0.72, 0.29, 0.22)
	var shield_mat := ShaderMaterial.new()
	shield_mat.shader = preload("res://shaders/arcane_damage_edge.gdshader")
	shield_frame.material = shield_mat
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
	place(box, Vector2(0.5, 0), Vector2(-200, 11), Vector2(400, 0))
	box.alignment = BoxContainer.ALIGNMENT_CENTER
	box.add_theme_constant_override("separation", 0)
	box.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(box)
	timer_label = _label("--:--", 32, IVORY)
	timer_label.add_theme_font_override("font", ArcaneTheme.DISPLAY)
	timer_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	box.add_child(timer_label)
	var ornament := _art_texture("astral_crest", Vector2.ZERO, Vector2(150, 31))
	ornament.custom_minimum_size = Vector2(150, 28)
	ornament.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	ornament.modulate = Color(1.0, 0.92, 0.78, 0.88)
	box.add_child(ornament)
	score_label = _label("", 18, IVORY)
	score_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	box.add_child(score_label)


func _build_banner() -> void:
	banner = _label("", 86)
	banner.add_theme_font_override("font", ArcaneTheme.DISPLAY)
	place(banner, Vector2(0.5, 0.5), Vector2(-450, -210), Vector2(900, 110))
	banner.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	banner.add_theme_constant_override("outline_size", 14)
	add_child(banner)
	sub_banner = _label("", 26, TEXT_DIM)
	place(sub_banner, Vector2(0.5, 0.5), Vector2(-450, -95), Vector2(900, 40))
	sub_banner.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	add_child(sub_banner)


func _build_vitals() -> void:
	# Two small artifacts suspended at the edge of the view, no screen-covering panel.
	var talismans := Control.new()
	place(talismans, Vector2(0, 1), Vector2(22, -184), Vector2(185, 170))
	talismans.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(talismans)
	hp_bar = ArcaneReservoir.new()
	hp_bar.configure(false)
	hp_bar.position = Vector2(0, 0)
	hp_bar.size = Vector2(78, 132)
	talismans.add_child(hp_bar)
	mana_bar = ArcaneReservoir.new()
	mana_bar.configure(true)
	mana_bar.position = Vector2(88, 9)
	mana_bar.size = Vector2(73, 123)
	talismans.add_child(mana_bar)
	hp_text = _relic_number("100", Vector2(0, 48), Vector2(78, 31), talismans)
	mana_text = _relic_number("100", Vector2(88, 54), Vector2(73, 30), talismans)
	for i in 2:
		var title := _label("VIDA" if i == 0 else "MANA", 14, IVORY)
		title.add_theme_font_override("font", ArcaneTheme.DISPLAY)
		title.position = Vector2(0 if i == 0 else 88, 128)
		title.size = Vector2(78 if i == 0 else 73, 20)
		title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		talismans.add_child(title)
	dash_label = _label("Shift · avanço pronto", 13, TEXT_DIM)
	dash_label.position = Vector2(0, 150)
	dash_label.size = Vector2(170, 19)
	dash_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	talismans.add_child(dash_label)


func _build_spellbar() -> void:
	var holder := VBoxContainer.new()
	place(holder, Vector2(0.5, 1), Vector2(-376, -9), Vector2(752, 0))
	holder.grow_vertical = Control.GROW_DIRECTION_BEGIN
	holder.mouse_filter = Control.MOUSE_FILTER_IGNORE
	holder.alignment = BoxContainer.ALIGNMENT_END
	holder.add_theme_constant_override("separation", 1)
	add_child(holder)
	# The explanation is briefly revealed on selection; the permanent text is
	# limited to name + mana so combat never has a persistent paragraph of UI.
	spell_tip = _label("", 14, TEXT_DIM)
	spell_tip.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	spell_tip.custom_minimum_size.y = 21
	holder.add_child(spell_tip)
	spell_info = _label("", 20, IVORY)
	spell_info.add_theme_constant_override("outline_size", 4)
	spell_info.add_theme_font_override("font", ArcaneTheme.DISPLAY)
	spell_info.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	holder.add_child(spell_info)
	var bar := HBoxContainer.new()
	bar.alignment = BoxContainer.ALIGNMENT_CENTER
	bar.add_theme_constant_override("separation", 4)
	bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	holder.add_child(bar)
	spell_bar = bar
	refresh_spellbar()


## Eight illustrated arcane seals in a shallow curve. They read as forged talismans
## with real painted artwork, never uniform rectangular inventory tiles.
func refresh_spellbar() -> void:
	for c in spell_bar.get_children():
		spell_bar.remove_child(c)
		c.queue_free()
	spell_slots.clear()
	for i in Data.equipped.size():
		var s: Dictionary = Data.equipped[i]
		var color := Color(s.color)
		var panel := Control.new()
		panel.custom_minimum_size = Vector2(78, 96)
		panel.mouse_filter = Control.MOUSE_FILTER_IGNORE
		spell_bar.add_child(panel)
		var curve := 3.0 + absf(float(i) - 3.5) * 1.7
		var medal := Control.new()
		medal.size = Vector2(78, 78)
		medal.position = Vector2(0, curve)
		medal.pivot_offset = Vector2(39, 39)
		medal.mouse_filter = Control.MOUSE_FILTER_IGNORE
		panel.add_child(medal)
		# The frame has an actual alpha-cut opening. Art is octagon-masked underneath
		# the painted bronze, preserving crisp material overlap and the cover image.
		var icon := TextureRect.new()
		icon.texture = SpellArt.texture(s)
		icon.texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
		icon.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
		icon.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_COVERED
		icon.position = Vector2(9, 9)
		icon.size = Vector2(60, 60)
		icon.mouse_filter = Control.MOUSE_FILTER_IGNORE
		var sigil := ShaderMaterial.new()
		sigil.shader = preload("res://shaders/spell_seal.gdshader")
		sigil.set_shader_parameter("accent", color)
		icon.material = sigil
		medal.add_child(icon)
		var frame := _art_texture("spell_seal", Vector2.ZERO, Vector2(78, 78))
		medal.add_child(frame)
		var countdown := _label("", 17, IVORY)
		countdown.add_theme_font_override("font", ArcaneTheme.DISPLAY)
		countdown.add_theme_constant_override("outline_size", 4)
		countdown.position = Vector2(10, 26)
		countdown.size = Vector2(58, 24)
		countdown.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		countdown.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
		countdown.visible = false
		medal.add_child(countdown)
		var key := _label(str(i + 1), 15, TEXT_DIM)
		key.add_theme_font_override("font", ArcaneTheme.DISPLAY)
		key.position = Vector2(0, 77)
		key.size = Vector2(78, 19)
		key.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		panel.add_child(key)
		var marker := ColorRect.new()
		marker.color = color.lightened(0.35)
		marker.position = Vector2(39, 0)
		marker.size = Vector2(5, 5)
		marker.rotation = PI * 0.25
		marker.mouse_filter = Control.MOUSE_FILTER_IGNORE
		marker.visible = false
		panel.add_child(marker)
		spell_slots.append({"panel": panel, "medal": medal, "icon": icon, "frame": frame, "material": sigil, "key": key, "marker": marker, "countdown": countdown, "curve": curve, "id": s.id, "color": color})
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
	lobby_title.add_theme_font_override("font", ArcaneTheme.DISPLAY)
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


func _build_ritual() -> void:
	var panel := VBoxContainer.new()
	place(panel, Vector2(1,1),Vector2(-304,-118),Vector2(286,0))
	panel.mouse_filter=Control.MOUSE_FILTER_IGNORE
	panel.add_theme_constant_override("separation",1)
	add_child(panel)
	var crest:=_art_texture("astral_crest",Vector2.ZERO,Vector2(112,26))
	crest.custom_minimum_size=Vector2(112,23)
	crest.size_flags_horizontal=Control.SIZE_SHRINK_END
	panel.add_child(crest)
	ritual_label=_label("",17,IVORY)
	ritual_label.horizontal_alignment=HORIZONTAL_ALIGNMENT_RIGHT
	panel.add_child(ritual_label)
	status_label=_label("",15,Color("bde6f7"))
	status_label.horizontal_alignment=HORIZONTAL_ALIGNMENT_RIGHT
	panel.add_child(status_label)
	weather_label=_label("",21,IVORY)
	weather_label.add_theme_font_override("font",ArcaneTheme.DISPLAY)
	weather_label.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER
	place(weather_label,Vector2(.5,0),Vector2(-340,102),Vector2(680,33))
	add_child(weather_label)
	ritual_notice_label=_label("",19,BRASS)
	ritual_notice_label.horizontal_alignment=HORIZONTAL_ALIGNMENT_CENTER
	place(ritual_notice_label,Vector2(.5,0),Vector2(-375,137),Vector2(750,29))
	add_child(ritual_notice_label)


func ritual_notice(msg:String,color: Color=BRASS) -> void:
	if _notice_tween and _notice_tween.is_valid(): _notice_tween.kill()
	ritual_notice_label.text=msg
	ritual_notice_label.add_theme_color_override("font_color",color)
	ritual_notice_label.modulate.a=1.0
	_notice_tween=ritual_notice_label.create_tween()
	_notice_tween.tween_interval(2.0)
	_notice_tween.tween_property(ritual_notice_label,"modulate:a",0.0,.35)


func update_recovery(left:float) -> void:
	if spell_info:
		spell_info.modulate.a=0.72 if left>0.02 else 1.0


func _build_controls_hint() -> void:
	controls_hint = _label("WASD mover · Mouse olhar · Clique conjurar · 1–8 magias · R ritual · Espaço pular · Shift avançar", 14, Color("d5c6aa"))
	place(controls_hint, Vector2(0, 0), Vector2(18, 14), Vector2(890, 24))
	controls_hint.modulate.a = 0.75
	add_child(controls_hint)


# ------------------------------------------------------------------ updates

func set_selected(i: int) -> void:
	_selected = i
	for j in spell_slots.size():
		var slot: Dictionary = spell_slots[j]
		var on := j == i
		slot.material.set_shader_parameter("selected", on)
		slot.frame.modulate = Color(1.19, 1.15, 0.96) if on else Color(0.85, 0.80, 0.73)
		slot.key.add_theme_color_override("font_color", slot.color.lightened(0.35) if on else TEXT_DIM)
		slot.marker.visible = on
		var tw: Tween = slot.medal.create_tween().set_parallel(true)
		tw.tween_property(slot.medal, "scale", Vector2.ONE * (1.15 if on else 1.0), 0.14)
		tw.tween_property(slot.medal, "position:y", float(slot.curve) - (5.0 if on else 0.0), 0.14)
	var s: Dictionary = Data.equipped[i]
	spell_info.text = "%s   ·   %d mana" % [s.name, s.cost]
	spell_info.add_theme_color_override("font_color", IVORY)
	if _tip_tween and _tip_tween.is_valid():
		_tip_tween.kill()
	spell_tip.text = s.desc
	spell_tip.modulate.a = 1.0
	_tip_tween = spell_tip.create_tween()
	_tip_tween.tween_interval(2.8)
	_tip_tween.tween_property(spell_tip, "modulate:a", 0.0, 0.3)


func update_cooldowns(cooldowns: Dictionary, now: float, mana: float) -> void:
	for slot in spell_slots:
		var s: Dictionary = Data.spell(slot.id)
		var ready_at: float = cooldowns.get(slot.id, 0.0)
		var left := maxf(0.0, ready_at - now)
		slot.material.set_shader_parameter("cooldown", clampf(left / float(s.cooldown), 0.0, 1.0))
		slot.countdown.visible = left > 0.06
		slot.countdown.text = "%.1f" % left
		slot.icon.modulate.a = 1.0 if mana >= s.cost else 0.3


func update_dash(cooldown_left: float) -> void:
	dash_label.text = "Shift · avanço pronto" if cooldown_left <= 0.0 else "Shift · %.1fs" % cooldown_left
	dash_label.modulate = Color(1, 1, 1, 0.9) if cooldown_left <= 0.0 else Color(0.77, 0.74, 0.70, 0.8)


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
		var status: Array[String]=[]
		if me.get("burn",0)>0: status.append("EM CHAMAS")
		if me.get("wet",0)>0: status.append("MOLHADO")
		if me.get("frozen",0)>0: status.append("CONGELADO")
		elif me.get("stun",0)>0: status.append("ATORDOADO")
		if me.get("slow",0)>0: status.append("LENTO")
		status_label.text="  ·  ".join(status)
	var ult:=Data.ultimate(str(me.get("ultimate", Data.ultimate_id)))
	var charge:=int(me.get("ultCharge",0))
	var needed:=int(Data.combat.get("ultimateKills",3))
	var active:=str(s.get("cataclysm",""))
	if not ult.is_empty():
		var ready: bool=charge>=needed and not me.get("ultUsed",false) and phase=="playing"
		var dots:=""
		for i in needed: dots+="◆ " if i<charge else "◇ "
		var info := "USADO" if me.get("ultUsed",false) else "R · LIBERADO" if ready and active.is_empty() else "R · AGUARDE" if ready else dots.strip_edges()
		ritual_label.text="%s  ·  %s" % [ult.name,info]
		ritual_label.add_theme_color_override("font_color",Color(ult.color) if ready else TEXT_DIM)
	if not active.is_empty():
		var current:=Data.ultimate(active)
		var remain:=float(s.get("cataclysmStart",0))-float(s.get("clock",0))
		weather_label.text="%s · %s" % [current.get("name",active),"ATENÇÃO %.1fs"%remain if remain>0 else "ATIVO %.0fs"%maxf(0,float(s.get("cataclysmEnd",0))-float(s.get("clock",0)))]
		weather_label.add_theme_color_override("font_color",Color(current.get("color","#ffffff")))
	else:
		weather_label.text=""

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

	controls_hint.text = "WASD mover · Mouse olhar · Clique conjurar · 1–8 magias · R ritual · Espaço pular · Shift avançar" if phase == "lobby" else "TAB  Placar   ·   R  Ritual   ·   ESC  Menu"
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
	var row := HBoxContainer.new()
	row.mouse_filter = Control.MOUSE_FILTER_IGNORE
	row.add_theme_constant_override("separation", 6)
	row.alignment = BoxContainer.ALIGNMENT_END
	var h := row
	var mark := _label("◆", 12, BRASS)
	h.add_child(mark)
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
