extends Node
## Test production presentation: ALL map sky restoration, floor followers, warning and ice wall.
var failures:=0
func check(ok:bool,msg:String) -> void:
	if not ok:
		failures+=1
		push_error(msg)
func _ready() -> void:
	call_deferred("_run")
func _run() -> void:
	PackFx.enabled=false
	var game:=Game.new()
	add_child(game)
	var orig:=Data.loadout_ids()
	var ult_orig:=Data.ultimate_id
	var menu:=Menu.new()
	add_child(menu)
	await get_tree().process_frame
	for i in Data.presets.size():
		var preset:Dictionary=Data.presets[i]
		menu._apply_preset(preset.id)
		check(Data.loadout_ids()==preset.spells and Data.ultimate_id==preset.ultimate,"Preset loads a complete recipe")
		check(menu.ultimate_picker.selected>=0,"Ultimate selected")
	for spell in Data.spells:
		menu._show_detail(spell)
		check(menu.spell_counter.text.contains(spell.counter),"Every variant exposes a counter")
	Data.set_loadout(orig)
	Data.set_ultimate(ult_orig)
	Data.save_loadout()
	menu.queue_free()
	for map_id in Data.arena_ids:
		game.swap_arena(map_id)
		await get_tree().process_frame
		var env:Environment=game.cataclysms._environment
		var sky:Sky=env.sky
		var density:=env.fog_density
		var sun:=game.cataclysms._sun
		var sun_color:=sun.light_color
		for id in ["meteorfall","astral_shift","frost_age"]:
			game.cataclysms.sync({"cataclysm":id,"clock":20.0,"cataclysmStart":21.8,"cataclysmEnd":32.0,"marks":{"m":{"x":0,"y":0,"z":0,"radius":4.0,"at":21.8}}})
			check(game.cataclysms.kind==id and env.sky!=sky,"Distinct ritual sky")
			check(game.cataclysms._overlays.size()==game.arena.floor_surfaces.size(),"Overlay follows all actual floors")
			check(game.cataclysms._marks.size()==1,"Authoritative mark visual")
			game.cataclysms._process(.5)
			game.cataclysms.sync({"cataclysm":""})
			check(env.sky==sky and is_equal_approx(env.fog_density,density) and sun.light_color.is_equal_approx(sun_color),"Exact original map atmosphere restored")
			check(game.cataclysms._marks.is_empty() and game.cataclysms._overlays.is_empty(),"No stale ritual nodes")
			await get_tree().process_frame
	game._sync_walls({"wall":{"owner":"p","x":6.0,"y":0.0,"z":6.0,"ry":.4,"w":4.8,"h":2.9,"d":.75,"hp":52,"maxHp":52,"ttl":6}})
	var wall:IceWall=game.ice_walls.get("wall")
	var collider:=wall.get_child(0) as CollisionShape3D
	check(collider.shape is BoxShape3D and (collider.shape as BoxShape3D).size.is_equal_approx(Vector3(4.8,2.9,.75)) and wall.collision_layer==1,"Ice wall true world collider")
	game._sync_walls({})
	check(game.ice_walls.is_empty(),"Wall removed on authoritative expiry")
	game.audio.set_arena("forest")
	await get_tree().create_timer(.2).timeout
	game.queue_free()
	await get_tree().process_frame
	print("COMBAT RITUAL REGRESSION ", "PASS" if failures==0 else "FAIL"," failures=",failures)
	get_tree().quit(0 if failures==0 else 1)
