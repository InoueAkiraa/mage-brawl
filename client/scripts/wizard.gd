class_name Wizard
extends CharacterBody3D
## A wizard. The local one reads input and moves with physics (client-authoritative position);
## remote ones interpolate toward the server state. The model faces +Z.

const GRAVITY := 25.0
const BAR_SHADER := preload("res://shaders/billboard_bar.gdshader")
static var _bar_material: ShaderMaterial

var id := ""
var is_local := false
var team := 0
var display_name := ""
var alive := true
var hp := 100.0
var element := "fire"
var burn := 0.0
var slow := 0.0
var stun := 0.0
var wet := 0.0
var frozen := 0.0
var slow_mult := 1.0
var gravity_mult := 1.0
var friction_mult := 1.0
var fx_wet: GPUParticles3D
var frost_shell: MeshInstance3D

## Remote interpolation targets.
var target_pos := Vector3.ZERO
var target_ry := 0.0

## Local control.
var input_enabled := true
var aim_point := Vector3.ZERO
var gravity_zones: Array = []          # [{pos: Vector3, radius: float, pull: float}]
var knock_timer := 0.0
var dash_timer := 0.0
var dash_cooldown := 0.0
var dash_dir := Vector3.FORWARD
var facing_ry := 0.0
## First person: the local body only casts a shadow, and WASD moves relative to `view_yaw`
## (camera yaw, 0 looks down -Z).
var first_person := false
var view_yaw := 0.0

# Visual parts.
var model: Node3D
var body: Node3D
var staff_pivot: Node3D
var orb_mat: ShaderMaterial
var orb_light: OmniLight3D
var robe_mat: StandardMaterial3D
var hat_tip: Node3D
var hp_bar: MeshInstance3D
var name_label: Label3D
var fx_burn: GPUParticles3D
var fx_slow: GPUParticles3D
var fx_stun: GPUParticles3D
var shield_bubble: MeshInstance3D   # Barreira: a golden shell while damage is reduced
var shield := 0.0
var ground_ring: MeshInstance3D
var collider: CollisionShape3D
var _art_rig := false
# The playable familiar has an actual imported skin/skeleton, independent of its collider.
var _familiar_skeleton: Skeleton3D
var _familiar_bones: Dictionary = {}
var _blink_clock := 0.0
var _blink_seed := 0.0
var _familiar_pose: Dictionary = {}
const FAMILIAR_BONES := ["Root", "Torso", "Head", "HoodFold", "EyeL", "EyeR", "Mantle", "ShoulderL", "ShoulderR", "ElbowL", "ElbowR", "HandL", "HandR", "HipL", "HipR", "KneeL", "KneeR"]
var _art_orb: Node3D
var _art_orb_mat: StandardMaterial3D
var _head: Node3D
var _cape: Node3D
var _left_shoulder: Node3D
var _right_shoulder: Node3D
var _left_elbow: Node3D
var _right_elbow: Node3D
var _left_leg: Node3D
var _right_leg: Node3D

var _anim_t := 0.0
var _cast_kick := 0.0
var _hit_flash := 0.0
var _last_pos := Vector3.ZERO
var _speed_visual := 0.0
var _vertical_visual := 0.0
var _was_on_floor := true
var _visual_velocity := Vector3.ZERO
var _life_tween: Tween


func setup(p_id: String, p_name: String, p_team: int, p_local: bool) -> void:
	id = p_id
	display_name = p_name
	team = p_team
	is_local = p_local
	collision_layer = 2
	collision_mask = 1 | 2
	collider = CollisionShape3D.new()
	var cap := CapsuleShape3D.new()
	cap.radius = 0.45
	cap.height = 1.8
	collider.shape = cap
	collider.position.y = 0.9
	add_child(collider)
	_build_model()


# ------------------------------------------------------------------ model

func _mesh(mesh: Mesh, mat: Material, pos: Vector3, parent: Node3D) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = mat
	mi.position = pos
	parent.add_child(mi)
	return mi


func _cone(bottom: float, top: float, height: float, segments := 12) -> CylinderMesh:
	var c := CylinderMesh.new()
	c.bottom_radius = bottom
	c.top_radius = top
	c.height = height
	c.radial_segments = segments
	c.rings = 1
	return c


func _ball(radius: float, segments := 12) -> SphereMesh:
	var s := SphereMesh.new()
	s.radius = radius
	s.height = radius * 2.0
	s.radial_segments = segments
	s.rings = segments / 2
	return s


func _build_model() -> void:
	var tc := Data.team_color(team)
	var seed_val := hash(id)
	model = Node3D.new()
	add_child(model)
	body = Node3D.new()
	model.add_child(body)

	if not _build_familiar_visual(tc, seed_val) and not _build_art_visual(tc, seed_val):
		_build_legacy_visual(tc, seed_val)

	# Team ring on the ground: the local player's is brighter.
	ground_ring = MeshInstance3D.new()
	var plane := PlaneMesh.new()
	plane.size = Vector2(1.7, 1.7)
	ground_ring.mesh = plane
	ground_ring.material_override = Vfx.ring_material(tc, 2.5 if is_local else 1.3, 0.12 if is_local else 0.08)
	ground_ring.position.y = 0.04
	ground_ring.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(ground_ring)

	# Name and health bar.
	name_label = Label3D.new()
	name_label.font = ArcaneTheme.BODY
	name_label.text = display_name
	name_label.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	name_label.no_depth_test = true
	name_label.font_size = 40
	name_label.pixel_size = 0.008
	name_label.outline_size = 10
	name_label.modulate = tc.lightened(0.35)
	name_label.position.y = 2.58 if _familiar_skeleton else 3.2
	name_label.render_priority = 5
	add_child(name_label)
	if _bar_material == null:
		_bar_material = ShaderMaterial.new()
		_bar_material.shader = BAR_SHADER
		_bar_material.render_priority = 4
	hp_bar = MeshInstance3D.new()
	var quad := QuadMesh.new()
	quad.size = Vector2(1.2, 0.16)
	hp_bar.mesh = quad
	hp_bar.material_override = _bar_material
	hp_bar.position.y = 2.22 if _familiar_skeleton else 2.72
	hp_bar.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	hp_bar.set_instance_shader_parameter("fill_color", Color(0.35, 1.0, 0.45) if is_local else tc.lightened(0.2))
	add_child(hp_bar)

	# Status effects.
	fx_burn = Vfx.particles({"amount": 24, "lifetime": 0.5, "radius": 0.45, "vmin": 0.5, "vmax": 1.5,
		"gravity": Vector3(0, 4, 0), "smin": 0.25, "smax": 0.5,
		"colors": [Color(1, 0.9, 0.5, 1), Color(1, 0.45, 0.1, 0.8), Color(0.5, 0.1, 0.05, 0)]})
	fx_burn.position.y = 0.9
	fx_burn.emitting = false
	add_child(fx_burn)
	fx_slow = Vfx.particles({"amount": 18, "lifetime": 0.8, "radius": 0.6, "vmin": 0.1, "vmax": 0.4,
		"gravity": Vector3(0, -1, 0), "smin": 0.08, "smax": 0.18,
		"colors": [Color(1, 1, 1, 0), Color(0.7, 0.97, 1, 1), Color(0.5, 0.9, 1, 0)]})
	fx_slow.position.y = 1.0
	fx_slow.emitting = false
	add_child(fx_slow)
	fx_stun = Vfx.particles({"amount": 16, "lifetime": 0.4, "radius": 0.35, "vmin": 0.0, "vmax": 0.2,
		"tangential": 20.0, "local": true, "smin": 0.08, "smax": 0.16,
		"colors": [Color(1, 1, 0.6, 1), Color(1, 0.95, 0.3, 0.9), Color(1, 0.9, 0.3, 0)]})
	fx_stun.position.y = 2.0 if _familiar_skeleton else 2.45
	fx_stun.emitting = false
	add_child(fx_stun)
	shield_bubble = _mesh(_ball(1.15, 20), Vfx.energy_material(Color("ffe9a8"), 1.1, 0.0, 2.6), Vector3(0, 1.05, 0), self)
	shield_bubble.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	shield_bubble.visible = false
	fx_wet = Vfx.particles({"amount": 10, "lifetime": 0.55, "radius": 0.45, "vmin": 0.1, "vmax": 0.6, "gravity": Vector3(0,-7,0), "smin":0.12,"smax":0.24,"colors":[Color("54a9e2"),Color("82d1ff"),Color(0.4,0.8,1,0)]})
	fx_wet.position.y=1.0
	fx_wet.emitting=false
	add_child(fx_wet)
	var frost := CapsuleMesh.new()
	frost.radius = 0.60
	frost.height = 2.0
	frost_shell = _mesh(frost,Vfx.energy_material(Color("b8efff"),0.6,0.0,2.5),Vector3(0,1.0,0),self)
	frost_shell.visible=false
	frost_shell.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


func _build_legacy_visual(tc: Color, seed_val: int) -> void:
	robe_mat = Vfx.lit_material(tc.darkened(0.45), 0.0, 0.9)
	robe_mat.emission_enabled = true
	robe_mat.emission = Color.WHITE
	robe_mat.emission_energy_multiplier = 0.0
	var trim_mat := Vfx.lit_material(tc, 0.25, 0.6)
	var skin_mat := Vfx.lit_material(Color(0.93, 0.76, 0.63), 0.0, 0.9)
	var beard_mat := Vfx.lit_material(Color(0.92, 0.92, 0.95) if seed_val % 2 == 0 else Color(0.45, 0.3, 0.2), 0.0, 1.0)
	var hat_mat := Vfx.lit_material(tc, 0.12, 0.7)
	var eye_mat := Vfx.lit_material(Color(0.05, 0.05, 0.08), 0.0, 0.3)
	var wood_mat := Vfx.lit_material(Color(0.36, 0.22, 0.12), 0.0, 1.0)

	_mesh(_cone(0.58, 0.26, 1.2, 14), robe_mat, Vector3(0, 0.6, 0), body)
	_mesh(_cone(0.6, 0.6, 0.08, 14), trim_mat, Vector3(0, 0.04, 0), body)
	_mesh(_cone(0.34, 0.34, 0.07, 12), trim_mat, Vector3(0, 0.95, 0), body)
	_mesh(_ball(0.33), robe_mat, Vector3(0, 1.22, 0), body)
	_mesh(_ball(0.23), skin_mat, Vector3(0, 1.56, 0.02), body)
	_mesh(_ball(0.035, 6), eye_mat, Vector3(-0.08, 1.6, 0.21), body)
	_mesh(_ball(0.035, 6), eye_mat, Vector3(0.08, 1.6, 0.21), body)
	var beard := _mesh(_cone(0.03, 0.17, 0.42, 8), beard_mat, Vector3(0, 1.33, 0.15), body)
	beard.rotation_degrees.x = 12
	# Hat: brim, cone, and a bent tip that wobbles.
	_mesh(_cone(0.48, 0.48, 0.05, 16), hat_mat, Vector3(0, 1.72, 0), body)
	_mesh(_cone(0.3, 0.12, 0.5, 12), hat_mat, Vector3(0, 1.98, 0), body)
	_mesh(_cone(0.31, 0.31, 0.06, 12), trim_mat, Vector3(0, 1.78, 0), body)
	hat_tip = Node3D.new()
	hat_tip.position = Vector3(0, 2.22, 0)
	body.add_child(hat_tip)
	var tip := _mesh(_cone(0.12, 0.0, 0.42, 10), hat_mat, Vector3(0, 0.2, 0), hat_tip)
	tip.rotation_degrees.x = -8
	hat_tip.rotation_degrees.x = -18.0 - float(seed_val % 20)
	# Hands.
	_mesh(_ball(0.09, 8), skin_mat, Vector3(-0.42, 1.0, 0.12), body)
	# Staff on the right hand, pivoting at the hand.
	staff_pivot = Node3D.new()
	staff_pivot.position = Vector3(0.44, 1.0, 0.14)
	body.add_child(staff_pivot)
	_mesh(_ball(0.09, 8), skin_mat, Vector3.ZERO, staff_pivot)
	_mesh(_cone(0.035, 0.045, 1.7, 6), wood_mat, Vector3(0, 0.0, 0), staff_pivot)
	var claw := _mesh(_cone(0.02, 0.1, 0.14, 5), wood_mat, Vector3(0, 0.88, 0), staff_pivot)
	claw.rotation_degrees.y = 36
	orb_mat = Vfx.energy_material(Data.spell_color(element), 3.0, 0.8)
	var orb := _mesh(_ball(0.13, 12), orb_mat, Vector3(0, 0.98, 0), staff_pivot)
	orb.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	orb_light = OmniLight3D.new()
	orb_light.light_color = Data.spell_color(element)
	orb_light.light_energy = 1.2
	orb_light.omni_range = 3.0
	orb_light.position = Vector3(0, 0.98, 0)
	staff_pivot.add_child(orb_light)


## Articulated original wizard: imported visual parts never affect CharacterBody3D, hitboxes or protocol.
func _build_art_visual(tc: Color, seed_val: int) -> bool:
	robe_mat = CitadelArt.material("TeamCloth").duplicate() as StandardMaterial3D
	robe_mat.albedo_color = tc.lerp(Color("646057"), 0.44).darkened(0.18)
	robe_mat.emission_enabled = true
	robe_mat.emission = Color.WHITE
	robe_mat.emission_energy_multiplier = 0.0
	var trim_mat := CitadelArt.material("TeamTrim").duplicate() as StandardMaterial3D
	trim_mat.albedo_color = tc.lerp(Color("b8a78c"), 0.45).darkened(0.09)
	var hair_mat := CitadelArt.material("Hair").duplicate() as StandardMaterial3D
	hair_mat.albedo_color = Color("ded3c3") if seed_val % 2 == 0 else Color("8f7b67")
	var shared := {"TeamCloth": robe_mat, "TeamTrim": trim_mat, "Hair": hair_mat}
	var specs := ["wizard_torso", "wizard_head", "wizard_hat_tip", "wizard_cape", "wizard_upper_arm", "wizard_upper_arm", "wizard_forearm", "wizard_forearm", "wizard_leg", "wizard_leg", "wizard_staff"]
	var parts: Array[Node3D] = []
	for spec in specs:
		var part := CitadelArt.make_model(spec, shared)
		if not part:
			for previous in parts:
				previous.free()
			return false
		parts.append(part)
	body.add_child(parts[0])
	_head = _joint(body, Vector3(0, 1.385, 0), parts[1])
	hat_tip = _joint(_head, Vector3(0, 0.50, 0), parts[2])
	_cape = _joint(body, Vector3(0, 1.28, 0), parts[3])
	_left_shoulder = _joint(body, Vector3(-0.31, 1.27, 0), parts[4])
	_right_shoulder = _joint(body, Vector3(0.31, 1.27, 0), parts[5])
	_left_elbow = _joint(_left_shoulder, Vector3(0, -0.30, 0.025), parts[6])
	_right_elbow = _joint(_right_shoulder, Vector3(0, -0.30, 0.025), parts[7])
	_left_leg = _joint(body, Vector3(-0.14, 0.60, 0), parts[8])
	_right_leg = _joint(body, Vector3(0.14, 0.60, 0), parts[9])
	staff_pivot = _joint(_right_elbow, Vector3(0.01, -0.315, 0.035), parts[10])
	_setup_art_staff_orb()
	_art_rig = true
	return true


## Load original skin and a real deform skeleton, then attach equipment at HandR.
## No gameplay dimensions, physics or server messages are derived from the mesh.
func _build_familiar_visual(tc: Color, seed_val: int) -> bool:
	robe_mat = CitadelArt.material("TeamCloth").duplicate() as StandardMaterial3D
	robe_mat.albedo_color = tc.lerp(Color("68645d"), 0.30).darkened(0.12)
	robe_mat.emission_enabled = true
	robe_mat.emission = Color.WHITE
	robe_mat.emission_energy_multiplier = 0.0
	var trim_mat := CitadelArt.material("TeamTrim").duplicate() as StandardMaterial3D
	trim_mat.albedo_color = tc.lerp(Color("c4b08d"), 0.60)
	var familiar := CitadelArt.make_model("arcane_familiar", {"TeamCloth": robe_mat, "TeamTrim": trim_mat})
	var staff := CitadelArt.make_model("wizard_staff")
	if not familiar or not staff:
		if familiar: familiar.free()
		if staff: staff.free()
		return false
	var skeletons := familiar.find_children("*", "Skeleton3D", true, false)
	if skeletons.size() != 1:
		familiar.free()
		staff.free()
		return false
	var rig := skeletons[0] as Skeleton3D
	var indices := {}
	for bone_name in FAMILIAR_BONES:
		var bone_idx := rig.find_bone(bone_name)
		if bone_idx < 0:
			familiar.free()
			staff.free()
			return false
		indices[bone_name] = bone_idx
	body.add_child(familiar)
	_familiar_skeleton = rig
	_familiar_bones = indices
	_blink_seed = float(posmod(seed_val, 1009)) / 1009.0 * 3.5
	var attachment := BoneAttachment3D.new()
	attachment.name = "StaffSocket"
	attachment.bone_name = "HandR"
	attachment.bone_idx = int(indices["HandR"])
	rig.add_child(attachment)
	staff_pivot = attachment
	attachment.add_child(staff)
	_setup_art_staff_orb()
	_art_rig = true
	return true


func _setup_art_staff_orb() -> void:
	_art_orb_mat = CitadelArt.material("Crystal").duplicate() as StandardMaterial3D
	var orb_color := Data.spell_color(element)
	_art_orb_mat.albedo_color = orb_color.lightened(0.15)
	_art_orb_mat.emission = orb_color
	_art_orb_mat.emission_energy_multiplier = 0.42
	_art_orb = CitadelArt.make_model("tower_core", {"Crystal": _art_orb_mat})
	if _art_orb:
		_art_orb.scale = Vector3.ONE * 0.34
		_art_orb.position = Vector3(0, 0.98, 0)
		staff_pivot.add_child(_art_orb)
		for part in _art_orb.find_children("*", "MeshInstance3D", true, false):
			(part as MeshInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	else:
		orb_mat = Vfx.energy_material(orb_color, 1.65, 0.5, 1.3)
		var fallback := _mesh(_ball(0.12, 8), orb_mat, Vector3(0, 0.98, 0), staff_pivot)
		fallback.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF

	orb_light = OmniLight3D.new()
	orb_light.light_color = Data.spell_color(element)
	orb_light.light_energy = 0.8
	orb_light.omni_range = 2.6
	orb_light.shadow_enabled = false
	orb_light.position = Vector3(0, 0.98, 0)
	staff_pivot.add_child(orb_light)


func _joint(parent: Node3D, at: Vector3, part: Node3D) -> Node3D:
	var pivot := Node3D.new()
	parent.add_child(pivot)
	pivot.position = at
	pivot.add_child(part)
	return pivot


## State-driven animation: grounded gait/idle, air pose, cast anticipation and follow-through,
## and separate cape/hat secondary motion. All transforms are purely visual.
func _animate_art_rig(moving: bool, swing: float, dt: float) -> void:
	var gait := clampf(_speed_visual / 7.0, 0.0, 1.0) if moving else 0.0
	var stride := sin(_anim_t) * 0.58 * gait
	var air := 0.0
	if is_local:
		air = 0.6 if not is_on_floor() else 0.0
	var ease := 1.0 - exp(-12.0 * dt)
	_left_leg.rotation.x = lerpf(_left_leg.rotation.x, stride - air * 0.35, ease)
	_right_leg.rotation.x = lerpf(_right_leg.rotation.x, -stride + air * 0.20, ease)
	_left_shoulder.rotation.x = lerpf(_left_shoulder.rotation.x, -0.15 - stride * 0.68 - swing * 0.65, ease)
	_left_shoulder.rotation.z = lerpf(_left_shoulder.rotation.z, -0.23 - swing * 0.45, ease)
	_left_elbow.rotation.x = lerpf(_left_elbow.rotation.x, -0.50 - swing * 0.35, ease)
	_right_shoulder.rotation.x = lerpf(_right_shoulder.rotation.x, -0.35 + stride * 0.22 - swing * 0.65, ease)
	_right_shoulder.rotation.z = lerpf(_right_shoulder.rotation.z, 0.32 + swing * 0.12, ease)
	_right_elbow.rotation.x = lerpf(_right_elbow.rotation.x, -0.94 - swing * 0.35, ease)
	if _right_elbow.is_inside_tree():
		var relative := body.global_basis.inverse() * _right_elbow.global_basis
		staff_pivot.basis = relative.inverse() * Basis.from_euler(Vector3(swing * 1.1, 0, -0.06))
	_head.rotation.x = lerpf(_head.rotation.x, -body.rotation.x * 0.76 - swing * 0.16, ease)
	_head.rotation.z = sin(_anim_t * 0.43) * 0.035
	_cape.rotation.x = lerpf(_cape.rotation.x, -0.10 - gait * 0.25 - swing * 0.14 + sin(_anim_t * 0.8) * 0.08, ease)
	_cape.rotation.z = lerpf(_cape.rotation.z, sin(_anim_t * 0.55) * (0.03 + gait * 0.08), ease)


## Set an additive local rotation relative to the bone's imported rest transform.
func _familiar_rotate(bone: String, angles: Vector3, ease: float) -> void:
	var idx: int = _familiar_bones[bone]
	var current: Vector3 = _familiar_pose.get(bone, Vector3.ZERO)
	current = current.lerp(angles, ease)
	_familiar_pose[bone] = current
	var rest := _familiar_skeleton.get_bone_rest(idx).basis.get_rotation_quaternion()
	_familiar_skeleton.set_bone_pose_rotation(idx, rest * Quaternion.from_euler(current))


## Original creature animation, driven by actual locomotion and cast/hit state.
## Its eyes, loose hood and mantle have independent secondary motion.
func _animate_familiar(moving: bool, swing: float, dt: float) -> void:
	var gait := clampf(_speed_visual / 7.0, 0.0, 1.0) if moving else 0.0
	var stride := sin(_anim_t) * 0.78 * gait
	var airborne := 0.0
	if is_local:
		airborne = 0.60 if is_physics_processing() and not is_on_floor() else 0.0
	else:
		# Remote avatars have no physics-floor query. Use the interpolated vertical motion.
		airborne = clampf((absf(_vertical_visual) - 0.35) * 0.22, 0.0, 0.60)
	var ease := 1.0 - exp(-17.0 * dt)
	var breathing := sin(_anim_t * 0.76) * 0.035
	_familiar_rotate("Torso", Vector3(-0.045 * swing, 0, -stride * 0.038), ease)
	_familiar_rotate("HipL", Vector3(stride - airborne * 0.32, 0, -0.05), ease)
	_familiar_rotate("HipR", Vector3(-stride + airborne * 0.20, 0, 0.05), ease)
	_familiar_rotate("KneeL", Vector3(maxf(0.0, -stride) * 0.66 + airborne * 0.65, 0, 0), ease)
	_familiar_rotate("KneeR", Vector3(maxf(0.0, stride) * 0.66 + airborne * 0.65, 0, 0), ease)
	# Left hand opens forward for casting; the right hand holds the actual staff socket.
	_familiar_rotate("ShoulderL", Vector3(-0.16 - stride * 0.53 - swing * 1.02, 0.05, -0.27 - swing * 0.30), ease)
	_familiar_rotate("ElbowL", Vector3(-0.39 - swing * 0.52, 0, -0.02), ease)
	_familiar_rotate("HandL", Vector3(-0.13 - swing * 0.44, -swing * 0.28, 0.04), ease)
	_familiar_rotate("ShoulderR", Vector3(-0.31 + stride * 0.19 - swing * 0.72, -0.02, 0.34 + swing * 0.12), ease)
	_familiar_rotate("ElbowR", Vector3(-0.95 - swing * 0.26, 0, 0.01), ease)
	_familiar_rotate("Head", Vector3(-body.rotation.x * 0.76 + breathing - swing * 0.14, stride * 0.036, sin(_anim_t * 0.43) * 0.055 - _hit_flash * 0.06), ease)
	_familiar_rotate("HoodFold", Vector3(gait * 0.19 + sin(_anim_t * 0.86) * 0.08, 0, sin(_anim_t * 0.70) * (0.08 + gait * 0.12)), ease)
	_familiar_rotate("Mantle", Vector3(0.10 + gait * 0.28 + swing * 0.14 + breathing, 0, sin(_anim_t * 0.55) * (0.045 + gait * 0.10)), ease)
	# Deform the eyeball meshes briefly for an animated blink. Never changes collision or visibility.
	_blink_clock += dt
	var blink_phase := fposmod(_blink_clock + _blink_seed, 4.35)
	var open_amount := 1.0
	if blink_phase < 0.15:
		open_amount = 1.0 - sin(blink_phase / 0.15 * PI) * 0.93
	for eye in ["EyeL", "EyeR"]:
		_familiar_skeleton.set_bone_pose_scale(int(_familiar_bones[eye]), Vector3(1.0, open_amount, 1.0))
	# Counter-rotate the gripping hand to keep the staff upright in idle and follow cast
	# forward even while the forearm runs through its gait. Socket follows skin automatically.
	_familiar_skeleton.force_update_all_bone_transforms()
	var elbow_pose := _familiar_skeleton.get_bone_global_pose(int(_familiar_bones["ElbowR"]))
	var desired := Basis.from_euler(Vector3(swing * 1.1, 0, -0.06))
	var hand_basis := elbow_pose.basis.inverse() * desired
	_familiar_skeleton.set_bone_pose_rotation(int(_familiar_bones["HandR"]), hand_basis.orthonormalized().get_rotation_quaternion())
	_familiar_skeleton.force_update_all_bone_transforms()


func set_first_person(on: bool) -> void:
	first_person = on
	var shadow_mode := GeometryInstance3D.SHADOW_CASTING_SETTING_SHADOWS_ONLY if on else GeometryInstance3D.SHADOW_CASTING_SETTING_ON
	for mi in model.find_children("*", "MeshInstance3D", true, false):
		(mi as MeshInstance3D).cast_shadow = shadow_mode
	orb_light.visible = not on
	name_label.visible = not on and alive
	hp_bar.visible = not on and alive
	ground_ring.visible = not on and alive


# ------------------------------------------------------------------ state from server

func apply_state(p: Dictionary) -> void:
	hp = p.get("hp", hp)
	burn = p.get("burn", 0.0)
	slow = p.get("slow", 0.0)
	stun = p.get("stun", 0.0)
	wet = p.get("wet", 0.0)
	frozen = p.get("frozen", 0.0)
	slow_mult = p.get("slowMult", 1.0)
	shield = p.get("shield", 0.0)
	set_element(p.get("element", element))
	var now_alive: bool = p.get("alive", true)
	if now_alive != alive:
		_set_alive(now_alive)
	if not is_local:
		target_pos = Vector3(p.get("x", 0.0), p.get("y", 0.0), p.get("z", 0.0))
		target_ry = p.get("ry", 0.0)
		if global_position.distance_to(target_pos) > 6.0:
			global_position = target_pos
	hp_bar.set_instance_shader_parameter("fill", clampf(hp / float(Data.player.maxHp), 0.0, 1.0))
	fx_burn.emitting = alive and burn > 0.0 and not first_person   # would fill the first-person view
	fx_slow.emitting = alive and slow > 0.0
	fx_stun.emitting = alive and stun > 0.0 and frozen <= 0.0
	fx_wet.emitting = alive and wet > 0.0 and not first_person
	frost_shell.visible = alive and frozen > 0.0 and not first_person
	# From inside, the shell would cover the whole view: first person shows it on the HUD instead.
	shield_bubble.visible = alive and shield > 0.0 and not first_person


func set_element(kind: String) -> void:
	if kind == element:
		return
	element = kind
	var c := Data.spell_color(kind)
	if _art_orb_mat:
		_art_orb_mat.albedo_color = c.lightened(0.15)
		_art_orb_mat.emission = c
	if orb_mat:
		orb_mat.set_shader_parameter("color", c)
	orb_light.light_color = c


func orb_position() -> Vector3:
	return staff_pivot.global_position + staff_pivot.global_basis.y * 0.98


func play_cast(kind: String) -> void:
	set_element(kind)
	_cast_kick = 1.0
	if get_parent() and not first_person:
		Vfx.cast_flash(get_parent(), orb_position(), kind)


func flash_hit() -> void:
	_hit_flash = 1.0


func _set_alive(value: bool) -> void:
	alive = value
	collider.disabled = not value
	if _life_tween and _life_tween.is_valid():
		_life_tween.kill()
	if value:
		_life_tween = model.create_tween()
		model.visible = true
		name_label.visible = not first_person
		hp_bar.visible = not first_person
		ground_ring.visible = not first_person
		model.scale = Vector3(0.2, 1.6, 0.2)
		_life_tween.tween_property(model, "scale", Vector3.ONE, 0.25).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
		if get_parent():
			Vfx.shockwave(get_parent(), global_position, Data.team_color(team), 2.5, 0.5)
	else:
		name_label.visible = false
		hp_bar.visible = false
		ground_ring.visible = false
		var momentum := velocity if is_local else _visual_velocity
		var ragdolled := FamiliarRagdoll.spawn_from(self, momentum)
		if ragdolled:
			# The corpse owns its own rig, staff and lifespan; never a second player collider.
			model.visible = false
		else:
			_life_tween = model.create_tween()
			_life_tween.tween_property(model, "scale", Vector3(1.3, 0.05, 1.3), 0.18).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_IN)
			_life_tween.tween_callback(func(): model.visible = false)
		velocity = Vector3.ZERO
		if get_parent() and global_position.y > -5.0:
			var c := Data.team_color(team)
			# A quick puff rather than a full-screen flash: the floppy creature is the punchline.
			Vfx.burst(get_parent(), global_position + Vector3.UP, {"amount": 15 if ragdolled else 40, "lifetime": 0.55 if ragdolled else 0.9, "vmin": 3, "vmax": 7,
				"damping": 5.0, "smin": 0.09 if ragdolled else 0.2, "smax": 0.22 if ragdolled else 0.5, "colors": [c.lightened(0.3), c, Color(c, 0.0)]})
			if not ragdolled:
				Vfx.pop_orb(get_parent(), global_position + Vector3.UP, c, 2.2, 0.35)


# ------------------------------------------------------------------ local control

func apply_knock(v: Vector3) -> void:
	velocity.x += v.x
	velocity.z += v.z
	velocity.y = maxf(velocity.y, 0.0) + v.y
	knock_timer = 0.45
	_hit_flash = 1.0


func teleport(pos: Vector3, ry: float) -> void:
	global_position = pos
	velocity = Vector3.ZERO
	facing_ry = ry
	model.rotation.y = ry


func _physics_process(dt: float) -> void:
	if not is_local or not alive:
		return
	var tuning: Dictionary = Data.player
	var can_act := input_enabled and stun <= 0.0
	var input := Input.get_vector("move_left", "move_right", "move_forward", "move_back") if can_act else Vector2.ZERO
	var dir := Vector3(input.x, 0, input.y)
	if first_person:
		var fwd := Vector3(-sin(view_yaw), 0, -cos(view_yaw))
		var right := Vector3(cos(view_yaw), 0, -sin(view_yaw))
		dir = right * input.x - fwd * input.y
	var speed: float = tuning.moveSpeed * (slow_mult if slow > 0.0 else 1.0)

	dash_cooldown -= dt
	if can_act and Input.is_action_just_pressed("dash") and dash_cooldown <= 0.0:
		dash_dir = dir.normalized() if dir.length() > 0.1 else Vector3(sin(facing_ry), 0, cos(facing_ry))
		dash_timer = tuning.dashTime
		dash_cooldown = tuning.dashCooldown
		Vfx.burst(get_parent(), global_position + Vector3.UP * 0.9, {"amount": 20, "lifetime": 0.35, "vmin": 1, "vmax": 3,
			"damping": 6.0, "smin": 0.3, "smax": 0.6, "colors": [Color(1, 1, 1, 0.6), Color(Data.team_color(team), 0.4), Color(1, 1, 1, 0)]})

	if dash_timer > 0.0:
		dash_timer -= dt
		velocity.x = dash_dir.x * tuning.dashSpeed
		velocity.z = dash_dir.z * tuning.dashSpeed
		velocity.y = maxf(velocity.y, 0.0)
	else:
		# Ice arenas have little grip: slow to start, slow to stop.
		var accel := 60.0 * float(Data.arena.get("friction", 1.0)) * friction_mult if is_on_floor() else 14.0
		if knock_timer > 0.0:
			knock_timer -= dt
			accel = 4.0
		var hv := Vector2(velocity.x, velocity.z).move_toward(Vector2(dir.x, dir.z) * speed, accel * dt)
		velocity.x = hv.x
		velocity.z = hv.y

	# Enemy gravity wells pull the local player; the server only simulates bots.
	for z in gravity_zones:
		var to: Vector3 = z.pos - global_position
		to.y = 0.0
		var d := to.length()
		if d < z.radius and d > 0.3 and absf(global_position.y - z.pos.y) < 4.0:
			velocity += to / d * z.pull * (1.0 - d / z.radius * 0.4) * dt * 4.0

	if not is_on_floor():
		velocity.y -= GRAVITY * gravity_mult * dt
	elif can_act and Input.is_action_just_pressed("jump"):
		velocity.y = tuning.jumpVelocity
	move_and_slide()

	if is_on_floor() and not _was_on_floor:
		body.scale = Vector3(1.12, 0.86, 1.12)   # landing squash, eased back in _process
	_was_on_floor = is_on_floor()

	var to_aim := aim_point - global_position
	to_aim.y = 0.0
	if to_aim.length() > 0.3 and can_act:
		facing_ry = atan2(to_aim.x, to_aim.z)


# ------------------------------------------------------------------ animation

func _process(dt: float) -> void:
	if not is_local:
		global_position = global_position.lerp(target_pos, 1.0 - exp(-14.0 * dt))
		facing_ry = lerp_angle(facing_ry, target_ry, 1.0 - exp(-16.0 * dt))
	model.rotation.y = lerp_angle(model.rotation.y, facing_ry, 1.0 - exp(-20.0 * dt))

	if not alive:
		_last_pos = global_position
		return
	var moved := global_position - _last_pos
	if moved.length() < 3.0:
		_visual_velocity = _visual_velocity.lerp((moved / maxf(dt, 0.0001)).limit_length(18.0), 1.0 - exp(-12.0 * dt))
	else:
		_visual_velocity = Vector3.ZERO
	_vertical_visual = lerpf(_vertical_visual, moved.y / maxf(dt, 0.0001), 1.0 - exp(-10.0 * dt))
	moved.y = 0.0
	_last_pos = global_position
	_speed_visual = lerpf(_speed_visual, moved.length() / maxf(dt, 0.0001), 1.0 - exp(-10.0 * dt))
	var moving := _speed_visual > 1.0

	_anim_t += dt * (11.0 if moving else 2.2)
	body.position.y = absf(sin(_anim_t)) * (0.045 if _art_rig else 0.09) if moving else sin(_anim_t) * 0.018
	var lean := clampf(_speed_visual / 8.0, 0.0, 1.0) * 0.16
	body.rotation.x = lerpf(body.rotation.x, lean - _cast_kick * 0.12, 1.0 - exp(-12.0 * dt))
	body.scale = body.scale.lerp(Vector3.ONE, 1.0 - exp(-14.0 * dt))
	if hat_tip:
		hat_tip.rotation.z = sin(_anim_t * 0.9) * (0.25 if moving else 0.08)

	# Cast: staff swings forward (anticipation is the input frame), orb swells, body squashes.
	_cast_kick = maxf(0.0, _cast_kick - dt * 4.5)
	var swing := sin(minf(_cast_kick, 1.0) * PI * 0.5)
	if _familiar_skeleton:
		_animate_familiar(moving, swing, dt)
	elif _art_rig:
		_animate_art_rig(moving, swing, dt)
	else:
		staff_pivot.rotation.x = swing * 1.15
	orb_light.light_energy = (0.8 if _art_rig else 1.2) + _cast_kick * 2.8
	if _art_orb:
		_art_orb.rotation.y += dt * (0.55 + swing * 1.5)
		_art_orb.scale = Vector3.ONE * (0.34 + swing * 0.065)
		_art_orb_mat.emission_energy_multiplier = 0.42 + swing * 0.54
	if _cast_kick > 0.85:
		body.scale = Vector3(1.06, 0.93, 1.06)

	_hit_flash = maxf(0.0, _hit_flash - dt * 6.0)
	robe_mat.emission_energy_multiplier = _hit_flash * 2.5
	if slow > 0.0:
		robe_mat.emission = Color(0.4, 0.85, 1.0)
		robe_mat.emission_energy_multiplier = maxf(robe_mat.emission_energy_multiplier, 0.35)
	else:
		robe_mat.emission = Color.WHITE
