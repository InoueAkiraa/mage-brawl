class_name CitadelArt
extends RefCounted
## Shared visual-only catalog. Models are generated in Blender; all instances share
## the texture/material resources below instead of embedding duplicate maps in each GLB.
## Gameplay dimensions, collision, structure HP and arena clocks remain owned by the
## existing arena definitions and server.

const BASE := "res://assets/art/citadel/"
const FLOOR := preload("res://shaders/citadel_floor.gdshader")
const STRUCTURES := ["tower", "column", "wall", "statue", "crystal"]
static var _materials: Dictionary = {}
static var _scenes: Dictionary = {}


static func active() -> bool:
	return Data.arena.get("id", "") == "island"


static func texture(name: String) -> Texture2D:
	return load(BASE + "textures/" + name + ".png") as Texture2D


static func material(key: String) -> StandardMaterial3D:
	if _materials.has(key):
		return _materials[key]
	var mat := StandardMaterial3D.new()
	mat.resource_name = key
	var map_name := ""
	match key:
		"Sandstone": map_name = "sandstone"
		"StoneLight":
			map_name = "sandstone"
			mat.albedo_color = Color(1.0, 0.97, 0.89)
		"StoneDark":
			map_name = "sandstone"
			mat.albedo_color = Color(0.67, 0.65, 0.64)
		"Slate": map_name = "slate"
		"Bronze":
			map_name = "bronze"
			mat.metallic = 0.65
		"Patina":
			map_name = "bronze"
			mat.albedo_color = Color(0.52, 0.8, 0.72)
			mat.metallic = 0.5
		"Iron":
			mat.albedo_color = Color("46505c")
			mat.metallic = 0.65
			mat.roughness = 0.65
		"Wood": map_name = "wood"
		"Cloth": map_name = "cloth"
		"Moss": map_name = "moss"
		"Skin":
			mat.albedo_color = Color("b98c74")
			mat.roughness = 0.86
		"Crystal", "Rune", "Amber":
			var c := Color("55c9c2") if key != "Amber" else Color("ffbd6c")
			mat.albedo_color = c
			mat.metallic = 0.13 if key == "Crystal" else 0.0
			mat.roughness = 0.28 if key == "Crystal" else 0.45
			mat.emission_enabled = true
			mat.emission = c
			mat.emission_energy_multiplier = 0.65 if key == "Crystal" else 0.45
		_:
			mat.albedo_color = Color("a49a89")
	if not map_name.is_empty():
		mat.albedo_texture = texture(map_name + "_albedo")
		mat.normal_enabled = true
		mat.normal_texture = texture(map_name + "_normal")
		mat.normal_scale = 0.43 if map_name == "sandstone" or map_name == "slate" else 0.25
		mat.roughness_texture = texture(map_name + "_roughness")
		mat.roughness_texture_channel = BaseMaterial3D.TEXTURE_CHANNEL_RED
		mat.roughness = 1.0
		mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
	_materials[key] = mat
	return mat


static func make_model(kind: String) -> Node3D:
	if not _scenes.has(kind):
		var path := BASE + "models/" + kind + ".glb"
		if not ResourceLoader.exists(path):
			return null
		_scenes[kind] = load(path) as PackedScene
	var scene: PackedScene = _scenes[kind]
	if not scene:
		return null
	var model := scene.instantiate() as Node3D
	for m in model.find_children("*", "MeshInstance3D", true, false):
		var mi := m as MeshInstance3D
		if not mi.mesh: continue
		for i in mi.mesh.get_surface_count():
			var source := mi.mesh.surface_get_material(i)
			if source:
				mi.set_surface_override_material(i, material(source.resource_name))
	return model


## Fit a generated prop within the existing server footprint, retaining imported material names.
## The GLB root starts at ground level. Calculate ancestor transforms without needing a live tree.
static func fit_to_footprint(model: Node3D, box: Vector3) -> void:
	var bounds := AABB()
	var first := true
	for m in model.find_children("*", "MeshInstance3D", true, false):
		var mi := m as MeshInstance3D
		var xf := mi.transform
		var parent := mi.get_parent()
		while parent != model and parent is Node3D:
			xf = (parent as Node3D).transform * xf
			parent = parent.get_parent()
		var a := xf * mi.get_aabb()
		bounds = a if first else bounds.merge(a)
		first = false
	if first or bounds.size.y <= 0.0001:
		return
	var s := minf(box.y / bounds.size.y, minf(box.x / maxf(bounds.size.x, 0.001), box.z / maxf(bounds.size.z, 0.001)))
	model.scale = Vector3.ONE * s
	var center := bounds.get_center()
	model.position = Vector3(-center.x * s, -bounds.position.y * s, -center.z * s)


static func floor_material(radius: float) -> ShaderMaterial:
	var mat := ShaderMaterial.new()
	mat.shader = FLOOR
	mat.set_shader_parameter("albedo_tex", texture("flagstone_albedo"))
	mat.set_shader_parameter("normal_tex", texture("flagstone_normal"))
	mat.set_shader_parameter("rough_tex", texture("flagstone_roughness"))
	mat.set_shader_parameter("arena_radius", radius)
	return mat


## Atmosphere is a per-arena visual profile, not a property of the shared geometry.
## Future day/night variants can swap just these values and the panorama.
static func apply_environment(env: Environment) -> void:
	var sky := Sky.new()
	var sky_mat := ShaderMaterial.new()
	sky_mat.shader = preload("res://shaders/citadel_sky.gdshader")
	sky_mat.set_shader_parameter("panorama", texture("sky_citadel"))
	sky.radiance_size = Sky.RADIANCE_SIZE_64
	sky.sky_material = sky_mat
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color("acb8cf")
	env.ambient_light_energy = 0.45
	env.ambient_light_sky_contribution = 0.15
	env.tonemap_exposure = 0.85
	env.glow_intensity = 0.45
	env.glow_strength = 0.55
	env.glow_bloom = 0.035
	env.fog_light_color = Color("8998ac")
	env.fog_density = 0.0045
	env.fog_sky_affect = 0.0
	env.adjustment_saturation = 0.98


static func clear_cache() -> void:
	_materials.clear()
	_scenes.clear()
