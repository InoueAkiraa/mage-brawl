shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
// One instanced draw for slow, deterministic arcane motes; no particle simulation.
uniform float still = 0.0;
varying float seed;
varying float pulse;

void vertex(){
	seed=INSTANCE_CUSTOM.x;
	float phase=seed*6.2831853;
	float t=TIME*(1.0-still);
	vec3 origin=MODEL_MATRIX[3].xyz;
	origin.x+=sin(t*.52+phase)*.43;
	origin.z+=cos(t*.42+phase*1.19)*.38;
	origin.y+=sin(t*.78+phase)*.35;
	vec3 view=(VIEW_MATRIX*vec4(origin,1.0)).xyz;
	POSITION=PROJECTION_MATRIX*vec4(view+vec3(VERTEX.xy,0.0),1.0);
	pulse=.35+.65*pow(.5+.5*sin(t*1.35+phase),2.0);
}
void fragment(){
	float radius=length(UV-.5)*2.0;
	float halo=1.0-smoothstep(.05,1.0,radius);
	float core=1.0-smoothstep(.09,.33,radius);
	vec3 color=mix(vec3(.26,.82,.69),vec3(.93,.63,.24),step(.57,seed));
	ALBEDO=color;
	ALPHA=(halo*.28+core*.65)*pulse*.78;
}
