extends Node
## Deterministic graphic review of PRODUCTION sky, floor, warning and impact presentation.
## No fake UI, gameplay/score mutations or debug commands in the production room.
func _ready() -> void:
	call_deferred("_run")

func _run() -> void:
	var out:="user://cataclysm-review"
	var wall_only:=OS.get_cmdline_user_args().has("--wall-only")
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--output="): out=arg.trim_prefix("--output=")
	DirAccess.make_dir_recursive_absolute(out)
	Data.set_arena("island")
	PackFx.enabled=false
	var game:=Game.new()
	add_child(game)
	game.cam.set_process(false)
	game.cam.global_position=Vector3(27.0,6.3,17.0)
	game.cam.fov=76.0
	game.cam.look_at(Vector3(-5,3.8,-6))
	var player:=Wizard.new()
	player.setup("review","Familiar",3,false)
	game.add_child(player)
	player.set_physics_process(false)
	player.position=Vector3(20.4,.05,11.5)
	player.target_pos=player.position
	player.facing_ry=0.45
	player.target_ry=0.45
	player.name_label.visible=false
	player.hp_bar.visible=false
	player.ground_ring.visible=false
	player.set_element("water")
	for i in 6: await RenderingServer.frame_post_draw
	var initial:Image=get_viewport().get_texture().get_image()
	initial.save_png(out.path_join("normal.png"))
	for kind in ([] if wall_only else ["meteorfall","astral_shift","frost_age"]):
		var marks:Dictionary={
			"near":{"x":19.8,"y":0.0,"z":9.4,"radius":4.0,"at":102.1},
			"mid":{"x":5.0,"y":0.0,"z":0.0,"radius":4.0,"at":102.8},
			"far":{"x":-8.0,"y":0.0,"z":-8.0,"radius":4.1,"at":103.5}
		}
		game.cataclysms.sync({"cataclysm":kind,"clock":101.3,"cataclysmStart":100.0,"cataclysmEnd":111.0,"marks":marks})
		for i in 13: await RenderingServer.frame_post_draw
		CataclysmEffects.impact(game,kind,Vector3(13.5,0.0,5.0),4.2)
		# Capture the first shock front, with additional future marks on the actual floor.
		for i in 6: await RenderingServer.frame_post_draw
		get_viewport().get_texture().get_image().save_png(out.path_join(kind+".png"))
		game.cataclysms.clear()
		for i in 14: await RenderingServer.frame_post_draw
	player.position=Vector3(18.5,0.0,10.6)
	player.target_pos=player.position
	var wall:=IceWall.new()
	game.add_child(wall)
	wall.setup({"x":20.5,"y":0,"z":11.4,"ry":.8,"w":4.8,"h":2.9,"d":.75,"hp":52,"maxHp":52})
	game.cam.global_position=Vector3(25.2,3.6,17.0)
	game.cam.look_at(Vector3(20.5,1.5,11.4))
	for i in 10: await RenderingServer.frame_post_draw
	get_viewport().get_texture().get_image().save_png(out.path_join("icewall.png"))
	print("CATACLYSM REVIEW saved 5 real renderer frames")
	game.audio.set_arena("forest")
	await get_tree().create_timer(.2).timeout
	game.queue_free()
	await get_tree().process_frame
	get_tree().quit()
