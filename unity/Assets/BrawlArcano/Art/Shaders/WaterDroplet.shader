Shader "BrawlArcano/WaterDroplet"{
 Properties{_BaseColor("Tint",Color)=(1,1,1,1) _Style("Element",Float)=2}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
  Pass{
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;float _Style;
   CBUFFER_END
   struct A{float4 pos:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
   V Vert(A v){V o;VertexPositionInputs p=GetVertexPositionInputs(v.pos.xyz);o.pos=p.positionCS;o.world=p.positionWS;o.uv=v.uv;o.color=v.color*_BaseColor;return o;}
   half4 Frag(V i):SV_Target{
    float2 p=i.uv*2-1;
    p.x*=1.24+max(0,p.y)*.83;float r=length(float2(p.x,p.y*.92));
    float shape=1-smoothstep(.76,.99,r);float edge=smoothstep(.52,.94,r);
    float glint=pow(saturate(1-length(p-float2(-.27,.35))*2.3),3);
    float bottom=pow(saturate(1-length(p-float2(.18,-.40))*1.6),5);
    half3 body=lerp(half3(.055,.23,.33),half3(.39,.77,.91),edge*.68+bottom*.47);
    half3 col=body+glint*half3(1.3,1.5,1.5);
    float nearFade=smoothstep(.40,1.25,distance(i.world,GetCameraPositionWS()));
    return half4(col,shape*(.29+.33*edge+.33*glint)*i.color.a*nearFade);
   }
   ENDHLSL
  }
 }
}
