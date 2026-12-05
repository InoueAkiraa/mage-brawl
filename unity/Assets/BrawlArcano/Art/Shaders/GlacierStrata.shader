Shader "BrawlArcano/GlacierStrata" {
 Properties{
  _BaseMap("Scanned fractured clear ice",2D)="white"{}
  _FrostMap("Scanned cloudy ice",2D)="white"{}
  _IceNormal("Ice normal",2D)="bump"{}
  _IceSurface("AO green • smooth alpha",2D)="white"{}
  _BaseColor("Ice pigment",Color)=(.57,.82,1,1)
  _Mode("0 stratified, 1 deep, 2 frost",Float)=0
  _EmissionColor("Hit pulse",Color)=(0,0,0,0)
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass{
   Name "Fractured glacial strata" Tags{"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   TEXTURE2D(_FrostMap);TEXTURE2D(_IceNormal);TEXTURE2D(_IceSurface);
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor,_EmissionColor;float4 _BaseMap_ST;float _Mode;
   CBUFFER_END
   struct A{float4 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half fog:TEXCOORD2;};
   V Vert(A v){V o;VertexPositionInputs p=GetVertexPositionInputs(v.pos.xyz);o.pos=p.positionCS;o.world=p.positionWS;o.normal=TransformObjectToWorldNormal(v.normal);o.fog=ComputeFogFactor(p.positionCS.z);return o;}
   float H(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float N(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(H(i),H(i+float2(1,0)),f.x),lerp(H(i+float2(0,1)),H(i+float2(1,1)),f.x),f.y);}
   half4 Frag(V i):SV_Target{
    half3 n=normalize(i.normal),v=normalize(GetWorldSpaceViewDir(i.world));
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    half3 axis=abs(n);float3 p=i.world;
    // World metres, not the nonuniformly scaled source UV. Vertical
    // strata stay aligned along actual cliffs, icicles and frozen arches.
    float2 plane=axis.y>.64?p.xz:axis.x>axis.z?p.zy:p.xy;
    float2 offset=axis.y>.64?v.xz:axis.x>axis.z?v.zy:v.xy;
    float2 uv=plane*float2(.63,.14);
    float macro=N(p.xz*.165+float2(p.y*.04,7.1));
    half3 scan=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
    half3 frostScan=SAMPLE_TEXTURE2D(_FrostMap,sampler_BaseMap,uv*.82+float2(.37,.16)).rgb;
    half3 interior=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv*1.41+offset*(.12+.07*macro)+float2(.24,.47)).rgb;
    half4 packed=SAMPLE_TEXTURE2D(_IceSurface,sampler_BaseMap,uv);
    half3 nts=UnpackNormalScale(SAMPLE_TEXTURE2D(_IceNormal,sampler_BaseMap,uv),.68);
    half3 tangent=normalize(cross(abs(n.y)<.91?half3(0,1,0):half3(0,0,1),n));
    n=normalize(n*nts.z+tangent*nts.x*.72+cross(n,tangent)*nts.y*.72);
    float mineral=dot(scan,half3(.2126,.7152,.0722));
    float crack=smoothstep(.28,.72,mineral);
    float stratum=p.y*.86+macro*1.66+.12*sin(p.x*.43+p.z*.33);
    float bed=.5+.5*sin(stratum);float band=pow(saturate(.5+.5*sin(stratum*.83)),7);
    float fres=pow(1-saturate(dot(n,v)),2.7);
    float nd=saturate(dot(n,sun.direction));float spec=pow(saturate(dot(n,normalize(sun.direction+v))),lerp(16,43,packed.a));
    half3 dark=half3(.024,.108,.23),ice=half3(.060,.40,.67),frost=half3(.49,.88,1.14);
    half3 rgb=lerp(dark,ice,saturate(.28+.32*bed+.22*macro+mineral*.28));
    rgb=lerp(rgb,interior*1.18,.35);
    rgb=lerp(rgb,frostScan*1.28,saturate(crack*.44+band*.08));
    rgb=lerp(rgb,frost,saturate(fres*.34+crack*.19));
    rgb*=.73+nd*.70;rgb*=.74+.26*sun.shadowAttenuation;
    rgb*=lerp(.65,1,packed.g);
    rgb+=spec*half3(.62,.90,1.17)+half3(.014,.055,.095)*band;
    if(_Mode>.5&&_Mode<1.5)rgb*=half3(.47,.62,.82);
    if(_Mode>1.5)rgb=lerp(rgb,half3(.38,.86,1.07),.21+fres*.28)+half3(.026,.13,.20)*(crack*.35+fres*.5+.15);
    rgb*=lerp(half3(1,1,1),_BaseColor.rgb*1.25,.30);rgb+=_EmissionColor.rgb*.55;
    return half4(MixFog(rgb,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
