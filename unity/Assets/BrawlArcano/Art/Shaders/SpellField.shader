Shader "BrawlArcano/SpellField" {
 Properties {
  [HDR]_BaseColor("Element pigment",Color)=(1,1,1,1)
  _Style("Element",Float)=1 _Mode("0 impact, 1 field, 2 warning",Float)=0
  _Phase("Impact phase",Range(0,1))=0 _Opacity("Envelope",Range(0,1))=1
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+1"}
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off ZTest LEqual
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;float _Style,_Mode,_Phase,_Opacity;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
   struct Out{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;half fog:TEXCOORD1;};
   Out Vert(In v){Out o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);o.positionCS=p.positionCS;o.uv=v.uv;o.fog=ComputeFogFactor(p.positionCS.z);return o;}
   float H(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float N(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(H(i),H(i+float2(1,0)),f.x),lerp(H(i+float2(0,1)),H(i+1),f.x),f.y);}
   float Band(float x,float center,float width){return 1-smoothstep(width*.35,width,abs(x-center));}
   half4 Frag(Out i):SV_Target{
    float2 p=i.uv*2-1;float r=length(p);float a=atan2(p.y,p.x),t=_Time.y;
    float n=N(p*7+float2(t*.35,-t*.18))*.73+N(p*17-float2(t*.12,t*.37))*.27;
    float edge=1-smoothstep(.92,1,r);
    float impact=_Mode<.5?1:0;
    float front=lerp(.16,.96,_Phase);
    float pulse=Band(r+n*.055,front,.11)*impact;
    half3 rgb=_BaseColor.rgb*1.5;float alpha=0;
    if(_Mode>1.5){ // intentionally exact danger area; not a damage source
      float rim=Band(r,.97,.024),dash=pow(saturate(.5+.5*sin(a*16+t*2)),5);
      float sectors=Band(r,.74,.023)*dash;
      float fill=(1-r)*(.09+.10*(.5+.5*sin(t*6+r*11)));
      rgb=lerp(_BaseColor.rgb*.65,_BaseColor.rgb*3.2,rim+sectors*.45);
      alpha=max(fill,max(rim*.94,sectors*.74));
    }else if(_Style<1.5){ // scorched ember corona
      float broken=pow(saturate(n*1.7-.18),1.35);
      float hot=max(pulse*broken,Band(r,.66+.075*sin(a*9+t*3),.11)*(.52+broken*.48));
      float emb=pow(saturate(sin(a*19+r*38-t*9+n*3)),8)*(1-r)*.4;
      rgb=lerp(half3(.19,.035,.015),lerp(half3(2.1,.15,.018),half3(4.5,1.9,.25),hot),saturate(hot+emb));
      alpha=max(hot*.88,max(emb,.24*(1-r)*broken));
    }else if(_Style<2.5){ // fluid wavelets with foam
      float wave=pow(.5+.5*sin(r*25-t*6+n*5),5);
      float foam=wave*pow(saturate(n*1.6-.16),1.25);
      rgb=lerp(half3(.025,.14,.22),half3(.54,1.35,1.52),saturate(foam*.85+pulse));
      alpha=max(.23*(1-r),max(foam*.48,pulse*.69));
    }else if(_Style<3.5){ // branching charge creeping through the stone
      float branch=pow(saturate(1-abs(sin(a*7+n*4+r*5-t*3))),14);
      float ring=Band(r,.83+.045*sin(a*11+t*7),.035);
      float crack=branch*(.22+r*.78)*(1-smoothstep(.82,1,r));
      rgb=lerp(_BaseColor.rgb*.30,half3(4.7,4.0,1.8),saturate(crack+ring*.55+pulse));
      alpha=max(.08*(1-r),max(crack*.93,max(ring*.45,pulse*.62)));
    }else if(_Style<4.5){ // earthy fissure front and dust
      float crack=pow(saturate(1-abs(sin(a*7+N(p*5)*4.4+r*2))),22)*(1-r);
      float dust=pow(saturate(n-.31),1.4)*(1-r*.8);
      rgb=lerp(half3(.14,.085,.045),half3(1.48,.72,.30),saturate(crack+pulse*.75));
      alpha=max(crack*.88,max(pulse*.8,dust*.45));
    }else if(_Style<5.5){ // frost film, ice fractures and glacial wavefront
      float vein=pow(saturate(1-abs(sin(a*6+n*2.2+r*13))),9);
      float facets=pow(saturate(.45+N(p*19)*.65),2);
      float snow=pow(saturate(N(p*31)*1.4-.25),2);
      float rim=Band(r,.89+n*.035,.07);
      rgb=lerp(half3(.075,.30,.48),half3(.68,2.15,2.8),saturate(vein*.65+rim*.58+pulse+.26*facets));
      alpha=max(.28*(1-r)+snow*.28,max(vein*.60,max(rim*.59,pulse*.90)));
    }else if(_Style<6.5){ // dark singularity with three rotating accretion arms
      float spiral=pow(.5+.5*cos(a*3+r*14-t*3.6+n*2.2),5);
      float acc=spiral*smoothstep(.08,.24,r)*(1-smoothstep(.77,1,r));
      float hole=1-smoothstep(.15,.36,r);
      float orbit=Band(r,.62+.045*sin(a*3-t*2),.09);
      rgb=lerp(half3(.018,.008,.055),half3(2.2,.44,4.8),saturate(acc+orbit*.35+pulse));
      alpha=max(hole*.94,max(acc*.87,max(orbit*.52,pulse*.82)));
    }else if(_Style<7.5){ // visible moving pressure bands
      float flow=pow(.5+.5*cos(a*4-r*16+t*6+n*2.2),4);
      rgb=lerp(half3(.10,.40,.32),half3(1.35,2.65,1.95),saturate(flow+pulse));
      alpha=max(.08*(1-r),max(flow*.55*(1-r*.55),pulse*.74));
    }else{ // warm ceremonial seal, not a generic cyan circle
      float rays=pow(saturate(.5+.5*cos(a*8)),8);
      float bands=max(Band(r,.89,.026),max(Band(r,.68,.018),Band(r,.39,.021)));
      float glyph=rays*Band(r,.59,.31);
      float sun=(1-smoothstep(0,.48,r))*(.6+.4*sin(t*3));
      rgb=lerp(half3(.32,.16,.035),half3(4.1,2.56,.69),saturate(bands+glyph*.7+pulse+sun*.4));
      alpha=max(.16*(1-r),max(bands*.92,max(glyph*.64,max(sun*.65,pulse*.65))));
    }
    return half4(MixFog(rgb,i.fog),saturate(alpha*edge*_Opacity*_BaseColor.a));
   }
   ENDHLSL
  }
 }
}
