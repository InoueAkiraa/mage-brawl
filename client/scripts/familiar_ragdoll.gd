class_name FamiliarRagdoll
extends Node3D
## The skinned familiar's last pose becomes a client-only articulated corpse.
## Bodies collide with the arena, NEVER with players or spell queries (layer 0).
## Root/torso/head and paired arms/legs have real joints, not a canned death tween.
const MAX_CORPSES := 4
const LIFETIME := 3.6
const SEGMENTS := [
	["Root", Vector3(0, 0.45, 0), 0.23, 0.48, 2.1, 0.0, 0.0],
	["Torso", Vector3(0, 0.29, 0), 0.24, 0.58, 2.4, 35.0, 30.0],
	["Head", Vector3(0, 0.30, 0), 0.28, 0.65, 1.3, 65.0, 55.0],
	["ShoulderL", Vector3(0, -0.13, 0), 0.095, 0.30, 0.32, 100.0, 80.0],
	["ElbowL", Vector3(0, -0.14, 0), 0.10, 0.33, 0.28, 85.0, 65.0],
	["ShoulderR", Vector3(0, -0.13, 0), 0.095, 0.30, 0.32, 100.0, 80.0],
	["ElbowR", Vector3(0, -0.14, 0), 0.10, 0.33, 0.28, 85.0, 65.0],
	["HipL", Vector3(0, -0.12, 0), 0.10, 0.30, 0.48, 85.0, 55.0],
	["KneeL", Vector3(0, -0.13, 0.035), 0.11, 0.32, 0.42, 85.0, 45.0],
	["HipR", Vector3(0, -0.12, 0), 0.10, 0.30, 0.48, 85.0, 55.0],
	["KneeR", Vector3(0, -0.13, 0.035), 0.11, 0.32, 0.42, 85.0, 45.0],
]
var rig: Skeleton3D
var segments: Dictionary = {} # bone -> rigid body, local body offset
var staff: RigidBody3D
var age := 0.0
var _joint_count := 0
var _spawn_lift := Vector3.UP * 0.16


static func spawn_from(source: Node3D, momentum: Vector3) -> bool:
	if not source._familiar_skeleton or not source.get_parent() or source.global_position.y < -8.0:
		return false
	var stage := source.get_parent()
	var corpses: Array[Node] = []
	for child in stage.get_children():
		if child is FamiliarRagdoll and not child.is_queued_for_deletion():
			corpses.append(child)
	if corpses.size() >= MAX_CORPSES:
		# Oldest first; children remain in creation order.
		corpses[0].queue_free()
	var corpse := FamiliarRagdoll.new()
	stage.add_child(corpse)
	if not corpse._build(source, momentum):
		corpse.queue_free()
		return false
	return true


func _build(source: Node3D, momentum: Vector3) -> bool:
	var original: Skeleton3D = source._familiar_skeleton
	var team_color := Data.team_color(source.team)
	var robe := CitadelArt.material("TeamCloth").duplicate() as StandardMaterial3D
	robe.albedo_color = source.robe_mat.albedo_color
	var trim := CitadelArt.material("TeamTrim").duplicate() as StandardMaterial3D
	trim.albedo_color = team_color.lerp(Color("c4b08d"), 0.60)
	var visual := CitadelArt.make_model("arcane_familiar", {"TeamCloth": robe, "TeamTrim": trim})
	if not visual:
		return false
	add_child(visual)
	for mesh in visual.find_children("*", "MeshInstance3D", true, false):
		(mesh as MeshInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	rig = visual.find_children("*", "Skeleton3D", true, false)[0] as Skeleton3D
	if not rig:
		return false
	rig.global_transform = original.global_transform.orthonormalized()
	rig.global_position += _spawn_lift
	for i in rig.get_bone_count():
		var old := original.find_bone(rig.get_bone_name(i))
		if old >= 0:
			rig.set_bone_pose_position(i, original.get_bone_pose_position(old))
			rig.set_bone_pose_rotation(i, original.get_bone_pose_rotation(old))
	# A slightly squinting, silly expression instead of hiding or deforming the face.
	for eye in ["EyeL", "EyeR"]:
		rig.set_bone_pose_scale(rig.find_bone(eye), Vector3(1.0, 0.52, 1.0))
	rig.force_update_all_bone_transforms()

	var rng := RandomNumberGenerator.new()
	rng.seed = hash(source.id) + Time.get_ticks_msec()
	var side := -1.0 if rng.randf() < 0.5 else 1.0
	var toss := momentum.limit_length(7.5) + rig.global_basis.x * side * 1.6 + Vector3.UP * 3.1
	var tumble := Vector3(-2.1, side * 1.5, side * 4.3)
	var material := PhysicsMaterial.new()
	material.friction = 0.72
	material.bounce = 0.19

	for spec in SEGMENTS:
		var bone: String = spec[0]
		var idx := rig.find_bone(bone)
		var offset: Vector3 = spec[1]
		var pose := rig.global_transform * rig.get_bone_global_pose(idx)
		var rb := _rigid(spec[4], spec[2], spec[3], material)
		rb.name = "Physics" + bone
		rb.global_transform = pose * Transform3D(Basis.IDENTITY, offset)
		rb.linear_velocity = toss + tumble.cross(rb.global_position - rig.global_position - Vector3.UP * 0.6) * 0.42
		rb.angular_velocity = tumble + Vector3(rng.randf_range(-1.6, 1.6), rng.randf_range(-1.3, 1.3), rng.randf_range(-1.6, 1.6))
		# The little arms and boots trail in different directions as the torso tumbles.
		if bone.begins_with("Shoulder") or bone.begins_with("Elbow"):
			rb.angular_velocity += rig.global_basis.z * (-5.2 if bone.ends_with("L") else 5.2)
		elif bone.begins_with("Knee"):
			rb.angular_velocity += rig.global_basis.x * (4.0 if bone.ends_with("L") else -3.0)
		segments[bone] = {"body": rb, "offset": offset, "idx": idx}
		if bone == "Root":
			continue
		var parent_name := rig.get_bone_name(rig.get_bone_parent(idx))
		var parent: RigidBody3D = segments[parent_name].body
		var joint := ConeTwistJoint3D.new()
		joint.name = bone + "Joint"
		add_child(joint)
		# Cone twist uses X for the twist axis. Align it along the segment's Y.
		joint.global_transform = pose * Transform3D(Basis(Vector3.FORWARD, PI * 0.5), Vector3.ZERO)
		joint.set_param(ConeTwistJoint3D.PARAM_SWING_SPAN, deg_to_rad(spec[5]))
		joint.set_param(ConeTwistJoint3D.PARAM_TWIST_SPAN, deg_to_rad(spec[6]))
		joint.set_param(ConeTwistJoint3D.PARAM_BIAS, 0.35)
		joint.set_param(ConeTwistJoint3D.PARAM_SOFTNESS, 0.85)
		joint.exclude_nodes_from_collision = true
		joint.node_a = joint.get_path_to(parent)
		joint.node_b = joint.get_path_to(rb)
		_joint_count += 1

	# Let the staff go: the same independent prop flies, spins and clacks to the floor.
	staff = _rigid(0.45, 0.065, 1.70, material)
	staff.name = "DroppedStaff"
	var staff_pose: Transform3D = source.staff_pivot.global_transform.orthonormalized()
	staff_pose.origin += _spawn_lift
	staff.global_transform = staff_pose * Transform3D(Basis.IDENTITY, Vector3(0, 0.22, 0))
	var wood := CitadelArt.make_model("wizard_staff")
	if wood:
		staff.add_child(wood)
		wood.position.y = -0.22
		for mesh in wood.find_children("*", "MeshInstance3D", true, false):
			(mesh as MeshInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var crystal := CitadelArt.material("Crystal").duplicate() as StandardMaterial3D
	crystal.albedo_color = Data.spell_color(source.element).lightened(0.12)
	crystal.emission_energy_multiplier = 0.35
	crystal.emission = Data.spell_color(source.element)
	var gem := CitadelArt.make_model("tower_core", {"Crystal": crystal})
	if gem:
		staff.add_child(gem)
		gem.position.y = 0.76
		gem.scale = Vector3.ONE * 0.34
		for mesh in gem.find_children("*", "MeshInstance3D", true, false):
			(mesh as MeshInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	staff.linear_velocity = toss + rig.global_basis.x * side * 1.65 + Vector3.UP * 1.5
	staff.angular_velocity = Vector3(4.2, side * 3.2, side * 5.1)
	return true


func _rigid(mass_value: float, radius: float, height: float, material: PhysicsMaterial) -> RigidBody3D:
	var rb := RigidBody3D.new()
	rb.mass = mass_value
	rb.collision_layer = 0
	rb.collision_mask = 1
	rb.physics_material_override = material
	rb.linear_damp = 0.12
	rb.angular_damp = 0.65
	rb.continuous_cd = true
	var shape := CollisionShape3D.new()
	var capsule := CapsuleShape3D.new()
	capsule.radius = radius
	capsule.height = height
	shape.shape = capsule
	rb.add_child(shape)
	add_child(rb)
	return rb


func _process(dt: float) -> void:
	age += dt
	if not rig or not segments.has("Root"):
		return
	var root_body: RigidBody3D = segments.Root.body
	if age >= LIFETIME or root_body.global_position.y < -13.0:
		queue_free()
		return
	# Update parents before children. Bone origins remain joined even though the
	# simulation is detached from the CharacterBody3D and the living animation.
	var inverse := rig.global_transform.affine_inverse()
	for spec in SEGMENTS:
		var segment: Dictionary = segments[spec[0]]
		var rb: RigidBody3D = segment.body
		var offset: Vector3 = segment.offset
		var pose := inverse * rb.global_transform * Transform3D(Basis.IDENTITY, -offset)
		rig.set_bone_global_pose(segment.idx, pose)
	rig.force_update_all_bone_transforms()
