shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_opaque, shadows_disabled;
// A thread of water under the lip. It fades before it reaches the play disc.
uniform float still = 0.0;

void vertex(){
	float t=TIME*(1.0-still);
	VERTEX.x+=sin(t*0.7+UV.y*4.0)*0.08*UV.y;
}
void fragment(){
	float t=TIME*(1.0-still);
	float column=1.0-smoothstep(0.08,0.42,abs(UV.x-0.5));
	float fall=1.0-smoothstep(0.15,0.92,UV.y);
	float mist=smoothstep(0.55,1.0,UV.y);
	float streak=0.55+0.45*sin(UV.y*18.0-t*1.4);
	ALBEDO=mix(vec3(0.72,0.84,0.9),vec3(0.86,0.9,0.95),mist);
	ALPHA=column*fall*streak*0.22+mist*column*0.08;
}
