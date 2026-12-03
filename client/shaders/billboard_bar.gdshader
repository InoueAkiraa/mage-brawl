// Billboarded health bar drawn on a QuadMesh. `fill` is an instance uniform, so every
// wizard shares one material: set it with set_instance_shader_parameter("fill", v).
shader_type spatial;
render_mode unshaded, depth_test_disabled, cull_disabled, shadows_disabled;

instance uniform float fill = 1.0;
instance uniform vec4 fill_color : source_color = vec4(0.35, 1.0, 0.45, 1.0);
uniform vec4 bg_color : source_color = vec4(0.02, 0.02, 0.04, 0.75);

void vertex() {
	// Face the camera, keep the node's world position and scale.
	MODELVIEW_MATRIX = VIEW_MATRIX * mat4(
		INV_VIEW_MATRIX[0] * length(MODEL_MATRIX[0].xyz),
		INV_VIEW_MATRIX[1] * length(MODEL_MATRIX[1].xyz),
		INV_VIEW_MATRIX[2],
		MODEL_MATRIX[3]);
}

void fragment() {
	vec2 uv = UV;
	bool inner = uv.x > 0.03 && uv.x < 0.97 && uv.y > 0.16 && uv.y < 0.84;
	float t = (uv.x - 0.03) / 0.94;
	if (inner && t <= fill) {
		ALBEDO = fill_color.rgb * (1.1 - uv.y * 0.35);
		ALPHA = 1.0;
	} else {
		ALBEDO = bg_color.rgb;
		ALPHA = bg_color.a;
	}
}
