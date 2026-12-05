Shader "BrawlArcano/VolcanicSmoke"{
 Properties{_BaseColor("Ash tint",Color)=(1,1,1,1)}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
  Pass{Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
   struct Out{float4 positionCS:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
   Out Vert(In v){Out o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.color=v.color*_BaseColor;o.uv=v.uv;o.world=TransformObjectToWorld(v.positionOS.xyz);return o;}
   float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float N(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
   half4 Frag(Out i):SV_Target{
    float2 p=i.uv*2-1;float n=N(p*3.7+_Time.y*.15)+N(p*8.2)*.45;
    float r=length(p+float2(N(p*2.3)-.5,N(p*2.3+5)-.5)*.26);
    half alpha=pow(saturate(1-r+(n-.72)*.32),1.3)*i.color.a*saturate(1-max(abs(p.x),abs(p.y)));
    half3 c=i.color.rgb*(.54+n*.65);
    float clearance=smoothstep(.16,1.28,distance(i.world,GetCameraPositionWS()));
    return half4(c,alpha*clearance);
   }
   ENDHLSL
  }
 }
}
