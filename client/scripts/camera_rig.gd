class_name CameraRig
extends Camera3D
## Three modes:
##   first person   the local wizard is alive: eye height, mouse look (yaw/pitch set by Game),
##                  a staff in the right hand that swings when casting
##   follow         any other target (dead local wizard, effect showcase): high-angle follow
##   orbit          no target (menu): slow circle around the island
## Shake is trauma-based (trauma^2, decays in real time) and writes h/v offset only.

const OFFSET := Vector3(0, 13.5, 9.5)
const EYE_HEIGHT := 1.62
const FP_FOV := 78.0
const FOLLOW_FOV := 50.0
const PITCH_LIMIT := deg_to_rad(82.0)

var target: Node3D
var aim_point := Vector3.ZERO
var trauma := 0.0
var shake_strength := 1.0

## First-person look, in radians. yaw 0 looks down -Z.
var first_person := false
var yaw := 0.0
var pitch := 0.0

var menu_orbit_paused := false
var menu_composition := false
var _orbit := 0.0
var _t := 0.0
var _focus := Vector3.ZERO
var _eye_y := 0.0
var _bob := 0.0
var reduced_camera_motion := false
var _fp_initialized := false
var _walk_weight := 0.0
var _land_offset := 0.0
var _roll := 0.0
var _was_grounded := false
var _fall_speed := 0.0
var _step_distance := 0.0

signal footstep
signal landed(strength: float)

# Viewmodel: hand + staff + orb, drawn in front of the eye.
var _viewmodel: Node3D
var _staff: Node3D
var _familiar_sleeve: StandardMaterial3D
var _familiar_cuff: StandardMaterial3D
var _viewmodel_team := -1
var _orb_mat: StandardMaterial3D
var _orb_light: OmniLight3D
var _orb: MeshInstance3D
var _tassel: Node3D
var _staff_sparks: GPUParticles3D
var _kick := 0.0
var _sway := Vector2.ZERO


func _ready() -> void:
	fov = FOLLOW_FOV
	far = 400.0
	near = 0.03
	current = true
	_build_viewmodel()


func add_trauma(amount: float) -> void:
	trauma = clampf(trauma + amount, 0.0, 1.0)


## Mouse motion in pixels.
func look(delta: Vector2, sensitivity: float) -> void:
	yaw -= delta.x * sensitivity
	pitch = clampf(pitch - delta.y * sensitivity, -PITCH_LIMIT, PITCH_LIMIT)
	_sway += delta * 0.0006


## Turns the view toward a world point (autoplay, respawn).
func look_toward(point: Vector3) -> void:
	var from := global_position
	var d := point - from
	if d.length() < 0.01:
		return
	yaw = atan2(-d.x, -d.z)
	pitch = clampf(atan2(d.y, Vector2(d.x, d.z).length()), -PITCH_LIMIT, PITCH_LIMIT)


## Facing in the wizard's convention (model faces +Z): ry such that forward = (sin ry, 0, cos ry).
func facing_ry() -> float:
	return yaw + PI


func forward_flat() -> Vector3:
	return Vector3(-sin(yaw), 0, -cos(yaw))


func right_flat() -> Vector3:
	return Vector3(cos(yaw), 0, -sin(yaw))


func set_element(kind: String) -> void:
	var c := Data.spell_color(kind)
	_orb_mat.albedo_color = _orb_tint(c)
	_orb_mat.emission = _orb_tint(c)
	_orb_light.light_color = c


## Staff thrust forward and the orb flares: the first-person version of Wizard.play_cast.
func cast_kick() -> void:
	_kick = 1.0


func _process(dt: float) -> void:
	var real_dt := dt / maxf(Engine.time_scale, 0.0001)
	var wiz := target as Wizard
	var fp := first_person and wiz != null and is_instance_valid(wiz) and wiz.alive
	if not fp:
		_fp_initialized = false
	_viewmodel.visible = fp
	if _staff_sparks and _staff_sparks.emitting != fp:
		_staff_sparks.emitting = fp
	if fp:
		_first_person(wiz, dt)
	elif target and is_instance_valid(target):
		_follow(dt)
	else:
		fov = FOLLOW_FOV
		if not menu_orbit_paused:
			_orbit += dt * (0.028 if menu_composition else 0.08)
		if menu_composition:
			# Display the real floating arena above the physical book; its own lighting,
			# sky, clouds and architecture remain rendered in real time.
			fov = 51.0
			global_position = Vector3(cos(_orbit + 0.38) * 81.0, 12.0, sin(_orbit + 0.38) * 81.0)
			look_at(Vector3(0, -22.0, 0), Vector3.UP)
		else:
			global_position = Vector3(cos(_orbit) * 46.0, 24.0, sin(_orbit) * 46.0)
			look_at(Vector3(0, 0, 0), Vector3.UP)
		_focus = Vector3.ZERO

	_t += real_dt * 30.0
	if trauma > 0.0:
		trauma = maxf(trauma - 1.4 * real_dt, 0.0)
		# First person sits inside the action: shake less so it stays readable.
		var shake := trauma * trauma * shake_strength * (0.35 if fp else 1.0) * (0.15 if reduced_camera_motion else 1.0)
		h_offset = 0.7 * shake * sin(_t * 1.7)
		v_offset = 0.5 * shake * sin(_t * 2.3)
	else:
		h_offset = 0.0
		v_offset = 0.0


func _first_person(wiz: Wizard, dt: float) -> void:
	if _familiar_sleeve and _viewmodel_team != wiz.team:
		_viewmodel_team = wiz.team
		var tc := Data.team_color(wiz.team)
		_familiar_sleeve.albedo_color = tc.lerp(Color("68645d"), 0.30).darkened(0.12)
		_familiar_cuff.albedo_color = tc.lerp(Color("c4b08d"), 0.60)
	var feet := wiz.global_position
	var want_y := feet.y + EYE_HEIGHT
	var grounded := wiz.is_on_floor()
	var planar := Vector3(wiz.velocity.x, 0, wiz.velocity.z)
	var speed := planar.length()
	var strafe := clampf(planar.dot(right_flat()) / 7.0, -1.0, 1.0)
	var dash := wiz.dash_timer > 0.0
	var walking := grounded and speed > 0.7 and not dash
	var comfort := 0.0 if reduced_camera_motion else 1.0
	# Reset immediately on respawn, including changes of arena or spectator mode.
	if not _fp_initialized or absf(_eye_y - want_y) > 2.0:
		_eye_y = want_y
		_walk_weight = 0.0
		_land_offset = 0.0
		_roll = 0.0
		_fall_speed = 0.0
		_step_distance = 0.0
		_bob = 0.0
		_was_grounded = grounded
		_fp_initialized = true
	# Use actual speed rather than input: ice, slow spells and knockbacks all feel different.
	var weight := clampf(speed / 7.0, 0.0, 1.0) if walking else 0.0
	_walk_weight = lerpf(_walk_weight, weight, 1.0 - exp(-12.0 * dt))
	var bob_amt := _walk_weight * comfort
	if walking:
		var travel := minf(speed, 9.0) * dt
		_bob = fposmod(_bob + travel * TAU / 4.6, TAU)
		_step_distance += travel
		if _step_distance >= 2.3:
			_step_distance = fmod(_step_distance, 2.3)
			footstep.emit()
	if not grounded:
		_fall_speed = maxf(_fall_speed, -wiz.velocity.y)
	elif not _was_grounded:
		var impact := clampf(_fall_speed / 12.0, 0.0, 1.0)
		_land_offset = -0.085 * impact
		if impact > 0.18:
			landed.emit(impact)
		_bob = 0.0
		_step_distance = 0.0
		_fall_speed = 0.0
	_was_grounded = grounded
	_land_offset = lerpf(_land_offset, 0.0, 1.0 - exp(-11.0 * dt))
	_eye_y = lerpf(_eye_y, want_y, 1.0 - exp(-25.0 * dt))
	_roll = lerpf(_roll, -strafe * 0.018 * comfort, 1.0 - exp(-9.0 * dt))
	fov = lerpf(fov, FP_FOV + (4.0 * comfort if dash else 0.0), 1.0 - exp(-10.0 * dt))
	var lateral := right_flat() * (sin(_bob) * 0.018 * bob_amt)
	var vertical := (0.019 - cos(_bob * 2.0) * 0.019) * bob_amt + _land_offset * comfort
	global_position = Vector3(feet.x, _eye_y + vertical, feet.z) + lateral
	# Never smooth or offset mouse yaw/pitch. The crosshair remains the actual aim direction.
	rotation = Vector3(pitch, yaw, _roll)
	_focus = feet

	_kick = maxf(0.0, _kick - dt * 4.0)
	_sway = _sway.limit_length(0.12).lerp(Vector2.ZERO, 1.0 - exp(-8.0 * dt))
	var thrust := sin(minf(_kick, 1.0) * PI * 0.5)
	# A little inertia in the hand, rather than a rigid wand attached to the lens.
	_viewmodel.position = Vector3(0.55 - _sway.x * 0.6 * comfort - strafe * 0.025 * comfort + sin(_bob) * 0.018 * bob_amt,
		-0.50 + _sway.y * 0.4 * comfort + sin(_bob * 2.0) * 0.022 * bob_amt + _land_offset * comfort * 0.8,
		-0.65 - thrust * 0.14)
	_staff.rotation = Vector3(-0.43 - thrust * 0.5, 0.1, 0.1 + sin(_bob) * 0.045 * bob_amt - _roll)
	_orb.scale = Vector3.ONE * (1.0 + thrust * 0.8)
	_orb_light.light_energy = 0.4 + thrust * 1.5
	_orb.rotation.y += dt * (0.55 + thrust * 1.7)
	_orb_mat.emission_energy_multiplier = 0.28 + thrust * 0.55
	if _tassel:
		_tassel.rotation.x = lerpf(_tassel.rotation.x, -thrust * 0.8 + sin(_bob * 1.2) * 0.23 * bob_amt, 1.0 - exp(-8.0 * dt))
		_tassel.rotation.z = lerpf(_tassel.rotation.z, (_sway.x * 2.0 + sin(_bob * 0.9) * 0.12 * _walk_weight) * comfort, 1.0 - exp(-6.0 * dt))


func _follow(dt: float) -> void:
	fov = lerpf(fov, FOLLOW_FOV, 1.0 - exp(-10.0 * dt))
	var look_ahead := (aim_point - target.global_position) * 0.12
	look_ahead.y = 0.0
	look_ahead = look_ahead.limit_length(3.0)
	var focus := target.global_position + look_ahead
	focus.y = maxf(focus.y, -6.0)
	_focus = _focus.lerp(focus, 1.0 - exp(-7.0 * dt))
	global_position = _focus + OFFSET
	look_at(_focus + Vector3.UP, Vector3.UP)


func _build_viewmodel() -> void:
	_viewmodel = Node3D.new()
	add_child(_viewmodel)
	_staff = Node3D.new()
	_viewmodel.add_child(_staff)
	_familiar_sleeve = CitadelArt.material("TeamCloth").duplicate() as StandardMaterial3D
	_familiar_cuff = CitadelArt.material("TeamTrim").duplicate() as StandardMaterial3D
	var art := CitadelArt.make_model("familiar_staff_fp", {"TeamCloth": _familiar_sleeve, "TeamTrim": _familiar_cuff})
	if not art:
		art = CitadelArt.make_model("staff")
	if art:
		_staff.add_child(art)
		_tassel = CitadelArt.make_model("staff_tassel")
		if _tassel:
			_staff.add_child(_tassel)
			_tassel.position = Vector3(0.043, 0.417, 0.022)
			for mesh in _tassel.find_children("*", "MeshInstance3D", true, false):
				(mesh as MeshInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		for mesh in art.find_children("*", "MeshInstance3D", true, false):
			(mesh as MeshInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	else:
		var skin := Vfx.lit_material(Color("507972"), 0.0, 0.71)
		var wood := Vfx.lit_material(Color(0.36, 0.22, 0.12), 0.0, 1.0)
		_vm_mesh(_ball(0.065), skin, Vector3(0, -0.02, 0.02), Vector3.ZERO)
		_vm_mesh(_cyl(0.018, 0.024, 1.0), wood, Vector3(0, 0.2, 0), Vector3.ZERO)
		_vm_mesh(_cyl(0.05, 0.012, 0.08), wood, Vector3(0, 0.6, 0), Vector3.ZERO)
	# Plain unshaded color kept under the glow threshold: an HDR orb this close to the lens
	# blooms into a blob that covers half the screen.
	_orb_mat = StandardMaterial3D.new()
	_orb_mat.shading_mode = BaseMaterial3D.SHADING_MODE_PER_PIXEL
	_orb_mat.roughness = 0.26
	_orb_mat.emission_enabled = true
	_orb_mat.emission = Color("a7ede3")
	_orb_mat.emission_energy_multiplier = 0.28
	_orb_mat.albedo_color = _orb_tint(Data.spell_color("fire"))
	var gem := _faceted_gem()
	_orb = _vm_mesh(gem, _orb_mat, Vector3(0, 0.67, 0), Vector3.ZERO)
	_orb_light = OmniLight3D.new()
	_orb_light.light_energy = 0.4
	_orb_light.omni_range = 2.0
	_orb_light.position = Vector3(0, 0.67, 0)
	_orb_light.shadow_enabled = false
	_staff.add_child(_orb_light)
	# Sparks sized by the quad itself: at 0.7 m from the lens, the default 1 m quad bloomed into
	# a white disc over half the screen.
	_staff_sparks = Vfx.particles({"amount": 10, "lifetime": 0.4, "radius": 0.05, "vmin": 0.05, "vmax": 0.2,
		"gravity": Vector3(0, 0.6, 0), "local": false, "smin": 0.6, "smax": 1.0,
		"colors": [Color(1, 1, 1, 0.8), Color(1, 1, 1, 0)]})
	(_staff_sparks.draw_pass_1 as QuadMesh).size = Vector2(0.025, 0.025)
	_staff_sparks.emitting = false
	_orb.add_child(_staff_sparks)
	_viewmodel.visible = false


func _orb_tint(c: Color) -> Color:
	var t := c.lightened(0.25)
	return Color(t.r * 0.85, t.g * 0.85, t.b * 0.85)


func _vm_mesh(mesh: Mesh, mat: Material, pos: Vector3, rot: Vector3) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = mat
	mi.position = pos
	mi.rotation = rot
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_staff.add_child(mi)
	return mi


func _cyl(top: float, bottom: float, h: float) -> CylinderMesh:
	var c := CylinderMesh.new()
	c.top_radius = top
	c.bottom_radius = bottom
	c.height = h
	c.radial_segments = 8
	c.rings = 1
	return c


func _ball(r: float) -> SphereMesh:
	var s := SphereMesh.new()
	s.radius = r
	s.height = r * 2.0
	s.radial_segments = 10
	s.rings = 5
	return s


## Flat-shaded, hexagonal crystal; its color remains driven by the equipped spell.
func _faceted_gem() -> ArrayMesh:
	var st := SurfaceTool.new()
	st.begin(Mesh.PRIMITIVE_TRIANGLES)
	st.set_smooth_group(-1)
	for i in 6:
		var a := TAU * i / 6.0
		var b := TAU * (i + 1) / 6.0
		var l := Vector3(cos(a)*0.052, -0.040, sin(a)*0.052)
		var r := Vector3(cos(b)*0.052, -0.040, sin(b)*0.052)
		var u := Vector3(cos(a)*0.045, 0.033, sin(a)*0.045)
		var v := Vector3(cos(b)*0.045, 0.033, sin(b)*0.045)
		for point in [Vector3.DOWN*0.085, r, l, l, r, v, l, v, u, u, v, Vector3.UP*0.092]:
			st.add_vertex(point)
	st.generate_normals()
	return st.commit()
