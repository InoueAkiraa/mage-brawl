extends Node
## Entry point: arena in the background, join menu on top, Esc to leave a room.
## Command-line options (after `--`):
##   --join                  join immediately with the options below
##   --name=Akira --mode=2v2 --server=ws://host:2567
##   --arena=glacier         island, glacier, volcano, sky, forest, traps (as host: picks it in the lobby)
##   --fps                   print the frame rate every 2 s
##   --nopacks               procedural effects only (no VFX pack scenes)
##   --loadout=fire_meteor,water_wave,...   equip these spells (one per element, others keep their pick)
##   --bots --start          as host: fill with bots and start the match
##   --autoplay              the local wizard aims at the nearest enemy and casts every spell
##   --screenshot=path.png --after=8   save a screenshot after N seconds and quit
##   --nomenu                hide the join menu (preview an arena with --arena=...)
##   --showcase=fire         offline: replay one spell (flight, impact, structure break) in a loop

var game: Game
var menu: Menu
var menu_layer: CanvasLayer
var args := {}


func _ready() -> void:
	for a in OS.get_cmdline_user_args():
		var kv: PackedStringArray = a.trim_prefix("--").split("=", true, 1)
		args[kv[0]] = kv[1] if kv.size() > 1 else "true"

	if args.has("arena"):
		Data.set_arena(args.arena)
	game = Game.new()
	add_child(game)
	menu_layer = CanvasLayer.new()
	menu_layer.layer = 10
	add_child(menu_layer)
	menu = Menu.new()
	menu_layer.add_child(menu)
	menu.join_requested.connect(func(url, n, mode): Net.join(url, n, mode))
	menu.exit_requested.connect(func(): get_tree().quit())
	menu.motion_changed.connect(func(paused): game.cam.menu_orbit_paused = paused)
	game.cam.menu_orbit_paused = menu.preferences.reduced_motion
	game.cam.menu_composition = true
	menu.visual_settings_changed.connect(game.apply_visual_presentation)
	game.apply_visual_presentation(menu.preferences.smooth_edges, menu.preferences.reduced_motion, menu.preferences.economy_mode)
	game.hud.leave_pressed.connect(_leave)

	Net.connected.connect(_on_connected)
	Net.connection_failed.connect(func(msg): menu.show_error(msg))
	Net.disconnected.connect(_on_disconnected)

	if args.has("loadout"):
		Data.set_loadout(Array(args.loadout.split(",")))
		menu.refresh_grimoire()
	if args.has("name"):
		menu.name_edit.text = args.name
	if args.has("server"):
		menu.server_edit.text = args.server
	if args.get("mode", "") == "2v2":
		menu.mode_select.select(1)
	game.autoplay = args.has("autoplay")
	PackFx.enabled = not args.has("nopacks")
	if args.has("fps"):
		_print_fps()
	if args.has("join"):
		menu.call_deferred("_on_join")
	if args.has("screenshot"):
		_schedule_screenshot(args.screenshot, float(args.get("after", "8")))
	if args.has("nomenu"):
		game.cam.menu_composition = false
		menu.set_menu_active(false)
		menu_layer.visible = false      # arena preview: the orbiting camera only
	if args.has("showcase"):
		menu.set_menu_active(false)
		menu_layer.visible = false
		_showcase(args.showcase)


## --fps: prints the frame rate every 2 s (performance check with pack effects).
func _print_fps() -> void:
	while is_inside_tree():
		await get_tree().create_timer(2.0).timeout
		print("[fps] %d" % Engine.get_frames_per_second())


func _on_connected() -> void:
	menu.set_menu_active(false)
	menu_layer.visible = false
	game.start_online()
	if args.has("arena"):
		get_tree().create_timer(0.3).timeout.connect(func(): Net.send("arena", {"id": args.arena}))
	if args.has("bots"):
		get_tree().create_timer(0.5).timeout.connect(func(): Net.send("fill_bots"))
	if args.has("start"):
		get_tree().create_timer(1.0).timeout.connect(func(): Net.send("start"))


func _on_disconnected(reason: String) -> void:
	game.stop_online()
	menu_layer.visible = true
	menu.set_menu_active(true)
	menu.show_error("Desconectado: %s" % reason)


func _leave() -> void:
	Net.leave()
	game.stop_online()
	menu_layer.visible = true
	menu.set_menu_active(true)
	menu.reset()


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and event.keycode == KEY_ESCAPE and game.online:
		_leave()


func _schedule_screenshot(path: String, after: float) -> void:
	await get_tree().create_timer(after).timeout
	await RenderingServer.frame_post_draw
	var img := get_viewport().get_texture().get_image()
	img.save_png(path)
	print("screenshot saved: ", path)
	get_tree().quit()


# ------------------------------------------------------------------ offline effect showcase

## Every 7 s: a projectile of `kind` flies at a structure, hits it and (for most kinds) breaks it.
## Gravity opens its well next to the structure instead and swallows it. Used to review VFX.
func _showcase(kind: String) -> void:
	var targets := {"fire": "s7", "water": "s1", "thunder": "s11", "rock": "s2", "ice": "s12",
		"gravity": "s3", "wind": "s13", "light": "s1", "crystal": "s15"}
	var st: Structure = game.arena.structures.get(targets.get(Data.element_of(kind), "s1"))
	var focus := Node3D.new()
	game.add_child(focus)
	var toward_center := -st.global_position.normalized()
	var end := st.global_position + toward_center * (st.footprint() + 0.3) + Vector3.UP * 1.3
	var side := toward_center.cross(Vector3.UP)
	var start := end + toward_center * 9.0 + side * 2.0
	focus.global_position = end.lerp(start, 0.2) - Vector3.UP * 1.3
	game.cam.target = focus
	game.cam.aim_point = focus.global_position
	while is_inside_tree():
		await get_tree().create_timer(1.0).timeout
		if kind == "crystal":
			game.arena.structures[targets.crystal].break_apart("rock", end, toward_center)
			game.cam.add_trauma(Vfx.spawn_impact(game, "crystal", st.global_position + Vector3.UP * 1.1))
		else:
			await _showcase_shot(kind, start, end, st)
		await get_tree().create_timer(5.0).timeout
		st.restore()


func _showcase_shot(kind: String, start: Vector3, end: Vector3, st: Structure) -> void:
	var def := Data.spell(kind)
	var node := Vfx.make_projectile(kind)
	game.add_child(node)
	node.global_position = start
	var flight := 1.2
	var dir := (end - start).normalized()
	if not node.has_meta("upright"):
		node.look_at(end, Vector3.UP)
		node.rotate_object_local(Vector3.UP, PI)
	var land := end if kind != "wind" else Vector3(end.x, 1.3, end.z)
	var arc: float = 3.0 if def.get("type", "") == "lob" else 0.0
	var tw := node.create_tween()
	tw.tween_method(func(t: float): node.global_position = start.lerp(land, t) + Vector3.UP * sin(t * PI) * arc, 0.0, 1.0, flight)
	await tw.finished
	node.queue_free()
	game.cam.add_trauma(Vfx.spawn_impact(game, kind, land, dir))
	st.on_hit(40.0, kind)
	game.arena.react_spell(kind, end, 0.0, dir)
	var zdef: Dictionary = def.get("zone", {})
	if not zdef.is_empty() and zdef.get("pull", 0.0) <= 0.0:
		# Non-pulling zones (tide pool, storm) just sit on the floor for their lifetime.
		var z := Vfx.make_zone(kind, float(zdef.radius))
		game.add_child(z)
		z.global_position = Vector3(land.x, 0.0, land.z)
		Vfx.auto_free(z, float(zdef.time))
	match kind:
		"gravity":
			var ground := Vector3(land.x, 0.0, land.z)
			var zone := Vfx.make_zone("gravity", 5.5)
			game.add_child(zone)
			zone.global_position = ground
			st.well = ground + Vector3.UP * 1.2
			await get_tree().create_timer(2.6).timeout
			st.break_apart("gravity", ground + Vector3.UP * 1.2, Vector3.ZERO)
			st.well = null
			await get_tree().create_timer(0.9).timeout
			Vfx.gravity_collapse(game, ground, 5.5)
			var ztw := zone.create_tween()
			ztw.tween_property(zone, "scale", Vector3.ONE * 0.01, 0.25).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_IN)
			ztw.tween_callback(zone.queue_free)
		"fire", "rock", "thunder", "wind":
			st.break_apart(kind, land, Vector3(dir.x, 0, dir.z).normalized())
