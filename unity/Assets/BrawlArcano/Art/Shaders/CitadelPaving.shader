Shader "BrawlArcano/CitadelPaving" {
 Properties {
  _BaseMap("Sandstone relief",2D)="white"{}
  _BumpMap("Stone normal",2D)="bump"{}
  _StoneSurface("Stone AO/roughness",2D)="white"{}
  _MossMap("Weathered moss",2D)="white"{}
  _MossNormal("Moss normal",2D)="bump"{}
  _MossSurface("Moss AO/roughness",2D)="white"{}
  _BaseColor("Mineral pigment",Color)=(1,1,1,1)
  [HideInInspector]_PavingPalette("Batched mineral palette",Float)=0
  [HideInInspector]_Tint1("Warm",Color)=(1,1,1,1)
  [HideInInspector]_Tint2("Cool",Color)=(1,1,1,1)
  [HideInInspector]_Tint3("Pale",Color)=(1,1,1,1)
  [HideInInspector]_Tint4("Weathered",Color)=(1,1,1,1)
  _EmissionColor("Impact",Color)=(0,0,0,0)
  _BumpScale("Relief strength",Range(0,2))=1
  [HideInInspector]_Cull("Cull",Float)=2
  [HideInInspector]_Cutoff("Cutoff",Float)=.5
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "Weathered layered sandstone" Tags {"LightMode"="UniversalForward"}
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
   TEXTURE2D(_BumpMap);TEXTURE2D(_StoneSurface);TEXTURE2D(_MossMap);TEXTURE2D(_MossNormal);TEXTURE2D(_MossSurface);
   CBUFFER_START(UnityPerMaterial)
     half4 _BaseColor,_EmissionColor,_Tint1,_Tint2,_Tint3,_Tint4;float4 _BaseMap_ST;float _BumpScale,_PavingPalette;
   CBUFFER_END
   struct A{float4 pos:POSITION;float3 n:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;half4 color:COLOR;};
   struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 n:TEXCOORD1;half4 tangent:TEXCOORD2;float2 uv:TEXCOORD3;half4 weather:TEXCOORD4;half fog:TEXCOORD5;};
   V Vert(A v){
    V o;VertexPositionInputs p=GetVertexPositionInputs(v.pos.xyz);VertexNormalInputs n=GetVertexNormalInputs(v.n,v.tangent);
    o.pos=p.positionCS;o.world=p.positionWS;o.n=n.normalWS;o.tangent=half4(n.tangentWS,v.tangent.w*GetOddNegativeScale());
    o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.weather=v.color;o.fog=ComputeFogFactor(o.pos.z);return o;
   }
   half4 Frag(V i):SV_Target{
    // Vertices encode distance from the actual chipped seam, location of
    // sheltered growth, and stone-to-stone pigment. Texture detail breaks
    // the masks into mineral grains, rather than a uniform green stripe.
    float2 stUV=i.uv+float2(i.weather.b*3.71,i.weather.b*1.97);
    // The blue channel is constant on each slab, so this does not distort
    // the tangent basis or introduce cross-slab texture discontinuities.
    half4 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,stUV);
    half4 props=SAMPLE_TEXTURE2D(_StoneSurface,sampler_BaseMap,stUV);
    half3 nor=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BaseMap,stUV),_BumpScale);
    float seam=saturate(i.weather.r),shelter=saturate(i.weather.g);
    float grain=saturate(albedo.r*1.7);
    float mossWeight=smoothstep(.15,.76,shelter*(.38+seam*.83)+grain*.14)*smoothstep(.07,.68,seam);
    // Vertex tint variants were formerly five separate material draws.
    // Each triangle has a constant discrete palette index.
    half3 tint=_BaseColor.rgb;
    if(_PavingPalette>.5){
      int variant=(int)round(i.weather.a*4);
      tint=variant==1?_Tint1.rgb:variant==2?_Tint2.rgb:variant==3?_Tint3.rgb:variant==4?_Tint4.rgb:_BaseColor.rgb;
    }
    half3 rgb=albedo.rgb*tint*(.89+i.weather.b*.22);
    // Fine pale chipped shoulders catch light; darker damp seams retain AO.
    rgb*=lerp(1,.87,seam*seam*.78);
    rgb+=half3(.034,.028,.026)*smoothstep(.42,.8,seam)*(1-smoothstep(.89,1,seam));
    [branch] if(mossWeight>.018){
      float2 mu=i.uv*1.41+float2(.8,1.7);
      half4 moss=SAMPLE_TEXTURE2D(_MossMap,sampler_BaseMap,mu);
      half3 mn=UnpackNormalScale(SAMPLE_TEXTURE2D(_MossNormal,sampler_BaseMap,mu),.87);
      half4 mp=SAMPLE_TEXTURE2D(_MossSurface,sampler_BaseMap,mu);
      float patch=mossWeight*(.38+.62*smoothstep(.065,.35,moss.g+.11))*.95;
      rgb=lerp(rgb,moss.rgb,patch);nor=normalize(lerp(nor,mn,patch));props=lerp(props,mp,patch);
    }
    SurfaceData s=(SurfaceData)0;s.albedo=max(0,rgb);s.alpha=1;s.metallic=0;
    s.occlusion=lerp(1,props.g,.76)*lerp(1,.88,seam*seam);s.smoothness=props.a;
    s.normalTS=nor;s.emission=_EmissionColor.rgb;
    half3 n=normalize(i.n),t=normalize(i.tangent.xyz),b=cross(n,t)*i.tangent.w;
    InputData d=(InputData)0;d.positionWS=i.world;d.positionCS=i.pos;
    d.normalWS=NormalizeNormalPerPixel(TransformTangentToWorld(nor,half3x3(t,b,n)));
    d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);d.shadowCoord=TransformWorldToShadowCoord(i.world);
    d.bakedGI=SampleSH(d.normalWS);d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
    d.shadowMask=half4(1,1,1,1);d.vertexLighting=VertexLighting(i.world,d.normalWS);d.fogCoord=i.fog;
    half4 color=UniversalFragmentPBR(d,s);color.rgb=MixFog(color.rgb,i.fog);return color;
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
