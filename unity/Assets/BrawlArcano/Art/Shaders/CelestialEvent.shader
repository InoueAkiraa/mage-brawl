Shader "BrawlArcano/CelestialEvent"{
 Properties{
  _EventIntensity("Visibility",Range(0,1))=1
  _EventClock("Simulation seconds",Float)=0
  _EventInkContrast("Optional original glyph ink",Range(0,1))=0
  _BaseColor("Arcane tone",Color)=(1,.83,.54,.9)
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
  Pass{
   Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;float _EventIntensity,_EventClock,_EventInkContrast;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
   struct Out{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
   Out Vert(In v){Out o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;o.color=v.color;return o;}
   half4 Frag(Out i):SV_Target{
    float flow=.5+.5*sin(i.uv.x*28-_EventClock*2.8);
    float glint=pow(saturate(flow),6);
    half3 c=lerp(i.color.rgb*_BaseColor.rgb,half3(1.40,1.26,.87),.22+glint*.26);
    // Preserve legacy glint for every other event. The broken codex
    // intentionally uses near-black manuscript under-strokes plus vivid
    // core pigment, including against sunny/cloud-white panoramas.
    half3 ink=i.color.rgb*_BaseColor.rgb*(.96+.10*glint);
    half contrast=saturate(_EventInkContrast);
    c=lerp(c,ink,contrast);
    half alpha=i.color.a*_BaseColor.a*_EventIntensity*lerp(.76+.24*flow,.96+.04*flow,contrast);
    return half4(c,alpha);
   }
   ENDHLSL
  }
 }
}
