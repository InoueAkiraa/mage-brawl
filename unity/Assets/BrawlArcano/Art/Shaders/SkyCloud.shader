Shader "BrawlArcano/SkyCloud"{
 Properties{
  _BaseColor("Sunlit vapor",Color)=(1,.98,.94,1)
  _ShadeColor("Cool cloud interior",Color)=(.53,.64,.82,1)
  _FlowMap("Cloud micro density",2D)="gray"{}
  _Depth("Atmospheric softness",Range(0,1))=.18
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-25"}
  Pass{
   Cull Back ZWrite On Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_FlowMap);SAMPLER(sampler_FlowMap);
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor,_ShadeColor;float _Depth;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;float3 normalOS:NORMAL;};
   struct Out{float4 positionCS:SV_POSITION;float3 pos:TEXCOORD0;half3 normal:TEXCOORD1;half fog:TEXCOORD2;};
   Out Vert(In v){Out o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);o.positionCS=p.positionCS;o.pos=p.positionWS;o.normal=TransformObjectToWorldNormal(v.normalOS);o.fog=ComputeFogFactor(p.positionCS.z);return o;}
   half4 Frag(Out i):SV_Target{
    half3 n=normalize(i.normal);Light sun=GetMainLight();
    half3 view=normalize(_WorldSpaceCameraPos-i.pos);
    half facing=saturate(dot(n,sun.direction)*.55+.48);
    half grazing=saturate(1-abs(dot(n,view)));half rim=grazing*grazing*grazing;
    float2 uv=(i.pos.xz+i.pos.y*float2(.34,.22))*.070;
    half3 d=SAMPLE_TEXTURE2D(_FlowMap,sampler_FlowMap,uv+float2(_Time.y*.003,-_Time.y*.002)).rgb;
    half grain=d.b; // one texture sample for the billow; keep the shader cheap
    half softness=saturate(facing*.65+(n.y*.5+.5)*.19+(d.r-.5)*.22+(grain-.5)*.065);
    half3 shadow=_ShadeColor.rgb*(.94+d.g*.10);
    half3 light=_BaseColor.rgb*(.95+sun.color*.10);
    half3 c=lerp(shadow,light,smoothstep(.09,.86,softness));
    c=lerp(c,light,rim*.20+_Depth*.24);
    // At glancing view angles the optical path through a billow shortens;
    // fade its silhouette instead of drawing a hard solid rock edge.
    half alpha=1-rim*(.73+.17*d.b);
    return half4(MixFog(c,i.fog),saturate(alpha));
   }
   ENDHLSL
  }
 }
}
