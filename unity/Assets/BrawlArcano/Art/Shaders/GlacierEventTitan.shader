Shader "BrawlArcano/GlacierEventTitan"{
 Properties{
  _EventIntensity("Glacial awakening",Range(0,1))=0
  _EventClock("Simulation seconds",Float)=0
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  HLSLINCLUDE
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
  float4 _ArcaneVeilLightDir;
  CBUFFER_START(UnityPerMaterial)
   float _EventIntensity,_EventClock;
  CBUFFER_END
  struct In{float4 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR;};
  struct Out{float4 positionCS:SV_POSITION;float3 normalWS:TEXCOORD0;float3 local:TEXCOORD1;float3 world:TEXCOORD2;half4 color:COLOR;};
  Out Vert(In v){
   Out o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
   o.normalWS=TransformObjectToWorldNormal(v.normalOS);o.local=v.positionOS.xyz;
   o.world=TransformObjectToWorld(v.positionOS.xyz);o.color=v.color;return o;
  }
  half4 Frag(Out i):SV_Target{
   float3 n=normalize(i.normalWS),view=normalize(GetCameraPositionWS()-i.world);
   float lit=saturate(.38+dot(n,normalize(_ArcaneVeilLightDir.xyz))*.62);
   float rim=pow(1-saturate(dot(n,view)),2.6);
   float band=pow(saturate(.5+.5*sin(i.local.y*.91+i.local.x*.17+sin(i.local.z*.83))),7);
   float fleck=frac(sin(dot(floor(i.local*2.8),float3(12.9898,78.233,37.719)))*43758.5453);
   half3 pigment=lerp(half3(.040,.105,.19),half3(.16,.39,.56),i.color.r);
   pigment=lerp(pigment,half3(.62,.81,.89),i.color.g);
   pigment*=.64+lit*.76;
   pigment+=half3(.022,.074,.096)*band+half3(.01,.019,.033)*(fleck-.5);
   pigment+=half3(.11,.32,.45)*rim*(.44+i.color.b*.56);
   // The eyes, breast veins and rune are ice-buried lights; the geomorph
   // itself is lit only by the actual map key, not a new directional light.
   half3 resonance=half3(.16,1.26,1.73)*(.72+.28*sin(_EventClock*2.4+i.local.y*.24));
   pigment=lerp(pigment,resonance,i.color.a*_EventIntensity);
   return half4(pigment,1);
  }
  half4 FragDepth(Out i):SV_Target{return 0;}
  half4 FragNormal(Out i):SV_Target{
   float3 n=normalize(i.normalWS);
   #if defined(_GBUFFER_NORMALS_OCT)
    float2 oct=PackNormalOctQuadEncode(n);
    return half4(PackFloat2To888(saturate(oct*.5+.5)),0);
   #else
    return half4(n,0);
   #endif
  }
  ENDHLSL
  Pass{
   Name "Forward glacial mineral"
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
