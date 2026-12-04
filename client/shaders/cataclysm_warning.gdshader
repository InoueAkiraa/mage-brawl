shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never,cull_disabled,fog_disabled;
uniform vec4 tint:source_color=vec4(1.0,.3,.08,1.0);
uniform float progress=0.0;
void fragment(){
	vec2 p=UV*2.0-1.0;
	float r=length(p);
	float a=atan(p.y,p.x);
	float inside=1.0-smoothstep(.98,1.0,r);
	float rim=1.0-smoothstep(.025,.07,abs(r-.93));
	float ticks=step(.38,cos(a*16.0))*smoothstep(.72,.78,r);
	float dial=1.0-smoothstep(.025,.06,abs(r-max(.12,progress*.9)));
	float rune=pow(max(0.0,cos(a*6.0+r*5.0)),9.0)*.16;
	float mask=inside*(max(rim,ticks*.65)+dial*.68+rune+.13+.14*progress);
	ALBEDO=tint.rgb;EMISSION=tint.rgb*.65;
	ALPHA=clamp(mask,0.0,.86);
}
