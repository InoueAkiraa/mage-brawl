Shader "BrawlArcano/CanopyShaft" {
 Properties { _BaseColor("Light pigment",Color)=(1,.86,.53,.14) }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+8" }
  Pass {
   Blend SrcAlpha One ZWrite Off Cull Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
   CBUFFER_END
   struct In {float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
   struct Out {float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
   Out Vert(In v){Out o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;return o;}
   half4 Frag(Out i):SV_Target{
     half edge=pow(saturate(1-abs(i.uv.x*2-1)),2.1);
     half fall=smoothstep(0,.12,i.uv.y)*(1-smoothstep(.72,1,i.uv.y));
     half dust=.82+.18*sin(i.uv.y*13+i.uv.x*5+_Time.y*.37);
     return half4(_BaseColor.rgb,_BaseColor.a*edge*fall*dust);
   }
   ENDHLSL
  }
 }
}
