Shader "BrawlArcano/SkyCascade"{
 Properties{_BaseColor("Cold falling water",Color)=(.55,.82,1,.58) _FlowMap("Water variation",2D)="gray"{}}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
  Pass{
   Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_FlowMap);SAMPLER(sampler_FlowMap);
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
   struct Out{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half fog:TEXCOORD1;};
   Out Vert(In v){Out o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
   half4 Frag(Out i):SV_Target{
    float2 p=i.uv;float t=_Time.y*.55;
    half3 field=SAMPLE_TEXTURE2D(_FlowMap,sampler_FlowMap,float2(p.x*2.2,p.y*4.0-t)).rgb;
    half grain=SAMPLE_TEXTURE2D(_FlowMap,sampler_FlowMap,float2(p.x*7.5,p.y*2.0-t*.71)).g;
    half edge=smoothstep(0,.16,p.x)*smoothstep(0,.16,1-p.x);
    half tail=1-smoothstep(.72,1,p.y);
    half stream=smoothstep(.22,.74,field.r*.64+grain*.36);
    half3 c=lerp(_BaseColor.rgb*.68,half3(1.05,1.17,1.23),stream*.55+field.b*.18);
    half alpha=_BaseColor.a*edge*tail*(.42+.53*stream);
    return half4(MixFog(c,i.fog),alpha);
   }
   ENDHLSL
  }
 }
}
