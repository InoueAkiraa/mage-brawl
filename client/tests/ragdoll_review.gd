extends Node
## Developer-only animation review on the actual map, using real physics and live skin.
## Run with --fixed-fps 24, capture 48 sequential images in --output=<directory>.
func _ready() -> void:
	call_deferred("_run")

func _run() -> void:
	var out := "user://ragdoll-review"
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--output="):
			out = arg.trim_prefix("--output=")
	DirAccess.make_dir_recursive_absolute(out)
	Data.set_arena("island")
	PackFx.enabled = false
	var game := Game.new()
	add_child(game)
	var wiz := Wizard.new()
	wiz.setup("ragdoll-review", "Familiar", 4, true)
	game.add_child(wiz)
	wiz.position = Vector3(17, 0.02, 6)
	wiz.facing_ry = 0.75
	wiz.input_enabled = false
	wiz.ground_ring.visible = false
	wiz.name_label.visible = false
	wiz.hp_bar.visible = false
	wiz.set_element("gravity")
	var cam := game.cam
	cam.set_process(false)
	cam.fov = 38
	var focus := wiz.global_position + Vector3.UP * 1.0
	cam.position = focus + Vector3(4.0, 1.7, 4.9)
	cam.look_at(focus)
	for i in 16:
		await RenderingServer.frame_post_draw
	for i in 48:
		if i == 8:
			wiz.velocity = Vector3(1.7, 0, -0.4)
			wiz._set_alive(false)
		var corpse: FamiliarRagdoll
		for child in game.get_children():
			if child is FamiliarRagdoll:
				corpse = child
				break
		var want := wiz.global_position + Vector3.UP * 0.95
		if corpse:
			want = corpse.segments.Root.body.global_position.lerp(corpse.staff.global_position, 0.25) + Vector3.UP * 0.18
		focus = focus.lerp(want, 0.12)
		cam.position = focus + Vector3(4.0, 1.65, 4.9)
		cam.look_at(focus)
		await RenderingServer.frame_post_draw
		var img := get_viewport().get_texture().get_image()
		if img.save_png(out.path_join("frame_%03d.png" % i)) != OK:
			get_tree().quit(1)
			return
	print("RAGDOLL REVIEW: 48 frames, independent staff and real joints")
	game.audio.set_arena("forest")
	await get_tree().create_timer(0.3).timeout
	game.queue_free()
	await get_tree().process_frame
	get_tree().quit()
