extends Node
## Render the real Main scene and its Menu at the requested resolution, never the showcase.
## -- --state=normal|settings|economy|exit --spell=gravity_mass --output=/absolute/path.png

func _ready() -> void:
	call_deferred("_run")

func _run() -> void:
	var opts := {}
	for arg in OS.get_cmdline_user_args():
		var kv := arg.trim_prefix("--").split("=", true, 1)
		if kv.size() == 2: opts[kv[0]] = kv[1]
	var main = load("res://scenes/main.tscn").instantiate()
	add_child(main)
	var menu: Menu = main.menu
	# Capture deterministic preferences, without saving them into the player's profile.
	menu.preferences.reduced_motion = false
	menu.preferences.economy_mode = false
	menu.preferences.sound_enabled = false
	menu._update_presentation(false)
	match opts.get("state", "normal"):
		"settings": menu._open_settings()
		"exit": menu._open_exit()
		"economy":
			menu.preferences.economy_mode = true
			menu.preferences.reduced_motion = true
			menu._update_presentation(false)
	await get_tree().create_timer(2.0).timeout
	if opts.has("spell") and Data.spell_by_id.has(opts["spell"]):
		menu._show_detail(Data.spell(opts["spell"]))
	for i in 4: await RenderingServer.frame_post_draw
	var start := Time.get_ticks_usec()
	for i in 12: await RenderingServer.frame_post_draw
	var fps := 12000000.0 / maxf(1.0, Time.get_ticks_usec() - start)
	var img := get_viewport().get_texture().get_image()
	var path: String = opts.get("output", "user://menu-review.png")
	var err := img.save_png(path)
	print("MENU REVIEW state=", opts.get("state", "normal"), " image=", img.get_size(), " logical=", menu.size, " fps=", "%.2f" % fps, " result=", err)
	# In expanded/stretch layouts the whole menu should fit within the logical viewport.
	var bounds := Rect2(Vector2.ZERO, menu.size)
	for control in [menu.card, menu.grimoire, menu.settings_button, menu.exit_button]:
		if not bounds.encloses(control.get_global_rect()):
			push_error("Control outside viewport: " + str(control.name) + " " + str(control.get_global_rect()))
			err = FAILED
	get_tree().call_deferred("quit", 0 if err == OK else 1)
