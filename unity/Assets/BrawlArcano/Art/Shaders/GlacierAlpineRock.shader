Shader "BrawlArcano/GlacierAlpineRock" {
 Properties {
  _RockMap("Alpine rock scan",2D)="white"{}
  _SnowMap("Snow scan",2D)="white"{}
  _BaseColor("Pigment",Color)=(1,1,1,1)
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "DEM alpine rock and snow" Tags {"LightMode"="UniversalForward"}
   ZWrite On Cull Back
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_RockMap);SAMPLER(sampler_RockMap);
   TEXTURE2D(_SnowMap);
   CBUFFER_START(UnityPerMaterial)
     half4 _BaseColor;
   CBUFFER_END
   struct In {float4 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR;};
   struct Out {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half weight:TEXCOORD2;half fog:TEXCOORD3;};
   Out Vert(In v){
     Out o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);o.positionCS=p.positionCS;o.world=p.positionWS;
     o.normal=TransformObjectToWorldNormal(v.normalOS);o.weight=v.color.r;o.fog=ComputeFogFactor(p.positionCS.z);return o;
   }
   half4 Frag(Out i):SV_Target{
     half3 n=normalize(i.normal);half3 axis=abs(n);float3 p=i.world;
     // Two continuous projections in steep terrain; the snow mask is
     // preserved on vertices from measured elevation and slope.
     float2 vertical=axis.x>axis.z?p.zy:p.xy;float2 top=p.xz;
     float wt=smoothstep(.38,.86,axis.y);
     half3 rock=lerp(SAMPLE_TEXTURE2D(_RockMap,sampler_RockMap,vertical*.135).rgb,SAMPLE_TEXTURE2D(_RockMap,sampler_RockMap,top*.135).rgb,wt);
     half3 snow=lerp(SAMPLE_TEXTURE2D(_SnowMap,sampler_RockMap,vertical*.17).rgb,SAMPLE_TEXTURE2D(_SnowMap,sampler_RockMap,top*.17).rgb,wt);
     float coverage=smoothstep(.35,.77,i.weight+(rock.r-.25)*.17);
     half3 c=lerp(rock*_BaseColor.rgb*half3(.35,.48,.62),snow,coverage);
     Light sun=GetMainLight();float nd=saturate(dot(n,sun.direction));
     half3 ambient=max(half3(.10,.12,.15),SampleSH(n));
     half3 rgb=c*(ambient*.48+sun.color*(.12+nd*.60));
     return half4(MixFog(rgb,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
