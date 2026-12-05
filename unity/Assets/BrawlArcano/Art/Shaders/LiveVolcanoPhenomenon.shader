Shader "BrawlArcano/LiveVolcanoPhenomenon"{
 Properties{
  [HDR]_BaseColor("Phenomenon pigment",Color)=(1,.52,.18,1)
  _EventIntensity("Presentation envelope",Range(0,1))=1
  _EventClock("Simulation seconds",Float)=0
  _PhenomenonMode("0 smoke / 1 flowing magma / 2 ring / 3 cinder / 4 ash front",Float)=0
  _SeedPhase("Shape phase",Float)=0
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
  Pass{
   Name "Volcanic phenomena"
   Tags{"LightMode"="UniversalForward"}
   Blend SrcAlpha OneMinusSrcAlpha
   Cull Back ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _ArcaneEventSourceDir;
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    float _EventIntensity,_EventClock,_PhenomenonMode,_SeedPhase;
   CBUFFER_END
   struct In{
    float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;
   };
   struct Out{
    float4 positionCS:SV_POSITION;float3 normalWS:TEXCOORD0;float3 local:TEXCOORD1;
    float3 world:TEXCOORD2;float2 uv:TEXCOORD3;
   };
   Out Vert(In v){
    Out o;float3 p=v.positionOS.xyz;
    if(_PhenomenonMode>.5&&_PhenomenonMode<1.5){
      float height=v.uv.y;float t=_EventClock;
      p.x+=sin(height*8.7-t*.97+_SeedPhase)*height*.18;
      p.z+=cos(height*11.3-t*.85+_SeedPhase)*height*.16;
    }
    o.positionCS=TransformObjectToHClip(p);o.normalWS=TransformObjectToWorldNormal(v.normalOS);
    o.local=v.positionOS.xyz;o.world=TransformObjectToWorld(p);o.uv=v.uv;return o;
   }
   // Lightweight analytic turbulent surface. No per-view texture fetch or
   // fullscreen overlay; the silhouette and lighting are generated per mesh.
   float H(float2 p){p=frac(p*float2(.1031,.11369));p+=dot(p,p.yx+19.19);return frac(p.x*p.y*29.37);}
   float N(float2 p){
    float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(H(i),H(i+float2(1,0)),f.x),lerp(H(i+float2(0,1)),H(i+1),f.x),f.y);
   }
   half4 Frag(Out i):SV_Target{
    float s=saturate(_EventIntensity);
    if(s<.001)discard;
    float3 n=normalize(i.normalWS),v=normalize(GetCameraPositionWS()-i.world);
    float facing=saturate(dot(n,v)),rim=pow(1-facing,1.7);
    float t=_EventClock,seed=_SeedPhase;
    if(_PhenomenonMode>3.5){
      // A broad rolling ash front, optically softer than the eruptive
      // rock-shaped lobes. Smooth macro normal controls optical depth:
      // fine surface folds alter pigment, never punch holes in the cloud.
      float3 sphereNormal=TransformObjectToWorldNormal(normalize(i.local));
      float optical=saturate(dot(sphereNormal,v));
      float2 p=i.local.xz*2.4+i.local.y*float2(1.1,2.7)+seed*.11;
      float broad=N(p+float2(-t*.095,t*.041));
      float folds=N(p*2.15+float2(t*.06,-t*.13+4.3));
      float field=saturate(broad*.72+folds*.28);
      float3 key=normalize(_ArcaneEventSourceDir.xyz+float3(0,.001,0));
      float lit=saturate(.45+.55*dot(sphereNormal,key));
      float depth=smoothstep(.015,.83,optical);
      float feather=smoothstep(.08,.44,optical+(field-.50)*.19);
      float alpha=(.68+.28*field)*depth*feather;
      half3 lower=_BaseColor.rgb*half3(.52,.55,.69);
      half3 upper=_BaseColor.rgb*half3(1.17,1.10,1.04);
      half3 c=lerp(lower,upper,saturate(lit*.68+field*.30));
      // Gentle ember illumination from the underside, without creating a
      // new sun. Semi-transparent edges feather into the real panorama.
      c+=half3(.088,.039,.016)*(1-depth)*(.35+.65*lit);
      return half4(c,alpha*_BaseColor.a*s);
    }
    if(_PhenomenonMode<.5){
      // Cauliflower silhouette is true geometry; multiple large folds,
      // cool stone-purple shadow and warm source-side scattering model ash.
      float2 p=i.local.xz*3.6+i.local.y*float2(1.7,2.8)+seed*.11;
      float large=N(p+float2(t*.08,-t*.13));
      float small=N(p*2.4+float2(t*.13,t*.28+2.7));
      float cloud=saturate(.57*large+.43*small);
      float3 key=normalize(_ArcaneEventSourceDir.xyz+float3(0,.001,0));
      float lit=saturate(.45+.55*dot(n,key));
      float opacity=smoothstep(.06,.37,cloud)*smoothstep(.01,.42,facing)*.92;
      half3 deep=_BaseColor.rgb*half3(.48,.54,.73);
      half3 light=_BaseColor.rgb*half3(1.41,1.30,1.24);
      half3 c=lerp(deep,light,saturate(lit*.73+cloud*.43-.16));
      c+=half3(.25,.075,.018)*rim*lit*.55;
      return half4(c,opacity*_BaseColor.a*s);
    }
    if(_PhenomenonMode<1.5){
      // Flow scroll is upwards in local height; ribs and hotter veins are
      // anchored to the helical mesh rather than ad-hoc particles.
      float y=i.uv.y,u=i.uv.x;
      float vscroll=y*6.8-t*.96;
      float turb=N(float2(u*9.2+seed*.17,vscroll));
      float torn=N(float2(u*22.4+seed*.25,vscroll*1.75));
      float vein=.5+.5*sin(u*62.83185+sin(y*12.2+t*.72)*2.3+(turb-.5)*4.4);
      float hot=saturate(pow(vein,2.5)*.72+turb*.5+torn*.12);
      float baseFade=smoothstep(0,.035,y);
      float endFade=1-smoothstep(.66,.985,y+(torn-.5)*.13);
      float alpha=baseFade*endFade*saturate(.45+.55*facing)*saturate(.64+.63*turb);
      half3 heat=lerp(half3(.50,.032,.003),half3(2.45,.56,.032),hot);
      heat+=half3(1.0,.73,.23)*smoothstep(.76,.99,hot);
      return half4(heat*_BaseColor.rgb,alpha*_BaseColor.a*s);
    }
    if(_PhenomenonMode<2.5){
      float a=i.uv.x*6.2831853;
      float pulse=.5+.5*sin(a*11+seed+t*.43);
      float fragments=smoothstep(.15,.37,.52+.34*sin(a*17+sin(a*5)*2-t*.35)+.16*cos(a*35+seed));
      float fade=saturate(facing*1.9+.10);
      return half4(_BaseColor.rgb*lerp(.7,1.52,pulse),s*_BaseColor.a*fragments*fade);
    }
    // Spinning glowing clinker drops. They remain tiny and exclusively
    // outside the walkable envelope, never resembling a projectile/player.
    float crust=N(i.local.xz*5.4+i.local.y*3.7+seed);
    float heat=1-smoothstep(.29,.52,crust+(.4-facing)*.06);
    half3 stone=lerp(half3(.075,.034,.024),half3(.19,.09,.052),crust);
    half3 magma=half3(2.8,.57,.055)*(.55+.45*heat);
    return half4(lerp(stone,magma,heat)*_BaseColor.rgb,s*_BaseColor.a);
   }
   ENDHLSL
  }
 }
}
