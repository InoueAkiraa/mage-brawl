shader_type canvas_item;
render_mode unshaded;
uniform float clock = 0.0;
varying vec4 tint;
void vertex() { tint = COLOR; }
void fragment() {
	vec4 page = texture(TEXTURE, UV);
	// Localized glow on the armillary crystal and hourglass: no colour wash over
	// the blank reading surfaces or any of the live spell buttons.
	vec2 aspect = vec2(2.4, 1.0);
	float a = exp(-dot((UV - vec2(0.064, 0.119)) * aspect, (UV - vec2(0.064, 0.119)) * aspect) * 150.0);
	float b = exp(-dot((UV - vec2(0.946, 0.742)) * aspect, (UV - vec2(0.946, 0.742)) * aspect) * 225.0);
	float pulse = 0.65 + 0.35 * sin(clock * 1.65);
	vec3 c = page.rgb + vec3(0.18, 0.045, 0.29) * (a * pulse + b * (0.75 + 0.25 * sin(clock * 1.3 + 1.9)));
	COLOR = vec4(c, page.a) * tint;
}
