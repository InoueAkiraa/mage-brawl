extends Node
## Real Main menu -> Colyseus -> match -> leave -> second mode. Requires server on 2567.
var failures: Array[String] = []

func _ready() -> void:
	call_deferred("_run")

func check(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
		push_error(message)

func _wait_until(condition: Callable, seconds: float) -> bool:
	var deadline := Time.get_ticks_msec() + int(seconds * 1000.0)
	while not condition.call() and Time.get_ticks_msec() < deadline:
		await get_tree().process_frame
	return condition.call()

func _run() -> void:
	var main = load("res://scenes/main.tscn").instantiate()
	add_child(main)
	var menu: Menu = main.menu
	menu.preferences.sound_enabled = false
	menu._update_presentation(false)
	menu.server_edit.text = "ws://localhost:2567"
	menu.name_edit.text = "Menu Probe"
	menu.mode_select.select(0)
	menu.join_button.pressed.emit()
	var joined: bool = await _wait_until(func(): return main.game.online and main.game.local != null, 10.0)
	check(joined, "Actual FFA connection")
	if joined:
		check(not menu.visible and not menu.arcane_title.is_processing(), "Connected menu suspends effects")
		Net.send("fill_bots")
		var bots: bool = await _wait_until(func(): return main.game.wizards.size() == 4, 8.0)
		check(bots, "Lobby fill bots")
		Net.send("start")
		var playing: bool = await _wait_until(func(): return main.game.state.get("phase", "") == "playing", 8.0)
		check(playing, "Actual game start")
		main.game.hud.leave_pressed.emit()
		await get_tree().process_frame
		check(not main.game.online and menu.visible and not menu.join_button.disabled, "Return to functional menu")
		check(menu.arcane_title.get_node("Logo").modulate.a > 0.99, "No duplicate intro on return")
		menu.mode_select.select(1)
		menu.join_button.pressed.emit()
		var second: bool = await _wait_until(func(): return main.game.online and main.game.local != null, 10.0)
		check(second and Net.state.get("mode", "") == "2v2", "Actual team-mode connection")
		main.game.hud.leave_pressed.emit()
		await get_tree().process_frame
		check(menu.visible and not menu.join_button.disabled, "Second return")
	Net.leave()
	main.queue_free()
	await get_tree().process_frame
	await get_tree().process_frame
	print("MENU FLOW PROBE ", "PASS" if failures.is_empty() else "FAIL", " failures=", failures.size())
	get_tree().quit(0 if failures.is_empty() else 1)
