shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled;
// Original geometric sigils. All eight schools get distinct angular marks without textures.
uniform vec4 tint : source_color = vec4(.4,.85,.8,1.0);
uniform float progress : hint_range(0.0,1.0)=0.0;
uniform float style = 0.0;
uniform float gain = .85;
float circle_line(float r,float a,float w){return 1.0-smoothstep(w*.48,w,abs(r-a));}
void fragment(){
	vec2 p=UV*2.0-1.0;
	float r=length(p), a=atan(p.y,p.x);
	float opening = smoothstep(0.0,.19,progress);
	float fade = opening*(1.0-smoothstep(.57,1.0,progress));
	float band = circle_line(r,.85,.016)+circle_line(r,.68,.012)+circle_line(r,.35,.010);
	float sides=4.0+mod(style,5.0);
	float angle=a+style*.33+progress*.22;
	float points=1.0-smoothstep(.045,.12,abs(sin(angle*sides)));
	float spokes=points*smoothstep(.35,.40,r)*(1.0-smoothstep(.64,.68,r));
	float rune=points*(circle_line(r,.77,.04)+circle_line(r,.52,.015));
	float pulse=circle_line(r,mix(.10,.94,progress),.035)*.65;
	float near=smoothstep(.35,.95,-VERTEX.z);
	ALBEDO=tint.rgb*min(band+spokes+rune+pulse,1.0)*fade*gain*near;
}
