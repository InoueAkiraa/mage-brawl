extends Node
## Reproducible offline frame capture using the real Arena and CameraRig.
## -- --arena=island --view=ground|wide|edge|detail|character|reference|statue --output=/absolute/file.png
## Optional comparison: --shadow-mode=4|2|1 --shadow-distance=75 --lod-bias=0.75 --frames=24
## Character extras: --pose=idle|cast|run --angle=front|side|back --team=1..8
## Presentation review: --finish=off --aa=off --hud=on

func _ready() -> void:
	call_deferred("_run")

func _run() -> void:
	var opts := {}
	for arg in OS.get_cmdline_user_args():
		var kv := arg.trim_prefix("--").split("=", true, 1)
		if kv.size() == 2:
			opts[kv[0]] = kv[1]
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	Data.set_arena(opts.get("arena", "island"))
	PackFx.enabled = false
	var game := Game.new()
	add_child(game)
	game.apply_visual_presentation(opts.get("aa", "on") != "off", false, opts.get("economy", "off") == "on")
	# Developer-only A/B capture. There is no in-game switch for the art finish.
	if opts.get("finish", "on") == "off":
		game.world_finish.visible = false
	if opts.has("scale"):
		var vp := get_viewport()
		vp.scaling_3d_mode = Viewport.SCALING_3D_MODE_FSR
		vp.scaling_3d_scale = clampf(float(opts.scale), 0.5, 1.0)
	if opts.get("glow", "on") == "off":
		for child in game.arena.get_children():
			if child is WorldEnvironment:
				(child as WorldEnvironment).environment.glow_enabled = false
	if opts.get("shade", "on") == "off" and game.arena._citadel_floor:
		game.arena._citadel_floor.set_shader_parameter("shade_count", 0)
	# Runtime-only knobs for controlled shadow benchmarking without changing project settings.
	for child in game.arena.get_children():
		if child is DirectionalLight3D and child.shadow_enabled:
			var light := child as DirectionalLight3D
			if opts.has("shadow-mode"):
				match str(opts["shadow-mode"]):
					"4": light.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_4_SPLITS
					"2": light.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS
					"1": light.directional_shadow_mode = DirectionalLight3D.SHADOW_ORTHOGONAL
			if opts.has("shadow-distance"):
				light.directional_shadow_max_distance = clampf(float(opts["shadow-distance"]), 25.0, 150.0)
			print("SUN shadow_mode=", light.directional_shadow_mode, " distance=", light.directional_shadow_max_distance)
	if opts.has("lod-bias"):
		var bias := clampf(float(opts["lod-bias"]), 0.1, 2.0)
		for mesh in game.arena.find_children("*", "MeshInstance3D", true, false):
			(mesh as MeshInstance3D).lod_bias = bias
		print("ARENA LOD bias=", bias)
	var camera := game.cam
	var view: String = opts.get("view", "ground")
	var character: Wizard
	if view == "wide":
		camera.set_process(false)
		camera.position = Vector3(45, 24, 32)
		camera.fov = 58.0
		camera.look_at(Vector3(0, 0, 0))
	elif view == "statue":
		camera.set_process(false)
		var statue: Structure = game.arena.structures.get("s11")
		var focus := statue.position if statue else Vector3(13.9,0,0)
		camera.position = focus+Vector3(5.5,2.0,3.5)
		camera.fov = 46.0
		camera.look_at(focus+Vector3.UP*2.1)
	elif view == "character":
		var wizard := Wizard.new()
		wizard.setup("character-review", "Review", clampi(int(opts.get("team", 1)), 1, 8), true)
		character = wizard
		game.add_child(wizard)
		wizard.input_enabled = false
		wizard.set_physics_process(false)
		wizard.set_first_person(false)
		wizard.position = Vector3(13, 0, 6)
		wizard.facing_ry = 0.33
		wizard.name_label.visible = false
		wizard.hp_bar.visible = false
		wizard.ground_ring.visible = false
		wizard.set_element("water")
		camera.set_process(false)
		var offset := Vector3(1.15, 1.55, 3.3)
		match str(opts.get("angle", "front")):
			"side": offset = Vector3(3.3, 1.55, 1.6)
			"back": offset = Vector3(1.15, 1.55, -3.3)
		camera.position = wizard.position + offset
		camera.fov = 44.0
		camera.look_at(wizard.position + Vector3(0, 1.08, 0))
	else:
		var wizard := Wizard.new()
		wizard.setup("review", "Review", 0, true)
		game.add_child(wizard)
		wizard.input_enabled = false
		wizard.set_physics_process(false)
		wizard.set_first_person(true)
		wizard.position = Vector3(15, 0, 8) if view == "ground" else (Vector3(6.0, 0, 4.9) if view == "detail" else (Vector3(11.0, 0, 5.5) if view == "reference" else Vector3(26, 0, 10)))
		camera.target = wizard
		camera.first_person = true
		camera.set_element("water")
		camera.position = wizard.position + Vector3.UP * CameraRig.EYE_HEIGHT
		camera.look_toward(Vector3(0, 2.5, 0) if view in ["ground", "detail", "reference"] else Vector3(10, 2.0, -5))
	if opts.get("hud", "off") == "on":
		game.hud.visible = true
		game.hud.update_state({"phase":"playing", "timeLeft":147, "mode":"ffa", "targetScore":8,
			"players":{"review":{"hp":67.0, "mana":46.0, "alive":true, "kills":2}}}, "review")
		game.hud.set_selected(5)
		game.hud.update_cooldowns({Data.equipped[0].id:0.25, Data.equipped[2].id:1.1, Data.equipped[5].id:2.4}, 0.0, 46.0)
		game.hud.update_dash(0.0)
		game.crosshair.visible = true
		game.crosshair.color = Data.spell_color(Data.equipped[5].id)
	await get_tree().create_timer(2.5).timeout
	for i in 3:
		await RenderingServer.frame_post_draw
	var frames := clampi(int(opts.get("frames", 12)), 6, 120)
	var samples: Array[float] = []
	var start := Time.get_ticks_usec()
	var tick := start
	for i in frames:
		await RenderingServer.frame_post_draw
		var now := Time.get_ticks_usec()
		samples.append((now - tick) / 1000.0)
		tick = now
	var sample_fps := frames * 1000000.0 / maxf(1, Time.get_ticks_usec() - start)
	samples.sort()
	var median_ms := samples[frames >> 1]
	var p90_ms := samples[mini(frames - 1, int(ceil(frames * 0.9)) - 1)]
	var p99_ms := samples[mini(frames - 1, int(ceil(frames * 0.99)) - 1)]
	var process_ms := Performance.get_monitor(Performance.TIME_PROCESS) * 1000.0
	var physics_ms := Performance.get_monitor(Performance.TIME_PHYSICS_PROCESS) * 1000.0
	var vram := int(Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED))
	var texmem := int(Performance.get_monitor(Performance.RENDER_TEXTURE_MEM_USED))
	if character and character._familiar_skeleton:
		# Capture a repeatable, real pose of the live Godot skeleton rather than waiting
		# for the software renderer to hit a short animation frame by chance.
		var pose: String = opts.get("pose", "idle")
		if pose != "idle":
			character.set_process(false)
			if pose == "cast":
				character.set_element("water")
				character._animate_familiar(false, 1.0, 0.30)
				character._art_orb.scale = Vector3.ONE * 0.405
				character._art_orb_mat.emission_energy_multiplier = 0.96
			elif pose == "run":
				character._anim_t = 1.1
				character._speed_visual = 7.0
				character._animate_familiar(true, 0.0, 0.30)
			await RenderingServer.frame_post_draw
			await RenderingServer.frame_post_draw
	var img := get_viewport().get_texture().get_image()
	if img.is_empty():
		push_error("No frame available: run with a graphical renderer")
		get_tree().quit(1)
		return
	var path: String = opts.get("output", "user://visual-review.png")
	var err := img.save_png(path)
	print("REVIEW ", view, " sampled_fps=", "%.2f" % sample_fps, " median_ms=", "%.2f" % median_ms, " p90_ms=", "%.2f" % p90_ms, " p99_ms=", "%.2f" % p99_ms, " process_ms=", "%.2f" % process_ms, " physics_ms=", "%.2f" % physics_ms, " objects=", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_OBJECTS_IN_FRAME), " primitives=", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME), " draw_calls=", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME), " vram=", vram, " texmem=", texmem, " path=", path, " result=", err)
	remove_child(game)
	game.free()
	await get_tree().process_frame
	get_tree().quit(0 if err == OK else 1)
