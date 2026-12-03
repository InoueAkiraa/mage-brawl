// Ground ring on a PlaneMesh: shockwaves (animate `progress`), zone circles (`fill`, `swirl`)
// and the aim reticle. Additive, unlit, never writes depth.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, fog_disabled;

uniform vec4 color : source_color = vec4(0.4, 0.8, 1.0, 1.0);
uniform float intensity : hint_range(0.0, 8.0) = 2.0;
uniform float progress : hint_range(0.0, 1.0) = 1.0;
uniform float thickness : hint_range(0.0, 0.5) = 0.08;
uniform float fill : hint_range(0.0, 1.0) = 0.0;
uniform float swirl : hint_range(0.0, 4.0) = 0.0;
uniform float fade : hint_range(0.0, 1.0) = 1.0;

void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	float inside = 1.0 - smoothstep(0.98, 1.0, r);
	float ring = smoothstep(thickness, 0.0, abs(r - progress * 0.98));
	float ang = atan(p.y, p.x);
	float stripes = swirl > 0.0 ? 0.5 + 0.5 * sin(ang * 5.0 + r * 9.0 * swirl - TIME * 5.0) : 1.0;
	float inner = fill * stripes * smoothstep(1.0, 0.15, r) * step(r, progress);
	float mask = clamp((ring + inner) * inside * fade, 0.0, 1.0);
	ALBEDO = color.rgb * 0.92;
	EMISSION = color.rgb * min(intensity * 0.24, 0.78) * mask;
	ALPHA = mask * 0.84;
}
