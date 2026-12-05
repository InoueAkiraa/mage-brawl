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
   #include "LiveEventSky.hlsl"
   #include "RitualSkyEffect.hlsl"
   float4 _ArcaneVeilParams;
   half4 _ArcaneVeilColor,_ArcaneVeilScattering;
   float4 _ArcaneVeilLightDir;
   TEXTURE2D(_ArcaneSkyPanorama);SAMPLER(sampler_ArcaneSkyPanorama);
   float4 _ArcaneSkyLook;
   half4 _ArcaneSkyTint;
   TEXTURE3D(_ArcaneCloudVolume);SAMPLER(sampler_ArcaneCloudVolume);
   float4 _ArcaneCloudParams;float _ArcaneCloudQuality;
   // Live event: distant bank rise, density addition, and continuous
   // horizontal displacement of the existing optical field. Zero = base.
   float4 _ArcaneLiveCloud;
   half4 _ArcaneCloudTint;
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
      return half4(ArcaneRitualSky(ArcaneLiveEventSky(c*_ArcaneSkyTint.rgb*_ArcaneSkyLook.x,d),d),original.a);
   }
   float DensityAt(float y) {
      // Do not infinitely amplify fog below an island, and do not flatten
      // the foreground with a uniform overlay. Units are metres.
      float h=max(-4,y-_ArcaneVeilParams.z);
      return exp(-_ArcaneVeilParams.y*h);
   }
   float CloudDensity(float3 p,float3 wind,float mip){
      float far=smoothstep(45,78,length(p.xz));
      // Do not let the cloud sea conceal the safe walking lip or any
      // moving floor. Only scenic banks beyond the combat boundary rise.
      float rise=far*max(0,_ArcaneLiveCloud.x);
      if(rise>0)rise*=.80+.20*sin(p.x*.048+p.z*.026+_ArcaneLiveCloud.w*.04);
      if(p.y>lerp(-5.5,17,far)+rise||p.y<-47) return 0;
      float4 n=SAMPLE_TEXTURE3D_LOD(_ArcaneCloudVolume,sampler_ArcaneCloudVolume,
          (p+wind)*float3(.016,.032,.016),mip);
      float coverage=smoothstep(.28,.72,n.b);
      float ceiling=lerp(-11.7,10,far)+coverage*6.0+rise;
      float h=saturate((p.y+47)/max(1,ceiling+47));
      float vertical=smoothstep(0,.18,h)*(1-smoothstep(.79,1,h));
      float billow=n.r*.82+n.g*.18+(coverage-.5)*.20+(n.a-.5)*.065;
      float threshold=.505+(1-vertical)*.11+(1-coverage)*.045;
      return smoothstep(threshold,threshold+.125,billow)*vertical*(.43+.57*coverage)*(_ArcaneCloudParams.z+far*_ArcaneLiveCloud.y);
   }
   half3 CloudSea(float3 eye,float3 dir,float sceneDistance,half3 original,float2 pixel){
      if(_ArcaneCloudParams.x<.5) return original;
      float tStart=0,tEnd=min(sceneDistance,_ArcaneCloudParams.y);
      float top=17+max(0,_ArcaneLiveCloud.x);
      // Intersection with the full atmospheric slab; skip all rays that
      // do not reach it, including the foreground's opaque geometry.
      if(abs(dir.y)<.0001){
        if(eye.y>top||eye.y<-47)return original;
      }else {
        float a=(-47-eye.y)/dir.y,b=(top-eye.y)/dir.y;
        tStart=max(0,min(a,b));tEnd=min(tEnd,max(a,b));
      }
      // No volume can exist above the safe island ceiling within 45m.
      // Skip the foreground and advance to either the lower band or the
      // first exit from this cylinder before doing any expensive sampling.
      if(length(eye.xz)<45&&eye.y>-5.5){
        float toLower=dir.y<-.0001?(-5.5-eye.y)/dir.y:1e5;
        float qa=dot(dir.xz,dir.xz),qb=dot(eye.xz,dir.xz),qc=dot(eye.xz,eye.xz)-45*45;
        float toDistant=qa>.0001?(-qb+sqrt(max(0,qb*qb-qa*qc)))/qa:1e5;
        tStart=max(tStart,min(toLower,toDistant));
      }
      float span=tEnd-tStart;
      if(span<.18)return original;
      // Scale the optical sampling budget, not the cloud volume or light.
      // The high path remains byte-for-byte the original 7..22 steps.
      float quality=_ArcaneCloudQuality>0?_ArcaneCloudQuality:1;
      int count=(int)clamp(ceil(span/6.7*quality),max(3,ceil(7*quality)),max(5,ceil(22*quality)));
      float stepLength=span/count;
      // Stable pixel jitter avoids parallel slicing through the cloudfield.
      float jitter=frac(dot(pixel,float2(.06711056,.00583715))*52.9829189);
      float t=tStart+stepLength*(.25+jitter*.50);
      half3 scattered=0;float transmission=1;
      float3 wind=float3(_Time.y*_ArcaneCloudParams.w+_ArcaneLiveCloud.z,0,_Time.y*.11+_ArcaneLiveCloud.w);
      float3 toSun=normalize(_ArcaneVeilLightDir.xyz+float3(0,.10,0));
      float phase=pow(saturate(dot(dir,toSun)),7);
      [loop] for(int k=0;k<22;k++){
        if(k>=count||transmission<.025)break;
        float3 p=eye+dir*t;
        float mip=clamp(stepLength*.065+max(0,t-80)*.005,0,1.65);
        float density=CloudDensity(p,wind,mip);
        if(density>.008){
          // Approximate optical thickness toward the actual sun. This
          // makes shaded interiors blue and exposed billows warm, rather
          // than lighting the surface of an opaque mesh.
          float innerDensity=CloudDensity(p+toSun*3.4,wind,mip+.18);
          float outerDensity=quality>.6?CloudDensity(p+toSun*9,wind,mip+.45):innerDensity*.72;
          float light=exp(-(innerDensity+outerDensity*.65)*2.5);
          float powder=1-exp(-density*3.0);
          half3 shade=half3(.27,.42,.72);
          half3 lit=half3(1.64,1.47,1.22);
          half3 c=lerp(shade,lit,saturate(light*.84+.085+phase*.15));
          c+=phase*powder*half3(.24,.19,.12);
          c=lerp(c,half3(.84,1.03,1.26),saturate(t/280)*.30);
          c*=lerp(half3(1,1,1),_ArcaneCloudTint.rgb,.78);
          float a=1-exp(-density*stepLength*.086);
          scattered+=transmission*a*c;transmission*=1-a;
        }
        t+=stepLength;
      }
      return original*transmission+scattered;
   }
   half4 Frag(Varyings i):SV_Target {
      UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
      half4 src=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,i.texcoord);
      float raw=SampleSceneDepth(i.texcoord);
      // Before transparent warning rings and spell particles. The sky uses
      // the same texture as the normal skybox, without a cube edge.
      #if UNITY_REVERSED_Z
        bool skyPixel=raw<=0.00001;
        float d=skyPixel?0:raw;
      #else
        bool skyPixel=raw>=.99999;
        float d=skyPixel?1:lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
      #endif
      float3 eye=GetCameraPositionWS();
      float3 p=ComputeWorldSpacePosition(i.texcoord,d,UNITY_MATRIX_I_VP);
      float3 ray=p-eye;float dist=length(ray);
      float3 dir=ray/max(.01,dist);
      half3 color;
      if(skyPixel) color=FarSky(i.texcoord,d,src).rgb;
      else{
        // Simpson integral of the existing height veil.
        float mean=(DensityAt(eye.y)+4*DensityAt((p.y+eye.y)*.5)+DensityAt(p.y))/6;
        float alpha=min(_ArcaneVeilParams.w,1-exp(-_ArcaneVeilParams.x*max(0,dist-3)*mean));
        float phase=pow(saturate(dot(dir,_ArcaneVeilLightDir.xyz)),6);
        half3 tint=lerp(_ArcaneVeilColor.rgb,_ArcaneVeilScattering.rgb,phase*.4);
        color=lerp(src.rgb,tint,alpha);
      }
      // Cloud radiance is clipped at the actual opaque depth, not a
      // transparent solid surface. Other arenas branch out immediately.
      color=CloudSea(eye,dir,skyPixel?_ArcaneCloudParams.y:dist,color,i.positionCS.xy);
      return half4(color,src.a);
   }
   ENDHLSL
  }
 }
}
