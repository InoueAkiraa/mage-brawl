Shader "BrawlArcano/ForestFoliage" {
 Properties {
  _BaseMap("Leaf pigment",2D)="white" {}
  _BaseColor("Pigment",Color)=(1,1,1,1)
  _OcclusionMap("Occlusion",2D)="white" {}
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   Name "Forest wrap lighting" Tags { "LightMode"="UniversalForward" }
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   TEXTURE2D(_OcclusionMap);SAMPLER(sampler_OcclusionMap);
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST; half4 _BaseColor;
   CBUFFER_END
   struct In { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; };
   struct Out{float4 positionCS:SV_POSITION;float3 posWS:TEXCOORD0;half3 normal:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;};
   Out Vert(In v){Out o;float3 world=TransformObjectToWorld(v.positionOS.xyz);
     float drift=sin(_Time.y*.78+world.x*.29+world.z*.24)*.045+sin(_Time.y*1.36+world.y*.58)*.025;
     VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);
     world.x+=drift;world.z+=drift*.74;p.positionWS=world;p.positionCS=TransformWorldToHClip(world);o.positionCS=p.positionCS;o.posWS=p.positionWS;
     o.normal=TransformObjectToWorldNormal(v.normalOS);o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.fog=ComputeFogFactor(p.positionCS.z);return o;}
   half4 Frag(Out i):SV_Target{
    half3 leaf=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
    half ao=SAMPLE_TEXTURE2D(_OcclusionMap,sampler_OcclusionMap,i.uv).r;
    // The original texture supplies leaf-scale pigmentation; preserve its patches
    // but lift dark reverse faces as light is transmitted through a thin leaf.
    leaf=max(leaf,half3(.10,.18,.055))*_BaseColor.rgb;
    half3 n=normalize(i.normal);
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.posWS));
    half facing=abs(dot(n,sun.direction));
    half back=saturate(dot(-n,sun.direction));
    half wrap=.61+.39*facing;
    half shadow=.60+.40*sun.shadowAttenuation;
    half variation=.84+.16*sin(dot(i.posWS,half3(.38,.32,.26)));
    half3 transmitted=half3(.20,.24,.075)*(.25+back*.75);
    half3 col=(leaf*(half3(.58,.73,.58)+sun.color*wrap*shadow*.63)+transmitted)*variation*(.78+ao*.22);
    return half4(MixFog(col,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
