extends Node
## Exercise the real Godot Game + Net clients with a running local Colyseus server.
## npm --prefix server start; godot --headless --path client res://tests/gameplay_probe.tscn
var _game: Game
var _joined := false
var _error := ""
var _events: Dictionary = {}
var _capture := ""

func _ready() -> void:
	Engine.max_fps = 60
	call_deferred("_run")

func _run() -> void:
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--capture="):
			_capture = arg.trim_prefix("--capture=")
	Data.set_arena("island")
	_game = Game.new()
	add_child(_game)
	# On a CPU-rendered test machine, let initial shader compilation finish before requesting a seat.
	if DisplayServer.get_name() != "headless":
		for i in 12:
			await RenderingServer.frame_post_draw
	Net.connected.connect(func():
		_joined = true
		_game.start_online())
	Net.connection_failed.connect(func(message): _error = str(message))
	Net.message.connect(func(kind, _data): _events[kind] = int(_events.get(kind, 0)) + 1)
	Net.join("ws://localhost:2567", "Art Review", "ffa")
	var until := Time.get_ticks_msec() + 8000
	while not _joined and _error.is_empty() and Time.get_ticks_msec() < until:
		await get_tree().process_frame
	if not _joined:
		await _finish(false, "Could not join: " + _error)
		return
	await get_tree().create_timer(0.3).timeout
	Net.send("fill_bots")
	var bot_deadline := Time.get_ticks_msec() + 5000
	while _game.wizards.size() < 4 and Time.get_ticks_msec() < bot_deadline:
		await get_tree().process_frame
	Net.send("start")
	_game.autoplay = true
	await get_tree().create_timer(10.0).timeout
	var ok: bool = _game.state.get("phase", "") == "playing" and _game.wizards.size() == 4 and _game.local != null and int(_events.get("impact", 0)) > 0
	if ok and not _capture.is_empty() and DisplayServer.get_name() != "headless":
		# Wait for an on-island first-person frame instead of capturing a ring-out.
		var capture_deadline := Time.get_ticks_msec() + 25000
		while Time.get_ticks_msec() < capture_deadline:
			await RenderingServer.frame_post_draw
			var local := _game.local
			if local and local.alive and local.global_position.y >= -0.1 and Vector2(local.global_position.x, local.global_position.z).length() < 31.5 and _game.cam.first_person:
				# On respawn the mode flag can update before the camera finishes entering
				# first person; only record a composed, level frame with the real viewmodel.
				if not _game.cam._viewmodel.visible or absf(_game.cam.global_position.y - local.global_position.y - CameraRig.EYE_HEIGHT) > 0.22 or absf(_game.cam.pitch) > 0.6:
					continue
				var image := get_viewport().get_texture().get_image()
				var saved := image.save_png(_capture)
				print("GAMEPLAY CAPTURE ", _capture, " result=", saved)
				ok = ok and saved == OK
				break
		if not FileAccess.file_exists(_capture):
			push_warning("No suitable first-person capture before deadline")
	print("GAMEPLAY PROBE phase=", _game.state.get("phase"), " wizards=", _game.wizards.size(), " events=", _events)
	await _finish(ok, "Match with local + three bots")

func _finish(ok: bool, message: String) -> void:
	Net.leave()
	_game.stop_online()
	_game.audio.set_arena("forest") # drain loop and one-shot audio before process exit
	await get_tree().create_timer(0.3).timeout
	remove_child(_game)
	_game.free()
	await get_tree().process_frame
	print("GAMEPLAY PROBE ", "PASS" if ok else "FAIL", " ", message)
	get_tree().quit(0 if ok else 1)
