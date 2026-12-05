Shader "BrawlArcano/FestivalPrecision" {
 Properties {
  _BaseColor("Factory pigment", Color)=(.25,.30,.34,1)
  _Metallic("Material metalness", Range(0,1))=0
  _Smoothness("Finish smoothness",Range(0,1))=.52
  _Finish("0 polymer, 1 brushed, 2 chrome, 3 optical glass, 4 LCD",Float)=0
  _EmissionColor("Small display indicator",Color)=(0,0,0,0)
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "Factory PBR" Tags {"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_instancing
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor,_EmissionColor;
    half _Metallic,_Smoothness,_Finish;
   CBUFFER_END
   struct A{float4 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float3 local:TEXCOORD2;
     float2 uv:TEXCOORD3;half fog:TEXCOORD4;UNITY_VERTEX_INPUT_INSTANCE_ID};
   V Vert(A v){
     V o;UNITY_SETUP_INSTANCE_ID(v);UNITY_TRANSFER_INSTANCE_ID(v,o);
     VertexPositionInputs p=GetVertexPositionInputs(v.pos.xyz);
     o.pos=p.positionCS;o.world=p.positionWS;o.normal=TransformObjectToWorldNormal(v.normal);
     o.local=v.pos.xyz;o.uv=v.uv;o.fog=ComputeFogFactor(o.pos.z);return o;
   }
   float Hash(float3 p){p=frac(.1031*p);p+=dot(p,p.yzx+33.33);return frac((p.x+p.y)*p.z);}
   float FineNoise(float3 p){
     float3 cell=floor(p),f=frac(p);f=f*f*(3-2*f);
     return lerp(lerp(lerp(Hash(cell),Hash(cell+float3(1,0,0)),f.x),lerp(Hash(cell+float3(0,1,0)),Hash(cell+float3(1,1,0)),f.x),f.y),
          lerp(lerp(Hash(cell+float3(0,0,1)),Hash(cell+float3(1,0,1)),f.x),lerp(Hash(cell+float3(0,1,1)),Hash(cell+1),f.x),f.y),f.z);
   }
   half4 Frag(V i):SV_Target{
     UNITY_SETUP_INSTANCE_ID(i);
     half3 n=normalize(i.normal),v=GetWorldSpaceNormalizeViewDir(i.world);
     float footprint=max(length(ddx(i.local)),length(ddy(i.local)));
     // Derivative-filtered manufacturing micro-finish: fine-grain moulded
     // polymer, directional brushed alloy, polished chrome, optical glass
     // and inactive pixel glass. None samples the fantasy materials.
     float micro=1-smoothstep(.0006,.0032,footprint);
     float grit=FineNoise(i.local*440+3.1)-.5;
     float3 brushSpace=i.local*float3(220,12,280);
     float brushed=(FineNoise(brushSpace)-.5)*micro;
     float coat=(FineNoise(i.local*73+8.2)-.5);
     half3 albedo=_BaseColor.rgb;
     half smooth=_Smoothness;
     if(_Finish<.5){albedo*=1+coat*.085+grit*.19*micro;smooth+=grit*.12*micro;}
     else if(_Finish<1.5){albedo*=1+brushed*.17;smooth+=brushed*.19;}
     else if(_Finish<2.5){albedo*=1+grit*.038*micro;smooth+=coat*.045;}
     else if(_Finish<3.5){smooth+=coat*.014;}
     else {
       float grid=(step(.08,frac(i.uv.x*52))*step(.09,frac(i.uv.y*31))-.5);
       albedo*=1+grid*.11*micro;smooth+=coat*.035;
     }
     InputData input=(InputData)0;
     input.positionWS=i.world;input.positionCS=i.pos;input.normalWS=n;input.viewDirectionWS=v;
     input.shadowCoord=TransformWorldToShadowCoord(i.world);input.fogCoord=i.fog;
     input.bakedGI=SampleSH(n);input.shadowMask=half4(1,1,1,1);input.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
     #if defined(_ADDITIONAL_LIGHTS_VERTEX)
       input.vertexLighting=VertexLighting(i.world,n);
     #endif
     SurfaceData surface=(SurfaceData)0;
     surface.albedo=max(half3(.002,.002,.002),albedo);surface.metallic=_Metallic;
     surface.smoothness=saturate(smooth);surface.normalTS=half3(0,0,1);surface.occlusion=1;surface.alpha=1;
     surface.emission=_EmissionColor.rgb;surface.clearCoatSmoothness=1;
     half4 lit=UniversalFragmentPBR(input,surface);
     // Retain a weak broad diffuse sky card on high-reflectance accents
     // when the optical layer sees a low-probe environment. Main reflections
     // and highlights still come from URP and the actual arena source.
     half3 reflected=reflect(-v,n);half zenith=saturate(reflected.y*.55+.45);
     half fres=pow(1-saturate(dot(n,v)),4);
     lit.rgb+=albedo*_Metallic*(.025+zenith*.06+fres*.035);
     if(_Finish>2.5&&_Finish<3.5)lit.rgb+=half3(.08,.18,.23)*fres*(.35+.65*zenith);
     return half4(MixFog(lit.rgb,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
