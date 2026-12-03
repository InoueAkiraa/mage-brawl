// Gravitational lens: a sphere that bends what is behind it toward its center
// and tints the rim. Reads the screen texture, so it renders in the transparent pass.
shader_type spatial;
render_mode unshaded, depth_draw_never, cull_back, fog_disabled, shadows_disabled;

uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;
uniform float strength : hint_range(0.0, 0.3) = 0.07;
uniform vec4 tint : source_color = vec4(0.62, 0.3, 1.0, 1.0);
uniform float rim_glow : hint_range(0.0, 4.0) = 1.6;

void fragment() {
	float facing = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	float rim = 1.0 - facing;
	// View-space normal points away from the center on screen: sample against it to pull inward.
	vec2 dir = NORMAL.xy;
	float swirl = sin(TIME * 3.0 + rim * 12.0) * 0.15;
	dir = mat2(vec2(cos(swirl), sin(swirl)), vec2(-sin(swirl), cos(swirl))) * dir;
	vec2 uv = SCREEN_UV + dir * strength * facing * facing;
	vec3 col = textureLod(screen_tex, uv, 0.0).rgb * mix(0.35, 1.0, rim);
	col += tint.rgb * pow(rim, 3.0) * rim_glow;
	ALBEDO = col;
}
