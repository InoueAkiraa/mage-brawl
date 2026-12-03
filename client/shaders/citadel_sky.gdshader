shader_type sky;
// Authored panoramic clouds with a directional, restrained sunset tint and sun disk.
uniform sampler2D panorama : source_color, filter_linear, repeat_enable;
uniform vec3 sun_direction = vec3(-0.56, 0.30, -0.78);
void sky() {
	vec3 d = normalize(EYEDIR);
	vec2 uv = vec2(atan(d.x,d.z) * 0.15915494 + 0.5, acos(clamp(d.y,-1.0,1.0)) * 0.31830989);
	vec3 color = texture(panorama,uv).rgb;
	float zenith = smoothstep(.02,.66,d.y);
	color *= mix(vec3(.79,.76,.80),vec3(.58,.56,.73),zenith);
	float align = max(dot(d,normalize(sun_direction)),0.0);
	float warm = pow(align,5.0) * exp(-abs(d.y-.12)*3.5);
	color = mix(color, color * vec3(1.32,0.87,0.69) + vec3(.05,.014,0.001), warm*.18);
	float halo = pow(align,70.0)*.17;
	color += vec3(.75,.36,.095)*halo;
	float disk = smoothstep(.9977,.9987,align);
	COLOR = mix(color, vec3(1.0,.52,.17), disk);
}
