Shader "BrawlArcano/AstralGem" {
 Properties {
  _BaseColor("Mineral hue",Color)=(.24,.83,.77,1)
  _EmissionColor("Hit pulse",Color)=(0,0,0,0)
  _InnerGlow("Inclusion luminosity",Range(0,1))=.32
  // Reserved for the monumental powered observatory crown. Other mineral
  // assets keep their original optical response by default.
  _ArcaneRadiance("Powered mineral radiance",Range(0,1))=0
  [HideInInspector]_Cull("Cull",Float)=2
  [HideInInspector]_Cutoff("Cutoff",Float)=.5
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "Aether mineral facets" Tags{"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor,_EmissionColor;float _InnerGlow,_ArcaneRadiance;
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
    half3 n=normalize(i.normal),v=normalize(GetWorldSpaceViewDir(i.world));
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    float nd=saturate(dot(n,sun.direction)),face=saturate(dot(n,v));
    float fres=pow(1-face,2.8),spec=pow(saturate(dot(n,normalize(sun.direction+v))),54)*sun.shadowAttenuation;
    // Imported FBXs can use centimetre-local coordinates. Convert to
    // metre-local coordinates BEFORE sampling inclusions. The pattern
    // follows a moving or rotating crystal, not the world.
    float4x4 model=GetObjectToWorldMatrix();
    float3 metres=i.local*float3(length(model._m00_m10_m20),length(model._m01_m11_m21),length(model._m02_m12_m22));
    float3 p=metres*4.7;
    float3 ray=normalize(TransformWorldToObjectDir(v));
    float3 inner=p-ray*(.45+.35*face);
    float cloud=N(inner*.84)+.30*N(inner*2.65+float3(5.1,2.3,6.8));
    float twist=N(inner*.77+float3(8.2,-1.1,2.7));
    float vein=abs(sin(dot(inner,float3(2.2,.9,1.4))+twist*3.1));
    float second=abs(sin(dot(inner,float3(-1.5,2.8,.83))+twist*2.15+2.1));
    float fine=(1-smoothstep(.040,.040+max(.042,fwidth(vein)*.65),vein))*.72+
       (1-smoothstep(.021,.021+max(.030,fwidth(second)*.60),second))*.28;
    float core=smoothstep(.42,1.02,cloud)*(.38+.62*face);
    half3 hue=max(_BaseColor.rgb,half3(.005,.005,.005));hue/=max(.12,max(hue.r,max(hue.g,hue.b)));
    float facet=saturate(dot(n,normalize(float3(.47,.71,-.35)))*.48+.48);
    half3 body=half3(.014,.019,.025)+hue*(.08+.15*facet+.12*nd);
    half3 lit=half3(.035,.058,.075)+hue*(.53+core*.72);
    half3 rgb=lerp(body,lit,saturate(core*.65+fine*.56));
    half3 env=max(half3(.11,.13,.15),SampleSH(n));
    rgb*=env*.53+sun.color*(.42+nd*.48)*(.55+.45*sun.shadowAttenuation);
    rgb+=hue*(fine*.26+pow(core,1.45)*_InnerGlow*.86+_ArcaneRadiance*(.31+.69*core));
    rgb=lerp(rgb,half3(.52,.67,.78)*(.46+.54*nd)+hue*.28,saturate(fres*.50+spec*.92));
    rgb+=spec*half3(.78,.92,1.0)+_EmissionColor.rgb*(.23+.30*core);
    return half4(MixFog(rgb,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
