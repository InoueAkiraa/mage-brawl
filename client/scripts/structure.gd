class_name Structure
extends StaticBody3D
## Destructible arena building, defined in res://data/arenas/<id>.json (the server keeps its hp).
## Kinds: tower, column, wall, statue, crystal (island), icepillar (glacier), basalt (volcano),
## tree, boulder, bigtree (forest), obelisk (trap sanctuary). "fixed" ones never break.
## A TripoSR model at res://assets/props/<kind>.glb replaces the procedural look; collision stays
## the simple shape the server uses.
## Breaking depends on the cause: gravity sucks the pieces into the well, fire blows them up,
## wind throws them along its path, anything else makes the structure crumble.

const PROPS_DIR := "res://assets/props"
const CHUNK_LIMIT := 28
const REACTION_SHADER := preload("res://shaders/structure_reaction.gdshader")
const SILENT_BREAK_DELAY := 0.25   # hp hit 0 in the state but no struct_break message (late join)

var def: Dictionary
var id := ""
var kind := ""
var broken := false
var hp := 1.0
var max_hp := 1.0

## Set by the game every frame: the gravity well pulling on this structure (or null).
var well: Variant = null

var _visual: Node3D
var _stump: Node3D
var _shape: CollisionShape3D
var _chunk_mat: Material
var _accent_mat: Material
var _citadel_glow_mat: StandardMaterial3D
var _damage_fx: GPUParticles3D
var _light: OmniLight3D
var _shake := 0.0
var _zero_since := -1.0
var _t := 0.0
var _tilt := Vector3.ZERO
var _orb: Node3D          # obelisk: the element orb that charges before the trap fires
var _ring: Node3D
var _tower_orrery: Node3D
var _tower_core: Node3D
var _reliquary_orb: Node3D
var _base_glow_color := Color("55c9c2")
var _banner_material: ShaderMaterial
var _floaters: Array[Node3D] = []
var _banner_gust := 0.0
var _element_overlay: ShaderMaterial
var _reaction_meshes: Array[MeshInstance3D] = []
var _reaction_left := 0.0
var _reaction_strength := 0.0
var _glow_tween: Tween


func setup(d: Dictionary) -> void:
	def = d
	id = d.id
	kind = d.kind
	hp = float(d.hp)
	max_hp = hp
	name = "Structure_%s" % id
	collision_layer = 1
	collision_mask = 0
	position = Vector3(d.x, 0, d.z)
	rotation.y = float(d.get("ry", 0.0))
	_t = randf() * 10.0

	_shape = CollisionShape3D.new()
	if d.shape == "box":
		var bs := BoxShape3D.new()
		bs.size = Vector3(d.w, d.h, d.d)
		_shape.shape = bs
	else:
		var cs := CylinderShape3D.new()
		cs.radius = d.r
		cs.height = d.h
		_shape.shape = cs
	_shape.position.y = float(d.h) * 0.5
	add_child(_shape)

	_visual = Node3D.new()
	add_child(_visual)
	if kind in CitadelArt.STRUCTURES:
		var art := CitadelArt.make_model(kind)
		if art:
			if kind == "obelisk":
				_build_obelisk(art, true)
			else:
				_build_citadel(art)
			_build_stump()
			_cache_floaters()
			return
	var custom := _load_custom()
	match kind:
		"tower": _build_tower(custom)
		"column": _build_column(custom)
		"wall": _build_wall(custom)
		"statue": _build_statue(custom)
		"crystal": _build_crystal(custom)
		"icepillar": _build_icepillar(custom)
		"basalt": _build_basalt(custom)
		"tree": _build_tree(custom, false)
		"bigtree": _build_tree(custom, true)
		"boulder": _build_boulder(custom)
		"obelisk": _build_obelisk(custom)
		_: _build_column(custom)
	_build_stump()
	_cache_floaters()


func _cache_floaters() -> void:
	_floaters.clear()
	for c in _visual.get_children():
		if c is Node3D and c.has_meta("float"):
			_floaters.append(c)


## Only replace visuals. The StaticBody3D and Shape3D above are untouched.
func _build_citadel(art: Node3D) -> void:
	_visual.add_child(art)
	var size := Vector3(def.get("w", def.get("r", 1.0) * 2.0), def.h, def.get("d", def.get("r", 1.0) * 2.0))
	if kind == "tree" or kind == "bigtree":
		# Canopy lives above the original cylinder; keep the trunk at the actual collider scale.
		var nominal_r := 2.4 if kind == "bigtree" else 0.6
		var nominal_h := 14.0 if kind == "bigtree" else 7.5
		art.scale = Vector3(float(def.r) / nominal_r, float(def.h) / nominal_h, float(def.r) / nominal_r)
		# Cylinder colliders are invariant under rotation; vary the canopy silhouette without changing physics.
		art.rotation.y = fposmod(float(str(id).hash()) * 0.017, TAU)
	else:
		CitadelArt.fit_to_footprint(art, size, def.shape == "box")
	_chunk_mat = CitadelArt.material("Sandstone")
	if kind in ["tree", "bigtree"]: _chunk_mat = CitadelArt.material("Bark")
	elif kind == "icepillar": _chunk_mat = CitadelArt.material("Ice")
	elif kind == "basalt": _chunk_mat = CitadelArt.material("Basalt")
	elif kind == "boulder": _chunk_mat = CitadelArt.material("Slate")
	if kind == "statue":
		art.rotation.y = atan2(float(def.x),float(def.z)) if CitadelArt.active() else atan2(-float(def.x), -float(def.z))
	if kind == "crystal":
		var color := Color("55c9c2")
		_chunk_mat = Vfx.energy_material(color, 1.4, 0.65, 1.0)
		_accent_mat = _chunk_mat
		# Animated emission is per crystal; all non-animated materials remain shared.
		_citadel_glow_mat = CitadelArt.material("Crystal").duplicate() as StandardMaterial3D
		for child in art.find_children("*", "MeshInstance3D", true, false):
			var mesh := child as MeshInstance3D
			for surface in mesh.mesh.get_surface_count():
				var mat := mesh.get_surface_override_material(surface)
				if mat and mat.resource_name == "Crystal":
					mesh.set_surface_override_material(surface, _citadel_glow_mat)
		_glow_light(color, 0.8, 3.0, float(def.h) * 0.65)
		# The island shares a single instanced mote field; avoid one GPU simulation per crystal.
		if not CitadelArt.active():
			_visual.add_child(Vfx.particles({"amount": 7, "lifetime": 1.4, "radius": 0.45, "dir": Vector3.UP,
				"vmin": 0.2, "vmax": 0.6, "smin": 0.04, "smax": 0.09,
				"colors": [Color(0.4, 1.0, 0.9, 0), Color(0.45, 0.9, 0.8, 0.8), Color(0.3, 0.8, 0.6, 0)]}))
	elif kind == "shrine":
		_add_shrine_banners(art)
	elif kind == "reliquary":
		_base_glow_color = Color("ffbd6c")
		_citadel_glow_mat = CitadelArt.material("Amber").duplicate() as StandardMaterial3D
		_citadel_glow_mat.emission_energy_multiplier = 0.65
		_reliquary_orb = CitadelArt.make_model("tower_core",{"Crystal":_citadel_glow_mat})
		if _reliquary_orb:
			art.add_child(_reliquary_orb)
			_reliquary_orb.scale = Vector3.ONE*0.39
			_reliquary_orb.position.y = 2.04
		_glow_light(_base_glow_color,0.65,3.4,float(def.h)*0.78)
	elif kind == "tower":
		# Present one sealed astronomical gate toward the primary approach instead of two partial side gates.
		art.rotation.y = deg_to_rad(40.0)
		_tower_orrery = CitadelArt.make_model("tower_orrery")
		_tower_core = CitadelArt.make_model("tower_core")
		if _tower_orrery:
			art.add_child(_tower_orrery)
			_tower_orrery.position.y = 6.24
			_tower_orrery.scale = Vector3(1.28, 1.0, 1.28)
		if _tower_core:
			art.add_child(_tower_core)
			_tower_core.position.y = 6.31
			_tower_core.scale = Vector3.ONE * 1.22
		_glow_light(Color("66d0c7"), 0.8, 5.0, float(def.h) * 0.87)
		# Local lantern glows, no expensive extra shadow casters.
		for a in [PI / 8.0, PI / 8.0 + PI]:
			var lamp := OmniLight3D.new()
			lamp.position = Vector3(cos(a) * 2.25, 2.6, -sin(a) * 2.25)
			lamp.light_color = Color("ffc482")
			lamp.light_energy = 0.7
			lamp.omni_range = 4.6
			lamp.shadow_enabled = false
			art.add_child(lamp)


# ------------------------------------------------------------------ looks

func _load_custom() -> Node3D:
	var path := "%s/%s.glb" % [PROPS_DIR, kind]
	if not ResourceLoader.exists(path):
		return null
	var scene := load(path) as PackedScene
	return scene.instantiate() if scene else null


func _use_custom(custom: Node3D) -> void:
	_visual.add_child(custom)
	var size := Vector3(def.get("w", def.get("r", 1.0) * 2.0), def.h, def.get("d", def.get("r", 1.0) * 2.0))
	Arena.fit_prop(custom, size)


func _mesh(mesh: Mesh, mat: Material, pos: Vector3, parent: Node3D = null) -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = mat
	mi.position = pos
	(parent if parent else _visual).add_child(mi)
	return mi


func _cyl(top: float, bottom: float, h: float, segs := 10) -> CylinderMesh:
	var c := CylinderMesh.new()
	c.top_radius = top
	c.bottom_radius = bottom
	c.height = h
	c.radial_segments = segs
	c.rings = 1
	return c


func _box(size: Vector3) -> BoxMesh:
	var b := BoxMesh.new()
	b.size = size
	return b


func _glow_light(color: Color, energy: float, rng: float, y: float) -> void:
	_light = OmniLight3D.new()
	_light.light_color = color
	_light.light_energy = energy
	_light.omni_range = rng
	_light.position.y = y
	_visual.add_child(_light)


func _build_tower(custom: Node3D) -> void:
	var r: float = def.r
	var h: float = def.h
	var stone := Vfx.lit_material(Color("5d5873"), 0.0, 0.95)
	var dark := Vfx.lit_material(Color("3f3a52"), 0.0, 1.0)
	_chunk_mat = stone
	if custom:
		_use_custom(custom)
	else:
		_mesh(_cyl(r * 1.08, r * 1.2, 0.6, 14), dark, Vector3(0, 0.3, 0))
		_mesh(_cyl(r * 0.88, r, h - 1.4, 14), stone, Vector3(0, 0.6 + (h - 1.4) * 0.5 - 0.0, 0))
		_mesh(_cyl(r * 1.05, r * 0.9, 0.5, 14), dark, Vector3(0, h - 0.8, 0))
		# Crenellations around the top.
		for i in 10:
			var a := TAU * i / 10.0
			var merlon := _mesh(_box(Vector3(0.6, 0.7, 0.45)), stone, Vector3(cos(a), 0, sin(a)) * r * 0.92 + Vector3.UP * (h - 0.2))
			merlon.rotation.y = -a
		# Arrow slits and a door glow.
		var slit_mat := Vfx.energy_material(Color("ffb35c"), 1.6, 0.8, 1.0)
		for i in 4:
			var a := TAU * i / 4.0 + PI / 4.0
			var slit := _mesh(_box(Vector3(0.18, 0.8, 0.1)), slit_mat, Vector3(cos(a), 0, sin(a)) * r * 0.93 + Vector3.UP * (h * 0.55))
			slit.rotation.y = -a + PI / 2.0
		var door := _mesh(_box(Vector3(1.0, 1.6, 0.2)), Vfx.lit_material(Color("2a1f2f"), 0.0, 1.0), Vector3(0, 0.8 + 0.6, r * 0.97))
		door.rotation.y = 0.0
	# Rune crystal floating above.
	_accent_mat = Vfx.energy_material(Color("5fd0ff"), 2.0, 0.7, 1.4)
	var cs := SphereMesh.new()
	cs.radius = 0.55
	cs.height = 1.6
	cs.radial_segments = 4
	cs.rings = 2
	var crystal := _mesh(cs, _accent_mat, Vector3(0, h + 1.2, 0))
	crystal.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	crystal.set_meta("float", true)
	_glow_light(Color("5fd0ff"), 1.2, 7.0, h + 1.2)


func _build_column(custom: Node3D) -> void:
	var r: float = def.r
	var h: float = def.h
	var stone := Vfx.lit_material(Color("6a6480"), 0.0, 0.92)
	var base_mat := Vfx.lit_material(Color("453f58"), 0.0, 1.0)
	_chunk_mat = stone
	if custom:
		_use_custom(custom)
		return
	_mesh(_box(Vector3(r * 2.6, 0.35, r * 2.6)), base_mat, Vector3(0, 0.17, 0))
	_mesh(_cyl(r * 1.15, r * 1.3, 0.3, 10), base_mat, Vector3(0, 0.5, 0))
	_mesh(_cyl(r * 0.82, r * 0.95, h - 1.1, 10), stone, Vector3(0, 0.65 + (h - 1.1) * 0.5, 0))
	_mesh(_cyl(r * 1.25, r * 0.85, 0.3, 10), base_mat, Vector3(0, h - 0.3, 0))
	_mesh(_box(Vector3(r * 2.5, 0.25, r * 2.5)), base_mat, Vector3(0, h - 0.07, 0))
	_accent_mat = Vfx.energy_material(Color("5fd0ff"), 1.4, 0.4, 1.4)
	var band := _mesh(_cyl(r * 0.9, r * 0.9, 0.12, 10), _accent_mat, Vector3(0, h * 0.45, 0))
	band.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


func _build_wall(custom: Node3D) -> void:
	var w: float = def.w
	var d: float = def.d
	var h: float = def.h
	var stone := Vfx.lit_material(Color("625c78"), 0.0, 0.95)
	var cap := Vfx.lit_material(Color("47415b"), 0.0, 1.0)
	_chunk_mat = stone
	if custom:
		_use_custom(custom)
		return
	_mesh(_box(Vector3(w + 0.3, 0.3, d + 0.3)), cap, Vector3(0, 0.15, 0))
	_mesh(_box(Vector3(w, h - 0.55, d)), stone, Vector3(0, 0.3 + (h - 0.55) * 0.5, 0))
	_mesh(_box(Vector3(w + 0.25, 0.25, d + 0.25)), cap, Vector3(0, h - 0.125, 0))
	# Brick seams: a few darker courses.
	for i in 3:
		_mesh(_box(Vector3(w + 0.02, 0.05, d + 0.02)), cap, Vector3(0, 0.75 + i * 0.55, 0))
	# Rune strip on both faces.
	_accent_mat = Vfx.energy_material(Color("8a7dff"), 1.6, 0.5, 1.2)
	for side in [-1, 1]:
		var strip := _mesh(_box(Vector3(w * 0.7, 0.14, 0.04)), _accent_mat, Vector3(0, h * 0.62, side * (d * 0.5 + 0.02)))
		strip.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		for j in 5:
			var glyph := _mesh(_box(Vector3(0.12, 0.34, 0.04)), _accent_mat,
				Vector3(-w * 0.3 + j * w * 0.15, h * 0.38, side * (d * 0.5 + 0.02)))
			glyph.rotation.z = 0.5 if j % 2 == 0 else -0.5
			glyph.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


func _build_statue(custom: Node3D) -> void:
	var h: float = def.h
	var stone := Vfx.lit_material(Color("8b8597"), 0.0, 0.85)
	var plinth := Vfx.lit_material(Color("4b4560"), 0.0, 1.0)
	_chunk_mat = stone
	if custom:
		_use_custom(custom)
		return
	_mesh(_box(Vector3(1.7, 0.7, 1.7)), plinth, Vector3(0, 0.35, 0))
	var body_h := h - 1.6
	_mesh(_cyl(0.28, 0.75, body_h, 10), stone, Vector3(0, 0.7 + body_h * 0.5, 0))
	var head := SphereMesh.new()
	head.radius = 0.26
	head.height = 0.52
	head.radial_segments = 10
	head.rings = 5
	_mesh(head, stone, Vector3(0, 0.7 + body_h + 0.18, 0))
	_mesh(_cyl(0.5, 0.5, 0.06, 12), stone, Vector3(0, 0.7 + body_h + 0.36, 0))
	var hat := _mesh(_cyl(0.0, 0.34, 0.75, 8), stone, Vector3(0, 0.7 + body_h + 0.75, -0.05))
	hat.rotation.x = -0.18
	var staff := _mesh(_cyl(0.05, 0.05, h - 0.9, 6), stone, Vector3(0.5, 0.7 + (h - 0.9) * 0.5, 0.2))
	staff.rotation.z = -0.05
	_accent_mat = Vfx.energy_material(Color("ffcf6b"), 1.8, 0.7, 1.4)
	var orb := SphereMesh.new()
	orb.radius = 0.16
	orb.height = 0.32
	var orb_mi := _mesh(orb, _accent_mat, Vector3(0.52, h - 0.1, 0.2))
	orb_mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_glow_light(Color("ffcf6b"), 0.6, 3.0, h - 0.1)


func _build_crystal(custom: Node3D) -> void:
	var h: float = def.h
	var c := Color("c56bff")
	_chunk_mat = Vfx.energy_material(c, 1.8, 0.7, 1.0)
	_accent_mat = _chunk_mat
	var rock := Vfx.lit_material(Color("3f3650"), 0.0, 1.0)
	_mesh(_cyl(0.7, 1.0, 0.4, 7), rock, Vector3(0, 0.2, 0))
	if custom:
		_use_custom(custom)
	else:
		var shard := SphereMesh.new()
		shard.radius = 0.3
		shard.height = 1.0
		shard.radial_segments = 4
		shard.rings = 2
		var specs := [[0.0, 0.0, 0.0, h * 0.82], [0.35, 0.1, 0.35, h * 0.5], [-0.3, 0.2, -0.32, h * 0.45],
			[0.2, -0.35, 0.4, h * 0.38], [-0.35, -0.2, -0.3, h * 0.33]]
		for s in specs:
			var mi := _mesh(shard, _chunk_mat, Vector3(s[0], 0.35 + s[3] * 0.5, s[1]))
			mi.scale = Vector3(1.0, s[3], 1.0)
			mi.rotation = Vector3(s[1] * 0.6, s[0] * 3.0, -s[0] * 0.6)
			mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_visual.add_child(Vfx.particles({"amount": 10, "lifetime": 1.4, "radius": 0.6, "dir": Vector3.UP, "spread": 20.0,
		"vmin": 0.3, "vmax": 0.8, "smin": 0.06, "smax": 0.14,
		"colors": [Color(0.9, 0.7, 1, 0), Color(0.85, 0.55, 1, 0.9), Color(0.6, 0.3, 1, 0)]}))
	_glow_light(c, 1.6, 4.5, h * 0.6)


func _build_icepillar(custom: Node3D) -> void:
	var r: float = def.r
	var h: float = def.h
	var ice := Vfx.lit_material(Color("c4e9f7"), 0.0, 0.12)
	ice.metallic = 0.15
	_chunk_mat = ice
	if custom:
		_use_custom(custom)
		return
	var rock := Vfx.lit_material(Color("4f6878"), 0.0, 1.0)
	_mesh(_cyl(r * 1.05, r * 1.3, 0.4, 7), rock, Vector3(0, 0.2, 0))
	var main := _mesh(_cyl(r * 0.1, r * 0.85, h - 0.3, 6), ice, Vector3(0, 0.3 + (h - 0.3) * 0.5, 0))
	main.rotation = Vector3(0.04, 0.3, -0.05)
	for i in 3:
		var a := TAU * i / 3.0 + 0.4
		var shard := _mesh(_cyl(0.03, r * 0.38, h * 0.45, 5), ice, Vector3(cos(a) * r * 0.6, 0.3 + h * 0.2, sin(a) * r * 0.6))
		shard.rotation = Vector3(sin(a) * 0.35, a, -cos(a) * 0.35)
	_accent_mat = Vfx.energy_material(Color("8fe3ff"), 1.2, 0.3, 1.6)
	var core := _mesh(_cyl(0.04, r * 0.3, h * 0.7, 6), _accent_mat, Vector3(0, 0.3 + h * 0.35, 0))
	core.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_glow_light(Color("8fe3ff"), 0.6, 4.0, h * 0.5)


func _build_basalt(custom: Node3D) -> void:
	var r: float = def.r
	var h: float = def.h
	var stone := Vfx.lit_material(Color("2f2725"), 0.0, 0.95)
	_chunk_mat = stone
	if custom:
		_use_custom(custom)
		return
	var dark := Vfx.lit_material(Color("1f1918"), 0.0, 1.0)
	_mesh(_cyl(r * 1.15, r * 1.3, 0.35, 6), dark, Vector3(0, 0.17, 0))
	_mesh(_cyl(r * 0.92, r, h - 0.45, 6), stone, Vector3(0, 0.35 + (h - 0.45) * 0.5, 0))
	_mesh(_cyl(r * 0.78, r * 0.92, 0.2, 6), dark, Vector3(0, h - 0.1, 0))
	# Glowing cracks down three faces, and a hot band near the base.
	_accent_mat = Vfx.energy_material(Color("ff6a2a"), 1.8, 0.5, 1.2)
	for i in 3:
		var a := TAU * i / 3.0 + PI / 6.0
		var crack := _mesh(_box(Vector3(0.07, h * 0.55, 0.05)), _accent_mat,
			Vector3(cos(a) * r * 0.86, h * 0.5, sin(a) * r * 0.86))
		crack.rotation = Vector3(0, -a + PI * 0.5, 0.12 * (i - 1))
		crack.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var band := _mesh(_cyl(r * 1.0, r * 1.0, 0.1, 6), _accent_mat, Vector3(0, 0.5, 0))
	band.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


## Forest trees. A "bigtree" is the border wall: huge, fixed, with a canopy that closes the sky.
func _build_tree(custom: Node3D, big: bool) -> void:
	var r: float = def.r
	var h: float = def.h
	var bark := Vfx.lit_material(Color("3a2a20") if big else Color("4a3528"), 0.0, 1.0)
	_chunk_mat = bark
	if custom:
		_use_custom(custom)
		return
	var trunk_h := h if big else h * 0.55
	_mesh(_cyl(r * 0.7, r, trunk_h, 9 if big else 8), bark, Vector3(0, trunk_h * 0.5, 0))
	for i in 4:
		var a := TAU * i / 4.0 + 0.5
		var root := _mesh(_box(Vector3(r * 0.5, r * 0.4, r * 1.6)), bark,
			Vector3(cos(a) * r * 0.9, r * 0.15, sin(a) * r * 0.9))
		root.rotation = Vector3(0.3, -a + PI * 0.5, 0)
	var leaves := Vfx.lit_material(Color("173f30") if big else Color("245e47"), 0.0, 0.9)
	var layers: Array = [[h * 0.45, 3.0, 2.8], [h * 0.62, 2.4, 2.4], [h * 0.8, 1.6, 2.0]]
	if big:
		layers = [[h * 0.7, 7.0, 4.5], [h * 0.92, 5.0, 4.0], [h * 1.12, 3.0, 3.5]]
	for l in layers:
		var cone := _mesh(_cyl(0.0, l[1], l[2], 9), leaves, Vector3(0, l[0], 0))
		cone.rotation.y = randf() * TAU
	if not big:
		_accent_mat = Vfx.energy_material(Color("6bffb8"), 1.8, 0.7, 1.2)
		var fruit := SphereMesh.new()
		fruit.radius = 0.12
		fruit.height = 0.24
		for i in 4:
			var a := TAU * i / 4.0 + randf()
			var f := _mesh(fruit, _accent_mat, Vector3(cos(a) * 1.6, h * 0.5, sin(a) * 1.6))
			f.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


func _build_boulder(custom: Node3D) -> void:
	var r: float = def.r
	var h: float = def.h
	var rock := Vfx.lit_material(Color("5a5a52"), 0.0, 1.0)
	_chunk_mat = rock
	if custom:
		_use_custom(custom)
		return
	var ball := SphereMesh.new()
	ball.radius = r
	ball.height = h * 1.1
	ball.radial_segments = 9
	ball.rings = 5
	var mi := _mesh(ball, rock, Vector3(0, h * 0.45, 0))
	mi.rotation = Vector3(randf() * 0.3, randf() * TAU, randf() * 0.3)
	var moss := SphereMesh.new()
	moss.radius = r * 0.85
	moss.height = h * 0.45
	moss.radial_segments = 9
	moss.rings = 4
	_mesh(moss, Vfx.lit_material(Color("3c6b3a"), 0.0, 1.0), Vector3(0.1, h * 0.82, 0))


## Trap obelisk: a stone pillar holding an orb of its spell's element (it glows before firing).
func _build_obelisk(custom: Node3D, imported := false) -> void:
	var color := Data.spell_color(str(def.get("spell", "")))
	var stone := Vfx.lit_material(Color("4b4560"), 0.0, 0.9)
	_chunk_mat = stone
	_accent_mat = Vfx.energy_material(color, 1.6, 0.2, 1.4)
	var circle := MeshInstance3D.new()
	var plane := PlaneMesh.new()
	plane.size = Vector2(4.4, 4.4)
	circle.mesh = plane
	circle.material_override = Vfx.ring_material(color, 2.0, 0.06, 0.08, 0.4)
	circle.position.y = 0.03
	circle.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_visual.add_child(circle)
	if custom:
		if imported:
			_visual.add_child(custom)
			CitadelArt.fit_to_footprint(custom, Vector3(float(def.r)*2.0, float(def.h), float(def.r)*2.0))
		else:
			_use_custom(custom)
	else:
		var dark := Vfx.lit_material(Color("2f2a3d"), 0.0, 1.0)
		_mesh(_box(Vector3(2.0, 0.4, 2.0)), dark, Vector3(0, 0.2, 0))
		var pillar := _mesh(_cyl(0.32, 0.62, 1.3, 4), stone, Vector3(0, 0.4 + 0.65, 0))
		pillar.rotation.y = PI * 0.25
		for i in 3:
			var a := TAU * i / 3.0
			var prong := _mesh(_box(Vector3(0.12, 0.9, 0.12)), dark, Vector3(cos(a) * 0.42, 1.95, sin(a) * 0.42))
			prong.rotation = Vector3(sin(a) * 0.35, 0, -cos(a) * 0.35)
		var rune := _mesh(_box(Vector3(0.5, 0.06, 0.02)), _accent_mat, Vector3(0, 1.1, 0.47))
		rune.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var orb := SphereMesh.new()
	orb.radius = 0.36
	orb.height = 0.72
	_orb = _mesh(orb, _accent_mat, Vector3(0, 2.0, 0))
	_orb.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var torus := TorusMesh.new()
	torus.inner_radius = 0.56
	torus.outer_radius = 0.62
	_ring = _mesh(torus, _accent_mat, Vector3(0, 2.0, 0))
	_ring.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	_glow_light(color, 0.8, 5.0, 2.0)


## Obelisk: charge up for `t` seconds (orb swells and brightens, sparks pull in), then settle.
func arm(t: float) -> void:
	if _orb == null or broken:
		return
	var m := _accent_mat as ShaderMaterial
	var color := Data.spell_color(str(def.get("spell", "")))
	var tw := create_tween().set_parallel(true)
	tw.tween_property(_orb, "scale", Vector3.ONE * 1.7, t).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_IN)
	tw.tween_method(func(v: float): m.set_shader_parameter("intensity", v), 1.6, 7.0, t)
	if _light:
		tw.tween_property(_light, "light_energy", 5.0, t)
	var after := tw.chain().set_parallel(true)
	after.tween_property(_orb, "scale", Vector3.ONE, 0.3).set_trans(Tween.TRANS_QUAD).set_ease(Tween.EASE_OUT)
	after.tween_method(func(v: float): m.set_shader_parameter("intensity", v), 7.0, 1.6, 0.3)
	if _light:
		after.tween_property(_light, "light_energy", 0.8, 0.3)
	var sparks := Vfx.particles({"amount": 26, "lifetime": 0.45, "radius": 1.5, "radial": -9.0, "vmin": 0.0, "vmax": 0.4,
		"smin": 0.05, "smax": 0.12, "colors": [Color(color, 0.0), Color(color.lightened(0.4), 1.0), Color(color, 0.0)]})
	sparks.position.y = 2.0
	add_child(sparks)
	Vfx.auto_free(sparks, t + 0.5)
	Vfx.later(sparks, t, func(): sparks.emitting = false)
	_shake = 0.12


func _build_stump() -> void:
	_stump = Node3D.new()
	_stump.visible = false
	add_child(_stump)
	var mat := _chunk_mat if kind != "crystal" else Vfx.lit_material(Color("3f3650"), 0.0, 1.0)
	if def.shape == "box":
		_mesh(_box(Vector3(def.w, 0.45, def.d)), mat, Vector3(0, 0.22, 0), _stump)
		for i in 4:
			var b := _mesh(_box(Vector3(0.5, 0.3, 0.45)), mat,
				Vector3(randf_range(-def.w * 0.45, def.w * 0.45), 0.55, randf_range(-0.2, 0.2)), _stump)
			b.rotation = Vector3(randf() * 0.6, randf() * TAU, randf() * 0.6)
	else:
		var r: float = def.r
		_mesh(_cyl(r * 0.9, r * 1.05, 0.55, 9), mat, Vector3(0, 0.27, 0), _stump)
		for i in 3:
			var a := TAU * i / 3.0 + randf()
			var b := _mesh(_box(Vector3(0.4, 0.35, 0.35) * maxf(1.0, r * 0.6)), mat,
				Vector3(cos(a) * r * 0.5, 0.65, sin(a) * r * 0.5), _stump)
			b.rotation = Vector3(randf() * 0.7, randf() * TAU, randf() * 0.7)


# ------------------------------------------------------------------ state

## hp from the server state. Breaks without a message only if none arrives (joined mid-fight).
func apply_hp(new_hp: float, new_max: float) -> void:
	max_hp = maxf(new_max, 1.0)
	if new_hp > 0.0 and broken:
		hp = new_hp
		restore()
	elif new_hp <= 0.0 and not broken:
		if _zero_since < 0.0:
			_zero_since = _t
	else:
		_zero_since = -1.0
	hp = new_hp
	_update_damage_look()


func on_hit(amount: float, spell_id := "") -> void:
	if broken:
		return
	if not spell_id.is_empty() and CitadelArt.active():
		_element_reaction(spell_id, amount)
	_shake = clampf(0.12 + amount / 80.0, 0.12, 0.45)
	if _citadel_glow_mat:
		_citadel_glow_mat.emission = _base_glow_color
		_citadel_glow_mat.emission_energy_multiplier = 1.5
		if _glow_tween and _glow_tween.is_valid():
			_glow_tween.kill()
		_glow_tween = create_tween()
		_glow_tween.tween_property(_citadel_glow_mat, "emission_energy_multiplier", 0.65, 0.25)
	if _accent_mat is ShaderMaterial:
		var m := _accent_mat as ShaderMaterial
		m.set_shader_parameter("intensity", 4.0)
		var tw := create_tween()
		tw.tween_method(func(v): m.set_shader_parameter("intensity", v), 4.0, 1.6, 0.25)


## Only the structure that was struck receives an elemental surface flash.
## Shared PBR materials are not mutated and no collider changes.
## Cloth heraldry belongs to each destructible sanctuary, not to separate fake obstacles.
func _add_shrine_banners(art: Node3D) -> void:
	_banner_material=ShaderMaterial.new()
	_banner_material.shader=preload("res://shaders/citadel_banner.gdshader")
	_banner_material.set_shader_parameter("fabric_tex",CitadelArt.texture("robe_albedo"))
	_banner_material.set_shader_parameter("emblem_tex",preload("res://arcano_menu/assets/arcane_mark.svg"))
	var cloth := QuadMesh.new()
	cloth.size=Vector2(.43,.88)
	cloth.subdivide_width=4
	cloth.subdivide_depth=7
	var rod := CylinderMesh.new()
	rod.top_radius=.025
	rod.bottom_radius=.025
	rod.height=.48
	rod.radial_segments=6
	rod.rings=0
	for sign_value in [-1.0,1.0]:
		var x: float=sign_value*1.12
		var banner := _mesh(cloth,_banner_material,Vector3(x,2.44,1.085),art)
		banner.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		var bar := _mesh(rod,CitadelArt.material("Bronze"),Vector3(x,2.89,1.097),art)
		bar.rotation.z=PI*.5
		bar.cast_shadow=GeometryInstance3D.SHADOW_CASTING_SETTING_OFF


func rustle_banner(strength: float) -> void:
	if _banner_material and not broken:
		_banner_gust=maxf(_banner_gust,clampf(strength,0.0,1.0))
		_banner_material.set_shader_parameter("gust",_banner_gust)


func _element_reaction(spell_id: String, amount: float) -> void:
	rustle_banner(1.0)
	if not _element_overlay:
		_element_overlay = ShaderMaterial.new()
		_element_overlay.shader = REACTION_SHADER
	if _reaction_meshes.is_empty():
		for part in _visual.find_children("*","MeshInstance3D",true,false):
			_reaction_meshes.append(part as MeshInstance3D)
		for part in _reaction_meshes:
			part.material_overlay = _element_overlay
	_reaction_left = 0.65
	_reaction_strength = clampf(0.4+amount/100.0,0.42,0.9)
	var tint := ArenaReactions.color_for(spell_id)
	_element_overlay.set_shader_parameter("tint", tint)
	_element_overlay.set_shader_parameter("element",maxi(0,ArenaReactions.ELEMENTS.find(Data.element_of(spell_id))))
	_element_overlay.set_shader_parameter("strength", _reaction_strength)
	if _light and kind in ["crystal","reliquary"]:
		_light.light_color = tint


## Neighboring mana stones answer a nearby spell with a brief glow, without taking damage.
func resonate_nearby(spell_id: String) -> void:
	if kind not in ["crystal","reliquary"] or broken or not _citadel_glow_mat or _reaction_left > 0.0:
		return
	if _glow_tween and _glow_tween.is_valid():
		_glow_tween.kill()
	_citadel_glow_mat.emission = ArenaReactions.color_for(spell_id)
	_citadel_glow_mat.emission_energy_multiplier = 0.95
	_glow_tween=create_tween().set_parallel(true)
	_glow_tween.tween_property(_citadel_glow_mat,"emission",_base_glow_color,0.7)
	_glow_tween.tween_property(_citadel_glow_mat,"emission_energy_multiplier",0.65,0.7)


func _clear_element_reaction() -> void:
	for part in _reaction_meshes:
		if is_instance_valid(part) and part.material_overlay == _element_overlay:
			part.material_overlay = null
	_reaction_meshes.clear()
	_reaction_left = 0.0
	if _light and kind in ["crystal","reliquary"]:
		_light.light_color = _base_glow_color


func _update_damage_look() -> void:
	var frac := hp / max_hp
	if broken:
		return
	if frac < 0.5 and _damage_fx == null:
		_tilt = Vector3(randf_range(-0.06, 0.06), 0, randf_range(-0.06, 0.06))
		_damage_fx = Vfx.particles({"amount": 8, "lifetime": 2.0, "radius": 0.4, "dir": Vector3.UP, "spread": 15.0,
			"vmin": 0.4, "vmax": 0.9, "smin": 0.5, "smax": 1.0, "additive": false, "grow": true,
			"colors": [Color(0.3, 0.28, 0.3, 0), Color(0.28, 0.26, 0.28, 0.35), Color(0.25, 0.24, 0.25, 0)]})
		_damage_fx.position.y = float(def.h) * 0.85
		add_child(_damage_fx)
	elif frac >= 0.5 and _damage_fx:
		_damage_fx.queue_free()
		_damage_fx = null
		_tilt = Vector3.ZERO


func restore() -> void:
	_clear_element_reaction()
	broken = false
	_zero_since = -1.0
	_shape.set_deferred("disabled", false)
	_stump.visible = false
	_visual.visible = true
	if _light:
		_light.visible = true
	if _citadel_glow_mat:
		_citadel_glow_mat.emission = _base_glow_color
		_citadel_glow_mat.emission_energy_multiplier = 0.65
	_visual.scale = Vector3(1, 0.02, 1)
	var tw := create_tween()
	tw.tween_property(_visual, "scale", Vector3.ONE, 0.45).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_OUT)
	Vfx.dust_cloud(get_parent(), global_position + Vector3.UP * 0.4, footprint() * 0.6, 14)
	if _accent_mat is ShaderMaterial:
		(_accent_mat as ShaderMaterial).set_shader_parameter("intensity", 1.6)


func footprint() -> float:
	return float(def.w) * 0.5 if def.shape == "box" else float(def.r)


# ------------------------------------------------------------------ breaking

## `cause`: spell kind that did it. `origin`: where the force came from. `dir`: push direction (XZ).
func break_apart(cause: String, origin: Vector3, dir: Vector3) -> void:
	if broken:
		return
	_clear_element_reaction()
	broken = true
	_zero_since = -1.0
	_shape.set_deferred("disabled", true)
	_visual.visible = false
	_stump.visible = true
	if _damage_fx:
		_damage_fx.queue_free()
		_damage_fx = null
	var world := get_parent()
	var h: float = def.h
	var pieces := _pieces()
	var fragment_mat: Material = _chunk_mat
	if cause == "ice":
		fragment_mat = CitadelArt.material("Ice")
	elif cause == "water":
		fragment_mat = Vfx.lit_material(Color("596b78"),0.03,0.72)
	for p in pieces:
		var local_pos: Vector3 = p.pos
		var size: Vector3 = p.size
		var xf := Transform3D(Basis.from_euler(Vector3(randf() * 0.4, randf() * TAU, randf() * 0.4)), global_transform * local_pos)
		var from_origin := xf.origin - origin
		from_origin.y = 0.0
		var out := from_origin.normalized() if from_origin.length() > 0.05 else Vector3(randf_range(-1, 1), 0, randf_range(-1, 1)).normalized()
		match cause:
			"gravity":
				Vfx.suck_chunk(world, xf, size, _chunk_mat, origin)
			"fire", "rock", "thunder", "crystal":
				var power := 11.0 if cause == "fire" else (7.0 if cause == "thunder" else 8.5)
				var rb := Vfx.spawn_chunk(world, xf, size, _chunk_mat,
					out * randf_range(0.5, 1.0) * power + Vector3.UP * randf_range(3.0, 8.0), 8.0)
				if cause == "fire" and randf() < 0.35:
					rb.add_child(Vfx.particles({"amount": 14, "lifetime": 0.5, "radius": 0.15, "vmin": 0.1, "vmax": 0.4,
						"gravity": Vector3(0, 3, 0), "smin": 0.25, "smax": 0.5,
						"colors": [Color(1, 0.8, 0.4, 0.7), Color(1, 0.4, 0.08, 0.5), Color(0.2, 0.1, 0.1, 0)]}))
			"ice":
				Vfx.spawn_chunk(world, xf, size, fragment_mat, out*randf_range(2.5,5.5)+Vector3.UP*randf_range(1.4,3.8),7.0)
			"water":
				Vfx.spawn_chunk(world, xf, size, fragment_mat, out*randf_range(0.8,3.0)+Vector3.UP*randf_range(0.2,1.8),4.0)
			"wind":
				var push := dir if dir.length() > 0.1 else out
				var side := push.cross(Vector3.UP).normalized()
				Vfx.spawn_chunk(world, xf, size, _chunk_mat,
					push * randf_range(8.0, 15.0) + side * randf_range(-4.0, 4.0) + Vector3.UP * randf_range(4.0, 9.0), 10.0)
			_:
				Vfx.spawn_chunk(world, xf, size, _chunk_mat,
					out * randf_range(0.5, 2.5) + Vector3.UP * randf_range(-0.5, 1.5), 3.0)

	var base := global_position
	Vfx.dust_cloud(world, base + Vector3.UP * 0.5, footprint() + 0.5, 34 if h > 4.0 else 22)
	Vfx.shockwave(world, base, Color(0.75, 0.68, 0.6), footprint() + 2.5, 0.5, 0.12)
	Vfx.ground_decal(world, base, Color(0.12, 0.1, 0.1, 0.6), footprint() + 1.5, 8.0)
	match cause:
		"fire":
			# The server also broadcasts the spell's impact. Do not stack two other full explosions.
			Vfx.burst(world,base+Vector3.UP*minf(1.0,h*0.5),{"amount":22,"lifetime":0.9,"radius":footprint()*0.42,
				"vmin":2.0,"vmax":6.0,"smin":0.08,"smax":0.19,"gravity":Vector3(0,-2.0,0),
				"colors":[Color(1.0,.78,.34,.9),Color(1.0,.30,.08,.6),Color(.28,.06,.025,0)]})
			Vfx.flash_light(world,base+Vector3.UP*minf(h,2.0),Color("f38d36"),2.1,4.6,0.24)
		"ice", "water", "light":
			var tint := ArenaReactions.color_for(cause)
			Vfx.burst(world,base+Vector3.UP*minf(h*0.5,2.0),{"amount":16,"lifetime":0.65,"radius":footprint()*0.45,
				"vmin":1.9,"vmax":4.0,"smin":0.09,"smax":0.21,"gravity":Vector3(0,-5,0),
				"colors":[Color(tint,0.85),Color(tint,0.4),Color(tint,0.0)]})
		"gravity":
			Vfx.burst(world, base + Vector3.UP * h * 0.5, {"amount": 30, "lifetime": 0.8, "radius": footprint(),
				"radial": -18.0, "vmin": 0, "vmax": 1, "smin": 0.1, "smax": 0.3,
				"colors": [Color(0.8, 0.5, 1, 0.9), Color(0.4, 0.1, 0.8, 0)]})
	if _light:
		_light.visible = false
		Vfx.flash_light(world, base + Vector3.UP * h * 0.6, _light.light_color, 4.0, 8.0, 0.4)


## Rough pieces that fill the structure's volume (local coordinates), capped at CHUNK_LIMIT.
func _pieces() -> Array:
	var out: Array = []
	var h: float = def.h
	if def.shape == "box":
		var w: float = def.w
		var d: float = def.d
		var nx := clampi(int(w / 1.1), 2, 7)
		var ny := clampi(int(h / 0.7), 2, 4)
		for iy in ny:
			for ix in nx:
				var sx := w / nx
				var sy := (h - 0.45) / ny
				out.append({"pos": Vector3(-w * 0.5 + sx * (ix + 0.5), 0.45 + sy * (iy + 0.5), 0),
					"size": Vector3(sx * randf_range(0.75, 0.95), sy * randf_range(0.75, 0.95), d * randf_range(0.7, 0.95))})
	else:
		var r: float = def.r
		var layers := clampi(int(h / 0.8), 2, 8)
		var around := 4 if r > 1.5 else (2 if kind == "crystal" else 3)
		for iy in layers:
			var sy := (h - 0.55) / layers
			for ia in around:
				var a := TAU * (ia + randf() * 0.3) / around + iy * 0.7
				var rr := r * (0.55 if around > 2 else 0.3)
				var s := r * (0.9 if around == 4 else 0.85)
				out.append({"pos": Vector3(cos(a) * rr, 0.55 + sy * (iy + 0.5), sin(a) * rr),
					"size": Vector3(s, sy * 0.9, s * 0.8) * randf_range(0.7, 1.0)})
	out.shuffle()
	return out.slice(0, CHUNK_LIMIT)


# ------------------------------------------------------------------ frame

func _process(dt: float) -> void:
	_t += dt
	if not broken and _zero_since >= 0.0 and _t - _zero_since > SILENT_BREAK_DELAY:
		break_apart("", global_position, Vector3.ZERO)
	if broken:
		return
	if _banner_gust > 0.0:
		_banner_gust=maxf(0.0,_banner_gust-dt*1.9)
		if _banner_material:
			_banner_material.set_shader_parameter("gust",_banner_gust)
	if _reaction_left > 0.0:
		_reaction_left -= dt
		if _reaction_left <= 0.0:
			_clear_element_reaction()
		elif _element_overlay:
			_element_overlay.set_shader_parameter("strength", _reaction_strength*clampf(_reaction_left/0.65,0.0,1.0))
	if _tower_orrery:
		_tower_orrery.rotation.y += dt * 0.31
		_tower_orrery.rotation.z = sin(_t * 0.62) * 0.30
	if _tower_core:
		_tower_core.rotation.y -= dt * 0.45
		_tower_core.position.y = 6.31 + sin(_t * 1.25) * 0.075
	if _reliquary_orb:
		_reliquary_orb.rotation.y += dt*0.72
		_reliquary_orb.position.y = 2.04+sin(_t*1.4)*0.07
		if _light:
			_light.light_energy = 0.65+sin(_t*1.8)*0.16
	if _ring:
		_ring.rotation.y += dt * 1.6
		_ring.rotation.x = 0.45 + sin(_t * 1.3) * 0.12
	if _orb:
		_orb.position.y = 2.0 + sin(_t * 2.0) * 0.06
	for c in _floaters:
		c.position.y = float(def.h) + 1.2 + sin(_t * 1.4) * 0.18
		c.rotation.y += dt * 0.8
	var offset := Vector3.ZERO
	var rot := _tilt
	if _shake > 0.0:
		_shake = maxf(0.0, _shake - dt * 1.6)
		offset = Vector3(randf_range(-1, 1), 0, randf_range(-1, 1)) * _shake * 0.35
	if well != null:
		# Gravity well nearby: the building strains toward it, shaking harder as hp drops.
		var to: Vector3 = well - global_position
		to.y = 0.0
		var strain := clampf(1.0 - hp / max_hp, 0.2, 1.0)
		var lean := to.normalized() * 0.07 * strain
		var local_lean := global_transform.basis.inverse() * lean
		rot += Vector3(local_lean.z, 0, -local_lean.x) + Vector3(sin(_t * 31.0), 0, cos(_t * 27.0)) * 0.012 * strain
		offset += Vector3(randf_range(-1, 1), 0, randf_range(-1, 1)) * 0.05 * strain
	_visual.position = offset
	_visual.rotation = rot
	if _light and kind == "crystal":
		_light.light_energy = 1.6 + sin(_t * 3.0) * 0.4 if hp / max_hp >= 0.5 else randf_range(0.4, 2.2)
