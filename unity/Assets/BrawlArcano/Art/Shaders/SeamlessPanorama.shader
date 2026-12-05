Shader "BrawlArcano/SeamlessPanorama" {
 Properties{
  _MainTex("Equirectangular panorama",2D)="gray"{}
  _Tint("Tint",Color)=(1,1,1,1)
  _Exposure("Exposure",Range(0,8))=.7
  _Rotation("Longitude",Range(0,360))=0
 }
 SubShader{
  Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
  Pass{Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.0
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "LiveEventSky.hlsl"
   TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
    half4 _Tint;float _Exposure,_Rotation;
   CBUFFER_END
   struct A{float4 vertex:POSITION;};struct V{float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
   V Vert(A v){
    // Keep the sky geometry stationary. Rotate only the texture longitude:
    // rotating the skybox cube can expose a thin rasterization edge in
    // software rendering, even with correct wrapped texture derivatives.
    V o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.dir=v.vertex.xyz;return o;
   }
   half4 Frag(V i):SV_Target{
    float3 d=normalize(i.dir);
    float2 uv=float2(.5-atan2(d.z,d.x)/(2*PI)+_Rotation/360,.5+asin(clamp(d.y,-1,1))/PI);
    // Keep longitude derivative continuous across U=0/1. This avoids the
    // skybox strip caused by discontinuity in equirectangular gradients.
    float2 gx=ddx(uv),gy=ddy(uv);gx.x-=round(gx.x);gy.x-=round(gy.x);
    half3 rgb=SAMPLE_TEXTURE2D_GRAD(_MainTex,sampler_MainTex,uv,gx,gy).rgb;
    #if defined(UNITY_COLORSPACE_GAMMA)
     rgb*=2.0;
    #else
     rgb*=4.5947938;
    #endif
    return half4(ArcaneLiveEventSky(rgb*_Tint.rgb*_Exposure,d),1);
   }
   ENDHLSL
  }
 }
}
