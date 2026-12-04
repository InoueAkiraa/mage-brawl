extends Node
## Test the real rigid bodies and camera against an actual static floor.
var failures: Array[String] = []
var steps := 0
var landings := 0

func check(ok: bool, message: String) -> void:
	if not ok:
		failures.append(message)
		push_error(message)

func _ready() -> void:
	Engine.max_fps = 60
	call_deferred("_run")

func _run() -> void:
	Data.set_arena("island")
	var stage := Node3D.new()
	add_child(stage)
	var floor_body := StaticBody3D.new()
	floor_body.collision_layer = 1
	floor_body.collision_mask = 0
	stage.add_child(floor_body)
	var floor_shape := CollisionShape3D.new()
	var box := BoxShape3D.new()
	box.size = Vector3(100, 1, 100)
	floor_shape.shape = box
	floor_shape.position.y = -0.5
	floor_body.add_child(floor_shape)
	var wizard := Wizard.new()
	wizard.setup("motion-test", "Familiar", 3, true)
	stage.add_child(wizard)
	wizard.position = Vector3(0, 0.1, 0)
	wizard.set_first_person(true)
	var camera := CameraRig.new()
	stage.add_child(camera)
	camera.target = wizard
	camera.first_person = true
	camera.footstep.connect(func(): steps += 1)
	camera.landed.connect(func(_strength): landings += 1)
	await get_tree().create_timer(0.55).timeout
	check(wizard.is_on_floor(), "Wizard must settle on floor")
	check(absf(camera.global_position.y - CameraRig.EYE_HEIGHT) < 0.03, "Camera eye height")
	Input.action_press("move_right")
	await get_tree().create_timer(0.9).timeout
	check(steps >= 1, "Actual travel must produce footsteps")
	check(absf(camera.rotation.z) > 0.005 and absf(camera.rotation.z) < 0.025, "Strafe roll bounded")
	check(absf(camera.global_position.y - wizard.global_position.y - CameraRig.EYE_HEIGHT) < 0.08, "Walk bob bounded")
	check(is_equal_approx(camera.rotation.x, camera.pitch) and is_equal_approx(camera.rotation.y, camera.yaw), "Movement may not change mouse aim")
	camera.reduced_camera_motion = true
	await get_tree().create_timer(0.45).timeout
	check(absf(camera.rotation.z) < 0.001 and absf(camera.global_position.x - wizard.global_position.x) < 0.001, "Comfort mode removes camera sway")
	Input.action_release("move_right")
	camera.reduced_camera_motion = false
	await get_tree().create_timer(0.25).timeout
	Input.action_press("jump")
	await get_tree().physics_frame
	await get_tree().physics_frame
	Input.action_release("jump")
	await get_tree().create_timer(1.3).timeout
	check(landings == 1, "Jump must produce one landing cue")
	check(wizard.is_on_floor(), "Wizard lands")
	Input.action_press("dash")
	await get_tree().create_timer(0.13).timeout
	Input.action_release("dash")
	check(camera.fov > CameraRig.FP_FOV + 1.0 and camera.fov <= CameraRig.FP_FOV + 4.1, "Dash has short bounded FOV response")
	await get_tree().create_timer(0.55).timeout
	check(absf(camera.fov - CameraRig.FP_FOV) < 0.1, "Dash FOV returns smoothly")
	camera.set_process(false)
	wizard.set_physics_process(false)
	wizard.velocity = Vector3(2.2, 0, 0)
	var before := wizard.global_position
	wizard._set_alive(false)
	check(not wizard.model.visible and not wizard.alive and wizard.collider.disabled, "Death hides live model and disables player collider")
	var corpse: FamiliarRagdoll
	for child in stage.get_children():
		if child is FamiliarRagdoll:
			corpse = child
			break
	check(corpse != null, "Real corpse must be created")
	if corpse:
		check(corpse.segments.size() == 11 and corpse._joint_count == 10, "Articulated head, torso, limbs")
		var root_body: RigidBody3D = corpse.segments.Root.body
		var head: RigidBody3D = corpse.segments.Head.body
		var initial_staff := corpse.staff.global_position
		var initial_head := head.global_transform
		for entry in corpse.segments.values():
			var rb: RigidBody3D = entry.body
			check(rb.collision_layer == 0 and rb.collision_mask == 1, "Cosmetic physics must not obstruct spells/players")
		await get_tree().create_timer(0.65).timeout
		check(root_body.global_position.distance_to(before) > 0.4, "Corpse must tumble away")
		check(head.global_transform.basis.get_rotation_quaternion().angle_to(initial_head.basis.get_rotation_quaternion()) > 0.18, "Head must actually rotate")
		check(corpse.staff.global_position.distance_to(initial_staff) > 0.4, "Staff must separately fall")
		for entry in corpse.segments.values():
			var rb: RigidBody3D = entry.body
			check(rb.global_position.is_finite() and rb.global_position.distance_to(root_body.global_position) < 2.1, "Physics joints must remain attached")
		var max_joint_gap := 0.0
		for entry in corpse.segments.values():
			var parent_bone := corpse.rig.get_bone_parent(entry.idx)
			if parent_bone < 0:
				continue
			var parent_name := corpse.rig.get_bone_name(parent_bone)
			var parent_pose := corpse.rig.get_bone_global_pose(parent_bone)
			var child_pose := corpse.rig.get_bone_global_pose(entry.idx)
			var rest_length := corpse.rig.get_bone_rest(entry.idx).origin.length()
			max_joint_gap = maxf(max_joint_gap, absf(parent_pose.origin.distance_to(child_pose.origin) - rest_length))
			check(corpse.segments.has(parent_name), "Simulated parent")
		print("RAGDOLL position=", root_body.global_position, " joint deviation=", max_joint_gap)
		check(max_joint_gap < 0.16, "No visible joint separation")
		wizard._set_alive(true)
		await get_tree().create_timer(0.4).timeout
		check(wizard.model.visible and wizard.alive and not wizard.collider.disabled and wizard.model.scale.is_equal_approx(Vector3.ONE), "Respawn remains independent")
		await get_tree().create_timer(3.05).timeout
		check(not is_instance_valid(corpse), "Corpse has bounded lifetime")
	var game := Game.new()
	add_child(game)
	game.apply_visual_presentation(false, true)
	check(game.world_finish.visible and game.cam.reduced_camera_motion, "Mandatory finish independent of AA and comfort")
	game.audio.set_arena("forest")
	await get_tree().create_timer(0.2).timeout
	game.queue_free()
	await get_tree().create_timer(0.15).timeout
	print("PHYSICAL MOTION: ", steps, " footsteps; ", landings, " landing; ", failures.size(), " failures")
	get_tree().quit(0 if failures.is_empty() else 1)
