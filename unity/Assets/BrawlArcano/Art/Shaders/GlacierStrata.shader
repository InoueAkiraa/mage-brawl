Shader "BrawlArcano/GlacierStrata" {
 Properties{
  _BaseMap("Mineral detail",2D)="white"{}
  _BaseColor("Ice pigment",Color)=(.57,.82,1,1)
  _Mode("0 stratified, 1 deep, 2 frost",Float)=0
  _EmissionColor("Hit pulse",Color)=(0,0,0,0)
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass{
   Name "Deep-frozen crystalline strata" Tags{"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor,_EmissionColor;float4 _BaseMap_ST;float _Mode;
   CBUFFER_END
   struct A{float4 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;};
   V Vert(A v){V o;VertexPositionInputs p=GetVertexPositionInputs(v.pos.xyz);o.pos=p.positionCS;o.world=p.positionWS;o.normal=TransformObjectToWorldNormal(v.normal);o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.fog=ComputeFogFactor(o.pos.z);return o;}
   float H(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float N(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(H(i),H(i+float2(1,0)),f.x),lerp(H(i+float2(0,1)),H(i+1),f.x),f.y);}
   half4 Frag(V i):SV_Target{
    half3 n=normalize(i.normal),v=normalize(GetWorldSpaceViewDir(i.world));Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    float2 plane=i.world.xz;
    // One low-frequency noise evaluation; the audited mineral texture and
    // inexpensive directional waves handle fine structure. Horizontal
    // layers stay subtle, vertical glacial fault lines dominate the read.
    float macro=N(plane*.43);
    half3 scan=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
    float mineral=dot(scan,half3(.2126,.7152,.0722));
    float stratum=i.world.y*2.1+macro*2.5+.14*sin(i.world.x*.61+i.world.z*.72);
    float bed=.5+.5*sin(stratum);
    float bandLine=pow(saturate(.5+.5*sin(stratum*.91+mineral*.65)),8);
    float fault=abs(sin(i.world.x*1.2+i.world.z*.95+i.world.y*.12+macro*2.9+.23*sin(i.world.y*1.7)));
    float crevasse=1-smoothstep(.027,.13,fault);
    float frostEdge=smoothstep(.07,.14,fault)*(1-smoothstep(.15,.24,fault));
    float micro=mineral;
    float fres=pow(1-saturate(dot(n,v)),2.6);
    float nd=saturate(dot(n,sun.direction));float spec=pow(saturate(dot(n,normalize(sun.direction+v))),18);
    half3 dark=half3(.032,.14,.29),blue=half3(.12,.49,.72),frost=half3(.35,.80,1.02);
    float layers=saturate(.18+bed*.26+macro*.18+mineral*.35);
    half3 rgb=lerp(dark,blue,layers);
    rgb=lerp(rgb,frost,saturate(bandLine*.21+fres*.39+micro*.14+frostEdge*.17));
    rgb*=1-.49*crevasse;
    rgb*=.72+nd*.86;rgb*=.75+.25*sun.shadowAttenuation;
    rgb+=half3(.012,.09,.17)*bandLine*(.25+fres*.5)+half3(.026,.15,.27)*frostEdge+spec*half3(.34,.66,.95);
    if(_Mode>.5&&_Mode<1.5)rgb*=half3(.40,.57,.75);
    if(_Mode>1.5)rgb=lerp(rgb,half3(.43,.83,1.16),(fres*.42+.26))+half3(.018,.06,.10)*bandLine;
    rgb*=lerp(half3(1,1,1),_BaseColor.rgb*1.3,.35);rgb+=_EmissionColor.rgb*.50;
    return half4(MixFog(rgb,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
