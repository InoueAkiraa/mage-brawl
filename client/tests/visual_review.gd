extends Node
## Reproducible offline frame capture using the real Arena and CameraRig.
## -- --arena=island --view=ground|wide|edge|detail --output=/absolute/file.png

func _ready() -> void:
	call_deferred("_run")

func _run() -> void:
	var opts := {}
	for arg in OS.get_cmdline_user_args():
		var kv := arg.trim_prefix("--").split("=", true, 1)
		if kv.size() == 2:
			opts[kv[0]] = kv[1]
	Data.set_arena(opts.get("arena", "island"))
	PackFx.enabled = false
	var game := Game.new()
	add_child(game)
	var camera := game.cam
	var view: String = opts.get("view", "ground")
	if view == "wide":
		camera.set_process(false)
		camera.position = Vector3(45, 24, 32)
		camera.fov = 58.0
		camera.look_at(Vector3(0, 0, 0))
	else:
		var wizard := Wizard.new()
		wizard.setup("review", "Review", 0, true)
		game.add_child(wizard)
		wizard.input_enabled = false
		wizard.set_physics_process(false)
		wizard.set_first_person(true)
		wizard.position = Vector3(15, 0, 8) if view == "ground" else (Vector3(6.0, 0, 4.9) if view == "detail" else Vector3(26, 0, 10))
		camera.target = wizard
		camera.first_person = true
		camera.set_element("water")
		camera.position = wizard.position + Vector3.UP * CameraRig.EYE_HEIGHT
		camera.look_toward(Vector3(0, 2.5, 0) if view == "ground" or view == "detail" else Vector3(10, 2.0, -5))
	await get_tree().create_timer(2.5).timeout
	for i in 3:
		await RenderingServer.frame_post_draw
	var start := Time.get_ticks_usec()
	for i in 6:
		await RenderingServer.frame_post_draw
	var sample_fps := 6000000.0 / maxf(1, Time.get_ticks_usec() - start)
	var img := get_viewport().get_texture().get_image()
	if img.is_empty():
		push_error("No frame available: run with a graphical renderer")
		get_tree().quit(1)
		return
	var path: String = opts.get("output", "user://visual-review.png")
	var err := img.save_png(path)
	print("REVIEW ", view, " sampled_fps=", "%.2f" % sample_fps, " objects=", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_OBJECTS_IN_FRAME), " primitives=", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME), " draw_calls=", RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME), " path=", path, " result=", err)
	remove_child(game)
	game.free()
	await get_tree().process_frame
	get_tree().quit(0 if err == OK else 1)
