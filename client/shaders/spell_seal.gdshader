shader_type canvas_item;
render_mode unshaded;
// Real spell painting inside an octagonal talisman. Readiness sweeps radially.
uniform vec4 accent : source_color = vec4(1.0);
uniform float cooldown : hint_range(0.0, 1.0) = 0.0;
uniform bool selected = false;
varying vec4 tint;
void vertex() { tint = COLOR; }
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	vec2 q = abs(p);
	float oct = max(max(q.x, q.y), (q.x + q.y) * 0.70710678);
	float mask = 1.0 - smoothstep(0.94, 0.99, oct);
	vec4 img = texture(TEXTURE, UV);
	float angle = fract(atan(p.x, -p.y) / 6.2831853 + 1.0);
	float active = step(0.002, cooldown);
	float covered = (1.0 - smoothstep(cooldown - 0.010, cooldown + 0.010, angle)) * active;
	vec3 c = mix(img.rgb, img.rgb * 0.24, covered);
	float rim = smoothstep(0.86, 0.96, oct) * mask;
	c = mix(c, accent.rgb, rim * (selected ? 0.57 : 0.13));
	float cursor = (1.0 - smoothstep(0.0, 0.016, abs(angle - cooldown))) * active * rim;
	c += accent.rgb * cursor * 0.44;
	COLOR = vec4(c, img.a * mask) * tint;
}
