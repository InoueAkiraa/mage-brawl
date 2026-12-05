Shader "BrawlArcano/GlacierGorgeMist" {
 Properties{_BaseColor("Cold vapor",Color)=(.46,.73,.92,.25)}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-35" "RenderType"="Transparent"}
  Pass{
   ZWrite Off Cull Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.0
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
   CBUFFER_END
   struct A{float4 pos:POSITION;};struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;};
   V Vert(A v){V o;VertexPositionInputs p=GetVertexPositionInputs(v.pos.xyz);o.pos=p.positionCS;o.world=p.positionWS;return o;}
   float H(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float N(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(H(i),H(i+float2(1,0)),f.x),lerp(H(i+float2(0,1)),H(i+float2(1,1)),f.x),f.y);}
   half4 Frag(V i):SV_Target{
     float2 p=i.world.xz;
     float n=N(p*.083+float2(_Time.y*.022,-_Time.y*.012))*.72+N(p*.19+float2(-_Time.y*.035,_Time.y*.015))*.28;
     float fade=1-smoothstep(33,48,length(p));
     // An optically thin moving wisp; never an opaque water surface.
     float opacity=smoothstep(.24,.82,n)*fade*_BaseColor.a;
     return half4(_BaseColor.rgb,opacity);
   }
   ENDHLSL
  }
 }
}
