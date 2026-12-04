shader_type spatial;
render_mode diffuse_burley, cull_disabled;
uniform sampler2D fabric_tex : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D emblem_tex : source_color, filter_linear_mipmap;
uniform float gust = 0.0;
uniform float still = 0.0;
varying float cloth_height;

void vertex(){
	cloth_height=UV.y;
	float anchored=UV.y*UV.y;
	float t=TIME*(1.0-still);
	VERTEX.z+=(sin(t*2.3+UV.x*4.5+UV.y*2.2)*.038+
		gust*sin(t*9.0+UV.y*5.0)*.071)*anchored;
	VERTEX.x+=sin(t*1.15+UV.y*3.5)*.018*anchored;
}
void fragment(){
	vec2 uv=UV;
	float torn=0.92+0.07*abs(sin(uv.x*12.0))-.05*step(.78,uv.x);
	if(uv.y>torn){discard;}
	vec3 fabric=texture(fabric_tex,uv*vec2(3.0,4.0)).rgb*vec3(.25,.12,.33);
	float gold_line=1.0-smoothstep(.017,.031,abs(min(uv.x,1.0-uv.x)-.08));
	float hem=1.0-smoothstep(.012,.025,abs(uv.y-.83));
	fabric=mix(fabric,vec3(.56,.35,.14),clamp(gold_line*.75+hem*.7,0.0,1.0));
	vec2 mark_uv=(uv-vec2(.13,.19))/vec2(.74,.38);
	if(all(greaterThanEqual(mark_uv,vec2(0.0)))&&all(lessThanEqual(mark_uv,vec2(1.0)))){
		vec4 mark=texture(emblem_tex,mark_uv);
		fabric=mix(fabric,mark.rgb*.68,mark.a*.8);
	}
	ALBEDO=fabric;
	ROUGHNESS=.91;
}
