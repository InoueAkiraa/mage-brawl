shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_opaque, cull_disabled, shadows_disabled;
// Golden dust, with a few slower petals. still freezes both when reduced motion is on.
uniform float still = 0.0;
varying float seed;

void vertex(){
	seed=INSTANCE_CUSTOM.x;
	float phase=seed*6.2831853;
	float t=TIME*(1.0-still);
	vec3 origin=MODEL_MATRIX[3].xyz;
	float petal=step(0.74,seed);
	origin.x+=sin(t*(0.22+petal*0.15)+phase)*0.9;
	origin.z+=cos(t*0.18+phase*1.17)*0.7;
	origin.y=0.55+mod(origin.y-t*(0.12+petal*0.35)+phase*3.0,5.4);
	vec3 view=(VIEW_MATRIX*vec4(origin,1.0)).xyz;
	float size=mix(1.0,2.4,petal);
	float spin=t*(0.4+petal*1.1)+phase;
	vec2 card=vec2(VERTEX.x*cos(spin)-VERTEX.y*sin(spin),VERTEX.x*sin(spin)+VERTEX.y*cos(spin))*size;
	POSITION=PROJECTION_MATRIX*vec4(view+vec3(card,0.0),1.0);
}
void fragment(){
	float radius=length(UV-.5)*2.0;
	float petal=step(0.74,seed);
	float dust=1.0-smoothstep(0.15,1.0,radius);
	float leaf=1.0-smoothstep(0.2,0.85,abs(UV.x-0.5)*2.2+abs(UV.y-0.45));
	ALBEDO=mix(vec3(0.95,0.78,0.46),vec3(0.72,0.42,0.28),petal);
	ALPHA=mix(dust*0.28,leaf*0.55,petal);
}
