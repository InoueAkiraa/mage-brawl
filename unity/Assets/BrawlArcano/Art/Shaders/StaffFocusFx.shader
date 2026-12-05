Shader "BrawlArcano/StaffFocusFx" {
 Properties {
  [HDR]_BaseColor("Element",Color)=(1,1,1,1)
  _Style("Element family",Float)=1
  _Age("Normalized age",Range(0,1))=0
  _Power("Cast intensity",Range(0,2))=1
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10"}
  Pass {
   Blend SrcAlpha One ZWrite Off Cull Off ZTest LEqual
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;float _Style,_Age,_Power;
   CBUFFER_END
   struct A{float4 pos:POSITION;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   V Vert(A v){V o;o.pos=TransformObjectToHClip(v.pos.xyz);o.uv=v.uv;return o;}
   float H(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float N(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(H(i),H(i+float2(1,0)),f.x),lerp(H(i+float2(0,1)),H(i+1),f.x),f.y);}
   float Line(float d,float width){return 1-smoothstep(width*.40,width,abs(d));}
   half4 Frag(V i):SV_Target {
    float2 p=i.uv*2-1;float r=length(p),a=atan2(p.y,p.x);
    float fade=pow(saturate(1-_Age),1.7),edge=1-smoothstep(.76,1.0,r);
    float n=N(p*6.8+float2(_Age*3,-_Age*9))*.68+N(p*15.5-_Age*4)*.32;
    float core=exp(-r*r*24)*pow(saturate(1-_Age*2.7),2.6);
    float pattern=0,whiteCore=.0;
    if(_Style<1.5){
      // Ragged rising tongues and small incandescent shoulders.
      float stretch=length(p*float2(1.25,.81));float tongues=pow(saturate(.5+.5*cos(a*5-r*12+_Age*8+n*4)),3);
      pattern=Line(stretch-(.27+.42*_Age+n*.08),.13)*tongues*(.6+.4*saturate(p.y+.6));
      whiteCore=core*.72;
    }else if(_Style<2.5){
      float crest=Line(r-(.20+.62*_Age),.055+n*.035);
      pattern=crest*(.42+.58*pow(saturate(.5+.5*cos(a*3+_Age*7)),3))+Line(r-.27-.46*_Age,.023)*n*.6;
      whiteCore=core*.48;
    }else if(_Style<3.5){
      float blades=pow(saturate(.5+.5*cos(a*5+n*1.6+r*4)),19);
      pattern=blades*pow(saturate(1-r),.65)*smoothstep(.12,.30,r);
      whiteCore=core*1.10;
    }else if(_Style<4.5){
      float ridges=pow(saturate(.5+.5*cos(a*7+r*8+n*3)),5);
      pattern=Line(r-(.18+.68*_Age+n*.09),.105)*ridges*.57+n*exp(-r*r*5)*.20;
      whiteCore=core*.22;
    }else if(_Style<5.5){
      float rays=pow(saturate(.5+.5*cos(a*6)),22);
      float shards=Line(r-(.26+.43*_Age),.032)*pow(saturate(.5+.5*cos(a*6+.4)),3);
      pattern=rays*0.66*edge*smoothstep(.08,.30,r)+shards;whiteCore=core*.72;
    }else if(_Style<6.5){
      float spiral=pow(saturate(.5+.5*cos(a*3+r*14-_Age*13+n*.7)),8);
      pattern=spiral*smoothstep(.17,.31,r)*edge+Line(r-.35-_Age*.24,.035)*.56;
      whiteCore=core*.28;
    }else if(_Style<7.5){
      float stroke=Line(r-(.17+.64*_Age),.045)*pow(saturate(.5+.5*cos(a*2-r*5+_Age*11)),3);
      pattern=stroke+Line(r-.29-_Age*.48,.018)*pow(saturate(.5+.5*cos(a*3+_Age*8)),2)*.7;
      whiteCore=core*.30;
    }else{
      float rays=pow(saturate(.5+.5*cos(a*8)),13)*smoothstep(.09,.26,r)*edge;
      pattern=rays*.71+Line(r-.35-_Age*.41,.025)*.75;whiteCore=core*.95;
    }
    half3 hue=max(half3(.03,.03,.03),_BaseColor.rgb);
    half3 rgb=hue*(.90+pattern*1.40)+whiteCore*half3(1.8,1.65,1.48);
    float alpha=saturate((pattern*.54+whiteCore*.68+core*.16)*fade*_Power*edge);
    return half4(rgb,alpha);
   }
   ENDHLSL
  }
 }
}
