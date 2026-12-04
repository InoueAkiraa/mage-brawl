extends Node
## Render the eight original element families in the actual arena, including projectile and impact stages.
## -- --dir=/absolute/output/directory

func _ready() -> void:
	call_deferred("_run")

func _run() -> void:
	var output := "user://"
	var variant:=0
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--dir="): output = arg.trim_prefix("--dir=")
		if arg.begins_with("--variant="): variant=clampi(int(arg.trim_prefix("--variant=")),0,2)
	DirAccess.make_dir_recursive_absolute(output)
	Data.set_arena("island")
	PackFx.enabled = false
	var game := Game.new()
	add_child(game)
	game.cam.set_process(false)
	game.cam.position = Vector3(16, 13, 19)
	game.cam.fov = 62.0
	game.cam.look_at(Vector3(16, 0.8, 0))
	var stage := Node3D.new()
	game.add_child(stage)
	var shots: Array[Node3D] = []
	var positions: Array[Vector3] = []
	var ids: Array[String] = []
	for i in Data.elements.size():
		var element: String = Data.elements[i]
		var spell: Dictionary = Data.spells_by_element[element][variant]
		var pos := Vector3(16.0 + (float(i % 4)-1.5)*5.4, 1.0, -3.0 if i < 4 else 3.2)
		positions.append(pos)
		ids.append(spell.id)
		if spell.type in ["projectile","lob"]:
			var shot := Vfx.make_projectile(spell.id)
			stage.add_child(shot)
			shot.position = pos
			shot.rotation.y = PI * 0.36
			shots.append(shot)
		else:
			if spell.type=="wall":
				var wall:=IceWall.new()
				stage.add_child(wall)
				wall.setup({"x":pos.x,"y":0.0,"z":pos.z,"ry":0.25,"w":4.8,"d":.75,"h":2.9,"hp":52,"maxHp":52})
				shots.append(wall)
			elif spell.has("zone"):
				var aura:=Vfx.make_zone(spell.id,spell.zone.radius)
				stage.add_child(aura)
				aura.position=Vector3(pos.x,0,pos.z)
				shots.append(aura)
			else:
				Vfx.spawn_impact(stage,spell.id,Vector3(pos.x,0.1,pos.z))
		var label := Label3D.new()
		label.text = str(spell.name)
		label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
		label.font_size = 32
		label.pixel_size = .008
		label.outline_size = 9
		label.modulate = Data.spell_color(spell.id).lightened(.36)
		label.no_depth_test = true
		stage.add_child(label)
		label.position = pos + Vector3.UP * 2.1
	await get_tree().create_timer(1.6).timeout
	await RenderingServer.frame_post_draw
	var error := get_viewport().get_texture().get_image().save_png(output.path_join("effects-projectiles.png"))
	for shot in shots: shot.queue_free()
	for i in ids.size():
		var spell:=Data.spell(ids[i])
		var at:=positions[i]+Vector3.UP*.27
		if spell.type in ["nova","leap","wall","self"]: at.y=0.1
		Vfx.spawn_impact(stage, ids[i], at, Vector3.FORWARD)
		if spell.has("zone"):
			var zone:=Vfx.make_zone(ids[i],spell.zone.radius)
			stage.add_child(zone)
			zone.position=Vector3(at.x,0.0,at.z)
	await get_tree().create_timer(.25).timeout
	await RenderingServer.frame_post_draw
	var second := get_viewport().get_texture().get_image().save_png(output.path_join("effects-impacts.png"))
	print("VFX REVIEW eight elements / variant ",variant," projectile=",error," impact=",second)
	# Let the SceneTree perform the teardown outside frame_post_draw. Freeing active GPU
	# particles synchronously from the render callback can stall software Vulkan.
	get_tree().call_deferred("quit", 0 if error == OK and second == OK else 1)
