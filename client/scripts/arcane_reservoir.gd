class_name ArcaneReservoir
extends TextureRect
## A painted relic instead of a rectangular progress bar. Values remain server-driven.
var max_value: float = 100.0:
	set(v):
		max_value = maxf(v, 1.0)
		_sync()
var value: float = 100.0:
	set(v):
		value = clampf(v, 0.0, max_value)
		_sync()


func configure(mana: bool) -> void:
	texture = preload("res://assets/art/hud/mana_relic.png") if mana else preload("res://assets/art/hud/life_relic.png")
	expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	var mat := ShaderMaterial.new()
	mat.shader = preload("res://shaders/relic_vessel.gdshader")
	mat.set_shader_parameter("is_mana", mana)
	material = mat
	_sync()


func _sync() -> void:
	if material is ShaderMaterial:
		(material as ShaderMaterial).set_shader_parameter("fill", value / maxf(max_value, 1.0))
