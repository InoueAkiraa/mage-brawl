Shader "BrawlArcano/GlacierGroundBlend" {
 Properties {
  _BaseMap("Weathered alpine stone",2D)="white"{}
  _SnowMap("Powder",2D)="white"{}
  _IceMap("Wind-glazed ice",2D)="white"{}
  _BumpMap("Stone normal",2D)="bump"{}
  _SnowNormal("Powder normal",2D)="bump"{}
  _IceNormal("Glaze normal",2D)="bump"{}
  _StoneSurface("Stone packed AO/smooth",2D)="white"{}
  _SnowSurface("Snow packed AO/smooth",2D)="white"{}
  _IceSurface("Ice packed AO/smooth",2D)="white"{}
  _BaseColor("Stone pigment",Color)=(1,1,1,1)
  _Seal("Engraved protected dais",Float)=0
  [HideInInspector]_Cull("Cull",Float)=2
  [HideInInspector]_Cutoff("Cutoff",Float)=.5
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "Compacted snow and exposed stone" Tags {"LightMode"="UniversalForward"}
   ZWrite On Cull Back
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   TEXTURE2D(_SnowMap);TEXTURE2D(_IceMap);
   TEXTURE2D(_BumpMap);TEXTURE2D(_SnowNormal);TEXTURE2D(_IceNormal);
   TEXTURE2D(_StoneSurface);TEXTURE2D(_SnowSurface);TEXTURE2D(_IceSurface);
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;float4 _BaseMap_ST;float _Seal;
   CBUFFER_END
   struct In {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float2 uv:TEXCOORD0;half4 cover:COLOR;};
   struct Out {float4 positionCS:SV_POSITION;float3 posWS:TEXCOORD0;half3 normal:TEXCOORD1;half4 tangent:TEXCOORD2;float2 uv:TEXCOORD3;half2 cover:TEXCOORD4;half fog:TEXCOORD5;};
   Out Vert(In v) {
     Out o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);o.positionCS=p.positionCS;o.posWS=p.positionWS;
     VertexNormalInputs n=GetVertexNormalInputs(v.normalOS,v.tangentOS);
     o.normal=n.normalWS;o.tangent=half4(n.tangentWS,v.tangentOS.w*GetOddNegativeScale());o.uv=TRANSFORM_TEX(v.uv,_BaseMap);
     o.cover=v.cover.rg;o.fog=ComputeFogFactor(p.positionCS.z);return o;
   }
   void Detail(int layer,float2 uv,float2 dx,float2 dy,out half3 normal,out half4 surface){
      [branch] if(layer==0){normal=UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_BumpMap,sampler_BaseMap,uv,dx,dy),.91);surface=SAMPLE_TEXTURE2D_GRAD(_StoneSurface,sampler_BaseMap,uv,dx,dy);}
      else if(layer==1){normal=UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_SnowNormal,sampler_BaseMap,uv,dx,dy),.47);surface=SAMPLE_TEXTURE2D_GRAD(_SnowSurface,sampler_BaseMap,uv,dx,dy);}
      else{normal=UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_IceNormal,sampler_BaseMap,uv,dx,dy),.64);surface=SAMPLE_TEXTURE2D_GRAD(_IceSurface,sampler_BaseMap,uv,dx,dy);}
   }
   float SealLine(float value,float width){return 1-smoothstep(width,width+.014,abs(value));}
   half4 Frag(Out i):SV_Target {
     half3 stone=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
     half3 powder=SAMPLE_TEXTURE2D(_SnowMap,sampler_BaseMap,i.uv).rgb;
     half3 ice=SAMPLE_TEXTURE2D(_IceMap,sampler_BaseMap,i.uv).rgb;
     // Small scanned grain breaks the interpolated edges without square cells.
     float amount=smoothstep(.35,.78,i.cover.x+(powder.r-.55)*.14);
     float glaze=saturate(i.cover.y*(.5+ice.r*.5))*(1-amount);
     if(_Seal>.5){amount=0;glaze=0;}
     half3 w=half3(max(0,1-amount-glaze),amount,glaze);
     half3 albedo=stone*_BaseColor.rgb*w.x+powder*w.y+ice*w.z;
     int first=0;if(w[1]>w[first])first=1;if(w[2]>w[first])first=2;
     int second=first==0?1:0;[unroll] for(int k=0;k<3;k++)if(k!=first&&w[k]>w[second])second=k;
     half3 n0,n1;half4 p0,p1;float2 dx=ddx(i.uv),dy=ddy(i.uv);
     Detail(first,i.uv,dx,dy,n0,p0);n1=n0;p1=p0;half blend=w[second]/max(.001,w[first]+w[second]);
     [branch] if(blend>.028)Detail(second,i.uv,dx,dy,n1,p1);
     half4 surf=lerp(p0,p1,blend);
     SurfaceData s=(SurfaceData)0;s.albedo=albedo;s.normalTS=normalize(lerp(n0,n1,blend));s.occlusion=lerp(1,surf.g,.61);
     s.smoothness=surf.a;s.metallic=0;s.alpha=1;
     if(_Seal>.5){
        float2 p=i.posWS.xz;float r=length(p),a=atan2(p.y,p.x);
        float circle=max(SealLine(r-2.03,.017),max(SealLine(r-1.74,.015),SealLine(r-1.51,.009)));
        float ticks=SealLine(sin(a*16),.075)*smoothstep(1.76,1.80,r)*(1-smoothstep(1.96,1.99,r));
        float compass=SealLine(r-(.86+.49*cos(a*4)),.016);
        compass=max(compass,SealLine(r-(.90+.45*cos((a+.785398)*4)),.012));
        float mark=saturate(max(circle,max(compass,ticks)))*(1-smoothstep(2.10,2.15,r));
        s.albedo=lerp(s.albedo,half3(.18,.54,.70),mark*.91);s.emission=mark*half3(.042,.44,.73);s.smoothness=lerp(s.smoothness,.61,mark);
     }
     half3 n=normalize(i.normal),t=normalize(i.tangent.xyz),b=cross(n,t)*i.tangent.w;
     InputData d=(InputData)0;d.positionWS=i.posWS;d.positionCS=i.positionCS;
     d.normalWS=NormalizeNormalPerPixel(TransformTangentToWorld(s.normalTS,half3x3(t,b,n)));
     d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.posWS);d.shadowCoord=TransformWorldToShadowCoord(i.posWS);
     d.bakedGI=SampleSH(d.normalWS);d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
     d.shadowMask=half4(1,1,1,1);d.vertexLighting=VertexLighting(i.posWS,d.normalWS);d.fogCoord=i.fog;
     half4 color=UniversalFragmentPBR(d,s);color.rgb=MixFog(color.rgb,i.fog);return color;
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
