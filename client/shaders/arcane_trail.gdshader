shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, fog_disabled;
// Two crossed, low-poly ribbons behind moving projectiles. No screen reads or per-frame mesh rebuilding.
uniform vec4 tint : source_color = vec4(1.0,0.6,0.2,1.0);
uniform float style = 0.0;
uniform float gain = 0.85;
void fragment() {
	float along = UV.y;
	float center = abs(UV.x*2.0-1.0);
	float width = mix(.08,.75,pow(along,.65));
	float wave = sin(along*12.0 - TIME*8.0 + style*.67)*.10;
	float body = 1.0-smoothstep(width*.32,width,abs(center+wave*(1.0-along)));
	float pulse = .72+.28*sin(along*(15.0+style*1.8)-TIME*(5.0+style*.6));
	float endfade = smoothstep(.0,.32,along)*(1.0-smoothstep(.90,1.0,along));
	float filament = (1.0-smoothstep(.02,.11,center))*pulse;
	float near = smoothstep(.35,1.2,-VERTEX.z);
	ALBEDO = tint.rgb*(body*.65+filament*.35)*gain*endfade*near;
}
