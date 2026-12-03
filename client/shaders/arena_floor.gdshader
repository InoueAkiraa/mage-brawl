// Arena floor: stone tiles with grout, pulsing rune lines and a darkened rim.
// Discs get radial tiles and rune circles; boxes (ice floes, bridges) a grid with a rune border.
// The pattern is computed in the floor's own XZ, so it needs no textures and moves with moving floors.
shader_type spatial;

uniform vec4 stone_a : source_color = vec4(0.40, 0.38, 0.46, 1.0);
uniform vec4 stone_b : source_color = vec4(0.30, 0.29, 0.36, 1.0);
uniform vec4 rune_color : source_color = vec4(0.35, 0.75, 1.0, 1.0);
uniform float arena_radius = 22.0;
uniform float tile_size = 2.2;
uniform bool is_box = false;
uniform vec2 half_size = vec2(5.0, 5.0);

varying vec3 lpos;

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

void vertex() {
	lpos = VERTEX;
}

void fragment() {
	vec2 p = lpos.xz;
	float pulse = 0.75 + 0.25 * sin(TIME * 1.4);
	vec3 col;
	float glow;
	if (is_box) {
		vec2 cell = floor(p / tile_size);
		col = mix(stone_a.rgb, stone_b.rgb, hash(cell));
		vec2 f = fract(p / tile_size);
		float grout = smoothstep(0.0, 0.05, f.x) * smoothstep(1.0, 0.95, f.x)
			* smoothstep(0.0, 0.05, f.y) * smoothstep(1.0, 0.95, f.y);
		col *= mix(0.5, 1.0, grout);
		float to_edge = min(half_size.x - abs(p.x), half_size.y - abs(p.y));
		float rune = smoothstep(0.1, 0.0, abs(to_edge - 0.8));
		float edge = smoothstep(0.25, 0.05, to_edge);
		col *= 1.0 - smoothstep(1.5, 0.0, to_edge) * 0.45;
		glow = rune * pulse + edge * 1.5;
	} else {
		float r = length(p);
		float turn = atan(p.y, p.x) / 6.2831853 + 0.5;
		float ring_i = floor(r / tile_size);
		float segs = 6.0 + ring_i * 5.0;
		float seg_i = floor(turn * segs);
		col = mix(stone_a.rgb, stone_b.rgb, hash(vec2(ring_i, seg_i)));
		float fr = fract(r / tile_size);
		float fa = fract(turn * segs);
		float grout = smoothstep(0.0, 0.05, fr) * smoothstep(1.0, 0.95, fr)
			* smoothstep(0.0, 0.04, fa) * smoothstep(1.0, 0.96, fa);
		col *= mix(0.5, 1.0, grout);
		float rune = smoothstep(0.12, 0.0, abs(r - arena_radius * 0.8)) + smoothstep(0.1, 0.0, abs(r - arena_radius * 0.42))
			+ smoothstep(0.1, 0.0, abs(r - arena_radius * 0.12));
		float glyphs = step(0.55, fract(turn * 48.0 + TIME * 0.015)) * smoothstep(0.45, 0.0, abs(r - arena_radius * 0.77));
		float edge = smoothstep(arena_radius - 0.25, arena_radius - 0.05, r);
		col *= 1.0 - smoothstep(arena_radius - 2.0, arena_radius, r) * 0.45;
		glow = (rune + glyphs * 0.4) * pulse + edge * 1.5;
	}
	ALBEDO = col;
	ROUGHNESS = 0.9;
	EMISSION = rune_color.rgb * glow;
}
