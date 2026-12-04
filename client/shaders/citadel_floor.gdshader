shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;
// Original tileable material; coordinates remain on the floor body (moving floors can reuse it).
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D rough_tex : filter_linear_mipmap, repeat_enable;
uniform float arena_radius = 34.0;
// The last confirmed impact briefly re-energizes existing engraved glyphs.
uniform vec2 resonance_origin = vec2(0.0);
uniform vec4 resonance_tint : source_color = vec4(0.2, 0.8, 0.7, 1.0);
uniform float resonance_elapsed = 0.0;
uniform float resonance_strength = 0.0;
// Large shade casters (tower, arcades, shrines, parapets). Moisture stays in their shadow joints.
uniform vec2 shade_at[12];
uniform int shade_count = 0;
varying vec3 local_pos;
varying vec3 local_normal;

float ring(float r, float at, float width) {
	return 1.0 - smoothstep(width * 0.55, width, abs(r-at));
}
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1,311.7)))*43758.5453); }
float value_noise(vec2 p) {
	vec2 i=floor(p), f=fract(p); f=f*f*(3.0-2.0*f);
	return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);
}
void vertex() { local_pos=VERTEX; local_normal=NORMAL; }
void fragment() {
	vec2 p=local_pos.xz, uv=p/5.2;
	// One sample. A per-cell offset plus a high-frequency detail breaks the repeat without a second texture fetch.
	vec2 cell=floor(uv);
	vec2 uv_j=uv+(vec2(hash(cell),hash(cell+19.0))-0.5)*0.07;
	vec3 base=texture(albedo_tex,uv_j).rgb;
	vec3 nsample=texture(normal_tex,uv_j).rgb;
	float rough_s=texture(rough_tex,uv_j).r;
	float tone=hash(cell+3.0);
	base*=vec3(0.94+0.09*tone, 0.96+0.05*tone, 0.93+0.06*hash(cell+7.0));
	float detail=value_noise(p*2.6);
	base*=0.95+0.07*detail;
	// Blue is the outward axis of the +Y normal map: low values are the mortar recess.
	float face=smoothstep(0.86,0.98,nsample.b);
	float r=length(p), a=atan(p.y,p.x), turn=a/6.2831853+0.5;
	float macro=0.5+0.5*sin(p.x*.28+sin(p.y*.19))*sin(p.y*.31);
	base*=vec3(1.02,0.97,0.91)*(0.94+macro*0.06);
	base*=mix(0.84,1.0,face);
	// Moss only in joints, inside the warning ring and in the shade of large structures.
	float rim_moss=smoothstep(arena_radius-3.4,arena_radius-1.45,r)*(1.0-smoothstep(arena_radius-1.15,arena_radius-0.62,r));
	float shade=0.0;
	for (int i=0; i<12; i++) {
		if (i>=shade_count) break;
		shade=max(shade,1.0-smoothstep(1.15,3.6,length(p-shade_at[i])));
	}
	float moss=smoothstep(.58,.84,value_noise(p*1.7))*(1.0-face)*max(rim_moss,shade*0.8);
	// Four axial promenades tie the observatory to the surrounding ruined cloisters.
	// Different stone courses make the island read as a built citadel rather than a flat disc.
	float axial=abs(sin(a*2.0-1.5707963))*r*.5;
	float path_span=smoothstep(5.0,5.8,r)*(1.0-smoothstep(28.5,30.5,r));
	float promenade=(1.0-smoothstep(1.15,1.48,axial))*path_span;
	float court=(smoothstep(12.0,12.32,r)-smoothstep(14.65,14.95,r))*.50;
	float outer_court=(smoothstep(25.9,26.2,r)-smoothstep(29.5,29.8,r))*.35;
	// Each peripheral sanctuary has its own paved precinct: the three actual destructible pieces
	// stand on a readable visual foundation rather than scattered over the same texture.
	float quadrant=.78539816+round((a-.78539816)/1.5707963)*1.5707963;
	vec2 radial_dir=vec2(cos(quadrant),sin(quadrant));
	vec2 along=p-radial_dir*27.1;
	float tangential=abs(dot(along,vec2(-radial_dir.y,radial_dir.x)));
	float axial_pad=abs(dot(along,radial_dir));
	float precinct=(1.0-smoothstep(5.35,5.60,tangential))*(1.0-smoothstep(3.40,3.65,axial_pad));
	float precinct_trim=ring(tangential,5.45,.095)*(1.0-smoothstep(3.4,3.6,axial_pad))+
		ring(axial_pad,3.50,.095)*(1.0-smoothstep(5.35,5.55,tangential));
	base=mix(base,base*vec3(.48,.56,.67),clamp(promenade*.86+court+outer_court+precinct*.68,0.0,1.0));
	float promenade_trim=ring(axial,1.48,.105)*path_span;
	float court_trim=ring(r,12.33,.055)+ring(r,14.65,.055)+ring(r,26.2,.055)+ring(r,29.5,.055);
	float center=ring(r,4.4,.095)+ring(r,4.72,.070)+ring(r,8.25,.10);
	float edge=ring(r,arena_radius-0.64,.12)+ring(r,arena_radius-1.66,.075);
	float belt=(smoothstep(8.0,8.11,r)-smoothstep(8.4,8.55,r))*0.38;
	base=mix(base,base*vec3(.62,.66,.70),belt);
	float a4=abs(sin(a*4.0));
	float compass=(1.0-smoothstep(.047,.079,a4))*smoothstep(3.0,3.4,r)*(1.0-smoothstep(4.4,5.2,r));
	float segment=fract(turn*32.0);
	float mark=ring(r,arena_radius-1.13,.16)*smoothstep(.32,.37,segment)*(1.0-smoothstep(.64,.69,segment));
	float radial_glyph=ring(r,8.25,.28)*(1.0-smoothstep(.04,.13,abs(sin(a*12.0))));
	float seal=0.0;
	float seal_glyph=0.0;
	// Decorative medallions on the inner approach and outer spawn quadrants. No gameplay effect.
	float seal_radius = abs(r-11.0)<abs(r-21.0) ? 11.0 : 21.0;
	if (abs(r-seal_radius)<2.1) {
		float angle=0.35+round((a-0.35)/1.5707963)*1.5707963;
		vec2 q=p-vec2(cos(angle),sin(angle))*seal_radius;
		float d=length(q), g=atan(q.y,q.x);
		float star=1.0-smoothstep(.04,.09,abs(sin(g*4.0)));
		seal=ring(d,1.72,.085)+ring(d,1.62,.025);
		float eye = ring(length(q*vec2(1.0,1.6)),0.39,.045);
		float dots = 1.0-smoothstep(.03,.085,abs(sin(g*4.0)));
		seal_glyph = ring(d,1.46,.032)+ring(d,.76,.031)+eye+star*smoothstep(.55,.67,d)*(1.0-smoothstep(1.1,1.40,d))+ring(d,1.30,.08)*dots;
	}
	float inlay=clamp(center+edge+compass+seal+promenade_trim*.82+court_trim*.66+precinct_trim*.85,0.0,1.0);
	float glyph=clamp(mark+radial_glyph+seal_glyph,0.0,1.0);
	if (local_normal.y < 0.6) { inlay=0.0; glyph=0.0; moss=0.0; base*=0.62; }
	base=mix(base,vec3(.18,.22,.11),moss*.5);
	// Four spawn approaches toward the tower. Traffic polishes the stone; joints stay matte.
	float spoke=abs(sin((a-0.34906585)*2.0));
	float worn=(1.0-smoothstep(0.05,0.16,spoke))*smoothstep(3.8,5.2,r)*(1.0-smoothstep(23.0,26.5,r));
	float polish=worn*(1.0-inlay);
	ALBEDO=mix(mix(base,vec3(.26,.15,.065),inlay*.9),vec3(.16,.52,.41),glyph*.88);
	ALBEDO=mix(ALBEDO,ALBEDO*vec3(1.05,1.01,0.96),polish*.35);
	ROUGHNESS=mix(mix(rough_s,0.97,1.0-face),.52,inlay*.8);
	ROUGHNESS=mix(ROUGHNESS,0.40,polish*.75);
	ROUGHNESS=mix(ROUGHNESS,0.98,moss);
	METALLIC=inlay*.34;
	NORMAL_MAP=nsample;
	NORMAL_MAP_DEPTH=1.05;
	EMISSION=vec3(.09,.36,.31)*glyph*(.28+.075*sin(TIME*1.2+radial_glyph*1.5+r*.12));
	if (resonance_strength > 0.01 && local_normal.y > 0.6) {
		float dist=length(p-resonance_origin);
		float wave=1.0-smoothstep(.25,1.7,abs(dist-resonance_elapsed*10.0));
		EMISSION+=resonance_tint.rgb*wave*glyph*resonance_strength*.8;
	}
}
