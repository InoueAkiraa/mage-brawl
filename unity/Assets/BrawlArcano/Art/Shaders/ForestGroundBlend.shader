Shader "BrawlArcano/ForestGroundBlend" {
 Properties {
  _BaseMap("Compacted earth",2D)="white"{}
  _RockMap("Pebbles",2D)="white"{}
  _MossMap("Woodland moss",2D)="white"{}
  _LeafMap("Leaf litter",2D)="white"{}
  _BumpMap("Earth normal",2D)="bump"{}
  _RockNormal("Gravel normal",2D)="bump"{}
  _MossNormal("Moss normal",2D)="bump"{}
  _LeafNormal("Leaves normal",2D)="bump"{}
  _EarthSurface("Earth • AO green, smooth alpha",2D)="white"{}
  _RockSurface("Gravel • AO green, smooth alpha",2D)="white"{}
  _MossSurface("Moss • AO green, smooth alpha",2D)="white"{}
  _LeafSurface("Leaves • AO green, smooth alpha",2D)="white"{}
  _BaseColor("Pigment",Color)=(1,1,1,1)
  [HideInInspector]_Cull("Cull",Float)=2
  [HideInInspector]_Cutoff("Cutoff",Float)=.5
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "Woodland ground shared physical surface" Tags {"LightMode"="UniversalForward"}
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
   TEXTURE2D(_RockMap);TEXTURE2D(_MossMap);TEXTURE2D(_LeafMap);
   TEXTURE2D(_BumpMap);TEXTURE2D(_RockNormal);TEXTURE2D(_MossNormal);TEXTURE2D(_LeafNormal);
   TEXTURE2D(_EarthSurface);TEXTURE2D(_RockSurface);TEXTURE2D(_MossSurface);TEXTURE2D(_LeafSurface);
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;float4 _BaseMap_ST;
   CBUFFER_END
   struct In {float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float2 uv:TEXCOORD0;half4 soil:COLOR;};
   struct Out {float4 positionCS:SV_POSITION;float3 posWS:TEXCOORD0;half3 normal:TEXCOORD1;half4 tangent:TEXCOORD2;float2 uv:TEXCOORD3;half4 weights:TEXCOORD4;half fog:TEXCOORD5;};
   Out Vert(In v){
    Out o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);
    o.positionCS=p.positionCS;o.posWS=p.positionWS;
    VertexNormalInputs n=GetVertexNormalInputs(v.normalOS,v.tangentOS);
    o.normal=n.normalWS;o.tangent=half4(n.tangentWS,v.tangentOS.w*GetOddNegativeScale());
    o.uv=TRANSFORM_TEX(v.uv,_BaseMap);
    half3 w=saturate(v.soil.rgb);o.weights=half4(max(0,1-w.r-w.g-w.b),w);
    o.fog=ComputeFogFactor(p.positionCS.z);return o;
   }
   #define SAMPLE(tex) SAMPLE_TEXTURE2D(tex,sampler_BaseMap,i.uv)
   void Detail(int layer,float2 uv,float2 dx,float2 dy,out half3 normal,out half4 surface){
      // Sample only the dominant detail layers; explicit gradients keep
      // mip selection stable when adjacent pixels select different layers.
      [branch] if(layer==0){
        normal=UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_BumpMap,sampler_BaseMap,uv,dx,dy),.88);
        surface=SAMPLE_TEXTURE2D_GRAD(_EarthSurface,sampler_BaseMap,uv,dx,dy);
      }else if(layer==1){
        normal=UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_RockNormal,sampler_BaseMap,uv,dx,dy),.92);
        surface=SAMPLE_TEXTURE2D_GRAD(_RockSurface,sampler_BaseMap,uv,dx,dy);
      }else if(layer==2){
        normal=UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_MossNormal,sampler_BaseMap,uv,dx,dy),.80);
        surface=SAMPLE_TEXTURE2D_GRAD(_MossSurface,sampler_BaseMap,uv,dx,dy);
      }else{
        normal=UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_LeafNormal,sampler_BaseMap,uv,dx,dy),.85);
        surface=SAMPLE_TEXTURE2D_GRAD(_LeafSurface,sampler_BaseMap,uv,dx,dy);
      }
   }
   half4 Frag(Out i):SV_Target {
    half4 w=max(half4(0,0,0,0),i.weights);w/=max(.001,dot(w,half4(1,1,1,1)));
    // Break down interpolated soil boundaries using material-scale detail,
    // without producing visible square terrain cells.
    half4 a0=SAMPLE(_BaseMap),a1=SAMPLE(_RockMap),a2=SAMPLE(_MossMap),a3=SAMPLE(_LeafMap);
    half4 micro=half4(a0.r,a1.r,a2.g,a3.r);
    w*=.73+micro*.81;w/=max(.001,dot(w,half4(1,1,1,1)));
    SurfaceData s=(SurfaceData)0;
    s.albedo=(a0.rgb*w.x+a1.rgb*w.y+a2.rgb*w.z+a3.rgb*w.w)*_BaseColor.rgb;
    int first=0;
    [unroll] for(int k=1;k<4;k++){if(w[k]>w[first])first=k;}
    int second=first==0?1:0;
    [unroll] for(int k=0;k<4;k++){if(k!=first&&w[k]>w[second])second=k;}
    float2 dx=ddx(i.uv),dy=ddy(i.uv);
    half3 n0,n1;half4 p0,p1;
    Detail(first,i.uv,dx,dy,n0,p0);n1=n0;p1=p0;
    half blend=w[second]/max(.001,w[first]+w[second]);
    [branch] if(blend>.025)Detail(second,i.uv,dx,dy,n1,p1);
    s.normalTS=normalize(lerp(n0,n1,blend));half4 packed=lerp(p0,p1,blend);
    s.metallic=0;s.smoothness=packed.a;s.occlusion=lerp(1,packed.g,.72);s.alpha=1;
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
