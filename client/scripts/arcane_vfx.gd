class_name ArcaneVfx
extends RefCounted
## Visual-only polish, shared across elemental families. Existing authoritative event timing remains intact.
const TRAIL := preload("res://shaders/arcane_trail.gdshader")
const SIGIL := preload("res://shaders/arcane_sigil.gdshader")
const STYLES := {"fire":0.0,"water":1.0,"thunder":2.0,"rock":3.0,"ice":4.0,"gravity":5.0,"wind":6.0,"light":7.0,"crystal":4.0}
static var _trail_materials: Dictionary = {}
static var _plane: PlaneMesh

static func style_for(kind: String) -> float:
	return float(STYLES.get(kind, 0.0))

## The projectile root faces +Z along velocity. A crossed ribbon follows without CPU trail buffers.
static func decorate_projectile(root: Node3D, kind: String, color: Color) -> void:
	if kind == "wind" or root.has_meta("upright"):
		return
	var width := 0.58
	var length := 2.2
	if kind == "light" or kind == "thunder":
		width = 0.38
		length = 3.3
	elif kind == "water" or kind == "gravity":
		width = 0.82
		length = 2.65
	elif kind == "rock":
		width = 0.7
		length = 1.8
	var key := kind + str(color)
	if not _trail_materials.has(key):
		var mat := ShaderMaterial.new()
		mat.shader = TRAIL
		mat.set_shader_parameter("tint", color)
		mat.set_shader_parameter("style", style_for(kind))
		mat.set_shader_parameter("gain", 0.72 if kind == "rock" else 1.0)
		_trail_materials[key] = mat
	if _plane == null:
		_plane = PlaneMesh.new()
		_plane.size = Vector2.ONE
	for axis in 2:
		var ribbon := MeshInstance3D.new()
		ribbon.mesh = _plane
		ribbon.material_override = _trail_materials[key]
		ribbon.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		ribbon.scale = Vector3(width, 1.0, length)
		ribbon.rotation.z = PI * 0.5 * axis
		ribbon.position.z = -length * 0.5 - 0.08
		root.add_child(ribbon)

## Compact floor seal at spell impact; purely visual/short-lived, never an extra hitbox.
static func impact_seal(parent: Node, pos: Vector3, kind: String, color: Color, radius: float) -> void:
	if pos.y > 3.2 or pos.y < -2.0:
		return
	var at := Vector3(pos.x, maxf(pos.y - 1.3, 0.0) + 0.04, pos.z)
	_spawn_seal(parent, at, kind, color, clampf(radius, 0.9, 4.2), 0.67)

static func cast_seal(parent: Node, pos: Vector3, kind: String, color: Color) -> void:
	_spawn_seal(parent, pos, Data.element_of(kind), color, 0.47, 0.32)

static func _spawn_seal(parent: Node, pos: Vector3, kind: String, color: Color, radius: float, life: float) -> void:
	if not is_instance_valid(parent) or not parent.is_inside_tree():
		return
	var mi := MeshInstance3D.new()
	var plane := PlaneMesh.new()
	plane.size = Vector2.ONE * radius * 2.0
	mi.mesh = plane
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	var mat := ShaderMaterial.new()
	mat.shader = SIGIL
	mat.set_shader_parameter("tint", color)
	mat.set_shader_parameter("style", style_for(kind))
	mat.set_shader_parameter("gain", 0.86)
	mi.material_override = mat
	parent.add_child(mi)
	mi.global_position = pos
	var tween := mi.create_tween()
	tween.tween_method(func(t: float): mat.set_shader_parameter("progress", t), 0.0, 1.0, life)
	tween.tween_callback(mi.queue_free)

static func clear_cache() -> void:
	_trail_materials.clear()
	_plane = null
