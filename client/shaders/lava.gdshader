// Molten lava: slow flowing noise, bright veins between dark crust plates. Used for the pools on the
// volcano floor and for the lava sea under it (smaller `scale` = bigger plates).
shader_type spatial;

uniform vec4 hot : source_color = vec4(1.0, 0.55, 0.12, 1.0);
uniform vec4 crust : source_color = vec4(0.16, 0.04, 0.02, 1.0);
uniform float scale = 0.7;
uniform float brightness = 3.0;
uniform float flow = 0.06;

varying vec3 wpos;

float hash(vec2 p) {
	vec3 p3 = fract(vec3(p.xyx) * 0.1031);
	p3 += dot(p3, p3.yzx + 33.33);
	return fract((p3.x + p3.y) * p3.z);
}

float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), u.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), u.x), u.y);
}

float fbm(vec2 p) {
	float v = 0.0;
	float a = 0.5;
	for (int i = 0; i < 4; i++) {
		v += noise(p) * a;
		p = p * 2.03 + vec2(1.7, 9.2);
		a *= 0.5;
	}
	return v;
}

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec2 p = wpos.xz * scale;
	vec2 warp = vec2(fbm(p + TIME * flow), fbm(p - TIME * flow * 0.8 + 5.0));
	float n = fbm(p + warp * 1.6);
	float veins = smoothstep(0.42, 0.6, n);
	float pulse = 0.85 + 0.15 * sin(TIME * 1.7 + n * 6.0);
	ALBEDO = mix(crust.rgb, hot.rgb * 0.4, veins);
	ROUGHNESS = mix(0.95, 0.4, veins);
	EMISSION = hot.rgb * pow(veins, 1.5) * brightness * pulse + crust.rgb * 0.3;
}
