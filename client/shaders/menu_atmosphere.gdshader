shader_type canvas_item;
render_mode unshaded;
// Subtle, low-cost atmospheric overlay. The live arena remains visible between the two panels.
void fragment(){
	vec2 p=(UV-.5)*vec2(1.16,1.0);
	float vignette=smoothstep(.20,.73,length(p));
	float sides=max(1.0-smoothstep(.06,.44,UV.x),smoothstep(.60,.99,UV.x));
	float glow=.037*(.5+.5*sin(TIME*.34+UV.y*6.0));
	vec3 tint=mix(vec3(.025,.032,.052),vec3(.095,.060,.032),glow*3.0);
	COLOR=vec4(tint,.18+vignette*.29+sides*.19);
}
