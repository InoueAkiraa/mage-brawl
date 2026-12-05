#ifndef BRAWL_ARCANO_GLACIER_EVENT_SKY
#define BRAWL_ARCANO_GLACIER_EVENT_SKY
// Cold polar twilight: preserve the authored opening and white horizon, darken
// the zenith instead of replacing/rotating the panorama or inventing moonlight.
// The bright aurora itself is three-dimensional curtain geometry.
half3 ArcaneGlacierSky(half3 baseSky,float3 d,float4 frame,float3 sourceDir){
    float w=saturate(frame.y);
    float source=pow(saturate(dot(d,sourceDir)),13);
    float up=smoothstep(-.04,.64,d.y);
    float luminance=dot(baseSky,half3(.2126,.7152,.0722));
    half3 dusk=lerp(half3(.16,.27,.40)+baseSky*.13,
        half3(.010,.034,.080)+luminance*half3(.025,.064,.11),up);
    dusk=lerp(dusk,baseSky*.76,source*.82);
    // The small number of stars is secondary to the real auroral curtains.
    float2 p=float2(atan2(d.z,d.x)/6.283185+.5,asin(clamp(d.y,-1,1))/3.141593+.5)*float2(162,78);
    float2 cell=floor(p);
    float h=frac(sin(dot(cell,float2(127.1,311.7)))*43758.5453);
    float h2=frac(sin(dot(cell,float2(269.5,183.3)))*43758.5453);
    float radius=lerp(.021,.071,h2*h2);
    float star=step(.77,h)*(1-smoothstep(radius,radius+max(.012,length(fwidth(p))*.24),
        length(frac(p)-(.24+.52*float2(h,h2)))));
    dusk+=half3(.54,.77,1.03)*star*up*(1-source)*(.76+.24*sin(frame.z*.59+h*25));
    return lerp(baseSky,dusk,w*.94);
}
#endif
