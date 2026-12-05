#ifndef BRAWL_ARCANO_RITUAL_SKY_EFFECT
#define BRAWL_ARCANO_RITUAL_SKY_EFFECT
// Shared by the actual skybox and the opaque-depth far-sky reconstruction.
// The authority supplies normalized -sun.forward and absolute ritual time.
// No camera-local streaks, wall-clock drift, or displaced light source.
float4 _ArcaneRitualSky; // style, envelope, time since herald, active
float4 _ArcaneRitualSourceDir;
float RitualHash(float2 q){return frac(sin(dot(q,float2(127.1,311.7)))*43758.5453);}
float RitualNoise(float2 p){
    float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(RitualHash(i),RitualHash(i+float2(1,0)),f.x),
                lerp(RitualHash(i+float2(0,1)),RitualHash(i+float2(1,1)),f.x),f.y);
}
float RitualCloud(float2 p){return RitualNoise(p)*.64+RitualNoise(p*2.11+float2(7.3,2.8))*.36;}
half3 ArcaneRitualSky(half3 baseSky,float3 worldDir){
    UNITY_BRANCH if(_ArcaneRitualSky.x<.5||_ArcaneRitualSky.y<.001)return baseSky;
    float3 d=normalize(worldDir);
    float3 source=normalize(_ArcaneRitualSourceDir.xyz+float3(0,.0001,0));
    float t=_ArcaneRitualSky.z,w=saturate(_ArcaneRitualSky.y);
    float lon=atan2(d.z,d.x),lat=asin(clamp(d.y,-1,1));
    float angle=acos(clamp(dot(d,source),-1,1));
    // Azimuth measured around the actual celestial source, even near a pole.
    float3 tangent=normalize(cross(source,abs(source.y)>.94?float3(0,0,1):float3(0,1,0)));
    float3 normal=cross(source,tangent);
    float polar=atan2(dot(d,normal),dot(d,tangent));
    float high=smoothstep(-.10,.42,d.y);
    float horizon=exp(-abs(d.y+.01)*5.3);
    float2 p=float2(d.x*3.2+d.y*1.15,d.z*3.2-d.y*2.1);
    float cloud=RitualCloud(p*2.0+float2(t*.035,-t*.023));
    half luminance=dot(baseSky,half3(.2126,.7152,.0722));
    half3 altered=baseSky;
    if(_ArcaneRitualSky.x<1.5){
        // A broken solar crown and a long incandescent rift. Ash silhouettes
        // move beneath the rift instead of painting every pixel orange.
        float turbulence=RitualCloud(p*3.1+float2(-t*.058,t*.025));
        float basalt=smoothstep(.37,.69,cloud*.64+turbulence*.36);
        half3 upper=lerp(half3(.065,.014,.041),half3(.31,.053,.056),turbulence);
        half3 lower=half3(.47,.155,.070)+baseSky*.24;
        altered=lerp(lower,upper,high*.92);
        altered=lerp(altered,half3(.034,.018,.038)+baseSky*.11,basalt*.78);
        float scar=.24+.16*sin(2*lon+.7)+.06*sin(5*lon-t*.09)+.12*(turbulence-.5);
        float wound=exp(-abs(lat-scar)*12.0);
        float seam=exp(-abs(lat-scar-.055*sin(lon*11+t*.24))*45.0);
        float broken=smoothstep(.30,.72,turbulence+.20*sin(lon*6.0-t*.12));
        altered+=half3(.87,.16,.027)*wound*(.25+.75*broken);
        altered+=half3(2.9,.72,.095)*seam*broken*.82;
        float crown=exp(-abs(angle-(.14+.018*sin(polar*9+t*.32)))*24);
        float flare=pow(saturate(.5+.5*sin(polar*17+cloud*4+t*.5)),4);
        altered+=half3(2.8,.91,.18)*crown*(.58+.42*flare);
        altered=lerp(altered,baseSky*.76,(1-smoothstep(0,.12,angle))*.53);
        altered+=half3(.53,.12,.025)*horizon*(.48+.52*cloud);
    }else if(_ArcaneRitualSky.x<2.5){
        // Source-centred eclipse: hard umbral disc, hot irregular corona and
        // concentric gravitational waves. Dark indigo sky still has depth.
        float nebula=RitualCloud(p*3.15+float2(.51-t*.024,t*.043));
        altered=baseSky*.075+half3(.017,.012,.067)+half3(.22,.075,.43)*pow(saturate(nebula*1.27-.12),2);
        altered+=half3(.14,.064,.25)*horizon;
        float2 starGrid=float2(lon/(2*PI)+.5,lat/PI+.5)*float2(176,90);
        float2 cell=floor(starGrid);
        float h=RitualHash(cell),h2=RitualHash(cell+float2(13,27));
        float2 delta=frac(starGrid)-(.22+.56*float2(h,h2));
        float starSize=lerp(.025,.10,h2*h2);
        float aa=max(.015,length(fwidth(starGrid))*.38);
        float star=(1-smoothstep(starSize,starSize+aa,length(delta)))*step(.82,h);
        altered+=half3(.84,.65,1.18)*star*high*(.74+.26*sin(t*.82+h*19));
        float discRadius=.22;
        float coronaRadius=discRadius+.009*sin(9*polar+cloud*3-t*.18);
        float rim=exp(-abs(angle-coronaRadius)*100);
        float plasma=exp(-abs(angle-discRadius-.032)*26)*(.25+.75*pow(saturate(.5+.5*sin(polar*19+nebula*7-t*.65)),2));
        float shadow=1-smoothstep(discRadius-.005,discRadius+.008,angle);
        altered=lerp(altered,half3(.0015,.001,.012),shadow*.997);
        altered+=half3(1.9,.85,3.9)*rim+half3(.64,.16,1.58)*plasma;
        float phase=frac(t*.13+.63);
        float ro=(angle-.31-phase*.83)*34;
        float ripple=exp(-abs(ro))*saturate(1.4-angle)*(.38+.62*sin(3*polar+cloud*2)*sin(3*polar+cloud*2));
        float orbit=exp(-abs(angle-.49-.038*sin(polar*5+cloud*2+t*.23))*53);
        altered+=half3(.30,.11,.63)*ripple+half3(.40,.16,.87)*orbit*.55;
    }else{
        // Frostbite sky: a clear moonlike source, thick prismatic air, and
        // aurora curtains made of stretched striations with separate folds.
        float veils=RitualCloud(p*2.85+float2(-t*.021,t*.055));
        half3 night=half3(.035,.13,.22)+baseSky*.10;
        half3 pearlescent=half3(.31,.55,.65)+luminance*half3(.09,.13,.16);
        altered=lerp(pearlescent,night,high*.82);
        altered+=half3(.08,.18,.22)*cloud*.53;
        float drape=.27+.15*sin(lon*2+.24*sin(t*.12))+.06*sin(lon*7-veils);
        float lower=exp(-abs(lat-drape)*22);
        float top=smoothstep(drape-.13,drape+.03,lat)*(1-smoothstep(drape+.17,drape+.43,lat));
        float ribs=.28+.72*pow(saturate(.5+.5*sin(lon*39+veils*9+t*.20)),3);
        float second=exp(-abs(lat-drape-.16-.045*sin(lon*4+t*.13))*21);
        altered+=half3(.20,1.02,.67)*lower*(.63+.37*ribs);
        altered+=half3(.12,.51,.62)*top*ribs;
        altered+=half3(.27,.40,1.05)*second*(.38+.62*veils);
        float silver=exp(-angle*angle*18);
        float halo=exp(-abs(angle-.21)*32);
        altered+=baseSky*.22*silver+half3(.58,.88,1.2)*silver*.55+half3(.18,.31,.44)*halo;
    }
    return lerp(baseSky,altered,w);
}
#endif
