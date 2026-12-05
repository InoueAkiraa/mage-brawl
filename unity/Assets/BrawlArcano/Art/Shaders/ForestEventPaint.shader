Shader "BrawlArcano/ForestEventPaint" {
 Properties {
  _EventIntensity("Season envelope",Range(0,1))=1
  _EventClock("Simulation time",Float)=0
  _DitherScale("Emergence cell size",Float)=8
  _BaseColor("Pigment multiplier",Color)=(1,1,1,1)
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
  CBUFFER_START(UnityPerMaterial)
   half4 _BaseColor;
   float _EventIntensity,_EventClock,_DitherScale;
  CBUFFER_END
  struct In { float4 positionOS:POSITION; float3 normalOS:NORMAL;half4 color:COLOR; float2 uv:TEXCOORD0; };
  struct Out {float4 positionCS:SV_POSITION;float3 posWS:TEXCOORD0;float3 local:TEXCOORD1;half3 normal:TEXCOORD2;half4 color:COLOR; float2 uv:TEXCOORD3;half fog:TEXCOORD4;};
  Out Vert(In v){
   Out o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);
   o.positionCS=p.positionCS;o.posWS=p.positionWS;o.local=v.positionOS.xyz;
   o.normal=TransformObjectToWorldNormal(v.normalOS);o.color=v.color*_BaseColor;o.uv=v.uv;
   o.fog=ComputeFogFactor(p.positionCS.z);return o;
  }
  // Match emergence in color and depth: otherwise opaque atmosphere would
  // replace the moving flowers and colossal trees with background pixels.
  void Reveal(float3 pos){
   UNITY_BRANCH if(_EventIntensity<.999){
    float chance=frac(dot(floor(pos*_DitherScale),float3(.1471,.221,.173))*75.73);
    clip(_EventIntensity-chance-.001);
   }
  }
  half4 DepthFragment(Out i):SV_Target {Reveal(i.local);return 0;}
  half4 NormalFragment(Out i,FRONT_FACE_TYPE side:FRONT_FACE_SEMANTIC):SV_Target {
   Reveal(i.local);float3 n=normalize(i.normal)*IS_FRONT_VFACE(side,1,-1);
   #if defined(_GBUFFER_NORMALS_OCT)
    float2 oct=PackNormalOctQuadEncode(n);
    return half4(PackFloat2To888(saturate(oct*.5+.5)),0);
   #else
    return half4(n,0);
   #endif
  }
  ENDHLSL
  Pass {
   Name "Living pigmented organic surfaces" Tags {"LightMode"="UniversalForwardOnly"}
   Cull Off ZWrite On ZTest LEqual
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   half4 Frag(Out i,FRONT_FACE_TYPE side:FRONT_FACE_SEMANTIC):SV_Target {
    Reveal(i.local);
    half3 n=normalize(i.normal)*IS_FRONT_VFACE(side,1,-1);
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.posWS));
    half facing=saturate(dot(n,sun.direction));
    half transmit=saturate(dot(-n,sun.direction));
    half3 view=normalize(GetCameraPositionWS()-i.posWS);
    half fresnel=pow(1-saturate(dot(n,view)),2.4);
    half gloss=pow(saturate(dot(n,normalize(view+sun.direction))),18);
    half grain=.88+.12*sin(dot(i.local,float3(38,17.5,25))+3*sin(i.uv.y*38));
    half ridge=.92+.08*sin(i.uv.x*114+2.7*sin(i.uv.y*18));
    half3 albedo=i.color.rgb*grain*ridge;
    half vitality=i.color.a;
    half3 indirect=max(half3(.19,.25,.19),SampleSH(n))*1.23;
    half3 col=albedo*(indirect+sun.color*(.26+.74*facing)*(.4+.6*sun.shadowAttenuation)*.66);
    col+=albedo*half3(1.13,1.02,.54)*sun.color*transmit*.16;
    col+=albedo*fresnel*.20+sun.color*gloss*.10;
    col+=albedo*vitality*(.58+.14*sin(_EventClock*3+i.local.y*1.4));
    return half4(MixFog(col,i.fog),1);
   }
   ENDHLSL
  }
  Pass {
   Name "DepthOnly" Tags {"LightMode"="DepthOnly"}
   Cull Off ZWrite On ZTest LEqual ColorMask R
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment DepthFragment
   ENDHLSL
  }
  Pass {
   Name "DepthNormals" Tags {"LightMode"="DepthNormalsOnly"}
   Cull Off ZWrite On ZTest LEqual
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment NormalFragment
   #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
   ENDHLSL
  }
  Pass {
   Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"}
   Cull Off ZWrite On ZTest LEqual ColorMask 0
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex ShadowVert
   #pragma fragment DepthFragment
   #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   float3 _LightDirection;
   float3 _LightPosition;
   Out ShadowVert(In v){
    Out o=Vert(v);
    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
     float3 dir=normalize(_LightPosition-o.posWS);
    #else
     float3 dir=_LightDirection;
    #endif
    float3 pos=ApplyShadowBias(o.posWS,o.normal,dir);
    o.positionCS=TransformWorldToHClip(pos);
    #if UNITY_REVERSED_Z
     o.positionCS.z=min(o.positionCS.z,o.positionCS.w*UNITY_NEAR_CLIP_VALUE);
    #else
     o.positionCS.z=max(o.positionCS.z,o.positionCS.w*UNITY_NEAR_CLIP_VALUE);
    #endif
    return o;
   }
   ENDHLSL
  }
 }
}
