Shader "BrawlArcano/ArcaneParticle" {
 Properties { _BaseColor("Tint", Color)=(1,1,1,1) _Style("Element",Float)=0 [HideInInspector]_NearFade("World eye clearance",Range(0,1))=1 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
  Pass {
   Blend SrcAlpha One
   ZWrite Off Cull Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    float _Style,_NearFade;
   CBUFFER_END
   struct Attributes { float4 positionOS:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
   struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; };
   Varyings Vert(Attributes v) {
     Varyings o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
     o.color=v.color*_BaseColor; o.uv=v.uv; o.world=TransformObjectToWorld(v.positionOS.xyz); return o;
   }
   float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
   half4 Frag(Varyings i):SV_Target {
     float2 p=i.uv*2-1;
     float t=_Time.y*3;
     float n=noise(p*4+float2(t*.27,-t))+noise(p*9+float2(-t*.17,-t*1.5))*.44;
     float r=length(p);
     half halo=saturate(1-r);
     half mask=halo*halo;
     half3 rgb=i.color.rgb*(1.35+pow(halo,5)*4);
     if(_Style>.5&&_Style<1.5) { // Hand-shaped flame; flickering tongue, white core / amber edge.
       p.x+=(n-.7)*.40; r=length(float2(p.x*(1.12+max(p.y,0)*1.1),p.y*.84));
       mask=pow(saturate(1-r+(n-.65)*.38),1.8)*saturate(1-abs(p.y));
       rgb=lerp(half3(2.8,.13,.025),half3(4.4,2.1,.32),saturate(mask*2.3));
       rgb=lerp(rgb,half3(5,4.1,2),pow(mask,3));
     } else if(_Style<2.5&&_Style>1.5) { // Water beads and rim of foamy droplets
       float d=length(float2(p.x*1.55,p.y*.8));mask=saturate(1-d)*saturate(1-d);
       rgb=i.color.rgb*(1.6+3*pow(mask,3));
     } else if(_Style<3.5&&_Style>2.5) { // Sharp electrical filament
       float x=abs(p.x+(noise(float2(p.y*4,t))-.5)*.55);
       mask=pow(saturate(1-x*5),2)*saturate(1-abs(p.y));rgb=lerp(i.color.rgb*2,half3(4,4,3),mask);
     } else if(_Style<4.5&&_Style>3.5) { // Granular stone dust
       mask=pow(saturate(1-r+(n-.65)*.32),2)*.55;rgb=i.color.rgb*.67;
     } else if(_Style<5.5&&_Style>4.5) { // Ice diamond and brilliant edges
       float d=abs(p.x)*1.5+abs(p.y)*.82;mask=saturate(1-d);rgb=i.color.rgb*(1.5+3*pow(mask,2));
     } else if(_Style<6.5&&_Style>5.5) { // Astral wisps
       float a=atan2(p.y,p.x)+r*8-t;mask=saturate(1-r)*pow(.5+.5*cos(a*2),3)*.85;rgb=i.color.rgb*(2.7+mask*2.3);
     } else if(_Style<7.5&&_Style>6.5) { // Wind ribbon
       float d=length(float2(p.x*.73,p.y*3.5));mask=pow(saturate(1-d+(n-.7)*.13),2);rgb=i.color.rgb*2;
     } else if(_Style>7.5) { // Sun sparkle
       float rays=pow(saturate(1-min(abs(p.x),abs(p.y))*8),3)*saturate(1-r);
       mask=max(mask*.7,rays);rgb=lerp(i.color.rgb*1.6,half3(4,3.4,2.3),mask);
     }
     mask*=saturate((1-max(abs(i.uv.x*2-1),abs(i.uv.y*2-1)))*4);
     float clearance=lerp(1,smoothstep(.12,.94,distance(i.world,GetCameraPositionWS())),_NearFade);
     return half4(rgb,i.color.a*mask*clearance);
   }
   ENDHLSL
  }
 }
}
