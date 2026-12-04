Shader "BrawlArcano/MoltenLava"{
 Properties{_BaseColor("Molten color",Color)=(1,.35,.06,1) _Crust("Cooling basalt",Color)=(.11,.035,.024,1) _Scale("Crust scale",Float)=1.1}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass{
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor,_Crust;float _Scale;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;};struct Out{float4 positionCS:SV_POSITION;float3 pos:TEXCOORD0;half fog:TEXCOORD1;};
   Out Vert(In v){Out o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);o.positionCS=p.positionCS;o.pos=p.positionWS;o.fog=ComputeFogFactor(p.positionCS.z);return o;}
   float2 Hash(float2 p){return frac(sin(float2(dot(p,float2(127.1,311.7)),dot(p,float2(269.5,183.3))))*43758.5453);}
   float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i).x,Hash(i+float2(1,0)).x,f.x),lerp(Hash(i+float2(0,1)).x,Hash(i+1).x,f.x),f.y);}
   half4 Frag(Out i):SV_Target{
    float2 p=(i.pos.xz+float2(i.pos.y*.42,i.pos.y*.21))*_Scale*1.95;
    float t=_Time.y*.16; p+=float2(Noise(p*.48+t),Noise(p*.43-t))*1.35+float2(t*.17,-t*.11);
    p+=float2(Noise(p*1.7+float2(3.1,t))-.5,Noise(p*1.9+float2(-t,5.4))-.5)*.23;
    float2 cell=floor(p),f=frac(p);float a=20,b=20;
    [unroll] for(int y=-1;y<=1;y++){[unroll] for(int x=-1;x<=1;x++){
       float2 k=float2(x,y);float2 j=k+.18+Hash(cell+k)*.64-f;float d=dot(j,j);
       if(d<a){b=a;a=d;}else if(d<b)b=d;
    }}
    float edge=max(0,sqrt(b)-sqrt(a)+(Noise(p*2.65+t)-.5)*.17);
    float grain=Noise(p*5.7+float2(t,-t));
    float hot=1-smoothstep(.025,.16,edge+grain*.035);
    float islands=smoothstep(.14,.40,edge)*(.72+grain*.28);
    half3 melt=lerp(half3(2.2,.16,.009),half3(3.8,1.18,.085),pow(hot,.62));
    half3 dark=_Crust.rgb*(.54+grain*.92)+half3(.14,.025,.012)*(1-islands);
    half3 rgb=lerp(melt,dark,smoothstep(.13,.37,edge))*_BaseColor.rgb;
    return half4(MixFog(rgb,i.fog),1);
   }
   ENDHLSL
  }
 }
}
