#ifndef BRAWL_ARCANO_LIVE_EVENT_SKY
#define BRAWL_ARCANO_LIVE_EVENT_SKY
// World-direction celestial archive. Same function for skybox and
// opaque-depth sky reconstruction; no panorama rotation or new light source.
float4 _ArcaneEventSky; // style, envelope, seconds, reserved
float4 _ArcaneEventSourceDir;
#include "GlacierEventSky.hlsl"
half3 ArcaneLiveEventSky(half3 baseSky,float3 d){
    UNITY_BRANCH if(_ArcaneEventSky.x<.5||_ArcaneEventSky.y<.001)return baseSky;
    if (_ArcaneEventSky.x>30.5&&_ArcaneEventSky.x<31.5) return ArcaneGlacierSky(baseSky,d,_ArcaneEventSky,_ArcaneEventSourceDir.xyz);
    float w=saturate(_ArcaneEventSky.y);
    // Archive: the daylight is inscribed into a blue nocturnal chart.
    // Keep the actual source visible, and preserve the warm horizon.
    float source=pow(saturate(dot(d,_ArcaneEventSourceDir.xyz)),18);
    float upper=smoothstep(-.09,.48,d.y);
    half luminance=dot(baseSky,half3(.2126,.7152,.0722));
    half3 chart=lerp(half3(.17,.12,.29)+baseSky*.21,half3(.018,.036,.125)+luminance*half3(.12,.19,.37),upper);
    chart=lerp(chart,baseSky*.82,source*.86);
    float2 sphere=float2(atan2(d.z,d.x)/6.2831853+.5,asin(clamp(d.y,-1,1))/3.14159265+.5);
    float2 grid=sphere*float2(122,62);
    float2 cell=floor(grid);
    float h=frac(sin(dot(cell,float2(127.1,311.7)))*43758.5453);
    float h2=frac(sin(dot(cell,float2(269.5,183.3)))*43758.5453);
    float2 center=.24+.52*float2(h,h2);
    float radius=lerp(.035,.105,h2*h2);
    float2 delta=frac(grid)-center;
    float antialias=max(.014,length(fwidth(grid))*.28);
    float star=(1-smoothstep(radius,radius+antialias,length(delta)))*step(.69,h);
    float flicker=.80+.20*sin(_ArcaneEventSky.z*.8+h*23);
    float atlasMask=smoothstep(0,.22,d.y)*(1-source*.82);
    float meridian=sin(sphere.x*18.84956+1.1*sin(sphere.y*6.28318)-_ArcaneEventSky.z*.11);
    float ribbon=smoothstep(.86,1,meridian)*smoothstep(.09,.48,d.y)*(1-smoothstep(.61,.99,d.y));
    chart+=half3(.23,.48,.72)*ribbon*.32*atlasMask;
    chart+=half3(1.22,1.06,.76)*star*flicker*atlasMask;
    return lerp(baseSky,chart,w*.96);
}
#endif
