Shader "BrawlArcano/ElementalResidue" {
 Properties {
  [HDR]_BaseColor("Element",Color)=(1,1,1,1)
  _Style("Family",Float)=1
  _Age("Lifetime",Range(0,1))=0
  _Opacity("Opacity",Range(0,1))=1
  _Depth("Projection depth",Float)=1
  _Facing("Projection direction",Vector)=(0,1,0,0)
 }
 SubShader {
  Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-14"}
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off ZTest LEqual Offset -1,-1
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
     half4 _BaseColor;float _Style,_Age,_Opacity,_Depth;float4x4 _Projection;float4 _Facing;
   CBUFFER_END
   struct A{float4 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;float3 projected:TEXCOORD0;float3 world:TEXCOORD1;half3 normal:TEXCOORD2;half fog:TEXCOORD3;float facing:TEXCOORD4;};
   V Vert(A v){V o;VertexPositionInputs p=GetVertexPositionInputs(v.pos.xyz);o.pos=p.positionCS;o.world=p.positionWS;o.projected=mul(_Projection,v.pos).xyz;o.facing=dot(v.normal,_Facing.xyz);o.normal=TransformObjectToWorldNormal(v.normal);o.fog=ComputeFogFactor(o.pos.z);return o;}
   float H(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float N(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(H(i),H(i+float2(1,0)),f.x),lerp(H(i+float2(0,1)),H(i+1),f.x),f.y);}
   float Line(float d,float w){return 1-smoothstep(w*.32,w,abs(d));}
   half4 Frag(V i):SV_Target{
    float2 p=i.projected.xy;float r=length(p);
    clip(1.05-r);clip(_Depth-abs(i.projected.z));clip(i.facing-.055);
    float a=atan2(p.y,p.x);
    float rough=N(p*6.3)*.68+N(p*19.5+3.7)*.32;
    float edge=(1-smoothstep(.58,.99,r+(rough-.45)*.29))*saturate(i.facing*2.5)* (1-smoothstep(_Depth*.75,_Depth,abs(i.projected.z)));
    float linger=1-smoothstep(.50,1,_Age);float hot=pow(saturate(1-_Age*1.6),2.2);
    float crack=pow(saturate(1-abs(sin(a*7+r*7+rough*3))),8)*smoothstep(.08,.33,r);
    float grain=smoothstep(.36,.68,rough);float alpha=0;
    half3 pigment=_BaseColor.rgb,body=0,emission=0;
    if(_Style<1.5){ // fire: scorched mineral and cooling glowing fissures
      body=lerp(half3(.023,.015,.012),half3(.105,.055,.028),rough);
      emission=half3(2.3,.34,.028)*crack*hot*(.4+.6*grain);
      alpha=edge*(.60+.25*grain+.12*crack);
    }else if(_Style<2.5){ // water: dark soaked stone, moving puddle reflections
      float flow=N(p*5+float2(_Time.y*.12,-_Time.y*.18));
      float ripple=Line(r-(.18+.54*frac(_Age*2.0)),.024)*hot;
      body=lerp(half3(.035,.089,.104),half3(.088,.17,.19),flow);
      float fresnel=pow(1-saturate(dot(normalize(i.normal),normalize(GetWorldSpaceViewDir(i.world)))),3);
      body+=half3(.13,.21,.27)*fresnel;emission=half3(.22,.68,.88)*ripple*.32;
      alpha=edge*(.52+.23*grain+.13*ripple);
    }else if(_Style<3.5){ // electric: fine branched electrical scar
      float branch=pow(saturate(1-abs(sin(a*5+r*19+rough*5))),13)*edge;
      body=lerp(half3(.075,.050,.026),half3(.20,.12,.055),rough);
      emission=half3(2.8,2.1,.55)*branch*hot;
      alpha=edge*(.20+.47*branch+.14*grain);
    }else if(_Style<4.5){ // rock: shadowed cracks, ground-up dust
      float split=max(crack,Line(r-(.45+.09*rough),.032)*grain);
      body=lerp(half3(.17,.105,.065),half3(.10,.065,.042),split);
      alpha=edge*(.21+.31*grain+.36*split);
    }else if(_Style<5.5){ // ice: dendritic freezing spreading outwards
      float six=pow(saturate(.5+.5*cos(a*6+rough*.6)),10);
      float veins=max(six*crack,Line(frac(r*5+rough*.5)-.5,.09)*six);
      body=lerp(half3(.16,.28,.34),half3(.68,.84,.90),grain*.57+veins*.43);
      emission=half3(.13,.49,.74)*veins*hot*.65;
      alpha=edge*(.42+.25*grain+.29*veins);
    }else if(_Style<6.5){ // gravity: compressed, dark accretion scratch
      float orbit=Line(r-(.58+.07*rough),.035);
      float spiral=pow(saturate(.5+.5*cos(a*3+r*16+rough*2-_Age*4)),7);
      body=lerp(half3(.030,.022,.048),half3(.095,.047,.14),grain);
      emission=half3(.9,.17,1.75)*(orbit+spiral*.61)*hot;
      alpha=edge*(.30+.27*grain+.25*orbit);
    }else if(_Style<7.5){ // wind: granular scoured streaks and pressure line
      float stroke=pow(saturate(.5+.5*cos(a*2-r*17+rough*3)),5);
      body=lerp(half3(.19,.20,.14),half3(.24,.29,.21),stroke);
      alpha=edge*(.14+.35*stroke)*linger;
    }else{ // light: warm etched afterglow, no extra healing
      float sigil=max(Line(r-.64,.018),max(Line(r-.33,.019),pow(saturate(.5+.5*cos(a*8)),16)*Line(r-.49,.16)));
      body=half3(.17,.12,.054);emission=half3(2.6,1.65,.40)*sigil*hot;
      alpha=edge*(.10+.55*sigil);
    }
    half3 normal=normalize(i.normal);Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    half3 ambient=max(half3(.12,.12,.14),SampleSH(normal));float nd=saturate(dot(normal,sun.direction));
    half3 rgb=body*(ambient*.72+sun.color*(.18+nd*.63)*(.42+.58*sun.shadowAttenuation))+emission;
    return half4(MixFog(rgb,i.fog),saturate(alpha*linger*_Opacity));
   }
   ENDHLSL
  }
 }
}
