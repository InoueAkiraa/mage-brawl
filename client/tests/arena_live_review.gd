extends Node
## Offline presentation of the actual game models/reaction methods, not gameplay mocks.
## -- --state=traces|ruin|overview --dir=/absolute/path

func _ready() -> void:
	call_deferred("_run")

func _save_frame(path: String) -> bool:
	await RenderingServer.frame_post_draw
	var image := get_viewport().get_texture().get_image()
	var err := image.save_png(path)
	print("ARENA LIVE REVIEW ",path," result=",err)
	return err == OK

func _run() -> void:
	var opts := {}
	for arg in OS.get_cmdline_user_args():
		var kv := arg.trim_prefix("--").split("=",true,1)
		if kv.size()==2:opts[kv[0]]=kv[1]
	var output: String = opts.get("dir","user://")
	Data.set_arena("island")
	PackFx.enabled = false
	var game := Game.new()
	add_child(game)
	game.cam.set_process(false)
	var state: String = opts.get("state","traces")
	var ok := true
	var states: Array = ["overview","ground","reference","shrine","arcade","reliquary","parapet","ruin","traces"] if state=="gallery" else [state]
	for view in states:
		ok = await _render_state(game,view,output) and ok
	call_deferred("_finish",game,ok)


func _render_state(game: Game, state: String, output: String) -> bool:
	var ok := true
	if state in ["ground","reference"]:
		var wizard := Wizard.new()
		wizard.setup("city-review","Review",0,true)
		game.add_child(wizard)
		wizard.input_enabled=false
		wizard.set_physics_process(false)
		wizard.set_first_person(true)
		wizard.position=Vector3(15.0,0,8.0) if state=="ground" else Vector3(11.0,0,5.5)
		game.cam.target=wizard
		game.cam.first_person=true
		game.cam.set_element("water")
		game.cam.position=wizard.position+Vector3.UP*CameraRig.EYE_HEIGHT
		game.cam.look_toward(Vector3(0,2.8,0))
		game.cam.set_process(true)
		await get_tree().create_timer(2.5).timeout
		for i in 3: await RenderingServer.frame_post_draw
		var start := Time.get_ticks_usec()
		for i in 18: await RenderingServer.frame_post_draw
		print("CITY PERF ",state," fps=","%.2f"%(18000000.0/maxf(1,Time.get_ticks_usec()-start))," primitives=",RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME)," calls=",RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME))
		ok=await _save_frame(output.path_join(state+".png"))
		game.cam.set_process(false)
		game.cam.target=null
		game.cam.first_person=false
		game.cam._viewmodel.hide()
		if game.cam._staff_sparks:
			game.cam._staff_sparks.emitting=false
		wizard.hide()
		wizard.queue_free()
		await get_tree().process_frame
	elif state == "ruin":
		var ruin: Structure = game.arena.structures.s29
		game.cam.position = ruin.position-ruin.position.normalized()*4.9+Vector3.UP*2.0+ruin.position.normalized().cross(Vector3.UP)*2.1
		game.cam.fov=52.0
		game.cam.look_at(ruin.position+Vector3.UP*0.8)
		await get_tree().create_timer(2.0).timeout
		ok = await _save_frame(output.path_join("ruin-intact.png"))
		ruin.on_hit(35.0,"ice")
		game.arena.react_spell("ice",ruin.position,2.3)
		await get_tree().create_timer(0.16).timeout
		ok = await _save_frame(output.path_join("ruin-hit.png")) and ok
		ruin.break_apart("fire",ruin.position+Vector3(4.0,0,3.0),Vector3(-0.8,0,-0.6))
		game.arena.react_spell("fire",ruin.position,2.6)
		await get_tree().create_timer(0.38).timeout
		ok = await _save_frame(output.path_join("ruin-destruction.png")) and ok
	elif state in ["shrine","arcade","reliquary","parapet"]:
		var ids := {"shrine":"s21","arcade":"s7","reliquary":"s2","parapet":"s22"}
		var st: Structure = game.arena.structures[ids[state]]
		var outward := st.position.normalized()
		var side := outward.cross(Vector3.UP)
		var distance := 7.5 if state=="arcade" else 4.7
		game.cam.position=st.position-outward*distance+side*(1.5 if state=="arcade" else 0.85)+Vector3.UP*2.0
		game.cam.fov=57.0
		game.cam.look_at(st.position+Vector3.UP*float(st.def.h)*.46)
		await get_tree().create_timer(2.2).timeout
		ok=await _save_frame(output.path_join(state+".png"))
	elif state == "overview":
		game.cam.position=Vector3(45,28,32)
		game.cam.fov=58.0
		game.cam.look_at(Vector3.ZERO)
		await get_tree().create_timer(2.5).timeout
		ok=await _save_frame(output.path_join("arena-viva.png"))
	else:
		game.cam.position=Vector3(0,19.5,30.0)
		game.cam.fov=53.0
		game.cam.look_at(Vector3(0,0.25,17.0))
		await get_tree().create_timer(2.0).timeout
		for i in range(8):
			var position := Vector3((float(i%4)-1.5)*5.0,0.0,13.4 if i<4 else 21.0)
			var element: String = ArenaReactions.ELEMENTS[i]
			game.arena.react_spell(element,position,2.25,Vector3.FORWARD)
			var mark := Label3D.new()
			mark.font_size=48
			mark.pixel_size=0.0085
			mark.text=["FOGO","ÁGUA","TROVÃO","PEDRA","GELO","GRAVIDADE","VENTO","LUZ"][i]
			mark.modulate=ArenaReactions.COLORS[i].lightened(0.2)
			mark.outline_size=13
			mark.billboard=BaseMaterial3D.BILLBOARD_ENABLED
			mark.no_depth_test=true
			game.add_child(mark)
			mark.position=position+Vector3(0,0.5,2.8)
		await get_tree().create_timer(0.44).timeout
		ok=await _save_frame(output.path_join("reacoes-elementais.png"))
	return ok

func _finish(game: Game, ok: bool) -> void:
	if RenderingServer.has_method("set_render_loop_enabled"):
		RenderingServer.call("set_render_loop_enabled",false)
	for emitter in game.find_children("*","GPUParticles3D",true,false):
		emitter.emitting = false
	game.hide()
	await get_tree().process_frame
	remove_child(game)
	game.free()
	await get_tree().process_frame
	get_tree().quit(0 if ok else 1)
