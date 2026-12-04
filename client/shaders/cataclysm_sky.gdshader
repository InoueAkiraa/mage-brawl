shader_type sky;
// Temporary, original celestial phenomena. Static radiance; animated weather is separate geometry.
uniform int mode = 0;
uniform sampler2D panorama : source_color, filter_linear, repeat_enable;
uniform bool painted = true;
uniform vec4 base_top : source_color = vec4(0.08,0.11,0.20,1.0);
uniform vec4 base_horizon : source_color = vec4(0.42,0.27,0.36,1.0);
float hash(vec2 q){return fract(sin(dot(q,vec2(127.1,311.7)))*43758.5453);}
float noise2(vec2 p){
	vec2 i=floor(p),f=fract(p); f=f*f*(3.0-2.0*f);
	return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);
}
float clouds(vec2 p){
	return noise2(p)*.57+noise2(p*2.03+vec2(9.3,6.1))*.26+noise2(p*4.19)*.12+noise2(p*8.31)*.05;
}
void sky(){
	vec3 d=normalize(EYEDIR);
	vec2 uv=vec2(atan(d.x,d.z)*.15915494+.5,acos(clamp(d.y,-1.0,1.0))*.31830989);
	vec3 old=painted?texture(panorama,uv).rgb:mix(base_horizon.rgb,base_top.rgb,smoothstep(0.0,.75,d.y));
	float zen=smoothstep(-.14,.8,d.y);
	float cloud=clouds(vec2(d.x,d.z)*3.7/(.43+abs(d.y))+vec2(2.1,5.8));
	vec3 c;
	if(mode==0){
		// Ashen storm fronts, orange-hot cracks in the cloud bank, luminous meteor stream.
		vec3 low=mix(vec3(.16,.028,.025),vec3(.58,.12,.028),smoothstep(.42,.72,cloud));
		float seam=pow(max(0.0,1.0-abs(cloud-.55)*7.0),4.0)*smoothstep(-.12,.15,d.y);
		c=mix(low,vec3(.045,.017,.045),zen*.67)+vec3(1.05,.24,.025)*seam*.68;
		for(int i=0;i<16;i++){
			float h=hash(vec2(float(i),5.5));
			vec2 p=uv-vec2(h,.075+hash(vec2(float(i),9.1))*.4);
			p.x=mod(p.x+.5,1.0)-.5;
			float l=clamp(dot(p,vec2(-.68,.73)),0.0,.032+h*.052);
			float streak=exp(-pow(length(p-vec2(-.68,.73)*l)*300.0,2.0))*(1.0-l/.091);
			c+=vec3(1.9,.45,.075)*max(streak,0.0);
		}
	}else if(mode==1){
		vec3 axis=normalize(vec3(-.38,.44,-.81));
		float angle=acos(clamp(dot(d,axis),-1.0,1.0));
		float neb=clouds(vec2(uv.x*9.0,uv.y*8.0));
		c=mix(vec3(.026,.019,.096),vec3(.33,.105,.48),smoothstep(.26,.82,neb))*(.72+.48*(1.0-zen));
		float halo=exp(-abs(angle-.225)*35.0);
		float disk=1.0-smoothstep(.215,.226,angle);
		c+=vec3(.77,.36,1.22)*halo*.95;
		c=mix(c,vec3(.005,.003,.022),disk);
		float bands=pow(max(0.0,cos((angle-.23)*65.0)),12.0)*(1.0-smoothstep(.45,.92,angle))*smoothstep(.25,.29,angle);
		c+=vec3(.37,.18,.85)*bands*.45;
		float stars=step(.996,hash(floor(uv*vec2(1200,620))))*smoothstep(.0,.16,d.y);
		c+=vec3(.72,.75,.99)*stars;
	}else{
		float band=exp(-pow((d.y-.25-.15*sin(uv.x*37.0)-.04*sin(uv.x*92.0))*8.0,2.0));
		float aurora=band*(.46+.54*clouds(uv*vec2(31,9)));
		c=mix(vec3(.044,.12,.20),vec3(.28,.46,.58),smoothstep(.25,.76,cloud));
		c=mix(c,vec3(.45,.67,.77),pow(1.0-zen,2.0)*.55);
		c+=aurora*vec3(.22,.85,.69)*.62;
		float moon=dot(d,normalize(vec3(.28,.49,-.82)));
		c+=vec3(.75,.91,1.0)*(smoothstep(.9935,.9945,moon)*.75+exp(-abs(acos(clamp(moon,-1.0,1.0))-.24)*70.0)*.35);
	}
	COLOR=mix(old*.55,c,.88);
}
