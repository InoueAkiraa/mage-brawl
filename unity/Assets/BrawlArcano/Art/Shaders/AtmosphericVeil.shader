Shader "Hidden/BrawlArcano/AtmosphericVeil" {
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline"}
  Pass {
   Name "Height mist • opaque world only"
   ZWrite Off ZTest Always Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   float4 _ArcaneVeilParams;
   half4 _ArcaneVeilColor,_ArcaneVeilScattering;
   float4 _ArcaneVeilLightDir;
   TEXTURE2D(_ArcaneSkyPanorama);SAMPLER(sampler_ArcaneSkyPanorama);
   float4 _ArcaneSkyLook;
   half4 _ArcaneSkyTint;
   half4 FarSky(float2 uv,float depth,half4 original){
      if(_ArcaneSkyLook.z<.5) return original;
      // Full-screen view ray, with no skybox cube triangles to expose a
      // rasterization seam. During rituals keep the authored ritual sky.
      float3 d=normalize(ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP)-GetCameraPositionWS());
      float2 panoUV=float2(.5-atan2(d.z,d.x)/(2*PI)+_ArcaneSkyLook.y,.5+asin(clamp(d.y,-1,1))/PI);
      half3 c=SAMPLE_TEXTURE2D_LOD(_ArcaneSkyPanorama,sampler_ArcaneSkyPanorama,panoUV,0).rgb;
      #if defined(UNITY_COLORSPACE_GAMMA)
       c*=2.0;
      #else
       c*=4.5947938;
      #endif
      return half4(c*_ArcaneSkyTint.rgb*_ArcaneSkyLook.x,original.a);
   }
   float DensityAt(float y) {
      // Do not infinitely amplify fog below an island, and do not flatten
      // the foreground with a uniform overlay. Units are metres.
      float h=max(-4,y-_ArcaneVeilParams.z);
      return exp(-_ArcaneVeilParams.y*h);
   }
   half4 Frag(Varyings i):SV_Target {
      UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
      half4 src=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,i.texcoord);
      float raw=SampleSceneDepth(i.texcoord);
      // Before transparent warning rings and spell particles. The sky uses
      // the same texture as the normal skybox, without a cube edge.
      #if UNITY_REVERSED_Z
        if(raw<=0.00001) return FarSky(i.texcoord,0,src);
        float d=raw;
      #else
        if(raw>=.99999) return FarSky(i.texcoord,1,src);
        float d=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
      #endif
      float3 p=ComputeWorldSpacePosition(i.texcoord,d,UNITY_MATRIX_I_VP);
      float3 eye=GetCameraPositionWS();
      float3 ray=p-eye;
      float dist=length(ray);
      // Simpson integral of the exponentially stratified medium, bounded at
      // low altitudes; stable across cascades and camera yaw.
      float mean=(DensityAt(eye.y)+4*DensityAt((p.y+eye.y)*.5)+DensityAt(p.y))/6;
      float alpha=min(_ArcaneVeilParams.w,1-exp(-_ArcaneVeilParams.x*max(0,dist-3)*mean));
      float phase=pow(saturate(dot(ray/max(.01,dist),_ArcaneVeilLightDir.xyz)),6);
      half3 tint=lerp(_ArcaneVeilColor.rgb,_ArcaneVeilScattering.rgb,phase*.4);
      return half4(lerp(src.rgb,tint,alpha),src.a);
   }
   ENDHLSL
  }
 }
}
