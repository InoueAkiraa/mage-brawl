Shader "BrawlArcano/RitualSky"{
 Properties{
  _MainTex("Original sky panorama",2D)="gray"{}
  _Tint("Original panorama tint",Color)=(1,1,1,1)
  _Exposure("Exposure",Float)=.75
  _Rotation("Degrees",Float)=0
  _RitualStyle("Compatibility property; global authority owns style",Float)=1
  _Strength("Compatibility property; global authority owns envelope",Range(0,1))=1
 }
 SubShader{
  Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
  Pass{Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "RitualSkyEffect.hlsl"
   TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
    half4 _Tint;float _Exposure,_Rotation,_RitualStyle,_Strength;
   CBUFFER_END
   struct In{float4 vertex:POSITION;};struct Out{float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
   Out Vert(In v){Out o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.dir=v.vertex.xyz;return o;}
   half4 Frag(Out i):SV_Target{
    // Same exposure, gamma and continuous wrapped texture derivative as
    // SeamlessPanorama. At zero strength the ritual is visually identity.
    float3 d=normalize(i.dir);
    float2 uv=float2(.5-atan2(d.z,d.x)/(2*PI)+_Rotation/360,.5+asin(clamp(d.y,-1,1))/PI);
    float2 gx=ddx(uv),gy=ddy(uv);gx.x-=round(gx.x);gy.x-=round(gy.x);
    half3 rgb=SAMPLE_TEXTURE2D_GRAD(_MainTex,sampler_MainTex,uv,gx,gy).rgb;
    #if defined(UNITY_COLORSPACE_GAMMA)
     rgb*=2.0;
    #else
     rgb*=4.5947938;
    #endif
    return half4(ArcaneRitualSky(rgb*_Tint.rgb*_Exposure,d),1);
   }
   ENDHLSL
  }
 }
}
