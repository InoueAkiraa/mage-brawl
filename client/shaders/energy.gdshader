// Additive energy orb: colored luminous core, colored fresnel rim and scrolling 3D value noise.
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_back, fog_disabled;

uniform vec4 color : source_color = vec4(1.0, 0.45, 0.1, 1.0);
uniform float intensity : hint_range(0.0, 8.0) = 2.5;
uniform float fresnel_power : hint_range(0.2, 6.0) = 1.6;
uniform float core : hint_range(0.0, 1.0) = 0.6;
uniform float noise_scale = 3.0;
uniform float noise_speed = 2.0;
uniform float flicker : hint_range(0.0, 1.0) = 0.0;
// Fades to nothing as the surface reaches the camera (first person: blasts at your face).
uniform float near_fade = 2.0;

varying vec3 local_pos;

float hash(vec3 p) {
	p = fract(p * 0.3183099 + 0.1);
	p *= 17.0;
	return fract(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float vnoise(vec3 x) {
	vec3 i = floor(x);
	vec3 f = fract(x);
	f = f * f * (3.0 - 2.0 * f);
	return mix(
		mix(mix(hash(i), hash(i + vec3(1, 0, 0)), f.x), mix(hash(i + vec3(0, 1, 0)), hash(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(hash(i + vec3(0, 0, 1)), hash(i + vec3(1, 0, 1)), f.x), mix(hash(i + vec3(0, 1, 1)), hash(i + vec3(1, 1, 1)), f.x), f.y),
		f.z);
}

void vertex() {
	local_pos = VERTEX;
}

void fragment() {
	float fres = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), fresnel_power);
	float n = vnoise(local_pos * noise_scale + vec3(0.0, -TIME * noise_speed, TIME * 0.7));
	n = n * 0.6 + vnoise(local_pos * noise_scale * 2.3 + vec3(TIME * noise_speed, 0.0, 0.0)) * 0.4;
	float body = clamp(core * (1.0 - fres) + fres + (n - 0.4) * 0.8, 0.0, 1.0);
	vec3 c = mix(color.rgb, vec3(1.0), (1.0 - fres) * core * 0.38);
	float f = 1.0 - flicker * step(0.5, fract(sin(floor(TIME * 24.0) * 12.9898) * 43758.5453));
	float near = smoothstep(0.35, near_fade, -VERTEX.z);
	float luminance = intensity / (1.0 + intensity * 0.34);
	ALBEDO = c * (0.52 + body*0.42);
	EMISSION = c * min(luminance * 0.46, 0.95) * body * f * near;
	ALPHA = clamp((body * 0.7 + 0.045) * f * near, 0.0, 0.82);
}
