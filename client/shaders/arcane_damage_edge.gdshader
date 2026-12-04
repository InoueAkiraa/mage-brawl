shader_type canvas_item;
render_mode unshaded;
varying vec4 tint;
void vertex() { tint = COLOR; }
void fragment() {
	vec2 q = abs(UV * 2.0 - 1.0);
	float edge = smoothstep(0.46, 1.14, length(q * vec2(0.94, 0.86)));
	COLOR = vec4(tint.rgb, tint.a * edge);
}
