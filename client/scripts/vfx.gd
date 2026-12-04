class_name Vfx
extends RefCounted
## Procedural spell visuals: projectiles, impacts, zones, debris, floating numbers.
## Built from primitive meshes, GPU particles, decals and four shaders: no texture or model files.
## Each look belongs to an element; the three spells of an element share it, sized by "vfxScale".
## A scene from a VFX pack replaces the procedural look of one spell when it exists at
## res://assets/vfx/<spell id>/projectile.tscn, impact.tscn or zone.tscn (see pack_scene).
## Motion personality: energetic (fast ease-out, overshoot pops, ease-in exits).

const ENERGY := preload("res://shaders/energy.gdshader")
const RING := preload("res://shaders/ring.gdshader")
const LENS := preload("res://shaders/lens.gdshader")
const FLOOR_LAYER := 2          # visual layer the arena floor is on; decals only paint it

static var _soft_tex: GradientTexture2D
static var _splat_tex: ImageTexture
static var _splat_glow_tex: ImageTexture
static var _add_mat: StandardMaterial3D
static var _mix_mat: StandardMaterial3D
static var _water_mat: StandardMaterial3D
static var _ice_mat: StandardMaterial3D
static var _unit_cyl: CylinderMesh
static var _fracture_mesh: Mesh
const DEBRIS_LIMIT := 96


# ================================================================== helpers: nodes that animate

## Rotates itself every frame (rad/s, local axes). Lets parts of an effect spin independently.
class Spinner extends Node3D:
	var spin := Vector3.ZERO

	func _process(dt: float) -> void:
		rotate_object_local(Vector3.RIGHT, spin.x * dt)
		rotate_object_local(Vector3.UP, spin.y * dt)
		rotate_object_local(Vector3.BACK, spin.z * dt)


## Jagged electric arcs, re-rolled every `interval` seconds. `flat` keeps them on the ground.
class Crackle extends Node3D:
	var color := Color("ffd83a")
	var radius := 0.9
	var arcs := 3
	var segs := 5
	var thickness := 0.035
	var interval := 0.06
	var flat := false
	var life := -1.0
	var _mat: ShaderMaterial
	var _nodes: Array = []
	var _t := 0.0

	func _ready() -> void:
		_mat = Vfx.energy_material(color, 5.0, 1.0, 1.0)
		for i in arcs * segs:
			var mi := MeshInstance3D.new()
			mi.mesh = Vfx.unit_cylinder()
			mi.material_override = _mat
			mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			add_child(mi)
			_nodes.append(mi)
		_rebuild()

	func _process(dt: float) -> void:
		if life > 0.0:
			life -= dt
			if life <= 0.0:
				queue_free()
				return
		_t += dt
		if _t >= interval:
			_t = 0.0
			_rebuild()

	func _rand() -> Vector3:
		var v := Vector3(randf_range(-1, 1), randf_range(-1, 1), randf_range(-1, 1)).normalized()
		if flat:
			v.y = 0.0
		return v

	func _rebuild() -> void:
		for a in arcs:
			var start: Vector3
			var end: Vector3
			if flat:
				start = Vector3(0, 0.06, 0)
				end = _rand().normalized() * radius * randf_range(0.6, 1.0) + Vector3(0, 0.06, 0)
			else:
				start = _rand() * radius * 0.15
				end = _rand() * radius
			var prev := start
			for i in segs:
				var next := start.lerp(end, float(i + 1) / segs)
				if i < segs - 1:
					next += _rand() * radius * 0.22
				Vfx.place_segment(_nodes[a * segs + i], prev, next, thickness)
				prev = next


## Vertical tornado funnel: stacked rings that widen upward, each wobbling at its own rate.
## Storm cloud strikes: a bolt from the sky at a random point of the zone every `interval`.
class StormStrikes extends Node3D:
	var color := Color.YELLOW
	var radius := 3.0
	var interval := 0.28
	var _t := 0.0

	func _process(dt: float) -> void:
		_t -= dt
		if _t > 0.0 or get_parent() == null or get_parent().get_parent() == null:
			return
		_t = interval * randf_range(0.6, 1.4)
		var a := randf() * TAU
		var d := sqrt(randf()) * radius
		var to := global_position + Vector3(cos(a) * d, 0.0, sin(a) * d)
		var world := get_parent().get_parent()
		Vfx.strike(world, to, color, 0.06)
		Vfx.pop_orb(world, to + Vector3.UP * 0.2, color, 1.0, 0.18)


class Tornado extends Node3D:
	var color := Color("c8ffd9")
	var height := 4.4
	var ground := -1.3                 # local y of the floor (projectiles fly 1.3 m up)
	var _rings: Array = []
	var _cone: MeshInstance3D
	var _t := 0.0

	func _ready() -> void:
		var cone_mesh := CylinderMesh.new()
		cone_mesh.top_radius = 1.8
		cone_mesh.bottom_radius = 0.22
		cone_mesh.height = height
		cone_mesh.radial_segments = 14
		cone_mesh.rings = 4
		cone_mesh.cap_top = false
		cone_mesh.cap_bottom = false
		_cone = MeshInstance3D.new()
		_cone.mesh = cone_mesh
		var cm := Vfx.energy_material(color, 0.55, 0.0, 0.6)
		cm.set_shader_parameter("noise_scale", 2.2)
		cm.set_shader_parameter("noise_speed", 5.0)
		_cone.material_override = cm
		_cone.position.y = ground + height * 0.5
		_cone.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		add_child(_cone)
		for i in 8:
			var t := float(i) / 7.0
			var ring := MeshInstance3D.new()
			var torus := TorusMesh.new()
			var r := lerpf(0.25, 1.75, t * t * 0.6 + t * 0.4)
			torus.inner_radius = r
			torus.outer_radius = r + 0.07 + t * 0.06
			torus.rings = 20
			torus.ring_segments = 5
			ring.mesh = torus
			ring.material_override = Vfx.energy_material(color.lerp(Color.WHITE, 0.3), 1.3 - t * 0.5, 0.0, 0.8)
			ring.position.y = ground + 0.15 + t * (height - 0.3)
			ring.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			add_child(ring)
			_rings.append(ring)
		var swirl := Vfx.particles({"amount": 60, "lifetime": 0.9, "radius": 0.6, "dir": Vector3.UP, "spread": 25.0,
			"vmin": 2.0, "vmax": 4.5, "tangential": 22.0, "radial": 3.0, "local": true, "smin": 0.12, "smax": 0.3,
			"additive": false, "colors": [Color(0.8, 0.95, 0.85, 0), Color(0.75, 0.92, 0.82, 0.28), Color(0.7, 0.9, 0.8, 0)]})
		swirl.position.y = ground + 0.2
		add_child(swirl)
		var leaf := BoxMesh.new()
		leaf.size = Vector3(0.12, 0.02, 0.08)
		leaf.material = Vfx.lit_material(Color("6fae5a"), 0.0, 0.9)
		var leaves := Vfx.particles({"amount": 18, "lifetime": 1.0, "radius": 0.8, "dir": Vector3.UP, "spread": 30.0,
			"vmin": 2.0, "vmax": 4.0, "tangential": 18.0, "radial": 2.0, "local": true, "smin": 0.8, "smax": 1.4,
			"mesh": leaf, "colors": [Color.WHITE, Color.WHITE]})
		leaves.position.y = ground + 0.4
		add_child(leaves)
		var dust := Vfx.particles({"amount": 26, "lifetime": 0.7, "radius": 0.5, "dir": Vector3.UP, "spread": 80.0,
			"vmin": 1.0, "vmax": 3.0, "tangential": 10.0, "smin": 0.4, "smax": 0.9, "additive": false, "damping": 2.0,
			"colors": [Color(0.55, 0.5, 0.45, 0), Color(0.55, 0.5, 0.42, 0.45), Color(0.5, 0.48, 0.45, 0)]})
		dust.position.y = ground + 0.1
		add_child(dust)

	func _process(dt: float) -> void:
		_t += dt
		_cone.rotation.y += dt * 11.0
		for i in _rings.size():
			var ring: MeshInstance3D = _rings[i]
			var k := float(i) / _rings.size()
			ring.rotation.y += dt * (9.0 + i * 1.5)
			ring.position.x = sin(_t * 5.0 + i * 0.7) * 0.3 * k
			ring.position.z = cos(_t * 4.3 + i * 0.9) * 0.3 * k


# ================================================================== materials and textures

static func soft_texture() -> GradientTexture2D:
	if _soft_tex == null:
		var g := Gradient.new()
		g.set_color(0, Color(1, 1, 1, 1))
		g.set_color(1, Color(1, 1, 1, 0))
		g.add_point(0.35, Color(1, 1, 1, 0.75))
		_soft_tex = GradientTexture2D.new()
		_soft_tex.gradient = g
		_soft_tex.fill = GradientTexture2D.FILL_RADIAL
		_soft_tex.fill_from = Vector2(0.5, 0.5)
		_soft_tex.fill_to = Vector2(1.0, 0.5)
		_soft_tex.width = 64
		_soft_tex.height = 64
	return _soft_tex


## Irregular round splat (noise-eroded disc) for scorch marks, puddles and frost.
static func splat_texture() -> ImageTexture:
	if _splat_tex == null:
		var size := 128
		var img := Image.create(size, size, false, Image.FORMAT_RGBA8)
		var noise := FastNoiseLite.new()
		noise.seed = 7
		noise.frequency = 0.05
		var half := (size - 1) * 0.5
		for y in size:
			for x in size:
				var r := Vector2(x - half, y - half).length() / half
				var n := noise.get_noise_2d(x, y) * 0.5 + 0.5
				var a := clampf((1.0 - r) * 1.8 - (1.0 - n) * 0.7, 0.0, 1.0)
				img.set_pixel(x, y, Color(1, 1, 1, a))
		_splat_tex = ImageTexture.create_from_image(img)
	return _splat_tex


## Same splat, premultiplied (rgb = alpha): decal emission ignores alpha, so it must fade to black.
static func splat_glow_texture() -> ImageTexture:
	if _splat_glow_tex == null:
		var img := splat_texture().get_image()
		for y in img.get_height():
			for x in img.get_width():
				var a := img.get_pixel(x, y).a
				img.set_pixel(x, y, Color(a, a, a, 1.0))
		_splat_glow_tex = ImageTexture.create_from_image(img)
	return _splat_glow_tex


static func unit_cylinder() -> CylinderMesh:
	if _unit_cyl == null:
		_unit_cyl = CylinderMesh.new()
		_unit_cyl.top_radius = 1.0
		_unit_cyl.bottom_radius = 1.0
		_unit_cyl.height = 1.0
		_unit_cyl.radial_segments = 5
		_unit_cyl.rings = 1
	return _unit_cyl


## Stretches a unit-cylinder node between two local points.
static func place_segment(mi: MeshInstance3D, from: Vector3, to: Vector3, thickness: float) -> void:
	var d := to - from
	var l := d.length()
	if l < 0.001:
		mi.visible = false
		return
	mi.visible = true
	var up := d / l
	var b := Basis(Quaternion(Vector3.UP, up)) if up.dot(Vector3.UP) > -0.999 else Basis(Vector3.RIGHT, PI)
	mi.transform = Transform3D(b * Basis.from_scale(Vector3(thickness, l, thickness)), (from + to) * 0.5)


## Billboarded particle material. additive=true for glow (fire, sparks), false for smoke, dust, water.
static func particle_material(additive: bool) -> StandardMaterial3D:
	if additive and _add_mat:
		return _add_mat
	if not additive and _mix_mat:
		return _mix_mat
	var m := StandardMaterial3D.new()
	m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	m.blend_mode = BaseMaterial3D.BLEND_MODE_ADD if additive else BaseMaterial3D.BLEND_MODE_MIX
	m.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
	m.vertex_color_use_as_albedo = true
	m.albedo_texture = soft_texture()
	if additive:
		m.albedo_color = Color(0.78, 0.78, 0.78, 0.57)
	m.disable_receive_shadows = true
	m.disable_fog = additive          # fog on an additive quad paints its whole rectangle
	# Particles at the lens (first person, hit point-blank) would cover the screen: fade them out.
	m.distance_fade_mode = BaseMaterial3D.DISTANCE_FADE_PIXEL_ALPHA
	m.distance_fade_min_distance = 0.4
	m.distance_fade_max_distance = 2.2
	if additive:
		_add_mat = m
	else:
		_mix_mat = m
	return m


static func energy_material(color: Color, intensity := 2.5, core := 0.6, fresnel := 1.6) -> ShaderMaterial:
	var m := ShaderMaterial.new()
	m.shader = ENERGY
	m.set_shader_parameter("color", color)
	m.set_shader_parameter("intensity", intensity)
	m.set_shader_parameter("core", core)
	m.set_shader_parameter("fresnel_power", fresnel)
	return m


static func ring_material(color: Color, intensity := 2.0, thickness := 0.08, fill := 0.0, swirl := 0.0) -> ShaderMaterial:
	var m := ShaderMaterial.new()
	m.shader = RING
	m.set_shader_parameter("color", color)
	m.set_shader_parameter("intensity", intensity)
	m.set_shader_parameter("thickness", thickness)
	m.set_shader_parameter("fill", fill)
	m.set_shader_parameter("swirl", swirl)
	m.set_shader_parameter("progress", 1.0)
	return m


static func lit_material(color: Color, emission := 0.0, roughness := 0.8) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.albedo_color = color
	m.roughness = roughness
	if emission > 0.0:
		m.emission_enabled = true
		m.emission = color
		m.emission_energy_multiplier = emission
	return m


## Glossy translucent blue: reads as liquid, not as glow.
static func water_material() -> StandardMaterial3D:
	if _water_mat == null:
		_water_mat = StandardMaterial3D.new()
		_water_mat.albedo_color = Color(0.12, 0.45, 0.95, 0.72)
		_water_mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		_water_mat.roughness = 0.03
		_water_mat.metallic_specular = 1.0
		_water_mat.rim_enabled = true
		_water_mat.rim = 0.8
		_water_mat.rim_tint = 0.2
		_water_mat.emission_enabled = true
		_water_mat.emission = Color(0.1, 0.35, 0.8)
		_water_mat.emission_energy_multiplier = 0.35
	return _water_mat


## Clear, faceted ice with a cold glow.
static func ice_material() -> StandardMaterial3D:
	if _ice_mat == null:
		_ice_mat = StandardMaterial3D.new()
		_ice_mat.albedo_color = Color(0.72, 0.95, 1.0, 0.8)
		_ice_mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		_ice_mat.roughness = 0.06
		_ice_mat.metallic_specular = 1.0
		_ice_mat.rim_enabled = true
		_ice_mat.rim = 1.0
		_ice_mat.rim_tint = 0.0
		_ice_mat.emission_enabled = true
		_ice_mat.emission = Color(0.35, 0.85, 1.0)
		_ice_mat.emission_energy_multiplier = 0.7
	return _ice_mat


static func gradient(colors: Array, offsets: Array = []) -> GradientTexture1D:
	var g := Gradient.new()
	g.colors = PackedColorArray(colors)
	if offsets.is_empty():
		var o := PackedFloat32Array()
		for i in colors.size():
			o.append(float(i) / max(1, colors.size() - 1))
		g.offsets = o
	else:
		g.offsets = PackedFloat32Array(offsets)
	var t := GradientTexture1D.new()
	t.gradient = g
	return t


static func shrink_curve() -> CurveTexture:
	var c := Curve.new()
	c.add_point(Vector2(0, 0.4))
	c.add_point(Vector2(0.2, 1.0))
	c.add_point(Vector2(1, 0.0))
	var t := CurveTexture.new()
	t.curve = c
	return t


static func grow_curve() -> CurveTexture:
	var c := Curve.new()
	c.add_point(Vector2(0, 0.3))
	c.add_point(Vector2(1, 1.0))
	var t := CurveTexture.new()
	t.curve = c
	return t


# ================================================================== particles

## Particle emitter. `o` keys: amount, lifetime, one_shot, explosive, local, radius, dir,
## spread, vmin, vmax, gravity, damping, smin, smax, colors, additive, radial, tangential, mesh, grow.
static var economy := false


static func particles(o: Dictionary) -> GPUParticles3D:
	var p := GPUParticles3D.new()
	var amount := int(o.get("amount", 16))
	if economy:
		amount = maxi(4, amount >> 1)
	p.amount = amount
	p.lifetime = o.get("lifetime", 0.6)
	p.one_shot = o.get("one_shot", false)
	p.explosiveness = o.get("explosive", 0.0)
	p.local_coords = o.get("local", false)
	p.randomness = 0.4
	p.visibility_aabb = AABB(Vector3(-10, -10, -10), Vector3(20, 20, 20))
	var pm := ParticleProcessMaterial.new()
	pm.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_SPHERE
	pm.emission_sphere_radius = o.get("radius", 0.2)
	pm.direction = o.get("dir", Vector3.UP)
	pm.spread = o.get("spread", 180.0)
	pm.initial_velocity_min = o.get("vmin", 0.5)
	pm.initial_velocity_max = o.get("vmax", 2.0)
	pm.gravity = o.get("gravity", Vector3.ZERO)
	pm.damping_min = o.get("damping", 0.0)
	pm.damping_max = o.get("damping", 0.0)
	pm.scale_min = o.get("smin", 0.2)
	pm.scale_max = o.get("smax", 0.5)
	pm.scale_curve = grow_curve() if o.get("grow", false) else shrink_curve()
	pm.radial_accel_min = o.get("radial", 0.0)
	pm.radial_accel_max = o.get("radial", 0.0)
	pm.tangential_accel_min = o.get("tangential", 0.0)
	pm.tangential_accel_max = o.get("tangential", 0.0)
	pm.color_ramp = gradient(o.get("colors", [Color.WHITE, Color(1, 1, 1, 0)]))
	if o.has("mesh"):
		pm.angular_velocity_min = -360.0
		pm.angular_velocity_max = 360.0
		pm.particle_flag_rotate_y = true
		p.draw_pass_1 = o.mesh
	else:
		var quad := QuadMesh.new()
		quad.material = particle_material(o.get("additive", true))
		p.draw_pass_1 = quad
	p.process_material = pm
	p.emitting = true
	return p


static func burst(parent: Node, pos: Vector3, o: Dictionary) -> GPUParticles3D:
	o["one_shot"] = true
	o["explosive"] = o.get("explosive", 0.95)
	var p := particles(o)
	parent.add_child(p)
	p.global_position = pos
	p.restart()
	auto_free(p, p.lifetime + 0.5)
	return p


static func auto_free(node: Node, seconds: float) -> void:
	node.get_tree().create_timer(seconds, false).timeout.connect(node.queue_free)


static func later(node: Node, seconds: float, fn: Callable) -> void:
	node.get_tree().create_timer(seconds, false).timeout.connect(fn)


static func flash_light(parent: Node, pos: Vector3, color: Color, energy := 6.0, radius := 7.0, time := 0.25) -> void:
	var l := OmniLight3D.new()
	l.light_color = color
	l.light_energy = energy
	l.omni_range = radius
	parent.add_child(l)
	l.global_position = pos
	var tw := l.create_tween()
	tw.tween_property(l, "light_energy", 0.0, time).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
	tw.tween_callback(l.queue_free)


## Expanding ground ring. Shockwaves read as "area hit".
static func shockwave(parent: Node, pos: Vector3, color: Color, radius: float, time := 0.45, thickness := 0.1, delay := 0.0) -> void:
	var mi := MeshInstance3D.new()
	var plane := PlaneMesh.new()
	plane.size = Vector2(radius * 2.0, radius * 2.0)
	mi.mesh = plane
	var mat := ring_material(color, 3.0, thickness)
	mat.set_shader_parameter("progress", 0.05)
	mat.set_shader_parameter("fade", 0.0 if delay > 0.0 else 1.0)
	mi.material_override = mat
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	parent.add_child(mi)
	mi.global_position = pos + Vector3(0, 0.06, 0)
	var tw := mi.create_tween()
	if delay > 0.0:
		tw.tween_interval(delay)
	tw.tween_callback(func(): mat.set_shader_parameter("fade", 1.0))
	tw.set_parallel(true)
	tw.tween_method(func(v): mat.set_shader_parameter("progress", v), 0.05, 1.0, time) \
		.set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
	tw.tween_method(func(v): mat.set_shader_parameter("fade", v), 1.0, 0.0, time) \
		.set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	tw.chain().tween_callback(mi.queue_free)


## A ball of light that pops in and collapses: cast flashes, impact cores.
static func pop_orb(parent: Node, pos: Vector3, color: Color, size: float, time := 0.3, implode := false) -> void:
	var mat := energy_material(color, 2.15, 0.50)
	# A blast a few metres from a first-person camera reads as a white wall: fade it out up close.
	mat.set_shader_parameter("near_fade", maxf(2.0, size * 2.0))
	var mi := _sphere(0.5, mat)
	parent.add_child(mi)
	mi.global_position = pos
	var tw := mi.create_tween()
	if implode:
		mi.scale = Vector3.ONE * size
		tw.tween_property(mi, "scale", Vector3.ONE * 0.02, time).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_IN)
	else:
		mi.scale = Vector3.ONE * size * 0.3
		tw.tween_property(mi, "scale", Vector3.ONE * size, time * 0.35).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
		tw.tween_property(mi, "scale", Vector3.ONE * 0.01, time * 0.65).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	tw.tween_callback(mi.queue_free)


## Mark on the floor (only the floor: decals use its visual layer). Fades out after `life`.
static func ground_decal(parent: Node, pos: Vector3, color: Color, radius: float, life := 4.0, glow := 0.0) -> void:
	if pos.y > 3.0:
		return
	var d := Decal.new()
	d.size = Vector3(radius * 2.0, 1.4, radius * 2.0)
	d.texture_albedo = splat_texture()
	d.modulate = color
	d.albedo_mix = 1.0
	d.cull_mask = FLOOR_LAYER
	if glow > 0.0:
		d.texture_emission = splat_glow_texture()
		d.emission_energy = minf(glow, 1.25)
	parent.add_child(d)
	d.global_position = Vector3(pos.x, 0.0, pos.z)
	d.rotation.y = randf() * TAU
	var tw := d.create_tween()
	tw.tween_interval(life * 0.6)
	tw.tween_property(d, "modulate:a", 0.0, life * 0.4).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	tw.parallel().tween_property(d, "emission_energy", 0.0, life * 0.4)
	tw.tween_callback(d.queue_free)


static func _sphere(radius: float, mat: Material, segments := 16) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	var s := SphereMesh.new()
	s.radius = radius
	s.height = radius * 2.0
	s.radial_segments = segments
	s.rings = maxi(4, segments / 2)
	mi.mesh = s
	mi.material_override = mat
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	return mi


static func _light(color: Color, energy: float, radius: float) -> OmniLight3D:
	var l := OmniLight3D.new()
	l.light_color = color
	l.light_energy = energy
	l.omni_range = radius
	return l


static func _droplet_mesh(radius: float) -> SphereMesh:
	var s := SphereMesh.new()
	s.radius = radius
	s.height = radius * 2.0
	s.radial_segments = 8
	s.rings = 4
	s.material = water_material()
	return s


static func _shard_mesh(length: float, width: float, mat: Material) -> CylinderMesh:
	var c := CylinderMesh.new()
	c.top_radius = 0.0
	c.bottom_radius = width
	c.height = length
	c.radial_segments = 5
	c.rings = 1
	c.material = mat
	return c


# ================================================================== projectiles

## A VFX pack scene for one spell part ("projectile", "impact", "zone"), or null.
static func pack_scene(id: String, part: String) -> Node3D:
	var path := "res://assets/vfx/%s/%s.tscn" % [id, part]
	if not ResourceLoader.exists(path):
		return null
	return (load(path) as PackedScene).instantiate() as Node3D


## Visual for a projectile of spell `id`. The root faces +Z along its velocity unless it has the
## "upright" meta (tornado), which keeps it vertical.
static func make_projectile(id: String) -> Node3D:
	var root := SpellSignatures.projectile(id, Data.spell_color(id))
	if root == null:
		root = pack_scene(id, "projectile")
	if root == null:
		root = PackFx.projectile(id)
	if root == null:
		root = _element_projectile(Data.element_of(id), Data.spell_color(id))
	ArcaneVfx.decorate_projectile(root, Data.element_of(id), Data.spell_color(id))
	var k: float = Data.spell(id).get("vfxScale", 1.0)
	if not is_equal_approx(k, 1.0):
		root.scale = Vector3.ONE * k
	return root


static func _element_projectile(kind: String, c: Color) -> Node3D:
	var root := Node3D.new()
	match kind:
		"fire":
			root.add_child(_sphere(0.38, energy_material(c, 3.0, 0.8)))
			root.add_child(_light(c, 3.0, 5.0))
			root.add_child(particles({"amount": 28, "lifetime": 0.4, "radius": 0.2, "vmin": 0.2, "vmax": 1.0,
				"gravity": Vector3(0, 3, 0), "smin": 0.2, "smax": 0.42,
				"colors": [Color(1, 0.85, 0.45, 0.55), Color(1, 0.42, 0.08, 0.45), Color(0.7, 0.08, 0.04, 0.25), Color(0.2, 0.05, 0.05, 0)]}))
			root.add_child(particles({"amount": 16, "lifetime": 1.0, "radius": 0.2, "vmin": 0.3, "vmax": 0.8,
				"gravity": Vector3(0, 1.5, 0), "smin": 0.4, "smax": 0.9, "additive": false, "grow": true,
				"colors": [Color(0.2, 0.18, 0.18, 0.0), Color(0.16, 0.14, 0.14, 0.4), Color(0.1, 0.1, 0.1, 0)]}))
		"water":
			var orb := Spinner.new()
			orb.spin = Vector3(0, 0, 6)
			var body := _sphere(0.55, water_material(), 20)
			body.scale = Vector3(1, 0.85, 1.4)
			orb.add_child(body)
			var inner := _sphere(0.3, energy_material(c, 0.9, 0.2, 2.0))
			orb.add_child(inner)
			root.add_child(orb)
			root.add_child(_light(c, 1.5, 4.0))
			# Trailing droplets (lit spheres) and blue spray: liquid, not glow.
			root.add_child(particles({"amount": 26, "lifetime": 0.55, "radius": 0.45, "vmin": 0.5, "vmax": 2.0,
				"gravity": Vector3(0, -14, 0), "smin": 0.6, "smax": 1.2, "mesh": _droplet_mesh(0.07),
				"colors": [Color.WHITE, Color.WHITE]}))
			root.add_child(particles({"amount": 24, "lifetime": 0.5, "radius": 0.4, "vmin": 0.3, "vmax": 1.2,
				"gravity": Vector3(0, -6, 0), "smin": 0.2, "smax": 0.4, "additive": false,
				"colors": [Color(0.3, 0.6, 1, 0.0), Color(0.25, 0.55, 1, 0.55), Color(0.15, 0.4, 0.9, 0)]}))
		"thunder":
			var bolt := _sphere(0.22, energy_material(c, 5.0, 1.0))
			bolt.scale = Vector3(0.8, 0.8, 4.0)
			bolt.material_override.set_shader_parameter("flicker", 0.6)
			root.add_child(bolt)
			var arcs := Crackle.new()
			arcs.color = c
			arcs.radius = 0.9
			arcs.arcs = 4
			root.add_child(arcs)
			root.add_child(_light(c, 5.0, 7.0))
			root.add_child(particles({"amount": 40, "lifetime": 0.22, "radius": 0.3, "vmin": 4, "vmax": 9,
				"smin": 0.08, "smax": 0.18, "damping": 20.0,
				"colors": [Color(1, 1, 0.85, 1), Color(1, 0.85, 0.2, 0.9), Color(1, 0.6, 0.1, 0)]}))
		"rock":
			var spin := Spinner.new()
			spin.spin = Vector3(7, 3, 0)
			var rock_mat := lit_material(c.darkened(0.12), 0.0, 0.92)
			var rock := CitadelArt.make_model("boulder", {"Slate": rock_mat, "Moss": rock_mat})
			if rock:
				CitadelArt.fit_to_footprint(rock, Vector3(1.4,1.25,1.4))
				rock.position.y -= 0.58
				spin.add_child(rock)
			else:
				var fallback := _sphere(0.65, rock_mat, 10)
				spin.add_child(fallback)
			root.add_child(spin)
			root.add_child(particles({"amount": 22, "lifetime": 0.7, "radius": 0.5, "vmin": 0.2, "vmax": 0.8,
				"gravity": Vector3(0, -2, 0), "smin": 0.4, "smax": 0.9, "additive": false,
				"colors": [Color(0.55, 0.45, 0.32, 0.5), Color(0.45, 0.38, 0.3, 0.25), Color(0.4, 0.35, 0.3, 0)]}))
		"ice":
			# A stalactite flying tip-first: long faceted spike plus a crown of smaller shards.
			var spike := Spinner.new()
			spike.spin = Vector3(0, 0, 4)
			spike.scale = Vector3.ONE * 1.4
			var main := MeshInstance3D.new()
			main.mesh = _shard_mesh(1.9, 0.3, ice_material())
			main.rotation_degrees.x = 90.0
			main.position.z = 0.25
			spike.add_child(main)
			var core := MeshInstance3D.new()
			core.mesh = _shard_mesh(1.6, 0.12, energy_material(c, 1.6, 0.8, 1.0))
			core.rotation_degrees.x = 90.0
			core.position.z = 0.2
			spike.add_child(core)
			for i in 4:
				var a := TAU * i / 4.0
				var side := MeshInstance3D.new()
				side.mesh = _shard_mesh(0.8, 0.13, ice_material())
				side.rotation_degrees.x = 90.0
				side.position = Vector3(cos(a) * 0.22, sin(a) * 0.22, -0.45)
				side.rotation.y = -cos(a) * 0.25
				side.rotation.z = sin(a) * 0.25
				spike.add_child(side)
			root.add_child(spike)
			root.add_child(_light(c, 1.6, 4.0))
			root.add_child(particles({"amount": 16, "lifetime": 0.6, "radius": 0.3, "vmin": 0.1, "vmax": 0.6,
				"gravity": Vector3(0, -1.5, 0), "smin": 0.05, "smax": 0.12,
				"colors": [Color(0.7, 0.95, 1, 0.9), Color(0.4, 0.85, 1, 0.6), Color(0.3, 0.7, 1, 0)]}))
			root.add_child(particles({"amount": 10, "lifetime": 0.7, "radius": 0.25, "vmin": 0.1, "vmax": 0.4,
				"smin": 0.3, "smax": 0.6, "additive": false, "grow": true,
				"colors": [Color(0.7, 0.9, 1, 0), Color(0.65, 0.88, 1, 0.18), Color(0.6, 0.85, 1, 0)]}))
		"gravity":
			var dark := StandardMaterial3D.new()
			dark.albedo_color = Color(0.01, 0.0, 0.03)
			dark.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			root.add_child(_sphere(0.32, dark))
			var lens_mat := ShaderMaterial.new()
			lens_mat.shader = LENS
			lens_mat.set_shader_parameter("tint", c)
			lens_mat.set_shader_parameter("strength", 0.05)
			root.add_child(_sphere(0.95, lens_mat, 24))
			var disk := Spinner.new()
			disk.spin = Vector3(0, 9, 0)
			disk.rotation_degrees = Vector3(25, 0, 10)
			var torus := TorusMesh.new()
			torus.inner_radius = 0.5
			torus.outer_radius = 0.85
			torus.rings = 28
			torus.ring_segments = 6
			var disk_mesh := MeshInstance3D.new()
			disk_mesh.mesh = torus
			disk_mesh.scale = Vector3(1, 0.12, 1)
			disk_mesh.material_override = energy_material(c.lerp(Color.WHITE, 0.25), 2.4, 0.3, 0.8)
			disk.add_child(disk_mesh)
			root.add_child(disk)
			var orbit := Spinner.new()
			orbit.spin = Vector3(0, -5, 0)
			var pebble := lit_material(Color("4a4258"), 0.0, 1.0)
			for i in 3:
				var a := TAU * i / 3.0
				var chunk := MeshInstance3D.new()
				var bm := BoxMesh.new()
				bm.size = Vector3(0.14, 0.11, 0.12)
				chunk.mesh = bm
				chunk.material_override = pebble
				chunk.position = Vector3(cos(a) * 1.05, sin(a * 2.0) * 0.2, sin(a) * 1.05)
				orbit.add_child(chunk)
			root.add_child(orbit)
			root.add_child(_light(c, 2.5, 5.0))
			root.add_child(particles({"amount": 44, "lifetime": 0.6, "radius": 1.5, "vmin": 0, "vmax": 0.2,
				"radial": -10.0, "tangential": 5.0, "local": true, "smin": 0.1, "smax": 0.25,
				"colors": [Color(0.6, 0.3, 1, 0), Color(0.75, 0.45, 1, 0.9), Color(0.2, 0, 0.4, 0)]}))
		"wind":
			var tornado := Tornado.new()
			tornado.color = c
			root.add_child(tornado)
			root.set_meta("upright", true)
		"light":
			# A lance: bright spindle along the flight axis with a short sparkle trail.
			var lance := MeshInstance3D.new()
			var cap := CapsuleMesh.new()
			cap.radius = 0.12
			cap.height = 1.8
			lance.mesh = cap
			lance.rotation.x = PI * 0.5
			lance.material_override = energy_material(c, 3.2, 0.9, 1.2)
			lance.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			root.add_child(lance)
			root.add_child(_light(c, 2.5, 5.0))
			root.add_child(particles({"amount": 30, "lifetime": 0.35, "radius": 0.15, "vmin": 0.1, "vmax": 0.5,
				"smin": 0.08, "smax": 0.18, "colors": [Color(1, 1, 1, 1), Color(1, 0.92, 0.6, 0.7), Color(1, 0.85, 0.5, 0)]}))
		_:
			root.add_child(_sphere(0.4, energy_material(c)))
	return root


# ================================================================== impacts

## Impact effect of spell (or "crystal") `id` at `pos`. Returns the camera trauma it is worth at its center.
static func spawn_impact(parent: Node, id: String, pos: Vector3, dir := Vector3.ZERO) -> float:
	var spell_radius := maxf(1.15, float(Data.spell(id).get("aoe", 0.0)) * 0.63)
	ArcaneVfx.impact_seal(parent, pos, Data.element_of(id), Color("55c9c2") if id == "crystal" else Data.spell_color(id), spell_radius)
	var unique := SpellSignatures.impact(parent, id, pos, dir)
	if unique >= 0.0:
		return unique
	var pack := pack_scene(id, "impact")
	if pack:
		parent.add_child(pack)
		pack.global_position = pos
		auto_free(pack, float(pack.get_meta("life", 3.0)))
		return 0.3
	if PackFx.impact(parent, id, pos, dir):
		return 0.35
	var trauma := _element_impact(parent, Data.element_of(id), Data.spell_color(id), pos)
	# Big-area variants (meteor, dense sphere) get a ring the size of their blast.
	var aoe: float = Data.spell(id).get("aoe", 0.0)
	if aoe >= 3.0 and Data.spell(id).get("type", "") != "nova":
		var g := Vector3(pos.x, maxf(pos.y - 1.3, 0.0), pos.z) if pos.y < 3.0 else pos
		shockwave(parent, g + Vector3.UP * 0.1, Data.spell_color(id), aoe * 1.1, 0.4, 0.12)
		ground_decal(parent, g, Data.spell_color(id).darkened(0.4), aoe * 0.6, 4.0, 0.4)
		trauma += 0.15 * aoe / 3.0
	return trauma


static func _element_impact(parent: Node, kind: String, c: Color, pos: Vector3) -> float:
	var ground := Vector3(pos.x, maxf(pos.y - 1.3, 0.0), pos.z) if pos.y < 3.0 else pos
	match kind:
		"fire":
			pop_orb(parent, pos, c, 2.35, 0.29)
			burst(parent, pos, {"amount": 36, "lifetime": 0.6, "vmin": 4, "vmax": 9, "damping": 9.0,
				"smin": 0.22, "smax": 0.56, "gravity": Vector3(0, 2, 0),
				"colors": [Color(1, 1, 0.7, 1), Color(1, 0.55, 0.1, 0.9), Color(0.7, 0.1, 0.05, 0.5), Color(0.1, 0.05, 0.05, 0)]})
			_smoke_column(parent, pos, 1.0, 2.8)
			burst(parent, pos, {"amount": 26, "lifetime": 1.6, "vmin": 2, "vmax": 5, "damping": 1.5, "explosive": 0.8,
				"gravity": Vector3(0, -2.5, 0), "smin": 0.05, "smax": 0.12,
				"colors": [Color(1, 0.9, 0.5, 1), Color(1, 0.5, 0.1, 1), Color(0.8, 0.2, 0.05, 0)]})
			shockwave(parent, ground, c, 3.0)
			ground_decal(parent, ground, Color(0.05, 0.03, 0.03, 0.85), 1.8, 6.0, 0.0)
			ground_decal(parent, ground, Color(1.0, 0.35, 0.05, 0.9), 0.9, 1.6, 2.5)
			flash_light(parent, pos, c, 4.8, 7.0, 0.30)
			return 0.45
		"water":
			# Splash crown of real droplets, a short water column, ripples and a puddle.
			burst(parent, ground + Vector3.UP * 0.2, {"amount": 40, "lifetime": 0.95, "dir": Vector3.UP, "spread": 35.0,
				"vmin": 4, "vmax": 8.5, "gravity": Vector3(0, -20, 0), "smin": 0.6, "smax": 1.4,
				"mesh": _droplet_mesh(0.08), "colors": [Color.WHITE, Color.WHITE]})
			burst(parent, pos, {"amount": 36, "lifetime": 0.7, "spread": 80.0, "dir": Vector3.UP, "vmin": 2, "vmax": 6,
				"gravity": Vector3(0, -14, 0), "smin": 0.25, "smax": 0.55, "additive": false,
				"colors": [Color(0.12, 0.42, 0.95, 0.85), Color(0.08, 0.32, 0.85, 0.6), Color(0.05, 0.25, 0.75, 0)]})
			_water_column(parent, ground)
			for i in 3:
				shockwave(parent, ground, Color(0.25, 0.6, 1.0), 2.2 + i * 0.9, 0.7, 0.05, i * 0.14)
			ground_decal(parent, ground, Color(0.1, 0.35, 0.85, 0.75), 1.7, 3.5, 0.4)
			return 0.3
		"thunder":
			strike(parent, ground, c, 0.11)
			later(parent, 0.12, func(): strike(parent, ground + Vector3(randf_range(-1, 1), 0, randf_range(-1, 1)), c, 0.06))
			var field := Crackle.new()
			field.color = c
			field.flat = true
			field.radius = 3.0
			field.arcs = 6
			field.segs = 6
			field.thickness = 0.04
			field.life = 0.5
			parent.add_child(field)
			field.global_position = ground
			burst(parent, pos, {"amount": 42, "lifetime": 0.35, "vmin": 6, "vmax": 14, "damping": 22.0,
				"smin": 0.08, "smax": 0.2, "colors": [Color(1, 1, 0.9, 1), Color(1, 0.85, 0.2, 0.9), Color(1, 0.5, 0.1, 0)]})
			burst(parent, ground + Vector3.UP * 0.2, {"amount": 20, "lifetime": 1.0, "dir": Vector3.UP, "spread": 60.0,
				"vmin": 3, "vmax": 6, "gravity": Vector3(0, -12, 0), "smin": 0.05, "smax": 0.1,
				"colors": [Color(1, 1, 0.8, 1), Color(1, 0.8, 0.2, 1), Color(1, 0.5, 0.1, 0)]})
			shockwave(parent, ground, c, 2.6, 0.3, 0.06)
			ground_decal(parent, ground, Color(0.04, 0.04, 0.03, 0.85), 1.4, 5.0, 0.0)
			ground_decal(parent, ground, Color(1.0, 0.85, 0.2, 0.9), 0.7, 0.8, 3.0)
			flash_light(parent, pos + Vector3.UP * 2.0, Color(1, 0.9, 0.5), 8.0, 10.0, 0.20)
			return 0.55
		"rock":
			var chunk := BoxMesh.new()
			chunk.size = Vector3(0.25, 0.2, 0.22)
			chunk.material = lit_material(c.darkened(0.2), 0.0, 1.0)
			burst(parent, ground + Vector3.UP * 0.3, {"amount": 20, "lifetime": 1.0, "dir": Vector3.UP, "spread": 60.0,
				"vmin": 4, "vmax": 9, "gravity": Vector3(0, -22, 0), "smin": 0.6, "smax": 1.4, "mesh": chunk,
				"colors": [Color.WHITE, Color.WHITE]})
			burst(parent, ground + Vector3.UP * 0.3, {"amount": 24, "lifetime": 1.2, "vmin": 2, "vmax": 5, "damping": 4.0,
				"additive": false, "smin": 0.8, "smax": 1.8, "explosive": 0.9,
				"colors": [Color(0.55, 0.47, 0.36, 0.7), Color(0.5, 0.43, 0.35, 0.35), Color(0.5, 0.45, 0.4, 0)]})
			shockwave(parent, ground, Color(0.9, 0.7, 0.4), 3.2, 0.5, 0.18)
			ground_decal(parent, ground, Color(0.2, 0.15, 0.1, 0.7), 1.6, 5.0)
			return 0.6
		"ice":
			_ice_crown(parent, ground)
			burst(parent, pos, {"amount": 22, "lifetime": 0.9, "vmin": 3, "vmax": 7, "damping": 2.0,
				"gravity": Vector3(0, -16, 0), "smin": 0.5, "smax": 1.1, "mesh": _shard_mesh(0.35, 0.07, ice_material()),
				"colors": [Color.WHITE, Color.WHITE]})
			burst(parent, pos, {"amount": 40, "lifetime": 0.8, "vmin": 2, "vmax": 5, "damping": 5.0,
				"gravity": Vector3(0, -4, 0), "smin": 0.06, "smax": 0.16,
				"colors": [Color(1, 1, 1, 1), Color(0.6, 0.95, 1, 0.8), Color(0.5, 0.9, 1, 0)]})
			burst(parent, ground + Vector3.UP * 0.3, {"amount": 16, "lifetime": 1.5, "vmin": 0.5, "vmax": 1.5, "damping": 1.0,
				"additive": false, "smin": 0.8, "smax": 1.6, "grow": true, "explosive": 0.8,
				"colors": [Color(0.85, 0.95, 1, 0), Color(0.82, 0.94, 1, 0.4), Color(0.8, 0.93, 1, 0)]})
			shockwave(parent, ground, c, 2.6, 0.5)
			ground_decal(parent, ground, Color(0.8, 0.96, 1.0, 0.8), 1.8, 4.5, 0.5)
			return 0.3
		"gravity":
			pop_orb(parent, pos, c, 1.8, 0.4)
			flash_light(parent, pos, c, 6.0, 8.0, 0.5)
			return 0.35
		"wind":
			burst(parent, pos, {"amount": 40, "lifetime": 0.7, "radius": 0.8, "dir": Vector3.UP, "spread": 50.0,
				"vmin": 2, "vmax": 5, "tangential": 18.0, "damping": 4.0, "smin": 0.2, "smax": 0.5, "additive": false,
				"colors": [Color(0.9, 1, 0.92, 0.7), Color(0.85, 1, 0.9, 0.4), Color(0.8, 1, 0.85, 0)]})
			burst(parent, ground + Vector3.UP * 0.2, {"amount": 24, "lifetime": 0.9, "vmin": 2, "vmax": 4, "damping": 3.0,
				"additive": false, "smin": 0.5, "smax": 1.0, "colors": [Color(0.55, 0.5, 0.45, 0.5), Color(0.5, 0.48, 0.45, 0)]})
			shockwave(parent, ground, c, 2.8, 0.4, 0.1)
			return 0.25
		"crystal":
			var cc := Color("55c9c2")
			pop_orb(parent, pos, cc, 2.8, 0.34)
			burst(parent, pos, {"amount": 26, "lifetime": 1.1, "vmin": 5, "vmax": 10, "damping": 2.0,
				"gravity": Vector3(0, -14, 0), "smin": 0.6, "smax": 1.3,
				"mesh": _shard_mesh(0.4, 0.09, energy_material(cc, 2.2, 0.7, 1.0)), "colors": [Color.WHITE, Color.WHITE]})
			burst(parent, pos, {"amount": 60, "lifetime": 0.6, "vmin": 5, "vmax": 11, "damping": 8.0, "smin": 0.1, "smax": 0.3,
				"colors": [Color(0.9, 1, 1, 1), Color(0.32, 0.9, 0.82, 0.9), Color(0.1, 0.55, 0.48, 0)]})
			var zap := Crackle.new()
			zap.color = cc
			zap.radius = 3.5
			zap.arcs = 5
			zap.life = 0.45
			parent.add_child(zap)
			zap.global_position = pos
			# Shockwave: no damage, it throws everyone out to 6 m. Two rings and a dust skirt sell the push.
			shockwave(parent, ground, cc, 7.0, 0.45, 0.12)
			shockwave(parent, ground, Color(1, 0.9, 1), 6.0, 0.55, 0.05, 0.08)
			burst(parent, ground + Vector3.UP * 0.3, {"amount": 50, "lifetime": 0.8, "radius": 0.8, "dir": Vector3(0, 0.15, 0),
				"spread": 90.0, "vmin": 10, "vmax": 16, "damping": 12.0, "additive": false, "smin": 0.6, "smax": 1.3,
				"colors": [Color(0.75, 0.6, 0.85, 0.6), Color(0.6, 0.5, 0.7, 0.3), Color(0.5, 0.45, 0.6, 0)]})
			ground_decal(parent, ground, Color(0.2, 0.8, 0.72, 0.8), 2.4, 3.0, 2.0)
			flash_light(parent, pos, cc, 10.0, 12.0, 0.45)
			return 0.7
		"light":
			pop_orb(parent, pos, c, 1.6, 0.25)
			burst(parent, pos, {"amount": 36, "lifetime": 0.5, "vmin": 3, "vmax": 7, "damping": 7.0,
				"smin": 0.1, "smax": 0.25, "colors": [Color(1, 1, 1, 1), Color(1, 0.93, 0.6, 0.8), Color(1, 0.85, 0.4, 0)]})
			shockwave(parent, pos, c, 1.8, 0.3, 0.06)
			flash_light(parent, pos, c, 6.0, 7.0, 0.25)
			return 0.2
	return 0.2


static func _smoke_column(parent: Node, pos: Vector3, radius: float, life: float) -> void:
	var smoke := burst(parent, pos, {"amount": 46, "lifetime": life, "radius": radius, "dir": Vector3.UP, "spread": 20.0,
		"vmin": 1.2, "vmax": 2.8, "gravity": Vector3(0.4, 0.8, 0), "damping": 0.6, "explosive": 0.35,
		"smin": 1.2, "smax": 2.6, "additive": false, "grow": true,
		"colors": [Color(0.12, 0.1, 0.1, 0.0), Color(0.1, 0.09, 0.09, 0.75), Color(0.13, 0.12, 0.12, 0.5), Color(0.16, 0.15, 0.15, 0)]})
	smoke.sorting_offset = -1.0


static func _water_column(parent: Node, at: Vector3) -> void:
	var col := MeshInstance3D.new()
	var cyl := CylinderMesh.new()
	cyl.top_radius = 0.25
	cyl.bottom_radius = 0.6
	cyl.height = 1.0
	cyl.radial_segments = 14
	cyl.rings = 2
	col.mesh = cyl
	col.material_override = water_material()
	col.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	parent.add_child(col)
	col.global_position = at
	col.scale = Vector3(1, 0.05, 1)
	var tw := col.create_tween()
	tw.tween_property(col, "scale", Vector3(0.8, 2.2, 0.8), 0.16).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
	tw.parallel().tween_property(col, "position:y", at.y + 1.1, 0.16).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
	tw.tween_property(col, "scale", Vector3(1.6, 0.02, 1.6), 0.35).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	tw.parallel().tween_property(col, "position:y", at.y, 0.35).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	tw.tween_callback(col.queue_free)


static func _ice_crown(parent: Node, at: Vector3) -> void:
	var crown := Node3D.new()
	parent.add_child(crown)
	crown.global_position = at
	for i in 9:
		var mi := MeshInstance3D.new()
		mi.mesh = _shard_mesh(1.2, 0.2, ice_material())
		var a := TAU * i / 9.0 + randf() * 0.3
		var r := 0.4 + randf() * 0.8
		mi.position = Vector3(cos(a) * r, 0.4, sin(a) * r)
		mi.rotation = Vector3(sin(a) * 0.55, 0, -cos(a) * 0.55)
		mi.scale = Vector3.ONE * 0.01
		crown.add_child(mi)
		var size := 0.7 + randf() * 0.9
		var tw := mi.create_tween()
		tw.tween_property(mi, "scale", Vector3.ONE * size, 0.12).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
		tw.tween_interval(0.9)
		tw.tween_property(mi, "scale", Vector3.ONE * 0.01, 0.35).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	auto_free(crown, 1.6)


## Jagged lightning bolt from the sky to `to`, with two side branches, flickering ~0.25 s.
static func strike(parent: Node, to: Vector3, color: Color, thickness := 0.09) -> void:
	var bolt := Node3D.new()
	parent.add_child(bolt)
	bolt.global_position = Vector3.ZERO
	var mat := energy_material(color, 6.0, 1.0, 1.0)
	mat.set_shader_parameter("flicker", 0.5)
	var glow := energy_material(color, 1.2, 0.0, 0.8)
	var top := to + Vector3(randf_range(-2, 2), 18, randf_range(-2, 2))
	var points: Array = [top]
	var steps := 10
	for i in range(1, steps + 1):
		var p := top.lerp(to, float(i) / steps)
		if i < steps:
			p += Vector3(randf_range(-1.0, 1.0), 0, randf_range(-1.0, 1.0))
		points.append(p)
	_bolt_path(bolt, points, mat, thickness)
	_bolt_path(bolt, points, glow, thickness * 3.0)
	for b in 2:
		var from: Vector3 = points[randi_range(3, 6)]
		var dir := Vector3(randf_range(-1, 1), -1.2, randf_range(-1, 1)).normalized()
		var branch: Array = [from]
		for i in 4:
			branch.append(branch[-1] + dir * 1.2 + Vector3(randf_range(-0.5, 0.5), 0, randf_range(-0.5, 0.5)))
		_bolt_path(bolt, branch, mat, thickness * 0.55)
	var tw := bolt.create_tween()
	tw.tween_interval(0.08)
	tw.tween_callback(func(): bolt.visible = false)
	tw.tween_interval(0.04)
	tw.tween_callback(func(): bolt.visible = true)
	tw.tween_interval(0.1)
	tw.tween_callback(bolt.queue_free)


static func _bolt_path(parent: Node3D, points: Array, mat: Material, thickness: float) -> void:
	for i in range(1, points.size()):
		var seg := MeshInstance3D.new()
		seg.mesh = unit_cylinder()
		seg.material_override = mat
		seg.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		parent.add_child(seg)
		place_segment(seg, points[i - 1], points[i], thickness)


# ================================================================== zones

static func make_zone(id: String, radius: float) -> Node3D:
	var pack := pack_scene(id, "zone")
	if pack:
		return pack
	var kind := Data.element_of(id)
	if Data.spell(id).has("shield"):
		kind = "barrier"
	var root := Node3D.new()
	var c := Data.spell_color(id)
	var disc := MeshInstance3D.new()
	var plane := PlaneMesh.new()
	plane.size = Vector2(radius * 2.0, radius * 2.0)
	disc.mesh = plane
	disc.position.y = 0.07
	disc.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	root.add_child(disc)
	match kind:
		"gravity":
			disc.material_override = ring_material(c, 1.6, 0.05, 0.45, 1.5)
			var spin_disc := Spinner.new()
			spin_disc.spin = Vector3(0, 2.5, 0)
			root.remove_child(disc)
			spin_disc.add_child(disc)
			root.add_child(spin_disc)
			# Core: black hole, lens, two accretion rings, orbiting debris, inward streaks, arcs.
			var core := Node3D.new()
			core.position.y = 1.4
			root.add_child(core)
			var dark := StandardMaterial3D.new()
			dark.albedo_color = Color(0.0, 0.0, 0.02)
			dark.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
			core.add_child(_sphere(0.75, dark, 20))
			var lens_mat := ShaderMaterial.new()
			lens_mat.shader = LENS
			lens_mat.set_shader_parameter("tint", c)
			lens_mat.set_shader_parameter("strength", 0.09)
			core.add_child(_sphere(2.3, lens_mat, 28))
			for r in 2:
				var ring_spin := Spinner.new()
				ring_spin.spin = Vector3(0, 6.0 - r * 9.0, 0)
				ring_spin.rotation_degrees = Vector3(18 + r * 55, r * 40, 8)
				var torus := TorusMesh.new()
				torus.inner_radius = 1.2 + r * 0.5
				torus.outer_radius = 1.9 + r * 0.4
				torus.rings = 40
				torus.ring_segments = 6
				var ring := MeshInstance3D.new()
				ring.mesh = torus
				ring.scale = Vector3(1, 0.1, 1)
				ring.material_override = energy_material(c.lerp(Color.WHITE, 0.3 - r * 0.2), 2.6 - r, 0.3, 0.7)
				ring.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
				ring_spin.add_child(ring)
				core.add_child(ring_spin)
			var arcs := Crackle.new()
			arcs.color = c.lerp(Color.WHITE, 0.3)
			arcs.radius = 2.0
			arcs.arcs = 3
			arcs.interval = 0.09
			core.add_child(arcs)
			var l := _light(c, 3.5, radius * 1.7)
			core.add_child(l)
			var pull := particles({"amount": 100, "lifetime": 0.9, "radius": radius, "vmin": 0, "vmax": 0.3,
				"radial": -radius * 2.4, "tangential": 7.0, "local": true, "smin": 0.1, "smax": 0.28,
				"colors": [Color(0.6, 0.3, 1, 0), Color(0.78, 0.5, 1, 0.9), Color(0.3, 0, 0.6, 0)]})
			pull.position.y = 1.0
			root.add_child(pull)
			var stone := BoxMesh.new()
			stone.size = Vector3(0.22, 0.16, 0.2)
			stone.material = lit_material(Color("4f4760"), 0.0, 1.0)
			var rubble := particles({"amount": 26, "lifetime": 1.3, "radius": radius, "vmin": 0, "vmax": 0.5,
				"radial": -radius * 1.6, "tangential": 4.0, "local": true, "smin": 0.6, "smax": 1.6,
				"gravity": Vector3(0, 1.5, 0), "mesh": stone, "colors": [Color.WHITE, Color.WHITE]})
			rubble.position.y = 0.4
			root.add_child(rubble)
			root.scale = Vector3.ONE * 0.2
			var tw := root.create_tween()
			tw.tween_property(root, "scale", Vector3.ONE, 0.3).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
		"light":
			disc.material_override = ring_material(c, 2.2, 0.06, 0.35, 0.0)
			var pillar := MeshInstance3D.new()
			pillar.name = "Pillar"
			var cyl := CylinderMesh.new()
			cyl.top_radius = 0.9
			cyl.bottom_radius = 1.2
			cyl.height = 7.0
			cyl.cap_top = false
			cyl.cap_bottom = false
			pillar.mesh = cyl
			pillar.material_override = energy_material(c, 1.4, 0.0, 0.6)
			pillar.position.y = 3.5
			pillar.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			root.add_child(pillar)
			var l2 := _light(c, 5.0, radius * 1.8)
			l2.position.y = 2.0
			root.add_child(l2)
			root.add_child(particles({"amount": 60, "lifetime": 1.1, "radius": radius * 0.8, "dir": Vector3.UP,
				"spread": 10.0, "vmin": 2, "vmax": 5, "smin": 0.12, "smax": 0.3,
				"colors": [Color(1, 1, 0.9, 0), Color(1, 0.95, 0.75, 1), Color(1, 0.9, 0.6, 0)]}))
			pillar.scale = Vector3(0.2, 0.2, 0.2)
			var tw2 := pillar.create_tween()
			tw2.tween_property(pillar, "scale", Vector3.ONE, 0.18).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
			tw2.tween_property(pillar, "scale", Vector3(0.05, 1.3, 0.05), 0.9).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
		"water":
			# Tide pool: a still water disc with slow ripples; it slows whoever stands in it.
			var pool := water_material().duplicate() as StandardMaterial3D
			pool.albedo_color = Color(0.25, 0.6, 1.0, 0.55)
			disc.material_override = pool
			var rim := MeshInstance3D.new()
			var rim_plane := PlaneMesh.new()
			rim_plane.size = plane.size
			rim.mesh = rim_plane
			rim.position.y = 0.09
			rim.material_override = ring_material(c, 1.4, 0.04, 0.0, 0.6)
			rim.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
			root.add_child(rim)
			root.add_child(particles({"amount": 30, "lifetime": 1.4, "radius": radius * 0.85, "dir": Vector3.UP,
				"spread": 15.0, "vmin": 0.3, "vmax": 1.0, "gravity": Vector3(0, -0.5, 0), "smin": 0.08, "smax": 0.2,
				"additive": false, "colors": [Color(0.7, 0.9, 1, 0), Color(0.6, 0.85, 1, 0.7), Color(0.5, 0.8, 1, 0)]}))
			root.scale = Vector3(0.3, 1, 0.3)
			var twp := root.create_tween()
			twp.tween_property(root, "scale", Vector3.ONE, 0.35).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
		"thunder":
			# Storm: a dark cloud overhead raining bolts into the circle.
			disc.material_override = ring_material(c, 1.8, 0.05, 0.2, 0.8)
			var cloud := particles({"amount": 40, "lifetime": 1.6, "radius": radius * 0.8, "vmin": 0.0, "vmax": 0.4,
				"tangential": 1.2, "local": true, "smin": 1.6, "smax": 3.0, "additive": false,
				"colors": [Color(0.15, 0.14, 0.2, 0), Color(0.18, 0.17, 0.24, 0.85), Color(0.12, 0.12, 0.16, 0)]})
			cloud.position.y = 7.0
			root.add_child(cloud)
			var glow := _light(c, 4.0, radius * 2.0)
			glow.position.y = 5.0
			root.add_child(glow)
			var strikes := StormStrikes.new()
			strikes.color = c
			strikes.radius = radius
			root.add_child(strikes)
		"barrier":
			disc.material_override = ring_material(c, 2.4, 0.08, 0.15, 0.0)
			root.add_child(particles({"amount": 40, "lifetime": 0.7, "radius": radius * 0.9, "dir": Vector3.UP,
				"spread": 5.0, "vmin": 3, "vmax": 6, "smin": 0.1, "smax": 0.25,
				"colors": [Color(1, 1, 0.9, 0), Color(1, 0.95, 0.75, 1), Color(1, 0.9, 0.6, 0)]}))
		_:
			disc.material_override = ring_material(c, 1.5, 0.05, 0.3)
	return root


## The gravity well's end: everything collapses into the core, then a burst outward.
static func gravity_collapse(parent: Node, pos: Vector3, radius: float) -> void:
	var c := Data.spell_color("gravity")
	var core := pos + Vector3.UP * 1.4
	pop_orb(parent, core, c, 3.0, 0.25, true)
	later(parent, 0.25, func():
		pop_orb(parent, core, Color(0.9, 0.8, 1.0), 2.4, 0.3)
		shockwave(parent, pos, c, radius * 1.3, 0.55, 0.08)
		burst(parent, core, {"amount": 70, "lifetime": 0.7, "vmin": 6, "vmax": 13, "damping": 6.0, "smin": 0.1, "smax": 0.3,
			"colors": [Color(1, 0.9, 1, 1), Color(0.7, 0.4, 1, 0.9), Color(0.2, 0, 0.5, 0)]})
		flash_light(parent, core, c, 10.0, radius * 2.5, 0.4))


# ================================================================== debris

## Physical chunk (collides with the floor and standing structures, never with wizards).
## Shared beveled unit chunk instead of thousands of independent primitive resources.
static func _debris_mesh() -> Mesh:
	if not _fracture_mesh:
		var model := CitadelArt.make_model("fracture_chunk")
		if model:
			var parts := model.find_children("*","MeshInstance3D",true,false)
			if not parts.is_empty():
				_fracture_mesh = (parts[0] as MeshInstance3D).mesh
			model.free()
		if not _fracture_mesh:
			var box := BoxMesh.new()
			box.size = Vector3.ONE
			_fracture_mesh = box
	return _fracture_mesh


## Per-scene cap, shared by ballistic and gravity fragments. Weak refs do not retain freed bodies.
static func _track_debris(parent: Node, node: Node3D) -> void:
	var candidates: Array = parent.get_meta("_arcane_debris", [])
	var active: Array = []
	for weak in candidates:
		var old = weak.get_ref()
		if is_instance_valid(old) and not old.is_queued_for_deletion():
			active.append(weak)
	while active.size() >= DEBRIS_LIMIT:
		var oldest = active.pop_front().get_ref()
		if is_instance_valid(oldest):
			oldest.hide()
			oldest.queue_free()
	active.append(weakref(node))
	parent.set_meta("_arcane_debris", active)


static func spawn_chunk(parent: Node, xform: Transform3D, size: Vector3, mat: Material, impulse: Vector3,
		spin: float, life := 4.5) -> RigidBody3D:
	var rb := RigidBody3D.new()
	rb.collision_layer = 4
	rb.collision_mask = 1 | 4
	var cs := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	bs.size = size
	cs.shape = bs
	rb.add_child(cs)
	var mi := MeshInstance3D.new()
	mi.mesh = _debris_mesh()
	mi.scale = size
	mi.material_override = mat
	# Moving debris invalidates the shadow map every frame. The chunk stays readable without it.
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	rb.add_child(mi)
	rb.mass = maxf(0.3, size.x * size.y * size.z * 3.0)
	parent.add_child(rb)
	_track_debris(parent,rb)
	rb.global_transform = xform
	rb.linear_velocity = impulse
	rb.angular_velocity = Vector3(randf_range(-1, 1), randf_range(-1, 1), randf_range(-1, 1)) * spin
	var tw := mi.create_tween()
	tw.tween_interval(life + randf() * 0.8)
	tw.tween_property(mi, "scale", Vector3.ONE * 0.01, 0.4).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	tw.tween_callback(rb.queue_free)
	return rb


## Chunks spiral into the well, shrinking as they fall in (no physics: they are being eaten).
static func suck_chunk(parent: Node, xform: Transform3D, size: Vector3, mat: Material, center: Vector3) -> void:
	var mi := MeshInstance3D.new()
	mi.mesh = _debris_mesh()
	mi.material_override = mat
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	parent.add_child(mi)
	_track_debris(parent,mi)
	mi.global_transform = Transform3D(xform.basis * Basis.from_scale(size),xform.origin)
	var start := xform.origin
	var rel := start - center
	var r0 := Vector2(rel.x, rel.z).length()
	var a0 := atan2(rel.z, rel.x)
	var y0 := rel.y
	var turns := randf_range(4.0, 7.0)
	var spin_axis := Vector3(randf_range(-1, 1), 1, randf_range(-1, 1)).normalized()
	var base_basis := xform.basis * Basis.from_scale(size)
	var dur := randf_range(1.0, 1.7)
	if randf() < 0.35:
		mi.add_child(particles({"amount": 10, "lifetime": 0.35, "radius": 0.1, "vmin": 0, "vmax": 0.2,
			"smin": 0.1, "smax": 0.22, "colors": [Color(0.8, 0.5, 1, 0.8), Color(0.4, 0.1, 0.8, 0)]}))
	var tw := mi.create_tween()
	tw.tween_interval(randf() * 0.35)
	tw.tween_method(func(t: float):
		var e := t * t
		var r := r0 * (1.0 - e)
		var a := a0 + e * turns
		var p := center + Vector3(cos(a) * r, lerpf(y0, 0.0, e) + sin(t * PI) * 0.8, sin(a) * r)
		mi.global_transform = Transform3D(base_basis.rotated(spin_axis, t * 12.0).scaled(Vector3.ONE * maxf(0.02, 1.0 - e)), p),
		0.0, 1.0, dur)
	tw.tween_callback(mi.queue_free)


# ================================================================== feedback

static func cast_flash(parent: Node, pos: Vector3, kind: String) -> void:
	var c := Data.spell_color(kind)
	ArcaneVfx.cast_seal(parent, pos, kind, c)
	pop_orb(parent, pos, c, 0.72, 0.22)
	burst(parent, pos, {"amount": 14, "lifetime": 0.35, "vmin": 2, "vmax": 4, "damping": 8.0, "smin": 0.1, "smax": 0.22,
		"colors": [Color(1, 1, 1, 1), c, Color(c, 0.0)]})


static func dust_cloud(parent: Node, pos: Vector3, radius: float, amount := 30) -> void:
	burst(parent, pos, {"amount": amount, "lifetime": 1.8, "radius": radius, "vmin": 1, "vmax": 3.5, "damping": 2.5,
		"dir": Vector3.UP, "spread": 70.0, "gravity": Vector3(0, 0.4, 0), "additive": false, "explosive": 0.9,
		"smin": 1.0, "smax": 2.2, "grow": true,
		"colors": [Color(0.5, 0.46, 0.5, 0), Color(0.48, 0.44, 0.48, 0.6), Color(0.42, 0.4, 0.44, 0)]})


## Floating number: pops with overshoot, rises, fades. `big` for crits/kills.
static func float_text(parent: Node, pos: Vector3, text: String, color: Color, big := false) -> void:
	var l := Label3D.new()
	l.font = ArcaneTheme.DISPLAY
	l.text = text
	l.billboard = BaseMaterial3D.BILLBOARD_ENABLED
	l.no_depth_test = true
	l.fixed_size = true
	l.pixel_size = 0.0012
	l.font_size = 64 if big else 46
	l.outline_size = 14
	l.modulate = color
	l.outline_modulate = Color(0, 0, 0, 0.85)
	l.render_priority = 10
	l.outline_render_priority = 9
	parent.add_child(l)
	l.global_position = pos + Vector3(randf_range(-0.4, 0.4), 0, randf_range(-0.2, 0.2))
	l.scale = Vector3.ONE * 0.4
	var tw := l.create_tween()
	tw.tween_property(l, "scale", Vector3.ONE * (1.25 if big else 1.0), 0.12).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
	tw.parallel().tween_property(l, "global_position:y", l.global_position.y + 1.4, 0.8).set_trans(Tween.TRANS_EXPO).set_ease(Tween.EASE_OUT)
	tw.tween_property(l, "modulate:a", 0.0, 0.25).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	tw.parallel().tween_property(l, "outline_modulate:a", 0.0, 0.25)
	tw.tween_callback(l.queue_free)
