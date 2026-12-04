Shader "BrawlArcano/GlacialIce"{
 Properties{_BaseMap("Mineral stratum",2D)="white"{} _BaseColor("Ice tint",Color)=(.42,.80,.92,1)}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass{
   Name "Glacial facet lighting" Tags{"LightMode"="UniversalForward"} Cull Back ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;float4 _BaseMap_ST;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;};
   struct Out{float4 positionCS:SV_POSITION;float3 pos:TEXCOORD0;half3 norm:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;};
   Out Vert(In v){Out o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);o.positionCS=p.positionCS;o.pos=p.positionWS;o.norm=TransformObjectToWorldNormal(v.normalOS);o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.fog=ComputeFogFactor(p.positionCS.z);return o;}
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
   half4 Frag(Out i):SV_Target{
     half3 n=normalize(i.norm);half3 v=normalize(GetWorldSpaceViewDir(i.pos));Light sun=GetMainLight(TransformWorldToShadowCoord(i.pos));
     float q=i.pos.y*1.7+Noise(i.pos.xz*.66)*4.1+Noise(i.pos.xy*1.8)*1.22;
     float strata=.52+.22*sin(q);float vein=pow(saturate(1-abs(sin(i.pos.x*2.3+i.pos.z*1.4+Noise(i.pos.xz*.8+i.pos.y*.12)*5.1))),15);
     half3 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
     float light=(.48+.52*saturate(dot(n,sun.direction)))*(.72+.28*sun.shadowAttenuation);
     float fres=pow(1-saturate(dot(n,v)),3.5);
     half3 depth=half3(.12,.30,.43),frost=half3(.58,.80,.91);
     half3 color=lerp(depth,frost,strata*.35+tex.r*.26+.15)*_BaseColor.rgb;
     color=color*(.65+light*1.2)+half3(.04,.22,.31)*vein+half3(.46,.72,.86)*fres*.45;
     return half4(MixFog(color,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
