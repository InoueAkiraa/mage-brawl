Shader "BrawlArcano/StaffGem" {
 Properties {
  _BaseColor("Element pigment",Color)=(.24,.83,.77,1)
  _EmissionColor("Hit pulse",Color)=(0,0,0,0)
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass {
   Name "Facet light" Tags{"LightMode"="UniversalForward"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor,_EmissionColor;
   CBUFFER_END
   struct A{float4 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float3 local:TEXCOORD2;half fog:TEXCOORD3;};
   V Vert(A v){V o;VertexPositionInputs p=GetVertexPositionInputs(v.pos.xyz);o.pos=p.positionCS;o.world=p.positionWS;o.normal=TransformObjectToWorldNormal(v.normal);o.local=v.pos.xyz;o.fog=ComputeFogFactor(o.pos.z);return o;}
   half4 Frag(V i):SV_Target{
    half3 n=normalize(i.normal),view=normalize(GetWorldSpaceViewDir(i.world));Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    float nd=saturate(dot(n,sun.direction)),fres=pow(1-saturate(dot(n,view)),2.65);
    float glint=pow(saturate(dot(n,normalize(sun.direction+view))),27);
    // A broad inner band and sparse fine fractures make the crystal feel
    // cut and mineral, rather than a featureless flat emission colour.
    float depth=saturate(.5+.5*sin(i.local.y*9.4+i.local.z*5.7+i.local.x*6.4));
    float cut=pow(saturate(1-abs(sin(i.local.y*15+i.local.x*10+depth*1.3))),18);
    float face=saturate(dot(n,normalize(float3(.5,.7,.28)))*.55+.47);
    // A staff changes its entire optical hue, not merely a teal tint.
    // White specular cuts remain visible across all eight spell families.
    half3 hue=max(half3(.012,.012,.012),_BaseColor.rgb);
    hue/=max(.20,max(hue.r,max(hue.g,hue.b)));
    half3 dark=half3(.036,.033,.040)+hue*.14;
    half3 jewel=half3(.08,.075,.075)+hue*.78;
    half3 glow=half3(.18,.17,.20)+hue*1.68;
    half3 rgb=lerp(dark,jewel,face*.65+nd*.20)*(.74+.33*depth);
    rgb=lerp(rgb,glow,saturate(fres*.64+glint*.73+cut*.15));
    rgb+=hue*(.095+.07*depth)+glint*half3(1.04,1.12,1.18)+_EmissionColor.rgb*.72;
    rgb*=.86+.20*sun.shadowAttenuation;
    return half4(MixFog(rgb,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
