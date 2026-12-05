Shader "BrawlArcano/StaffGem" {
 Properties {
  _BaseColor("Element pigment",Color)=(.24,.83,.77,1)
  _EmissionColor("Cast pulse",Color)=(0,0,0,0)
  _Pulse("Optical charge",Range(0,1))=0
  _GemCenter("Local bounds centre",Vector)=(0,0,0,0)
  _GemInvSize("Local inverse bounds",Vector)=(1,1,1,0)
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "Cut aether mineral" Tags{"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor,_EmissionColor;float _Pulse;float4 _GemCenter,_GemInvSize;
   CBUFFER_END
   struct A{float4 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float3 local:TEXCOORD2;half fog:TEXCOORD3;};
   V Vert(A v){V o;VertexPositionInputs p=GetVertexPositionInputs(v.pos.xyz);o.pos=p.positionCS;o.world=p.positionWS;o.normal=TransformObjectToWorldNormal(v.normal);o.local=v.pos.xyz;o.fog=ComputeFogFactor(o.pos.z);return o;}
   float Hash(float3 p){p=frac(p*.31831+float3(.11,.37,.71));p*=17.0;return frac(p.x*p.y*p.z*(p.x+p.y+p.z));}
   float N(float3 p){
     float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);
     return lerp(lerp(lerp(Hash(i),Hash(i+float3(1,0,0)),f.x),lerp(Hash(i+float3(0,1,0)),Hash(i+float3(1,1,0)),f.x),f.y),
                 lerp(lerp(Hash(i+float3(0,0,1)),Hash(i+float3(1,0,1)),f.x),lerp(Hash(i+float3(0,1,1)),Hash(i+float3(1,1,1)),f.x),f.y),f.z);
   }
   half4 Frag(V i):SV_Target{
    half3 n=normalize(i.normal),v=normalize(GetWorldSpaceViewDir(i.world));Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    float nd=saturate(dot(n,sun.direction)),face=saturate(dot(n,v));
    float fres=pow(1-face,2.5),spec=pow(saturate(dot(n,normalize(sun.direction+v))),48);
    // Parallax-like interior sampling on the actual cut mineral. Facets keep
    // their true geometric normals; no transparent sorting or environment
    // copy, so the mobile/desktop pipeline remains self-contained.
    float3 p=(i.local-_GemCenter.xyz)*_GemInvSize.xyz*5.6,ray=normalize(TransformWorldToObjectDir(v));
    float3 inner=p-ray*(.54+.36*face);
    float cloudy=N(inner*.88)+.32*N(inner*2.8+4.7);
    float warp=N(inner*.8+float3(4.5,-1.3,8.2));
    float vein1=abs(sin(dot(inner,float3(2.5,1.2,1.85))+warp*2.8));
    float vein2=abs(sin(dot(inner,float3(-1.4,2.3,1.05))+warp*1.7+1.8));
    float fwidths=max(.055,fwidth(vein1)*.70);
    float mineral=(1-smoothstep(.085,.085+fwidths,vein1))*.78+
                  (1-smoothstep(.036,.036+max(.025,fwidth(vein2)),vein2))*.31;
    float innerGlow=smoothstep(.38,1.05,cloudy)*(.44+.36*face);
    float sweep=pow(saturate(.5+.5*sin(dot(inner,float3(.8,2.3,-1.2))-_Time.y*(1.25+_Pulse*6.4))),5);
    half3 hue=max(half3(.009,.009,.009),_BaseColor.rgb);
    hue/=max(.17,max(hue.r,max(hue.g,hue.b)));
    half3 dark=half3(.012,.017,.022)+hue*.026;
    half3 body=half3(.020,.026,.032)+hue*(.13+.19*nd);
    half3 lit=half3(.045,.070,.085)+hue*(.78+innerGlow*.72);
    float facet=saturate(dot(n,normalize(float3(.53,.62,-.38)))*.5+.48);
    half3 rgb=lerp(dark,body,.22+.50*facet+.26*face);
    rgb=lerp(rgb,lit,saturate(innerGlow*.58+mineral*.74+sweep*.10+_Pulse*.13));
    rgb=lerp(rgb,half3(.95,1.02,1.06)*(.58+.40*nd)+hue*.32,saturate(fres*.40+spec*.80));
    rgb+=spec*half3(.74,.85,.94)+hue*mineral*.38+hue*sweep*_Pulse*.25+_EmissionColor.rgb*(.22+.30*innerGlow);
    rgb*=.84+.21*sun.shadowAttenuation;
    return half4(MixFog(rgb,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
