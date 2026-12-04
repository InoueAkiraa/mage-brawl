class_name WorldFinish
extends CanvasLayer
## Single full-screen pass, before the HUD (5) and menu (10).
## SMAA/MSAA are native viewport AA; the shader adds pigment, not edge blurring.

var surface: ColorRect


func _ready() -> void:
	layer = 0
	surface = ColorRect.new()
	surface.name = "WorldTextureFinish"
	surface.mouse_filter = Control.MOUSE_FILTER_IGNORE
	surface.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var shader_mat := ShaderMaterial.new()
	shader_mat.shader = preload("res://shaders/world_finish.gdshader")
	surface.material = shader_mat
	add_child(surface)


func set_enabled(enabled: bool) -> void:
	visible = enabled
