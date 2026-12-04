shader_type canvas_item;
render_mode unshaded;
uniform float clock = 0.0;
// 1.0 preserves the standalone showcase; the game composites this over its real 3D arena.
uniform float opacity : hint_range(0.0, 1.0) = 1.0;
float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}
float noise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    vec2 u = f*f*(3.0-2.0*f);
    return mix(mix(hash(i), hash(i+vec2(1,0)),u.x),
               mix(hash(i+vec2(0,1)), hash(i+vec2(1,1)),u.x),u.y);
}
float fbm(vec2 p) {
    return noise(p)*0.55 + noise(p*2.03)*0.28 + noise(p*4.17)*0.12+noise(p*8.3)*0.05;
}
void fragment() {
    vec2 uv = UV;
    vec2 p = (uv-vec2(0.5,0.36))*vec2(1.7,1.0);
    float halo = exp(-dot(p,p)*6.2);
    float fog = fbm(uv*5.0 + vec2(clock*0.017, -clock*0.011));
    float mist = smoothstep(0.31,0.78,fog);
    vec3 c = mix(vec3(0.025,0.018,0.052), vec3(0.132,0.064,0.22), halo);
    c += vec3(0.12,0.055,0.22)*mist*halo;
    float edge = smoothstep(0.2,0.85,length((uv-0.5)*vec2(0.9,1.0)));
    c *= 1.0-edge*0.65;
    float grain = (hash(floor(uv*vec2(1280.0,720.0)))-0.5)*0.013;
    COLOR = vec4(c+grain,opacity);
}
