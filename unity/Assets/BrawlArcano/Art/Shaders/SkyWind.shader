Shader "BrawlArcano/SkyWind"{
 Properties{
  _EventIntensity("Gust",Range(0,1))=1
  _EventClock("Simulation seconds",Float)=0
  _BaseColor("Wind silk",Color)=(.81,.93,1,.74)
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
    half4 _BaseColor;float _EventIntensity,_EventClock;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
   struct Out{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
   Out Vert(In v){Out o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;return o;}
   half4 Frag(Out i):SV_Target{
    float t=i.uv.y;
    float edge=1-abs(i.uv.x*2-1);edge=pow(saturate(edge),1.25);
    float envelope=smoothstep(0,.14,t)*(1-smoothstep(.82,1,t));
    float dash=frac(t*2.6-_EventClock*.52);
    float silk=smoothstep(.12,.36,dash)*(1-smoothstep(.72,.98,dash));
    float threads=.76+.24*sin(i.uv.x*22+t*12);
    half alpha=edge*envelope*(.38+.62*silk)*threads*_EventIntensity*_BaseColor.a;
    half3 sheen=lerp(_BaseColor.rgb*.68,half3(1.09,1.18,1.24),pow(saturate(edge),3.2));
    return half4(sheen*(.90+.16*silk),alpha);
   }
   ENDHLSL
  }
 }
}
