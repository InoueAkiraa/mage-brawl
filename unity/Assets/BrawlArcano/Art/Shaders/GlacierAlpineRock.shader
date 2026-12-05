Shader "BrawlArcano/GlacierAlpineRock" {
 Properties {
  _RockMap("Alpine rock scan",2D)="white"{}
  _SnowMap("Snow scan",2D)="white"{}
  _RockNormal("Rock face normal",2D)="bump"{}
  _RockSurface("Rock face AO green",2D)="white"{}
  _BaseColor("Pigment",Color)=(1,1,1,1)
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "DEM alpine rock and snow" Tags {"LightMode"="UniversalForward"}
   ZWrite On Cull Back
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_RockMap);SAMPLER(sampler_RockMap);
   TEXTURE2D(_SnowMap);TEXTURE2D(_RockNormal);TEXTURE2D(_RockSurface);
   CBUFFER_START(UnityPerMaterial)
     half4 _BaseColor;
   CBUFFER_END
   struct In {float4 positionOS:POSITION;float3 normalOS:NORMAL;half4 color:COLOR;};
   struct Out {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half weight:TEXCOORD2;half fog:TEXCOORD3;};
   Out Vert(In v){
     Out o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);o.positionCS=p.positionCS;o.world=p.positionWS;
     o.normal=TransformObjectToWorldNormal(v.normalOS);o.weight=v.color.r;o.fog=ComputeFogFactor(p.positionCS.z);return o;
   }
   float AlpineHash(float2 p){
     // Small coherent mineral deposition field, not uniform horizontal bands.
     p=frac(p*float2(.3183099,.3678794)+.18)*17;
     return frac(p.x*p.y*(p.x+p.y));
   }
   float AlpineDrift(float2 p){
     float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
     return lerp(lerp(AlpineHash(i),AlpineHash(i+float2(1,0)),f.x),lerp(AlpineHash(i+float2(0,1)),AlpineHash(i+1),f.x),f.y);
   }
   half4 Frag(Out i):SV_Target{
     float3 n=normalize(i.normal);float3 axis=abs(n);float3 p=i.world;
     // Two continuous projections in steep terrain; the snow mask is
     // preserved on vertices from measured elevation and slope.
     float2 vertical=axis.x>axis.z?p.zy:p.xy;float2 top=p.xz;
     float wt=smoothstep(.38,.86,axis.y);
     half3 rock=lerp(SAMPLE_TEXTURE2D(_RockMap,sampler_RockMap,vertical*.135).rgb,SAMPLE_TEXTURE2D(_RockMap,sampler_RockMap,top*.135).rgb,wt);
     half3 snow=lerp(SAMPLE_TEXTURE2D(_SnowMap,sampler_RockMap,vertical*.17).rgb,SAMPLE_TEXTURE2D(_SnowMap,sampler_RockMap,top*.17).rgb,wt);
     // The DEM's measured snow mask is the seed, not the final material.
     // Evaluate slope and altitude AFTER the authored dramatic scale of
     // each massif: talus sheds snow, ledges and hollows hold bright powder.
     float drift=AlpineDrift(p.xz*.075+float2(p.y*.021,-p.y*.016));
     float high=smoothstep(5,49,p.y+(drift-.5)*18);
     float shelf=smoothstep(.31,.83,n.y);
     float steep=1-smoothstep(.10,.57,n.y);
     float score=i.weight*.76+shelf*.24+high*.22+(drift-.5)*.23+(rock.r-.23)*.13-steep*.16;
     float coverage=smoothstep(.32,.61,score);
     // One dominant projection per extra map: 2 additional samples only.
     // The tangent contributions are projected off the actual geometric
     // normal, avoiding singular tangent frames and keeping silhouette
     // geometry and the sole existing directional sun untouched.
     bool upper=axis.y>.62;
     bool xface=axis.x>axis.z;
     float2 detailUV=(upper?top:vertical)*.20;
     half3 detail=UnpackNormalScale(SAMPLE_TEXTURE2D(_RockNormal,sampler_RockMap,detailUV),.72);
     half ao=SAMPLE_TEXTURE2D(_RockSurface,sampler_RockMap,detailUV).g;
     float3 U=upper||!xface?float3(1,0,0):float3(0,0,1);
     float3 V=upper?float3(0,0,1):float3(0,1,0);
     float3 tangent=U-dot(n,U)*n,bitangent=V-dot(n,V)*n;
     float3 nDetail=normalize(n+(tangent*detail.x+bitangent*detail.y)*(.82*(1-coverage)));
     half3 granite=rock*_BaseColor.rgb*half3(.40,.54,.66)*lerp(.67,1.04,ao);
     granite*=.78+.31*drift;
     half3 powder=snow*half3(1.13,1.15,1.19)*(.93+.11*drift);
     half3 c=lerp(granite,powder,coverage);
     Light sun=GetMainLight();float nd=saturate(dot(nDetail,sun.direction));
     half3 ambient=max(half3(.10,.12,.15),SampleSH(n));
     half3 rgb=c*(ambient*.40+sun.color*(.09+nd*.70));
     return half4(MixFog(rgb,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
