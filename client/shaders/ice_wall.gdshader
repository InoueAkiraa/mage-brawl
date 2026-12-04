shader_type spatial;
render_mode cull_back;
uniform vec4 crystal:source_color=vec4(.20,.53,.72,1.0);
uniform float integrity:hint_range(0.0,1.0)=1.0;
varying vec3 local_p;
float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
void vertex(){local_p=VERTEX;}
void fragment(){
	// Faceted cloudy ice with veins, frost and progressively brighter fractures.
	vec2 p=local_p.xy*vec2(3.8,2.7)+local_p.z*1.4;
	vec2 cell=floor(p),f=fract(p);
	float nearest=100.0,second=100.0,id=0.0;
	for(int x=-1;x<=1;x++){for(int y=-1;y<=1;y++){
		vec2 offset=vec2(float(x),float(y));
		vec2 o=offset+vec2(hash(cell+offset),hash(cell+offset+9.3))-f;
		float d=dot(o,o);
		if(d<nearest){id=hash(cell+offset+3.1);}
		second=min(second,max(nearest,d));nearest=min(nearest,d);
	}}
	float fracture=1.0-smoothstep(.012,.065+(.1*(1.0-integrity)),second-nearest);
	float facet=clamp(id*.72+nearest*.21,0.0,1.0);
	float fresnel=pow(1.0-max(dot(normalize(NORMAL),normalize(VIEW)),0.0),2.0);
	float cloud=.5+.5*sin(local_p.y*12.0+sin(local_p.x*7.0+local_p.z*5.0)*1.6);
	vec3 deep=crystal.rgb*vec3(.36,.61,.78);
	vec3 frost=vec3(.64,.89,.97);
	ALBEDO=mix(deep,frost,facet*.58+cloud*.14+fresnel*.16);
	ALBEDO=mix(ALBEDO,frost,fracture*(.42+.38*(1.0-integrity)));
	EMISSION=crystal.rgb*(.07+.14*fracture+.05*fresnel);
	ROUGHNESS=.29+.32*cloud;
	METALLIC=.10;
	SPECULAR=.62;
}
