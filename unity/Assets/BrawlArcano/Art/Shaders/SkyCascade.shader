Shader "BrawlArcano/SkyCascade"{
 Properties{_BaseColor("Cold falling water",Color)=(.55,.82,1,.58) _FlowMap("Water variation",2D)="gray"{}}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
  Pass{
   Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_FlowMap);SAMPLER(sampler_FlowMap);
   float4 _ArcaneSkyGust,_ArcaneLiveCloud;
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
   struct Out{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half fog:TEXCOORD1;float3 pos:TEXCOORD2;};
   Out Vert(In v){
     Out o;float3 p=TransformObjectToWorld(v.positionOS.xyz);
     // The drain lip remains anchored (uv.y=0). Wind deflects only
     // water falling below the lip, never the floor or its transform.
     float deflect=pow(saturate(v.uv.y),1.65)*_ArcaneSkyGust.z;
     float distant=smoothstep(45,78,length(p.xz));
     p.xz+=_ArcaneSkyGust.xy*(deflect*(4.7+3.6*distant));
     p.y+=deflect*.65*sin(v.uv.y*7-_ArcaneSkyGust.w*2);
     o.positionCS=TransformWorldToHClip(p);o.uv=v.uv;o.fog=ComputeFogFactor(o.positionCS.z);o.pos=p;return o;
   }
   half4 Frag(Out i):SV_Target{
    float2 p=i.uv;float t=_Time.y*.55;
    half3 field=SAMPLE_TEXTURE2D(_FlowMap,sampler_FlowMap,float2(p.x*2.2,p.y*4.0-t)).rgb;
    half grain=SAMPLE_TEXTURE2D(_FlowMap,sampler_FlowMap,float2(p.x*7.5,p.y*2.0-t*.71)).g;
    half edge=smoothstep(0,.16,p.x)*smoothstep(0,.16,1-p.x);
    half tail=1-smoothstep(.72,1,p.y);
    half stream=smoothstep(.22,.74,field.r*.64+grain*.36);
    half3 c=lerp(_BaseColor.rgb*.68,half3(1.05,1.17,1.23),stream*.55+field.b*.18);
    // Transparent water is composed after the cloud pass. Fade it into
    // the cloud band's height instead of painting a bright line on top.
    float far=smoothstep(45,78,length(i.pos.xz));
    float ceiling=lerp(-8.1,14,far)+far*max(0,_ArcaneLiveCloud.x)*.84;
    half cloudFade=smoothstep(ceiling-15,ceiling+1.0,i.pos.y);
    half alpha=_BaseColor.a*edge*tail*(.42+.53*stream)*cloudFade;
    return half4(MixFog(c,i.fog),alpha);
   }
   ENDHLSL
  }
 }
}
