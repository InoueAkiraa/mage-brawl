extends Node
## Actual Colyseus casts against the newly added Island objects. Server HP remains authoritative.
var failures: Array[String] = []
var _game: Game
var _hits := {}
var _breaks := {}
var _actual_reaction := false
var _crystal_cascade := false

func _ready() -> void:
	call_deferred("_run")

func check(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
		push_error(message)

func _wait_until(condition: Callable, seconds: float) -> bool:
	var deadline := Time.get_ticks_msec()+int(seconds*1000)
	while not condition.call() and Time.get_ticks_msec() < deadline:
		await get_tree().process_frame
	return condition.call()

func _on_event(kind: String, data: Variant) -> void:
	if not data is Dictionary: return
	if kind == "struct_hit":
		_hits[data.id] = int(_hits.get(data.id,0))+1
		var st: Structure = _game.arena.structures.get(data.id)
		if st and st._reaction_left > 0.0:
			_actual_reaction = true
	elif kind == "struct_break":
		_breaks[data.id] = str(data.kind)
	elif kind == "impact" and data.kind == "crystal":
		_crystal_cascade = true

func _strike(st: Structure, stand: Vector3) -> void:
	_game.local.set_physics_process(false)
	_game.local.global_position = stand
	_game.local.target_pos = stand
	_game.cam.look_toward(st.global_position+Vector3.UP*0.6)
	await get_tree().create_timer(0.3).timeout
	for i in 9:
		if st.broken: break
		Net.send("cast",{"spell":"fire","x":st.position.x,"y":0.65,"z":st.position.z})
		await get_tree().create_timer(0.82).timeout

func _run() -> void:
	Data.set_arena("island")
	var original := Data.loadout_ids()
	Data.set_loadout(["fire"])
	_game = Game.new()
	add_child(_game)
	Net.connected.connect(_game.start_online)
	Net.message.connect(_on_event)
	Net.join("ws://localhost:2567","Arena Probe","ffa")
	var joined: bool = await _wait_until(func(): return _game.online and _game.local != null,10.0)
	check(joined,"Actual room connection")
	if joined:
		check(Net.state.get("structures",{}).size() == 37,"Shared server layout includes new structures")
		var ruin: Structure = _game.arena.structures.s29
		await _strike(ruin,ruin.position-ruin.position.normalized()*4.0+Vector3.UP*0.2)
		check(ruin.broken and Net.state.structures.s29.hp <= 0 and _breaks.has("s29"),"Real fire casts destroy the new ruin")
		check(ruin._shape.disabled,"Client disables real obstruction on server destruction")
		var crystal: Structure = _game.arena.structures.s33
		var arcade_before: float = Net.state.structures.s7.hp
		await _strike(crystal,crystal.position+crystal.position.normalized()*3.0+Vector3.UP*0.2)
		check(crystal.broken and Net.state.structures.s33.hp <= 0 and _breaks.has("s33"),"Real fire casts shatter the new crystal")
		check(_crystal_cascade,"Crystal burst event from server")
		check(float(Net.state.structures.s7.hp)<arcade_before,"Crystal burst damages a neighboring arcade through server chain")
		check(_actual_reaction and _game.arena.reactions.active_count() > 0,"Actual server events drove local reaction visuals")
		for id in ["s7","s21","s22","s2"]:
			var architecture: Structure = _game.arena.structures[id]
			var offset := architecture.position.normalized()*4.0
			# Arcades are approached from outside their radius; edge shrines/parapets from inside.
			var stand := architecture.position+(offset if id=="s7" else -offset)+Vector3.UP*0.2
			await _strike(architecture,stand)
			check(architecture.broken and float(Net.state.structures[id].hp)<=0.0 and _breaks.has(id),"Actual destruction: "+architecture.kind)

		print("LIVE ARENA hits=",_hits," breaks=",_breaks," marks=",_game.arena.reactions.active_count())
		Net.send("fill_bots")
		await _wait_until(func(): return _game.wizards.size() == 4,8.0)
		Net.send("start")
		var restored: bool = await _wait_until(func(): return _game.state.get("phase","") == "playing" and not ruin.broken and not crystal.broken and not _game.arena.structures.s7.broken and not _game.arena.structures.s21.broken and not _game.arena.structures.s22.broken and not _game.arena.structures.s2.broken,10.0)
		check(restored,"Authoritative match start restores new ruins and crystals")
	Net.leave()
	_game.stop_online()
	Data.set_loadout(original)
	await get_tree().create_timer(0.2).timeout
	_game.queue_free()
	await get_tree().process_frame
	print("LIVING ARENA NETWORK ", "PASS" if failures.is_empty() else "FAIL", " failures=", failures.size())
	get_tree().quit(0 if failures.is_empty() else 1)
