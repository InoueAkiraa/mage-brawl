Shader "BrawlArcano/GlacierEventRadiance"{
 Properties{
  _EventIntensity("Envelope",Range(0,1))=0
  _EventClock("Simulation seconds",Float)=0
  _EventMode("Auroral curtain / fissure / frost wind",Float)=0
  _EventReveal("Revealed distance",Float)=1
  _BaseColor("Glacial light",Color)=(.23,.95,.8,.9)
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
  Pass{
   Name "Cold radiance"
   Blend One OneMinusSrcAlpha Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.0
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;
    float _EventIntensity,_EventClock,_EventMode,_EventReveal;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
   struct Out{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
   Out Vert(In v){
    Out o;float3 p=v.positionOS.xyz;
    if(_EventMode<.5){
     // Folded sheets ripple in three dimensions, with the brightest
     // lower arc remaining identifiable rather than swimming as a texture.
     p.z+=sin(v.uv.x*15.8-_EventClock*.47)*1.9+sin(v.uv.x*38+v.uv.y*2-_EventClock*.83)*.75;
     p.y+=sin(v.uv.x*8.8+_EventClock*.31)*1.1;
    }else if(_EventMode<1.5&&v.uv.x>1.5){
     // The detached ice facets subtly hover; their support remains the
     // same actual arena sector as their parent vein.
     p.y+=.17*sin(_EventClock*2.1+v.uv.y*43)*_EventIntensity;
     p.x+=.075*cos(_EventClock*1.5+v.uv.y*19)*_EventIntensity;
    }
    o.positionCS=TransformObjectToHClip(p);o.uv=v.uv;return o;
   }
   half4 Frag(Out i):SV_Target{
    float u=i.uv.x,v=i.uv.y;
    float a=0;half3 c;
    if(_EventMode<.5){
     // Diffuse green lower arcs, magenta/blue upper emission, thin
     // vertical rays from a coherent wavy arc. Filaments are procedural.
     float ends=smoothstep(0,.10,u)*(1-smoothstep(.87,1,u));
     float folds=.54+.46*sin(u*53+sin(u*18-_EventClock*.56)*2.3+_EventClock*.88);
     float rays=pow(saturate(.5+.5*sin(u*351+sin(u*50)*5.5-_EventClock*.7)),3.8);
     float bars=.55+.45*sin(u*11-_EventClock*.39+sin(v*9)*.44);
     float lower=exp(-pow((v-.10)*7.5,2));
     float upper=smoothstep(.035,.15,v)*pow(saturate(1-v),1.45);
     float sheet=(lower*.60+upper*(.54+.43*rays))*(.56+.44*folds)*(.72+.28*bars);
     half3 mint=lerp(_BaseColor.rgb,half3(.56,1.24,1.02),lower*.5);
     half3 violet=half3(.56,.27,1.16);
     c=lerp(mint*1.12,violet,smoothstep(.22,.85,v));
     c+=half3(.24,.41,.18)*lower*rays;
     a=sheet*ends*_EventIntensity*_BaseColor.a;
    }else if(_EventMode<1.5){
     float sweep=1-smoothstep(_EventReveal,_EventReveal+.055,v);
     if(u>1.5){
      // Mineral-like transparent facets, not additional physical cover.
      float facet=saturate(u-2);
      c=lerp(half3(.035,.18,.54),half3(.30,1.25,1.65),pow(facet,.8));
      c+=half3(.05,.22,.29)*(.45+.55*sin(v*32-_EventClock*1.7));
      a=sweep*_EventIntensity*(.54+.29*facet);
     }else{
      // Dark, irregular undercut silhouette around a resonant electric
      // cyan seam. Readable on white snow, unlike additive-only light.
      float edge=1-abs(u*2-1);
      float jagged=.045*sin(v*159)+.024*sin(v*417);
      float stroke=smoothstep(.035+jagged,.19+jagged,edge);
      float rim=smoothstep(.31+jagged,.48+jagged,edge)*(1-smoothstep(.55,.69,edge));
      float core=smoothstep(.58-jagged,.84-jagged,edge);
      float glints=.78+.22*sin(v*62-_EventClock*5.6);
      c=lerp(half3(.017,.065,.18),half3(.034,.48,.95),rim*.9);
      c=lerp(c,half3(.48,1.65,2.08)*glints,core);
      a=stroke*sweep*_EventIntensity*.97;
     }
    }else{
     // Flying ice powder, directional ribbons high above the arena/gorge.
     float edge=pow(saturate(1-abs(u*2-1)),2);
     float tapered=smoothstep(0,.09,v)*(1-smoothstep(.84,1,v));
     float gust=smoothstep(.17,.58,frac(v*3.25-_EventClock*.44));
     float silk=.56+.44*sin(u*23+v*15-_EventClock*1.7);
     c=lerp(_BaseColor.rgb*.68,half3(.83,1.09,1.24),edge);
     a=edge*tapered*(.18+.36*gust)*(.63+.37*silk)*_EventIntensity*_BaseColor.a;
    }
    return half4(c*a,a);
   }
   ENDHLSL
  }
 }
}
