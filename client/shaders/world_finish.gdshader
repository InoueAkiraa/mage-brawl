shader_type canvas_item;
render_mode unshaded, blend_disabled;
// The 3D scene only is copied. CanvasLayer ordering keeps the HUD and text sharp.
uniform sampler2D world_screen : hint_screen_texture, repeat_disable, filter_linear;
uniform float grain_amount : hint_range(0.0, 0.08) = 0.036;
uniform float pigment_amount : hint_range(0.0, 0.5) = 0.21;
uniform float vignette_amount : hint_range(0.0, 0.2) = 0.025;

float grain_hash(vec2 p) {
	vec3 q = fract(vec3(p.xyx) * 0.1031);
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}
void fragment() {
	vec3 scene = texture(world_screen, SCREEN_UV).rgb;
	// Preserve each map's own hue and exposure. A gentle pigment-like tonal curve,
	// stable fine/coarse paper grain and dither keep flat, low-poly faces tactile.
	float luma = dot(scene, vec3(0.2126, 0.7152, 0.0722));
	vec2 px = floor(SCREEN_UV / SCREEN_PIXEL_SIZE);
	float fine = grain_hash(px) - 0.5;
	float coarse = grain_hash(floor(px * 0.56) + vec2(19.0, 89.0)) - 0.5;
	// A fine, stable stipple evokes the tooth of painted paper without moving the image.
	float stipple = mod(px.x + 2.0 * px.y, 4.0) / 3.0 - 0.5;
	float grain = fine * 0.57 + coarse * 0.35 + stipple * 0.08;
	float midtone = 0.50 + 0.5 * (1.0 - abs(luma * 2.0 - 1.0));
	vec3 pigment = floor(scene * 48.0 + 0.5 + grain * 0.75) / 48.0;
	vec3 c = mix(scene, pigment, pigment_amount);
	c += grain * grain_amount * midtone;
	// Barely visible optical falloff, not a global dark-fantasy colour grade.
	float edge = smoothstep(0.24, 0.72, length((SCREEN_UV - 0.5) * vec2(1.0, 0.92)));
	c *= 1.0 - edge * vignette_amount;
	COLOR = vec4(clamp(c, 0.0, 1.0), 1.0);
}
