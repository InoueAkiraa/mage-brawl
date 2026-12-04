shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never, cull_back, shadows_disabled;
uniform vec4 tint : source_color = vec4(1.0, 0.45, 0.15, 1.0);
uniform int element = 0;
uniform float strength : hint_range(0.0, 1.0) = 0.0;
varying vec3 local_pos;

void vertex(){ local_pos = VERTEX; }
void fragment(){
	float rim = pow(1.0-clamp(abs(dot(normalize(NORMAL),normalize(VIEW))),0.0,1.0),2.4);
	vec3 p = local_pos;
	float jagged = sin(p.y*15.0 + floor(p.x*7.0+p.z*5.0)*1.72 + sin(p.z*15.0)*0.8);
	float fracture = 1.0-smoothstep(0.035,0.15,abs(jagged));
	if (element == 1 || element == 6) {
		fracture = 1.0-smoothstep(0.04,0.22,abs(sin(p.y*13.0+sin(p.x*7.0+p.z*7.0+TIME*2.0))));
	} else if (element == 4) {
		float crystal=min(abs(sin(dot(p,vec3(13.0,17.0,7.0)))),abs(sin(dot(p,vec3(-13.0,17.0,7.0)))));
		fracture=1.0-smoothstep(0.025,0.17,crystal);
	} else if (element == 5 || element == 7 || element == 8) {
		fracture=1.0-smoothstep(0.05,0.22,abs(sin(length(p.xz)*18.0+p.y*3.0-TIME*3.0)));
	}
	ALBEDO = tint.rgb;
	ALPHA = strength*(0.06+0.24*rim+0.15*fracture);
	EMISSION = tint.rgb*strength*fracture*0.17;
}
