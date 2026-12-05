Shader "BrawlArcano/LiveSanctuarySpectral" {
 Properties {
  _BaseColor("Spectral pigment",Color)=(.6,.75,1,.9)
  _BaseMap("Mirrored crater map",2D)="white"{}
  _EventStyle("Bell / rail / moon / abbey",Float)=0
  _EventIntensity("Envelope",Range(0,1))=1
  _EventClock("Simulation time",Float)=0
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+3"}
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    half _EventStyle,_EventIntensity;
    float _EventClock;
   CBUFFER_END
   struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR;};
   struct V {float4 positionCS:SV_POSITION;float3 p:TEXCOORD0;half3 normal:TEXCOORD1;float2 uv:TEXCOORD2;half4 color:COLOR;};
   V Vert(A a) {
    V o;o.p=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.p);
    o.normal=TransformObjectToWorldNormal(a.normalOS);o.uv=a.uv;o.color=a.color;return o;
   }
   half4 Frag(V i) : SV_Target {
    half3 n=normalize(i.normal);half3 eye=normalize(GetCameraPositionWS()-i.p);
    half ndv=abs(dot(n,eye));half edge=pow(saturate(1-ndv),1.5);
    half time=_EventClock;
    half a=_EventIntensity*_BaseColor.a;
    half3 tint=_BaseColor.rgb;
    half flow=.67+.33*sin(i.uv.y*35+time*2+i.p.y*.23);
    if (_EventStyle<.5) {
        // An engraved silvery shell, body deliberately dim and see-through,
        // brighter rim and reflected ripples. Not a solid blocker.
        half irid=.5+.5*sin(i.uv.x*26+time*.9+i.uv.y*8);
        half3 alloy=lerp(tint*half3(.53,.68,.92),half3(.65,1.18,1.4),irid*.30);
        half3 color=alloy*(.35+.75*ndv+.85*edge)*i.color.rgb*(.70+.30*flow);
        color+=tint*edge*.38;
        return half4(color,saturate(a*i.color.a*(.32+.50*edge+.30*flow)));
    } else if (_EventStyle<1.5) {
        half pulse=.56+.44*sin(i.uv.x*18-time*4.0);
        half3 color=tint*i.color.rgb*(1.15+.32*pulse)+tint*.26*edge;
        return half4(color,saturate(a*i.color.a*(.70+.30*pulse)));
    } else if (_EventStyle<2.5) {
        // Craters inherited from the existing map's original/audited atlas.
        // A transparent secondary phase, not another shadow-casting sun.
        float2 coord=float2(frac(1-i.uv.x+.009*sin(i.uv.y*31+time*.85)),i.uv.y);
        half crater=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,coord).r;
        half phase=smoothstep(-.09,.14,i.normal.x+.22*sin(time*.3));
        half strat=.85+.15*sin(i.uv.y*160+time*1.4);
        half3 color=lerp(tint*.21,tint*(.68+crater*.83),phase*.83+.17)*strat;
        color+=tint*edge*.35;
        return half4(color,saturate(a*(.60+.36*edge)*(.56+.44*phase)));
    } else {
        // Stone-like phantom surfaces: shaded recesses with illuminated
        // tracery, not flat neon slabs obscuring the fight.
        half key=.30+.45*saturate(dot(n,normalize(half3(-.3,.6,-.9))))+.20*edge;
        half3 color=tint*i.color.rgb*key+tint*.35*edge;
        return half4(color,saturate(a*i.color.a*(.54+.40*flow)));
    }
   }
   ENDHLSL
  }
 }
}
