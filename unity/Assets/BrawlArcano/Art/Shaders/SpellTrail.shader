Shader "BrawlArcano/SpellTrail"{
 Properties{_BaseColor("Tint",Color)=(1,1,1,1) _Style("Element",Float)=1}
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+2" "RenderType"="Transparent"}
  Pass{
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;float _Style;
   CBUFFER_END
   struct A{float4 pos:POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;half4 color:COLOR;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;};
   V Vert(A v){V o;VertexPositionInputs p=GetVertexPositionInputs(v.pos.xyz);o.pos=p.positionCS;o.world=p.positionWS;o.uv=v.uv;o.color=v.color*_BaseColor;return o;}
   float H(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float N(float2 p){float2 q=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(H(q),H(q+float2(1,0)),f.x),lerp(H(q+float2(0,1)),H(q+1),f.x),f.y);}
   half4 Frag(V i):SV_Target{
    float x=i.uv.x,y=i.uv.y*2-1;float time=_Time.y;
    float q=N(float2(x*12-time*5,y*3))* .72+N(float2(x*31-time*9,y*7))*.28;
    float mask=pow(saturate(1-abs(y+(q-.5)*.29)),1.5);
    half3 tint=i.color.rgb;float alpha=mask*smoothstep(.14,.77,q);
    if(_Style<1.5){tint=lerp(half3(.84,.10,.017),half3(3.1,1.2,.28),pow(mask,2)*q);alpha*=.87;}
    else if(_Style<2.5){float threads=pow(saturate(.5+.5*sin(y*14+q*4)),4);tint=lerp(half3(.05,.26,.37),half3(.52,1.32,1.55),threads*mask);alpha*=.54+threads*.38;}
    else if(_Style<3.5){tint=lerp(i.color.rgb,half3(4,3.7,2.1),pow(mask,6));alpha=pow(mask,3)*smoothstep(.25,.66,q);}
    else if(_Style<4.5){tint*=.58;alpha*=.50;}
    else if(_Style<5.5){tint=lerp(i.color.rgb,half3(.7,1.8,2.7),pow(mask,4));alpha*=.72;}
    else if(_Style<6.5){float coils=pow(.5+.5*cos(x*45+y*6+q*7-time*9),3);tint=lerp(half3(.09,.013,.24),half3(2.5,.40,4.2),coils*mask);alpha*=.4+coils*.6;}
    else if(_Style<7.5){tint*=1.1;alpha*=.6;}
    else{tint=lerp(i.color.rgb,half3(4.2,3.3,1.2),pow(mask,5));alpha*=.86;}
    float nearFade=smoothstep(.55,2.0,distance(i.world,GetCameraPositionWS()));
    return half4(tint,i.color.a*alpha*nearFade);
   }
   ENDHLSL
  }
 }
}
