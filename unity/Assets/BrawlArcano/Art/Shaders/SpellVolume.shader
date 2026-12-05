Shader "BrawlArcano/SpellVolume"{
 Properties{
  [HDR]_BaseColor("Element pigment",Color)=(1,1,1,1)
  _Style("Element",Float)=1 _Mode("Shape variant",Float)=0
  _Phase("Animation",Range(0,1))=0 _Opacity("Envelope",Range(0,1))=1
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+4"}
  Pass{
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;float _Style,_Mode,_Phase,_Opacity;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;};
   struct Out{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float2 uv:TEXCOORD2;float3 local:TEXCOORD3;half fog:TEXCOORD4;};
   Out Vert(In v){Out o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);o.positionCS=p.positionCS;o.world=p.positionWS;
     o.normal=TransformObjectToWorldNormal(v.normalOS);o.uv=v.uv;o.local=v.positionOS.xyz;o.fog=ComputeFogFactor(p.positionCS.z);return o;}
   float H(float3 p){return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453);}
   float N(float3 p){float3 i=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(lerp(H(i),H(i+float3(1,0,0)),f.x),lerp(H(i+float3(0,1,0)),H(i+float3(1,1,0)),f.x),f.y),
     lerp(lerp(H(i+float3(0,0,1)),H(i+float3(1,0,1)),f.x),lerp(H(i+float3(0,1,1)),H(i+float3(1,1,1)),f.x),f.y),f.z);}
   half4 Frag(Out i):SV_Target{
    half3 n=normalize(i.normal);half3 view=normalize(GetWorldSpaceViewDir(i.world));
    float fres=pow(1-saturate(abs(dot(n,view))),2.0);
    float t=_Time.y;
    float q=N(i.local*4.2+float3(t*.45,t*.78,-t*.29))*.70+N(i.local*11.5-float3(t*.5,t*.30,t*.61))*.30;
    half3 rgb=_BaseColor.rgb*1.5;float alpha=.60;
    if(_Style<1.5){ // hot turbulent plasma shell
      float billow=smoothstep(.21,.78,q);
      float flame=pow(saturate(1-abs(sin(i.local.y*8+i.local.z*3+q*6-t*8))),5);
      float heat=saturate(billow*.7+flame*.45);
      rgb=lerp(half3(.70,.020,.004),half3(3.2,.87,.075),heat);
      rgb=lerp(rgb,half3(3.3,2.42,.70),pow(billow,5)*(.80-fres*.48));
      float breakUp=smoothstep(.23,.64,q+.11*flame);
      alpha=lerp(.17,.80,breakUp)*(.68+fres*.32);
      if(_Mode>1.5){float tip=1-smoothstep(.64,1,i.uv.y);alpha*=tip*.88;rgb*=1.0+.30*(1-i.uv.y);}
    }else if(_Style<2.5){ // translucent moving water, cream-white foaming crest
      Light sun=GetMainLight();float spec=pow(saturate(abs(dot(normalize(sun.direction+view),n))),14);
      float ripples=pow(.5+.5*sin(i.local.z*13+i.local.y*7+q*5-t*8),5);
      float foam=saturate(fres*.70+ripples*.50+(_Mode>.5?smoothstep(.64,.99,i.uv.y)*.62:0));
      rgb=lerp(half3(.025,.31,.63),half3(.68,2.35,3.4),foam)+spec*.65;
      alpha=.29+foam*.58+q*.11;
    }else if(_Style<3.5){ // electric sheath
      float sparks=pow(saturate(.5+.5*sin(i.local.z*24+q*6-t*25)),7);
      rgb=lerp(_BaseColor.rgb*.8,half3(5.3,4.6,2.2),saturate(fres+sparks));
      alpha=.15+fres*.60+sparks*.34;
    }else if(_Style<4.5){ // opaque-looking dust lobes
      rgb=lerp(half3(.21,.115,.06),half3(1.1,.62,.30),q);
      alpha=q*.46*(.80+fres*.20);
    }else if(_Style<5.5){
      float veins=pow(saturate(1-abs(sin(i.local.y*9+i.local.x*6+q*8))),10);
      rgb=lerp(half3(.035,.29,.57),half3(.75,2.35,3.5),saturate(fres*.7+veins*.6+q*.25));
      alpha=.16+fres*.52+veins*.27;
    }else if(_Style<6.5){
      if(_Mode<.5){ // opaque dark central mass, bright violet event horizon
        rgb=lerp(half3(.012,.003,.028),half3(2.8,.45,4.8),pow(fres,3.2)*(.72+.28*q));
        alpha=.96;
      }else{
        float swirl=pow(saturate(.5+.5*sin(i.uv.x*37+i.uv.y*12+q*6-t*9)),4);
        rgb=lerp(half3(.30,.045,.72),half3(2.8,.59,5.4),saturate(swirl+fres*.6));
        alpha=.13+swirl*.64+fres*.21;
      }
    }else if(_Style<7.5){ // broad translucent moving wind ribbons
      float stream=pow(.5+.5*sin(i.uv.y*32-q*5-t*8),3);
      float soft=_Mode>.5?pow(saturate(1-abs(i.uv.x*2-1)),1.1):1;
      rgb=lerp(half3(.21,.71,.54),half3(1.7,2.8,2.3),saturate(stream+fres*.4));
      alpha=(.16+stream*.38+fres*.13)*soft;
    }else{ // auric healing light, or articulated barrier surface
      float runes=pow(saturate(1-abs(sin(i.uv.y*38+i.uv.x*12+q*3))),12);
      if(_Mode>.5){
        float grid=max(pow(saturate(1-abs(sin(i.local.y*16))),16),pow(saturate(1-abs(sin(i.uv.x*50))),20));
        rgb=lerp(half3(.58,.22,.026),half3(4.8,3.1,.65),saturate(fres*.9+runes*.4+grid*.6));
        alpha=.055+fres*.35+grid*.20;
      }else{
        rgb=lerp(half3(1.4,.64,.07),half3(5.7,4.3,1.78),saturate(q*.65+fres*.4+runes*.30));
        alpha=.24+q*.43+fres*.27;
      }
    }
    // A shield/pressure wave can enclose a player without turning
    // the entire first-person view into an opaque sphere. Fade from inside
    // the actual mesh volume, preserving the outer silhouette and collision.
    float3 cameraOS=TransformWorldToObject(GetCameraPositionWS());
    float insideFade=lerp(.18,1,smoothstep(.55,1.38,length(cameraOS)));
    float nearFade=lerp(.35,1,smoothstep(.38,1.45,distance(i.world,GetCameraPositionWS())));
    return half4(MixFog(rgb,i.fog),saturate(alpha*_Opacity*_BaseColor.a*insideFade*nearFade));
   }
   ENDHLSL
  }
 }
}
