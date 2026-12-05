Shader "BrawlArcano/MoltenLava"{
 Properties{
  _BaseColor("Molten color",Color)=(1,.85,.65,1)
  _Crust("Cooling basalt",Color)=(.095,.075,.09,1)
  _Scale("Flow scale",Float)=1.0
  _Rim("Hot channel edge",Range(0,1))=0
  _Cooling("Cooled crust coverage",Range(0,.7))=.02
  _FlowMap("Periodic flow field",2D)="gray"{}
  _RockMap("Basalt scan",2D)="gray"{}
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass{
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_FlowMap);SAMPLER(sampler_FlowMap);
   TEXTURE2D(_RockMap);SAMPLER(sampler_RockMap);
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor,_Crust;float _Scale,_Rim,_Cooling;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;};
   struct Out{float4 positionCS:SV_POSITION;float3 pos:TEXCOORD0;half fog:TEXCOORD1;};
   Out Vert(In v){Out o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);o.positionCS=p.positionCS;o.pos=p.positionWS;o.fog=ComputeFogFactor(p.positionCS.z);return o;}
   half4 Frag(Out i):SV_Target{
    float2 x=(i.pos.xz+float2(i.pos.y*.41,i.pos.y*.63))*_Scale*.25;
    float t=_Time.y*.035;
    float2 uv=float2(x.x*.87+x.y*.49,-x.x*.49+x.y*.87);
    float3 slow=SAMPLE_TEXTURE2D(_FlowMap,sampler_FlowMap,uv*.48+float2(t*.12,-t*.18)).rgb;
    float2 warp=(slow.rg-.5)*.64;
    float3 flow=SAMPLE_TEXTURE2D(_FlowMap,sampler_FlowMap,uv*float2(.72,1.12)+warp+float2(t*.71,-t*.28)).rgb;
    float3 fast=SAMPLE_TEXTURE2D(_FlowMap,sampler_FlowMap,uv*2.25+warp*.6+float2(-t*.31,t*.56)).rgb;
    float grain=SAMPLE_TEXTURE2D(_RockMap,sampler_RockMap,uv*5.3).r;
    float ridges=flow.r*.74+slow.g*.26+(fast.g-.5)*.11;
    // Rolling sheets of liquid and elongated basalt islands, not a tiled Voronoi diagram.
    float crust=smoothstep(.36,.63,ridges+_Cooling+(grain-.5)*.065)*(1-_Rim*.94);
    float streak=smoothstep(.25,.62,flow.g*.51+fast.r*.29+fast.b*.20);
    float heat=saturate((1-ridges)*.66+streak*.36+_Rim*.27);
    half3 liquid=lerp(half3(.48,.022,.003),half3(2.05,.29,.018),pow(heat,1.3));
    liquid+=half3(.28,.075,.008)*smoothstep(.72,.96,fast.r)*(1-crust);
    half3 cooled=_Crust.rgb*(.70+grain*.62)+half3(.14,.026,.010)*(1-smoothstep(.47,.74,ridges));
    half3 rgb=lerp(liquid,cooled,crust)*_BaseColor.rgb;
    return half4(MixFog(rgb,i.fog),1);
   }
   ENDHLSL
  }
 }
}
