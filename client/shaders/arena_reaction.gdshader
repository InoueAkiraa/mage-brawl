shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
// Local spell traces on the original floor, not new hazards or gameplay area markers.
uniform int element = 0;
uniform vec4 tint : source_color = vec4(1.0, 0.6, 0.2, 1.0);
uniform float progress : hint_range(0.0, 1.0) = 0.0;
uniform float intensity : hint_range(0.0, 1.0) = 1.0;
uniform float arena_radius = 34.0;
varying vec2 world_xz;

float stroke(float x, float width) { return 1.0 - smoothstep(width * 0.40, width, abs(x)); }
float ring(float r, float at, float width) { return stroke(r - at, width); }
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float noise2(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);
	return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);
}
void vertex() { world_xz = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz; }
void fragment() {
	vec2 p = UV*2.0-1.0;
	float r = length(p), a = atan(p.y,p.x);
	float edge = 1.0-smoothstep(0.75,1.0,r);
	float decay = (1.0-smoothstep(0.22,1.0,progress))*smoothstep(0.0,0.045,progress+0.012);
	float n = noise2(p*7.5);
	float spokes = stroke(sin(a*6.0 + (n-0.5)*2.0 + r*2.4),0.17) * smoothstep(0.05,0.18,r);
	float trace = 0.0, patch = 0.0;
	vec3 dark = vec3(0.07,0.045,0.035);
	vec3 color = tint.rgb;
	if (element == 0) { // charred stone, fading ember fissures
		patch = (0.27+0.42*n)*edge;
		trace = spokes*(0.4+0.6*noise2(p*18.0))*(1.0-smoothstep(0.55,0.92,r));
		trace *= 0.65+0.35*sin(progress*36.0+r*12.0);
	} else if (element == 1) { // damp stone and spreading water ripples
		dark = vec3(0.06,0.18,0.29);
		patch = 0.34*edge*(0.5+0.5*n);
		trace = ring(r,0.13+progress*1.20,0.04)+ring(r,0.30+progress*0.8,0.028)*0.8+ring(r,0.50+progress*0.45,0.026)*0.65;
	} else if (element == 2) { // branching electrical scorch
		patch = 0.24*edge*n;
		trace = stroke(sin(a*4.0 + (n-0.5)*4.8 + r*5.0),0.17) * smoothstep(0.05,0.24,r);
		trace *= 0.7+0.3*sin(progress*48.0+r*15.0);
	} else if (element == 3) { // stone fractures
		dark = vec3(0.24,0.16,0.105);
		patch = 0.44*edge*(0.5+0.5*n);
		trace = spokes*0.95+ring(r,0.50+0.16*n,0.039)*0.6;
		color = vec3(0.065,0.037,0.022);
	} else if (element == 4) { // six-point crystalline frost
		dark = vec3(0.42,0.67,0.83);
		patch = 0.26*edge*(0.5+0.5*n);
		float branches = stroke(sin(a*3.0),0.075)*smoothstep(0.10,0.2,r);
		trace = branches + ring(r,0.27+0.16*abs(sin(a*3.0)),0.026)+ring(r,0.54+0.16*abs(sin(a*3.0)),0.024);
	} else if (element == 5) { // gravity: inward collapsing spiral
		dark = vec3(0.14,0.035,0.25);
		patch = 0.29*edge;
		trace = stroke(sin(a*3.0+r*14.0+progress*16.0),0.10)*smoothstep(0.08,0.3,r)+ring(r,0.82-progress*0.62,0.035);
	} else if (element == 6) { // wind sweeps dust along the travel direction
		dark = vec3(0.31,0.36,0.31);
		patch = 0.14*edge*n;
		trace = stroke(sin(p.x*15.0+p.y*p.y*5.0-progress*17.0),0.15)*(1.0-smoothstep(0.18,0.80,abs(p.x)));
		trace *= smoothstep(-0.7,0.0,p.y);
	} else if (element == 7) { // light: a restrained radiant star
		dark = vec3(0.39,0.29,0.14);
		patch = 0.12*edge;
		trace = ring(r,0.22+progress*0.65,0.032)+stroke(sin(a*4.0),0.065)*smoothstep(0.2,0.4,r);
	} else { // crystal cascade — teal diamonds and outward resonance
		dark = vec3(0.06,0.26,0.24);
		patch = 0.20*edge*n;
		trace = ring(abs(p.x)+abs(p.y),0.20+progress*0.95,0.034)+ring(r,0.52+progress*0.48,0.03);
	}
	trace = clamp(trace,0.0,1.0)*edge;
	float inside = 1.0-smoothstep(arena_radius-0.18,arena_radius,length(world_xz));
	ALBEDO = mix(dark,color,trace);
	ALPHA = clamp(patch + trace*0.64,0.0,0.72)*decay*inside*intensity;
	EMISSION = color*trace*0.18*decay*intensity;
}
