class_name ArenaReactions
extends Node3D
## Visual-only event-driven layer of the Island. Never changes damage, collision or movement.
## Fixed-size reusable mesh slots; marks fade and no process runs when all are inactive.
const MAX_MARKS := 12
const ELEMENTS := ["fire","water","thunder","rock","ice","gravity","wind","light","crystal"]
const COLORS := [
	Color("f38d36"), Color("428cce"), Color("f4da66"), Color("bf9662"),
	Color("9ce2f0"), Color("b482ee"), Color("bae4d2"), Color("ffe5a0"), Color("62d9cd"),
]
const DURATIONS := [5.4,3.8,2.6,5.0,5.0,3.8,2.9,3.0,4.0]
const TRACE_SHADER = preload("res://shaders/arena_reaction.gdshader")

var arena_radius := 34.0
var floor_material: ShaderMaterial
var moss_material: ShaderMaterial
var _slots: Array[MeshInstance3D] = []
var _materials: Array[ShaderMaterial] = []
var _elapsed: Array[float] = []
var _life: Array[float] = []
var _cursor := 0
var _pulse_age := 99.0

func _ready() -> void:
	var plane := PlaneMesh.new()
	plane.size = Vector2(2.0, 2.0)
	for i in MAX_MARKS:
		var mat := ShaderMaterial.new()
		mat.shader = TRACE_SHADER
		mat.set_shader_parameter("arena_radius", arena_radius)
		var mark := MeshInstance3D.new()
		mark.mesh = plane
		mark.material_override = mat
		mark.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		mark.visible = false
		add_child(mark)
		_slots.append(mark)
		_materials.append(mat)
		_elapsed.append(0.0)
		_life.append(0.0)
	set_process(false)


static func color_for(spell_id: String) -> Color:
	var idx := ELEMENTS.find(Data.element_of(spell_id))
	return COLORS[idx] if idx >= 0 else Color("d9c29b")


func impact(spell_id: String, at: Vector3, radius := 0.0, direction := Vector3.ZERO) -> bool:
	var element := ELEMENTS.find(Data.element_of(spell_id))
	# Airborne bolts and off-island impacts do not paint an impossible platform.
	if element < 0 or at.y > 4.0 or Vector2(at.x,at.z).length() > arena_radius + 0.15:
		return false
	if radius <= 0.0:
		var def := Data.spell(spell_id)
		radius = maxf(1.65, float(def.get("aoe", 0.0))*0.65)
	var extent := clampf(radius,0.85,4.0)
	var index := _cursor
	_cursor = (_cursor+1)%MAX_MARKS
	var mark := _slots[index]
	mark.position = Vector3(at.x,0.024+index*0.001,at.z)
	mark.scale = Vector3(extent,1.0,extent)
	mark.rotation.y = atan2(direction.x,direction.z) if direction.length_squared() > 0.01 else 0.0
	_elapsed[index] = 0.0
	_life[index] = DURATIONS[element]
	var mat := _materials[index]
	mat.set_shader_parameter("element",element)
	mat.set_shader_parameter("tint",COLORS[element])
	mat.set_shader_parameter("progress",0.0)
	mat.set_shader_parameter("intensity",0.9)
	mark.visible = true
	if floor_material:
		floor_material.set_shader_parameter("resonance_origin",Vector2(at.x,at.z))
		floor_material.set_shader_parameter("resonance_tint",COLORS[element])
		floor_material.set_shader_parameter("resonance_elapsed",0.0)
		floor_material.set_shader_parameter("resonance_strength",0.8)
		_pulse_age = 0.0
	if moss_material:
		moss_material.set_shader_parameter("gust_origin",Vector2(at.x,at.z))
		moss_material.set_shader_parameter("gust_strength",1.0)
	set_process(true)
	return true


func active_count() -> int:
	var count := 0
	for mark in _slots:
		if mark.visible: count += 1
	return count


func reset() -> void:
	for i in _slots.size():
		_slots[i].visible = false
		_life[i] = 0.0
	_pulse_age = 99.0
	if floor_material:
		floor_material.set_shader_parameter("resonance_strength",0.0)
	if moss_material:
		moss_material.set_shader_parameter("gust_strength",0.0)
	set_process(false)


func _process(delta: float) -> void:
	var any := false
	for i in _slots.size():
		if not _slots[i].visible: continue
		_elapsed[i] += delta
		if _elapsed[i] >= _life[i]:
			_slots[i].hide()
		else:
			_materials[i].set_shader_parameter("progress",_elapsed[i]/_life[i])
			any = true
	if _pulse_age < 1.7:
		_pulse_age += delta
		if floor_material:
			floor_material.set_shader_parameter("resonance_elapsed",_pulse_age)
			floor_material.set_shader_parameter("resonance_strength",0.8*maxf(0.0,1.0-_pulse_age/1.7))
		if moss_material:
			moss_material.set_shader_parameter("gust_strength",maxf(0.0,1.0-_pulse_age/1.1))
		any = any or _pulse_age < 1.7
	elif floor_material:
		floor_material.set_shader_parameter("resonance_strength",0.0)
	if not any:
		set_process(false)
