shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// A small shared MultiMesh sways in the island's wind and bends near actual spell impacts.
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D rough_tex : filter_linear_mipmap, repeat_enable;
uniform vec2 gust_origin = vec2(0.0);
uniform float gust_strength = 0.0;
uniform float still = 0.0;

void vertex() {
	vec2 world_xz=(MODEL_MATRIX*vec4(VERTEX,1.0)).xz;
	float tip=clamp(VERTEX.y*5.0,0.0,1.0);
	float t=TIME*(1.0-still);
	float wind=sin(t*2.0+world_xz.x*.35+world_xz.y*.30)*.021;
	float gust=gust_strength*(1.0-smoothstep(0.0,6.5,length(world_xz-gust_origin)));
	VERTEX.x+=(wind+gust*.055)*tip;
	VERTEX.z+=(sin(t*1.4+world_xz.y*.6)*.014+gust*.025)*tip;
}
void fragment(){
	ALBEDO=texture(albedo_tex,UV).rgb*vec3(1.12,1.15,.86);
	NORMAL_MAP=texture(normal_tex,UV).rgb;
	NORMAL_MAP_DEPTH=.25;
	ROUGHNESS=texture(rough_tex,UV).r;
}
