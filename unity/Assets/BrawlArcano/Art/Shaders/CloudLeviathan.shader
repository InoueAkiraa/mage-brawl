Shader "BrawlArcano/CloudLeviathan"{
 Properties{
  _EventIntensity("Cloud emergence",Range(0,1))=1
  _SwimPhase("Swim phase",Float)=0
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
  TEXTURE3D(_ArcaneCloudVolume);SAMPLER(sampler_ArcaneCloudVolume);
  float4 _ArcaneVeilLightDir;float _ArcaneCloudQuality;
  CBUFFER_START(UnityPerMaterial)
   float _EventIntensity,_SwimPhase;
  CBUFFER_END
  struct In{float4 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR;};
  struct Out{float4 positionCS:SV_POSITION;float3 normalWS:TEXCOORD0;float3 local:TEXCOORD1;float3 world:TEXCOORD2;half4 color:COLOR;};
  Out Vert(In v){
   Out o;float3 p=v.positionOS.xyz;
   float tail=saturate((-p.x+1)/33);
   p.y+=sin(_SwimPhase-p.x*.125)*tail*tail*2.65;
   p.z+=sin(_SwimPhase*.72-p.x*.09)*tail*.75;
   o.positionCS=TransformObjectToHClip(p);o.normalWS=TransformObjectToWorldNormal(v.normalOS);
   o.world=TransformObjectToWorld(p);o.local=p;o.color=v.color;return o;
  }
  float3 FieldUV(float3 local){return local*.062+float3(_SwimPhase*.014,.25,0);}
  void Dissolve(float3 local){
   // Same deformation and visibility in color, depth and normals: the
   // depth-clipped world atmosphere must not replace the moving silhouette
   // with the panorama when URP uses a depth/normals prepass.
   if(_EventIntensity>.999)return;
   half density=SAMPLE_TEXTURE3D_LOD(_ArcaneCloudVolume,sampler_ArcaneCloudVolume,FieldUV(local),0).r;
   float fringe=frac(dot(floor(local*3.7),float3(.0971,.173,.119))*23.73);
   clip(_EventIntensity-(.23*density+.77*fringe));
  }
  half4 Frag(Out i):SV_Target{
   Dissolve(i.local);
   float3 n=normalize(i.normalWS);float3 view=normalize(GetCameraPositionWS()-i.world);
   float3 sun=normalize(_ArcaneVeilLightDir.xyz);
   half4 density=SAMPLE_TEXTURE3D_LOD(_ArcaneCloudVolume,sampler_ArcaneCloudVolume,FieldUV(i.local),0);
   float rim=pow(1-saturate(dot(n,view)),2.2);
   float lit=saturate(.48+dot(n,sun)*.52);
   float crest=saturate(i.local.y*.084+.50);
   float turbulence=density.r;
   if(_ArcaneCloudQuality>.6)turbulence=lerp(turbulence,SAMPLE_TEXTURE3D_LOD(_ArcaneCloudVolume,sampler_ArcaneCloudVolume,i.local*.148+float3(0,.3,.2),0).g,.28);
   half3 shadow=half3(.16,.31,.55);
   half3 white=half3(1.35,1.29,1.14);
   half3 color=lerp(shadow,white,saturate(lit*.69+crest*.19+(turbulence-.45)*.44));
   color+=rim*half3(.24,.30,.34)*(.5+.5*lit);
   color=lerp(color,half3(1.5,.83,.22),i.color.r*.85);
   color=lerp(color,half3(.79,.95,1.16),.14);
   return half4(color,1);
  }
  half4 FragDepth(Out i):SV_Target{Dissolve(i.local);return 0;}
  half4 FragNormal(Out i):SV_Target{
   Dissolve(i.local);float3 n=normalize(i.normalWS);
   #if defined(_GBUFFER_NORMALS_OCT)
    float2 oct=PackNormalOctQuadEncode(n);
    return half4(PackFloat2To888(saturate(oct*.5+.5)),0);
   #else
    return half4(n,0);
   #endif
  }
  ENDHLSL
  Pass{
   Name "Forward cloud"
   Tags{"LightMode"="UniversalForwardOnly"}
   Cull Back ZWrite On ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   ENDHLSL
  }
  Pass{
   Name "DepthOnly"
   Tags{"LightMode"="DepthOnly"}
   Cull Back ZWrite On ZTest LEqual ColorMask R
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment FragDepth
   #pragma target 3.5
   ENDHLSL
  }
  Pass{
   Name "DepthNormals"
   Tags{"LightMode"="DepthNormalsOnly"}
   Cull Back ZWrite On ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment FragNormal
   #pragma target 3.5
   #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
   ENDHLSL
  }
 }
}
