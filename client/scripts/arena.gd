class_name Arena
extends Node3D
## The battlefield, built from Data.arena (res://data/arenas/<id>.json; the server reads the same file):
##   floors       discs and boxes; a "move" floor slides back and forth (follows the room clock)
##   structures   destructible buildings (Structure); "fixed" ones never break (forest border, obelisks)
##   hazards      lava pools that burn whoever stands in them (the server applies the burn)
##   traps        obelisks that glow, then cast a spell at the closest wizard (server-driven)
##   theme        sky, fog, light and stone colors, what lies below (sea, lava, clouds) and ambient particles
## Props generated with TripoSR are picked up from res://assets/props/:
##   <kind>.glb          replaces the look of every structure of that kind (tower, column, wall,
##                       statue, crystal); collision stays the simple shape the server uses
##   deco/*.glb          scattered on floating rocks around the island arena

const FLOOR_SHADER := preload("res://shaders/arena_floor.gdshader")
const LAVA_SHADER := preload("res://shaders/lava.gdshader")
const PROPS_DIR := "res://assets/props"

## The island's look; each arena's "theme" overrides any of these.
const THEME_DEFAULTS := {
	"skyTop": "161036", "skyHorizon": "d76a8e", "groundHorizon": "5a2c63", "groundBottom": "0b0818",
	"fog": "5d3d7d", "fogDensity": 0.006, "sun": "ffd6ae", "sunEnergy": 1.25, "rim": "7aa6ff", "ambient": 0.55,
	"stoneA": "66617a", "stoneB": "4d4a5c", "rune": "59bfff", "rock": "3a2f47",
	"skyRock": "3d3150", "skyRockTop": "4f5d55", "below": "none", "belowY": -18.0, "fx": "none",
}

var def: Dictionary
var theme: Dictionary
var reactions: ArenaReactions
var _citadel_floor: ShaderMaterial
var _citadel_moss: ShaderMaterial
var floor_surfaces: Array[Dictionary] = []
var structures := {}            # id -> Structure
## Room time in seconds. Moving floors are a function of it; online it follows state.clock.
var clock := 0.0

var _bobbers: Array = []        # [{node, base_y, speed, amp, phase}]
var _movers: Array = []         # [{body, base, move}]
var _motion_materials: Array[ShaderMaterial] = []
var _reduced_motion := false
var _sun: DirectionalLight3D
var _sun_mode: int
var _sun_distance: float
var _env: Environment
var _glow_on := true
var _t := 0.0
var _clock_synced := false


func _ready() -> void:
	def = Data.arena
	theme = THEME_DEFAULTS.duplicate()
	theme.merge(def.get("theme", {}), true)
	_build_environment()
	for f in def.get("floors", []):
		_build_floor(f)
	_build_hazards()
	_build_structures()
	if CitadelArt.active():
		_build_citadel_greenery()
		_build_island_dressing()
		reactions = ArenaReactions.new()
		reactions.arena_radius = float(def.radius)
		reactions.floor_material = _citadel_floor
		reactions.moss_material = _citadel_moss
		add_child(reactions)
	_build_below()
	_build_sky_rocks()
	_build_ambient()
	if def.get("id", "") == "island":
		_build_deco_props()


func _c(key: String) -> Color:
	return Color(str(theme[key]))


func _build_environment() -> void:
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var psm := ProceduralSkyMaterial.new()
	psm.sky_top_color = _c("skyTop")
	psm.sky_horizon_color = _c("skyHorizon")
	psm.sky_curve = 0.09
	psm.ground_horizon_color = _c("groundHorizon")
	psm.ground_bottom_color = _c("groundBottom")
	psm.ground_curve = 0.05
	psm.sun_angle_max = 25.0
	sky.sky_material = psm
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_SKY
	env.ambient_light_energy = float(theme.ambient)
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = 1.05
	env.glow_enabled = true
	env.glow_intensity = 0.9
	env.glow_strength = 1.0
	env.glow_bloom = 0.05
	env.glow_hdr_threshold = 0.95
	env.glow_blend_mode = Environment.GLOW_BLEND_MODE_SOFTLIGHT
	env.fog_enabled = true
	env.fog_light_color = _c("fog")
	env.fog_density = float(theme.fogDensity)
	env.fog_sky_affect = 0.25
	env.adjustment_enabled = true
	env.adjustment_saturation = 1.1
	if CitadelArt.active():
		CitadelArt.apply_environment(env)
	var we := WorldEnvironment.new()
	we.environment = env
	add_child(we)
	_env = env
	_glow_on = env.glow_enabled

	var sun := DirectionalLight3D.new()
	sun.light_color = _c("sun")
	sun.light_energy = float(theme.sunEnergy)
	sun.rotation_degrees = Vector3(-52, -38, 0)
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 95.0
	# Compact combat arenas and the dense forest do not need four overlapping shadow passes.
	# Prioritize nearby combat; distant shadows fade before the limits of the camera.
	if def.get("id", "") in ["island", "forest"]:
		sun.directional_shadow_mode = DirectionalLight3D.SHADOW_PARALLEL_2_SPLITS
		sun.directional_shadow_max_distance = 75.0
	if CitadelArt.active():
		sun.light_color = Color("ffc995")
		sun.light_energy = 1.04
		sun.rotation_degrees = Vector3(-37, 48, 0)
	add_child(sun)
	_sun = sun
	_sun_mode = sun.directional_shadow_mode
	_sun_distance = sun.directional_shadow_max_distance
	var rim := DirectionalLight3D.new()
	rim.light_color = _c("rim")
	rim.light_energy = 0.35
	rim.rotation_degrees = Vector3(-25, 150, 0)
	if CitadelArt.active():
		rim.light_color = Color("acc8ed")
		rim.light_energy = 0.18
	add_child(rim)


# ------------------------------------------------------------------ floors

## One floor piece: a stone top with collision, rock hanging underneath. Moving floors are
## AnimatableBody3D, so a wizard standing on one is carried along by move_and_slide.
func _build_floor(f: Dictionary) -> void:
	var moving: bool = f.has("move")
	var body: PhysicsBody3D = AnimatableBody3D.new() if moving else StaticBody3D.new()
	body.collision_layer = 1
	body.collision_mask = 0
	body.position = Vector3(f.x, f.get("y", 0.0), f.z)
	body.rotation.y = float(f.get("ry", 0.0))
	add_child(body)
	if moving:
		(body as AnimatableBody3D).sync_to_physics = true
		_movers.append({"body": body, "base": body.position, "move": f.move})

	var is_box: bool = f.shape == "box"
	var size := Vector2(f.get("w", 1.0), f.get("d", 1.0))
	var radius: float = float(f.get("r", 1.0))
	var top := MeshInstance3D.new()
	var floor_mat := ShaderMaterial.new()
	floor_mat.shader = FLOOR_SHADER
	floor_mat.set_shader_parameter("stone_a", _c("stoneA"))
	floor_mat.set_shader_parameter("stone_b", _c("stoneB"))
	floor_mat.set_shader_parameter("rune_color", _c("rune"))
	var shape := CollisionShape3D.new()
	if is_box:
		var bm := BoxMesh.new()
		bm.size = Vector3(size.x, 0.6, size.y)
		top.mesh = bm
		floor_mat.set_shader_parameter("is_box", true)
		floor_mat.set_shader_parameter("half_size", size * 0.5)
		var bs := BoxShape3D.new()
		bs.size = Vector3(size.x, 0.6, size.y)
		shape.shape = bs
	else:
		var disc := CylinderMesh.new()
		disc.top_radius = radius
		disc.bottom_radius = radius
		disc.height = 0.6
		disc.radial_segments = clampi(int(radius * 3.0), 24, 96)
		disc.rings = 1
		top.mesh = disc
		floor_mat.set_shader_parameter("arena_radius", radius)
		var cyl := CylinderShape3D.new()
		cyl.radius = radius
		cyl.height = 0.6
		shape.shape = cyl
	top.material_override = CitadelArt.floor_material(radius) if CitadelArt.active() and not is_box else floor_mat
	if CitadelArt.active() and not is_box:
		_citadel_floor = top.material_override as ShaderMaterial
	top.position.y = -0.3
	top.layers = 1 | Vfx.FLOOR_LAYER      # decals (scorch, puddles, frost) only paint the floor
	body.add_child(top)
	floor_surfaces.append({"body":body,"def":f})
	shape.position.y = -0.3
	body.add_child(shape)
	if CitadelArt.active() and not is_box:
		var cliff := CitadelArt.make_model("island_cliff")
		if cliff:
			body.add_child(cliff)
		else:
			_build_underside(body, is_box, radius, size)
	else:
		_build_underside(body, is_box, radius, size)


## Rock hanging under a floor: a cone (square for boxes) and spikes, sized to the piece.
func _build_underside(parent: Node3D, is_box: bool, radius: float, size: Vector2) -> void:
	var rock_mat := Vfx.lit_material(_c("rock"), 0.0, 1.0)
	var reach := minf(size.x, size.y) * 0.5 if is_box else radius
	var under := MeshInstance3D.new()
	var cone := CylinderMesh.new()
	cone.top_radius = reach - 0.2
	cone.bottom_radius = maxf(0.6, reach * 0.08)
	cone.height = clampf(reach * 0.45, 2.5, 15.0)
	cone.radial_segments = 4 if is_box else 18
	cone.rings = 3
	under.mesh = cone
	under.material_override = rock_mat
	under.position.y = -0.6 - cone.height * 0.5
	if is_box:
		# The square cone turned 45° has its faces along the box sides; stretch it to the box.
		under.rotation.y = PI * 0.25
		var holder := Node3D.new()
		holder.scale = Vector3(size.x / (reach * 2.0) * 1.38, 1.0, size.y / (reach * 2.0) * 1.38)
		parent.add_child(holder)
		holder.add_child(under)
	else:
		parent.add_child(under)
	var rng := RandomNumberGenerator.new()
	rng.seed = int(reach * 100.0) + 7
	var count := clampi(int(reach * 0.6), 3, 20)
	for i in count:
		var a := TAU * i / count + rng.randf() * 0.4
		var r := rng.randf_range(0.15, 0.85)
		var spike := MeshInstance3D.new()
		var sc := CylinderMesh.new()
		sc.top_radius = rng.randf_range(0.05, 0.1) * reach + 0.4
		sc.bottom_radius = 0.0
		sc.height = rng.randf_range(0.15, 0.35) * reach + 2.0
		sc.radial_segments = 6
		spike.mesh = sc
		spike.material_override = rock_mat
		var off := Vector3(cos(a) * size.x * 0.45, 0, sin(a) * size.y * 0.45) * r if is_box \
			else Vector3(cos(a), 0, sin(a)) * r * reach
		spike.position = off + Vector3.UP * (-0.6 - sc.height * 0.5 - (1.0 - r) * reach * 0.35)
		parent.add_child(spike)


## Online: follow the server clock, snapping on big gaps (join, hitch) and easing small drift.
func sync_clock(server_clock: float) -> void:
	var diff := server_clock - clock
	if not _clock_synced or absf(diff) > 0.5:
		clock = server_clock
		_clock_synced = true
	else:
		clock += diff * 0.1


func floor_offset(move: Dictionary, t: float) -> Vector3:
	var s := sin(t / float(move.period) * TAU + float(move.get("phase", 0.0)))
	return Vector3(float(move.x) * s, 0.0, float(move.z) * s)


func _physics_process(dt: float) -> void:
	clock += dt
	for m in _movers:
		m.body.position = m.base + floor_offset(m.move, clock)


# ------------------------------------------------------------------ hazards

func _build_hazards() -> void:
	for h in def.get("hazards", []):
		if h.kind != "lava":
			continue
		var pos := Vector3(h.x, 0.0, h.z)
		var r: float = h.r
		var crust := MeshInstance3D.new()
		var cm := CylinderMesh.new()
		cm.top_radius = r + 0.45
		cm.bottom_radius = r + 0.7
		cm.height = 0.12
		cm.radial_segments = 28
		crust.mesh = cm
		crust.material_override = Vfx.lit_material(Color("1c1210"), 0.0, 1.0)
		crust.position = pos + Vector3.UP * 0.04
		add_child(crust)
		var pool := MeshInstance3D.new()
		var pm := CylinderMesh.new()
		pm.top_radius = r
		pm.bottom_radius = r
		pm.height = 0.1
		pm.radial_segments = 28
		pool.mesh = pm
		var mat := ShaderMaterial.new()
		mat.shader = LAVA_SHADER
		pool.material_override = mat
		pool.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		pool.position = pos + Vector3.UP * 0.07
		add_child(pool)
		var light := OmniLight3D.new()
		light.light_color = Color("ff7a2a")
		light.light_energy = 1.6
		light.omni_range = r * 2.6
		light.position = pos + Vector3.UP * 1.0
		add_child(light)
		_bobbers.append({"node": light, "base_y": 1.0, "speed": 2.3, "amp": 0.15, "phase": r})
		var embers := Vfx.particles({"amount": int(r * 6), "lifetime": 1.6, "radius": r * 0.8, "dir": Vector3.UP,
			"spread": 15.0, "vmin": 0.6, "vmax": 1.8, "smin": 0.05, "smax": 0.12,
			"colors": [Color(1, 0.8, 0.4, 0), Color(1, 0.55, 0.15, 1), Color(1, 0.2, 0.05, 0)]})
		embers.position = pos + Vector3.UP * 0.2
		add_child(embers)


# ------------------------------------------------------------------ structures and traps

func _build_structures() -> void:
	for d in def.get("structures", []):
		var st := Structure.new()
		st.setup(d)
		add_child(st)
		structures[st.id] = st


## Server hp map ({id: {hp, maxHp}}) -> structures.
func sync_structures(list: Dictionary) -> void:
	for id in list:
		var st: Structure = structures.get(id)
		if st:
			st.apply_hp(float(list[id].hp), float(list[id].maxHp))


## Authoritative impacts drive temporary local visual traces and engraved floor resonance.
func react_spell(spell_id: String, at: Vector3, radius := 0.0, direction := Vector3.ZERO) -> void:
	if reactions and reactions.impact(spell_id,at,radius,direction):
		for st in structures.values():
			if st.broken: continue
			var dist := Vector2(st.position.x-at.x,st.position.z-at.z).length()
			if st.kind in ["crystal","reliquary"] and dist <= 5.5:
				st.resonate_nearby(spell_id)
			elif st.kind=="shrine" and dist <= 6.5:
				st.rustle_banner(1.0-dist/6.5)


func clear_reactions() -> void:
	if reactions:
		reactions.reset()


## A trap obelisk starts glowing: it fires in `t` seconds.
func arm_trap(id: String, t: float) -> void:
	var st: Structure = structures.get(id)
	if st:
		st.arm(t)


## Gravity wells ([{pos, radius}]) make nearby structures strain toward them.
func set_wells(wells: Array) -> void:
	for st in structures.values():
		var found: Variant = null
		for w in wells:
			var d := Vector2(st.global_position.x - w.pos.x, st.global_position.z - w.pos.z).length()
			if d < float(w.radius) + st.footprint():
				found = w.pos
				break
		st.well = found


# ------------------------------------------------------------------ backdrop

## What lies under the arena: an icy sea, a lava lake or a cloud layer (falling in is a ring-out).
func _build_below() -> void:
	var y: float = float(theme.belowY)
	var radius: float = def.radius
	match str(theme.below):
		"sea":
			var sea := MeshInstance3D.new()
			var plane := PlaneMesh.new()
			plane.size = Vector2(3000, 3000)
			sea.mesh = plane
			var mat := StandardMaterial3D.new()
			mat.albedo_color = Color("0b2a3d")
			mat.metallic = 0.3
			mat.roughness = 0.12
			sea.material_override = mat
			sea.position.y = y
			add_child(sea)
			var rng := RandomNumberGenerator.new()
			rng.seed = 5
			var ice := Vfx.lit_material(Color("dff2fa"), 0.0, 0.4)
			for i in 26:
				var a := rng.randf() * TAU
				var d := rng.randf_range(radius * 0.5, radius * 2.8)
				var floe := MeshInstance3D.new()
				var fm := CylinderMesh.new()
				fm.top_radius = rng.randf_range(1.5, 5.0)
				fm.bottom_radius = fm.top_radius * 1.1
				fm.height = 0.6
				fm.radial_segments = 6
				floe.mesh = fm
				floe.material_override = ice
				floe.position = Vector3(cos(a) * d, y + 0.1, sin(a) * d)
				floe.rotation.y = rng.randf() * TAU
				add_child(floe)
				_bobbers.append({"node": floe, "base_y": y + 0.1, "speed": rng.randf_range(0.5, 0.9),
					"amp": 0.12, "phase": rng.randf() * TAU})
		"lava":
			var lake := MeshInstance3D.new()
			var plane := PlaneMesh.new()
			plane.size = Vector2(3000, 3000)
			lake.mesh = plane
			var mat := ShaderMaterial.new()
			mat.shader = LAVA_SHADER
			mat.set_shader_parameter("scale", 0.08)
			mat.set_shader_parameter("brightness", 1.5)
			lake.material_override = mat
			lake.position.y = y
			add_child(lake)
			var glow := OmniLight3D.new()
			glow.light_color = Color("ff5a1f")
			glow.light_energy = 2.0
			glow.omni_range = radius * 1.6
			glow.position.y = y + 3.0
			add_child(glow)
		"clouds":
			var rng := RandomNumberGenerator.new()
			rng.seed = 13
			var mat := StandardMaterial3D.new()
			mat.albedo_color = Color(1, 0.97, 0.95)
			mat.roughness = 1.0
			mat.emission_enabled = true
			mat.emission = Color(1, 0.85, 0.75) * 0.25
			for i in 46:
				var a := rng.randf() * TAU
				var d := sqrt(rng.randf()) * radius * 3.0
				var puff := MeshInstance3D.new()
				var sm := SphereMesh.new()
				sm.radius = 1.0
				sm.height = 2.0
				sm.radial_segments = 12
				sm.rings = 6
				puff.mesh = sm
				puff.material_override = mat
				puff.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
				var size := rng.randf_range(7.0, 16.0)
				puff.scale = Vector3(size, size * rng.randf_range(0.2, 0.32), size * rng.randf_range(0.7, 1.1))
				puff.position = Vector3(cos(a) * d, y + rng.randf_range(-2.0, 2.0), sin(a) * d)
				puff.rotation.y = rng.randf() * TAU
				add_child(puff)
				_bobbers.append({"node": puff, "base_y": puff.position.y, "speed": rng.randf_range(0.1, 0.25),
					"amp": 0.6, "phase": rng.randf() * TAU})


func _build_sky_rocks() -> void:
	if CitadelArt.active():
		_build_citadel_backdrop()
		return
	var rng := RandomNumberGenerator.new()
	rng.seed = 42
	var mat := Vfx.lit_material(_c("skyRock"), 0.0, 1.0)
	var top_mat := Vfx.lit_material(_c("skyRockTop"), 0.0, 1.0)
	var radius: float = def.radius
	for i in 22:
		var a := rng.randf() * TAU
		var dist := rng.randf_range(radius + 10.0, radius * 2.6)
		var size := rng.randf_range(1.5, 5.0)
		var rock := Node3D.new()
		rock.position = Vector3(cos(a) * dist, rng.randf_range(-16.0, 6.0), sin(a) * dist)
		add_child(rock)
		var under := MeshInstance3D.new()
		var cone := CylinderMesh.new()
		cone.top_radius = size
		cone.bottom_radius = 0.2
		cone.height = size * 1.8
		cone.radial_segments = 7
		under.mesh = cone
		under.material_override = mat
		under.position.y = -size * 0.9
		rock.add_child(under)
		var cap := MeshInstance3D.new()
		var capm := CylinderMesh.new()
		capm.top_radius = size * 0.95
		capm.bottom_radius = size
		capm.height = 0.4
		capm.radial_segments = 7
		cap.mesh = capm
		cap.material_override = top_mat
		cap.position.y = 0.2
		rock.add_child(cap)
		rock.rotation.y = rng.randf() * TAU
		_bobbers.append({"node": rock, "base_y": rock.position.y, "speed": rng.randf_range(0.2, 0.5),
			"amp": rng.randf_range(0.3, 0.9), "phase": rng.randf() * TAU})


## Small non-colliding details clustered at structure bases and along the stone rim.
func _build_citadel_greenery() -> void:
	var grass: Array[Transform3D] = []
	var rubble: Array[Transform3D] = []
	var rng := RandomNumberGenerator.new()
	rng.seed = 511
	for d in def.get("structures", []):
		if d.kind == "crystal": continue
		var center := Vector3(d.x, 0, d.z)
		if d.shape == "box":
			var rotation := Basis(Vector3.UP, float(d.get("ry", 0.0)))
			for i in (7 if d.kind in ["wall","arcade"] else 5):
				var side := -1.0 if i % 2 == 0 else 1.0
				var local := Vector3(rng.randf_range(-float(d.w)*.46,float(d.w)*.46),0.013,side*(float(d.d)*.5+rng.randf_range(.09,.24)))
				var pos := center + rotation * local
				grass.append(_ground_xform(pos, rng, 0.82, 1.42))
			for i in (4 if d.kind in ["wall","arcade"] else 2):
				var side := -1.0 if i % 2 == 0 else 1.0
				var end := -1.0 if (i < 2 if d.kind in ["wall","arcade"] else i%2 == 0) else 1.0
				var local := Vector3(end * (float(d.w)*.5-.12), 0.006, side*(float(d.d)*.5+.18))
				rubble.append(_ground_xform(center+rotation*local, rng, .68, .98))
		else:
			var count := 6 if d.kind == "tower" else 3
			for i in count:
				var a := rng.randf_range(0.0, TAU)
				var reach := float(d.get("r", 0.7)) + rng.randf_range(0.07, 0.29)
				var p := center + Vector3(cos(a)*reach, 0.013, sin(a)*reach)
				grass.append(_ground_xform(p,rng,0.78,1.45))
			if d.kind == "tower" or d.kind == "statue":
				for i in (4 if d.kind == "tower" else 2):
					var a := rng.randf_range(0.0, TAU)
					var reach := float(d.r)+.19
					rubble.append(_ground_xform(center+Vector3(cos(a)*reach,.008,sin(a)*reach),rng,.60,.95))
	for i in 60:
		var a := rng.randf_range(0.0, TAU)
		var reach := float(def.radius) - rng.randf_range(0.36, 1.15)
		grass.append(_ground_xform(Vector3(cos(a)*reach,.015,sin(a)*reach),rng,.68,1.35))
	_instanced_ground_detail("moss_cluster", "Moss", grass)
	_instanced_ground_detail("rubble_cluster", "Sandstone", rubble)


func _ground_xform(pos: Vector3, rng: RandomNumberGenerator, low: float, high: float) -> Transform3D:
	return Transform3D(Basis(Vector3.UP, rng.randf_range(0.0, TAU)).scaled(Vector3.ONE*rng.randf_range(low,high)),pos)


func _instanced_ground_detail(kind: String, material_key: String, transforms: Array[Transform3D]) -> void:
	var model := CitadelArt.make_model(kind)
	if not model: return
	var parts := model.find_children("*", "MeshInstance3D", true, false)
	if parts.is_empty():
		model.free()
		return
	var mesh: Mesh = (parts[0] as MeshInstance3D).mesh
	model.free()
	var multi := MultiMesh.new()
	multi.transform_format = MultiMesh.TRANSFORM_3D
	multi.mesh = mesh
	multi.instance_count = transforms.size()
	for i in transforms.size():
		multi.set_instance_transform(i, transforms[i])
	var detail := MultiMeshInstance3D.new()
	detail.multimesh = multi
	if kind == "moss_cluster":
		_citadel_moss = ShaderMaterial.new()
		_citadel_moss.shader = preload("res://shaders/citadel_moss.gdshader")
		_citadel_moss.set_shader_parameter("albedo_tex",CitadelArt.texture("moss_albedo"))
		_citadel_moss.set_shader_parameter("normal_tex",CitadelArt.texture("moss_normal"))
		_citadel_moss.set_shader_parameter("rough_tex",CitadelArt.texture("moss_roughness"))
		detail.material_override = _citadel_moss
		_motion_materials.append(_citadel_moss)
	else:
		detail.material_override = CitadelArt.material(material_key)
	detail.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(detail)


## Silhouettes only, entirely outside the playable floor or its collision bounds.
func _build_citadel_backdrop() -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 844
	var placed: Array[Vector3] = []
	for i in 17:
		var angle := TAU * i / 17.0 + rng.randf_range(-0.15, 0.15)
		var distance := rng.randf_range(52.0, 105.0)
		var model := CitadelArt.make_model("sky_ruin" if i % 4 == 0 else "sky_rock")
		if not model:
			continue
		var size := rng.randf_range(2.0, 5.8)
		model.scale = Vector3.ONE * size
		model.rotation.y = rng.randf() * TAU
		model.position = Vector3(cos(angle) * distance, rng.randf_range(-1.0, 26.0), sin(angle) * distance)
		for mesh in model.find_children("*", "MeshInstance3D", true, false):
			(mesh as MeshInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		add_child(model)
		placed.append(model.position)
		_bobbers.append({"node": model, "base_y": model.position.y, "speed": 0.18, "amp": 0.35, "phase": angle, "ambient": true})
	var extra := RandomNumberGenerator.new()
	extra.seed = 1207
	for i in 2:
		var angle := TAU * (float(i) + 0.37) / 2.0
		var distance := extra.randf_range(78.0, 108.0)
		var model := CitadelArt.make_model("sky_rock")
		if not model:
			continue
		model.scale = Vector3.ONE * extra.randf_range(3.2, 5.4)
		model.rotation.y = extra.randf() * TAU
		model.position = Vector3(cos(angle) * distance, extra.randf_range(4.0, 18.0), sin(angle) * distance)
		for mesh in model.find_children("*", "MeshInstance3D", true, false):
			(mesh as MeshInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		add_child(model)
		_bobbers.append({"node": model, "base_y": model.position.y, "speed": 0.12, "amp": 0.4, "phase": angle, "ambient": true})
	_link_sky_chains(placed)


## Weather over the whole arena: snow, rising embers, fireflies or arcane motes.
func _build_ambient() -> void:
	if CitadelArt.active():
		_build_citadel_motes()
		return
	var r: float = def.radius
	var o: Dictionary
	match str(theme.fx):
		"snow":
			o = {"amount": 700, "lifetime": 9.0, "box": Vector3(r * 1.3, 1, r * 1.3), "y": 16.0, "vel": Vector3(0.4, -2.2, 0.2),
				"jitter": 0.5, "size": 0.035, "additive": false,
				"colors": [Color(1, 1, 1, 0), Color(1, 1, 1, 0.85), Color(1, 1, 1, 0)]}
		"embers":
			o = {"amount": 220, "lifetime": 6.0, "box": Vector3(r * 1.3, 1, r * 1.3), "y": -3.0, "vel": Vector3(0, 2.4, 0),
				"jitter": 0.8, "size": 0.03, "additive": true,
				"colors": [Color(1, 0.7, 0.3, 0), Color(1, 0.5, 0.12, 1), Color(1, 0.2, 0.05, 0)]}
		"fireflies":
			o = {"amount": 160, "lifetime": 6.0, "box": Vector3(r * 0.95, 2.5, r * 0.95), "y": 2.2, "vel": Vector3.ZERO,
				"jitter": 0.6, "size": 0.035, "additive": true,
				"colors": [Color(0.7, 1, 0.5, 0), Color(0.75, 1, 0.55, 1), Color(0.6, 1, 0.8, 0)]}
		"motes":
			o = {"amount": 140, "lifetime": 7.0, "box": Vector3(r, 3.0, r), "y": 3.0, "vel": Vector3(0, 0.3, 0),
				"jitter": 0.4, "size": 0.03, "additive": true,
				"colors": [Color(1, 0.85, 0.5, 0), Color(1, 0.8, 0.45, 1), Color(0.8, 0.5, 1, 0)]}
		_:
			return
	var p := GPUParticles3D.new()
	p.amount = o.amount
	p.lifetime = o.lifetime
	p.preprocess = o.lifetime
	p.visibility_aabb = AABB(Vector3(-r * 1.5, -30, -r * 1.5), Vector3(r * 3.0, 60, r * 3.0))
	var pm := ParticleProcessMaterial.new()
	pm.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX
	pm.emission_box_extents = o.box
	var vel: Vector3 = o.vel
	pm.direction = vel.normalized() if vel.length() > 0.01 else Vector3.UP
	pm.spread = 180.0 if vel.length() < 0.01 else 12.0
	pm.initial_velocity_min = maxf(0.05, vel.length() - o.jitter)
	pm.initial_velocity_max = vel.length() + o.jitter
	pm.gravity = Vector3.ZERO
	pm.turbulence_enabled = true
	pm.turbulence_noise_strength = o.jitter
	pm.turbulence_noise_scale = 6.0
	pm.scale_min = 0.6
	pm.scale_max = 1.4
	pm.color_ramp = Vfx.gradient(o.colors)
	p.process_material = pm
	var quad := QuadMesh.new()
	quad.size = Vector2(o.size, o.size)
	quad.material = Vfx.particle_material(o.additive)
	p.draw_pass_1 = quad
	p.position.y = o.y
	add_child(p)


## Subtle arcane fireflies between relics. MultiMesh avoids an always-running GPU particle system.
func _build_citadel_motes() -> void:
	var multi := MultiMesh.new()
	multi.transform_format = MultiMesh.TRANSFORM_3D
	multi.use_custom_data = true
	var quad := QuadMesh.new()
	quad.size = Vector2(0.095,0.095)
	multi.mesh = quad
	multi.instance_count = 136
	var rng := RandomNumberGenerator.new()
	rng.seed = 916
	var focuses := structures.values().filter(func(st):return st.kind in ["crystal","reliquary"])
	for i in multi.instance_count:
		var angle := rng.randf()*TAU
		var distance := sqrt(rng.randf())*(float(def.radius)-1.0)
		var pos := Vector3(cos(angle)*distance,rng.randf_range(0.45,5.2),sin(angle)*distance)
		if i < focuses.size()*3:
			var st: Structure = focuses[int(i/3.0)]
			pos = st.position+Vector3(cos(angle)*1.0,rng.randf_range(.65,float(st.def.h)*1.08),sin(angle)*1.0)
		multi.set_instance_transform(i,Transform3D(Basis.IDENTITY,pos))
		multi.set_instance_custom_data(i,Color(rng.randf(),0.0,0.0,1.0))
	var swarm := MultiMeshInstance3D.new()
	swarm.multimesh = multi
	var mat := ShaderMaterial.new()
	mat.shader = preload("res://shaders/citadel_motes.gdshader")
	swarm.material_override = mat
	swarm.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	swarm.custom_aabb = AABB(Vector3(-36,-1,-36),Vector3(72,9,72))
	add_child(swarm)
	_motion_materials.append(mat)
	_build_citadel_drift()


func _build_deco_props() -> void:
	var dir := "%s/deco" % PROPS_DIR
	if not DirAccess.dir_exists_absolute(dir):
		return
	var scenes: Array = []
	for f in ResourceLoader.list_directory(dir):
		if f.ends_with(".glb") or f.ends_with(".gltf"):
			var s := _load_prop("%s/%s" % [dir, f])
			if s:
				scenes.append(s)
	if scenes.is_empty():
		return
	var radius: float = def.radius
	var rng := RandomNumberGenerator.new()
	rng.seed = 99
	var plate_mat := Vfx.lit_material(Color("3d3150"), 0.0, 1.0)
	for i in 8:
		var a := TAU * (i + 0.5) / 8.0
		var holder := Node3D.new()
		holder.position = Vector3(cos(a), 0, sin(a)) * (radius + 6.0) + Vector3(0, rng.randf_range(-2.5, 1.0), 0)
		add_child(holder)
		var plate := MeshInstance3D.new()
		var pm := CylinderMesh.new()
		pm.top_radius = 2.4
		pm.bottom_radius = 0.3
		pm.height = 3.0
		pm.radial_segments = 7
		plate.mesh = pm
		plate.material_override = plate_mat
		plate.position.y = -1.5
		holder.add_child(plate)
		var prop: Node3D = scenes[i % scenes.size()].instantiate()
		holder.add_child(prop)
		fit_prop(prop, Vector3(3.0, 3.0, 3.0))
		prop.rotation.y = rng.randf() * TAU
		_bobbers.append({"node": holder, "base_y": holder.position.y, "speed": 0.4, "amp": 0.4, "phase": a})


func _load_prop(path: String) -> PackedScene:
	if not ResourceLoader.exists(path):
		return null
	return load(path) as PackedScene


## Scale a prop to fit inside `box` (sitting on y = 0, centered on XZ). TripoSR meshes carry
## vertex colors, so they get a material that shows them.
static func fit_prop(prop: Node3D, box: Vector3) -> void:
	var meshes := prop.find_children("*", "MeshInstance3D", true, false)
	var aabb := AABB()
	var first := true
	for m in meshes:
		var mi := m as MeshInstance3D
		var t := prop.global_transform.affine_inverse() * mi.global_transform if prop.is_inside_tree() else mi.transform
		var b: AABB = t * mi.get_aabb()
		aabb = b if first else aabb.merge(b)
		first = false
		var mat := StandardMaterial3D.new()
		mat.vertex_color_use_as_albedo = true
		mat.roughness = 0.9
		mi.material_override = mat
	if first or aabb.size.y <= 0.0:
		return
	var s := minf(box.y / aabb.size.y, minf(box.x / maxf(aabb.size.x, 0.01), box.z / maxf(aabb.size.z, 0.01)))
	prop.scale = Vector3.ONE * s
	var center := aabb.get_center()
	prop.position = Vector3(-center.x * s, -aabb.position.y * s, -center.z * s)


func _shade_floor() -> void:
	if not _citadel_floor:
		return
	var pts := PackedVector2Array()
	for d in def.structures:
		if str(d.kind) in ["tower", "arcade", "shrine", "parapet"]:
			pts.append(Vector2(float(d.x), float(d.z)))
			if pts.size() >= 12:
				break
	_citadel_floor.set_shader_parameter("shade_at", pts)
	_citadel_floor.set_shader_parameter("shade_count", pts.size())


## Visual mass around the disc. Nothing here has a collider, and the pieces sit under the lip or outside the walk radius.
func _build_island_dressing() -> void:
	var rng := RandomNumberGenerator.new()
	rng.seed = 1204
	var radius := float(def.radius)
	var vines: Array[Transform3D] = []
	for i in 8:
		var a := TAU * float(i) / 8.0 + 0.31
		var pos := Vector3(cos(a) * (radius - 0.25), -0.12, sin(a) * (radius - 0.25))
		vines.append(Transform3D(Basis(Vector3.UP, a).scaled(Vector3.ONE * rng.randf_range(0.9, 1.3)), pos))
	_shade_floor()
	_instanced_ground_detail("hanging_vine", "Moss", vines)
	var posts: Array[Transform3D] = []
	var blocks: Array[Transform3D] = []
	var gems: Array[Transform3D] = []
	for i in 8:
		var a := TAU * (float(i) + 0.42) / 8.0
		var pos := Vector3(cos(a) * (radius + 0.35), -0.08, sin(a) * (radius + 0.35))
		var s := rng.randf_range(0.75, 1.15)
		posts.append(Transform3D(Basis(Vector3.UP, a).scaled(Vector3(s, s * rng.randf_range(0.55, 1.0), s)), pos))
	for i in 6:
		var a := TAU * (float(i) + 0.18) / 6.0
		var outside := i >= 3
		var reach := radius + 0.7 if outside else radius - 0.85
		var y := -0.22 if outside else 0.02
		var pos := Vector3(cos(a) * reach, y, sin(a) * reach)
		blocks.append(Transform3D(Basis(Vector3.UP, a + 0.4).scaled(Vector3.ONE * rng.randf_range(0.7, 1.05)), pos))
	for i in 6:
		var a := TAU * (float(i) + 0.7) / 6.0
		var pos := Vector3(cos(a) * (radius + 0.2), 0.02, sin(a) * (radius + 0.2))
		gems.append(Transform3D(Basis(Vector3.UP, a).scaled(Vector3.ONE * rng.randf_range(0.55, 0.85)), pos))
	_instanced_ground_detail("rim_post", "Sandstone", posts)
	_instanced_ground_detail("fallen_block", "Sandstone", blocks)
	_instanced_ground_detail("rim_crystal", "Crystal", gems)
	for i in 2:
		var a := 1.15 + float(i) * 2.6
		var sheet := CitadelArt.make_model("mist_fall")
		if not sheet:
			continue
		sheet.position = Vector3(cos(a) * (radius + 0.9), -0.35, sin(a) * (radius + 0.9))
		sheet.rotation.y = a
		var mist := ShaderMaterial.new()
		mist.shader = preload("res://shaders/citadel_mist.gdshader")
		_motion_materials.append(mist)
		for mesh in sheet.find_children("*", "MeshInstance3D", true, false):
			var mi := mesh as MeshInstance3D
			mi.material_override = mist
			mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		add_child(sheet)
	var far := RandomNumberGenerator.new()
	far.seed = 1302
	for i in 6:
		var chip := CitadelArt.make_model("orbit_chip")
		if not chip:
			continue
		var a := TAU * float(i) / 6.0 + 0.5
		var dist := 56.0 + float(i % 3) * 9.0
		chip.scale = Vector3.ONE * far.randf_range(1.3, 2.4)
		chip.rotation = Vector3(far.randf_range(-0.4, 0.4), far.randf() * TAU, far.randf_range(-0.3, 0.3))
		chip.position = Vector3(cos(a) * dist, far.randf_range(1.5, 12.0), sin(a) * dist)
		for mesh in chip.find_children("*", "MeshInstance3D", true, false):
			(mesh as MeshInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		add_child(chip)
		_bobbers.append({"node": chip, "base_y": chip.position.y, "speed": 0.16, "amp": 0.45, "phase": a, "ambient": true, "spin": 0.05})
	for st in structures.values():
		if st._banner_material:
			_motion_materials.append(st._banner_material)
		if st.kind == "arcade":
			_hang_arcade_banners(st)


func _hang_arcade_banners(st: Structure) -> void:
	var cloth := QuadMesh.new()
	cloth.size = Vector2(0.38, 0.78)
	cloth.subdivide_width = 3
	cloth.subdivide_depth = 5
	var rod := CylinderMesh.new()
	rod.top_radius = 0.02
	rod.bottom_radius = 0.02
	rod.height = 0.42
	rod.radial_segments = 6
	rod.rings = 0
	var mat := ShaderMaterial.new()
	mat.shader = preload("res://shaders/citadel_banner.gdshader")
	mat.set_shader_parameter("fabric_tex", CitadelArt.texture("cloth_albedo"))
	mat.set_shader_parameter("emblem_tex", preload("res://arcano_menu/assets/arcane_mark.svg"))
	_motion_materials.append(mat)
	var toward := (-st.position).normalized()
	var local_toward := st.transform.basis.inverse() * toward
	var face_z := -1.0 if local_toward.z >= 0.0 else 1.0
	var z := face_z * (float(st.def.d) * 0.5 + 0.08)
	for sign_value in [-1.0, 1.0]:
		var banner := MeshInstance3D.new()
		banner.mesh = cloth
		banner.material_override = mat
		banner.position = Vector3(sign_value * 2.05, 2.05, z)
		banner.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		st._visual.add_child(banner)
		var bar := MeshInstance3D.new()
		bar.mesh = rod
		bar.material_override = CitadelArt.material("Bronze")
		bar.position = Vector3(sign_value * 2.05, 2.46, z)
		bar.rotation.z = PI * 0.5
		bar.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		st._visual.add_child(bar)


func _segment_outside(a: Vector3, b: Vector3, limit: float) -> bool:
	var a2 := Vector2(a.x, a.z)
	var b2 := Vector2(b.x, b.z)
	var ab := b2 - a2
	var denom := ab.length_squared()
	if denom < 0.001:
		return a2.length() > limit
	var t := clampf(-a2.dot(ab) / denom, 0.0, 1.0)
	return (a2 + ab * t).length() > limit


func _link_sky_chains(placed: Array[Vector3]) -> void:
	var used := {}
	var made := 0
	for i in placed.size():
		if made >= 4 or used.has(i):
			continue
		var best := -1
		var best_d := 64.0
		for j in range(i + 1, placed.size()):
			if used.has(j):
				continue
			var dist := placed[i].distance_to(placed[j])
			if dist < 16.0 or dist > best_d:
				continue
			if not _segment_outside(placed[i], placed[j], float(def.radius) + 12.0):
				continue
			best = j
			best_d = dist
		if best < 0:
			continue
		_place_sky_chain(placed[i], placed[best])
		used[i] = true
		used[best] = true
		made += 1


func _place_sky_chain(a: Vector3, b: Vector3) -> void:
	var chain := CitadelArt.make_model("sky_chain")
	if not chain:
		return
	var delta := b - a
	var length := delta.length()
	var x_axis := delta / length
	var up := Vector3.UP if absf(x_axis.dot(Vector3.UP)) < 0.92 else Vector3.FORWARD
	var z_axis := x_axis.cross(up).normalized()
	var y_axis := z_axis.cross(x_axis).normalized()
	# Scale the span on X. Y/Z only thicken the thread; they must not turn it into a ribbon.
	chain.basis = Basis(x_axis, y_axis, z_axis).scaled(Vector3(length, 12.0, 12.0))
	chain.position = (a + b) * 0.5 + Vector3(0, -1.4, 0)
	for mesh in chain.find_children("*", "MeshInstance3D", true, false):
		(mesh as MeshInstance3D).cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(chain)


func _build_citadel_drift() -> void:
	var multi := MultiMesh.new()
	multi.transform_format = MultiMesh.TRANSFORM_3D
	multi.use_custom_data = true
	var quad := QuadMesh.new()
	quad.size = Vector2(0.07, 0.07)
	multi.mesh = quad
	multi.instance_count = 32
	var rng := RandomNumberGenerator.new()
	rng.seed = 1411
	var radius := float(def.radius) - 1.5
	for i in multi.instance_count:
		var angle := rng.randf() * TAU
		var distance := sqrt(rng.randf()) * radius
		var pos := Vector3(cos(angle) * distance, rng.randf_range(0.8, 5.6), sin(angle) * distance)
		multi.set_instance_transform(i, Transform3D(Basis.IDENTITY, pos))
		var petal := 0.82 if i >= 24 else rng.randf_range(0.0, 0.7)
		multi.set_instance_custom_data(i, Color(petal, 0, 0, 1))
	var swarm := MultiMeshInstance3D.new()
	swarm.multimesh = multi
	var mat := ShaderMaterial.new()
	mat.shader = preload("res://shaders/citadel_drift.gdshader")
	swarm.material_override = mat
	swarm.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	swarm.custom_aabb = AABB(Vector3(-36, -1, -36), Vector3(72, 10, 72))
	add_child(swarm)
	_motion_materials.append(mat)


## Economy keeps each arena's sun color, sky and fog. It only shortens the shadow and drops bloom.
func set_economy_rendering(enabled: bool) -> void:
	if not _sun or not _env:
		return
	if enabled:
		_sun.directional_shadow_mode = DirectionalLight3D.SHADOW_ORTHOGONAL
		_sun.directional_shadow_max_distance = minf(_sun_distance, 48.0)
		_env.glow_enabled = false
	else:
		_sun.directional_shadow_mode = _sun_mode
		_sun.directional_shadow_max_distance = _sun_distance
		_env.glow_enabled = _glow_on


func set_reduced_motion(enabled: bool) -> void:
	_reduced_motion = enabled
	var still := 1.0 if enabled else 0.0
	for mat in _motion_materials:
		if is_instance_valid(mat):
			mat.set_shader_parameter("still", still)


func _process(dt: float) -> void:
	_t += dt
	for b in _bobbers:
		var amp: float = b.amp
		if _reduced_motion and b.get("ambient", false):
			amp = 0.0
		b.node.position.y = b.base_y + sin(_t * b.speed + b.phase) * amp
		var spin: float = b.get("spin", 0.0)
		if spin != 0.0 and not _reduced_motion:
			b.node.rotate_y(spin * dt)
