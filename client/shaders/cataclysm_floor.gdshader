shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled;
uniform int mode=2;
uniform bool disk=true;
uniform vec2 extent=vec2(20.0);
float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
void fragment(){
	vec2 q=UV*2.0-1.0;
	if(disk && length(q)>.995) discard;
	vec2 p=q*extent;
	vec2 cell=floor(p*.58);vec2 f=fract(p*.58);
	float nearest=100.0,second=100.0;
	for(int x=-1;x<=1;x++){for(int y=-1;y<=1;y++){
		vec2 s=vec2(float(x),float(y));
		vec2 point=s+vec2(hash(cell+s),hash(cell+s+5.7))-f;
		float d=dot(point,point); second=min(second,max(d,nearest));nearest=min(nearest,d);
	}}
	float seam=1.0-smoothstep(.01,.11,second-nearest);
	float fleck=hash(floor(p*12.0));
	float rim=1.0-smoothstep(.0,.28,1.0-max(abs(q.x),abs(q.y)));
	if(mode==2){
		ALBEDO=mix(vec3(.22,.47,.59),vec3(.69,.90,.94),seam*.65+fleck*.2);
		ROUGHNESS=.24;METALLIC=.13;EMISSION=vec3(.045,.09,.13)*seam;
		ALPHA=.25+.33*seam+.08*rim;
	}else{
		float arc=pow(max(0.0,cos(length(p)*1.3-TIME*.75)),11.0);
		ALBEDO=mode==1?vec3(.39,.19,.61):vec3(.43,.075,.019);
		EMISSION=ALBEDO*seam*(.24+.22*arc);
		ALPHA=(.06+.26*seam)*(.6+.4*arc);
		ROUGHNESS=.95;
	}
}
