Shader "BrawlArcano/RitualWorld"{
 Properties{
  _RitualMode("0 fire streak, 1 astral ring, 2 stone, 3 aurora, 4 frost, 5-7 weather",Float)=0
  _RitualTint("Ritual accent",Color)=(1,1,1,1)
  _RitualParams("Arena radius, height, variant, local opacity",Vector)=(35,20,0,1)
 }
 SubShader{
  // Effects remain behind the authoritative projected seals and spell FX.
  Tags{"Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline"}
  Pass{
   Cull Off ZWrite Off ZTest LEqual Offset -1,-1
   Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float4 _ArcaneRitualSky,_ArcaneRitualSourceDir;
   CBUFFER_START(UnityPerMaterial)
    half4 _RitualTint;float4 _RitualParams;float _RitualMode;
   CBUFFER_END
   struct In{float3 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;float2 data:TEXCOORD1;};
   struct Out{float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float2 uv:TEXCOORD2;float fade:TEXCOORD3;};
   float HashR(float2 x){return frac(sin(dot(x,float2(127.1,311.7)))*43758.5453);}
   float NoiseR(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(HashR(i),HashR(i+float2(1,0)),f.x),lerp(HashR(i+float2(0,1)),HashR(i+float2(1,1)),f.x),f.y);}
   Out Vert(In v){
    Out o;float t=_ArcaneRitualSky.z;
    o.world=TransformObjectToWorld(v.pos);
    o.normal=TransformObjectToWorldNormal(v.normal);
    o.uv=v.uv;o.fade=1;
    // Analytical billboard field, frozen exactly at the authority's elapsed
    // time on a review frame. Seed stored in each quad's UV1; no particle sim.
    if(_RitualMode>4.5&&_RitualMode<7.5){
       float seed=v.data.y,height=max(1.0,_RitualParams.y);
       float rising=step(6.5,_RitualMode);
       float flow=lerp(-.29,.17,rising);
       float fraction=frac(v.pos.y/height+t*flow);
       o.world=TransformObjectToWorld(float3(
         v.pos.x+sin(t*.55+seed*6.2831853)*(1.3+seed),
         fraction*height-.4,
         v.pos.z+cos(t*.42+seed*13.0)*1.2));
       o.fade=smoothstep(0,.085,fraction)*(1-smoothstep(.92,1,fraction));
       float2 off=v.uv*v.data.x;
       float3 viewCenter=TransformWorldToView(o.world);
       viewCenter.xy+=off*float2(.72,lerp(1.9,1.1,rising));
       o.pos=mul(UNITY_MATRIX_P,float4(viewCenter,1));
    } else o.pos=TransformWorldToHClip(o.world);
    return o;
   }
   half4 Frag(Out i):SV_Target{
    float w=saturate(_ArcaneRitualSky.y)*_RitualParams.w;
    clip(w-.003);clip(_RitualMode+.5);
    float t=_ArcaneRitualSky.z;
    half3 c=_RitualTint.rgb;
    float a=0;
    if(_RitualMode<.5){
      float edge=pow(saturate(1-abs(i.uv.y*2-1)),1.75);
      float strand=.5+.5*sin(i.uv.x*31-t*6+i.uv.y*5);
      float head=exp(-i.uv.x*8.0);
      c=lerp(c*half3(1.42,.53,.30),half3(2.55,1.62,.60),head*.8+.20*strand);
      a=edge*(1-i.uv.x)*(.49+.51*strand);
    }else if(_RitualMode<1.5){
      // Wide filigree with two luminous edges and a moving braided spine.
      float cross=abs(i.uv.y*2-1);
      float inner=exp(-cross*11);
      float rails=exp(-abs(cross-.73)*26);
      float twist=pow(saturate(.5+.5*sin(i.uv.x*90+i.uv.y*16-t*2.4+_RitualParams.z)),3);
      float sectors=.30+.70*smoothstep(.18,.68,.5+.5*sin(i.uv.x*37+t*.84+_RitualParams.z));
      c=lerp(c*.64,half3(1.25,.85,2.35),inner*.86+twist*.14);
      a=(.17*(1-cross)+inner*.58+rails*.48+twist*.18)*sectors;
    }else if(_RitualMode<2.5){
      float3 n=normalize(i.normal);
      float lighting=.26+.74*saturate(dot(n,normalize(_ArcaneRitualSourceDir.xyz+float3(0,.0001,0))));
      float viewEdge=pow(1-saturate(abs(dot(n,normalize(GetCameraPositionWS()-i.world)))),2);
      float fissure=pow(saturate(1-abs(sin((i.world.y+i.world.x*.43+i.world.z*.67)*11.4))),10);
      c=half3(.065,.046,.13)*lighting+c*(.28*viewEdge+.38*fissure);
      a=.90+viewEdge*.09;
    }else if(_RitualMode<3.5){
      float ribs=.35+.65*pow(saturate(.5+.5*sin(i.uv.x*91+sin(i.uv.x*24-t*.56)*2+t*.22)),2.4);
      float hem=exp(-abs(i.uv.y-.22-.054*sin(i.uv.x*24+t*.55))*15);
      float cloud=smoothstep(.02,.18,i.uv.y)*(1-smoothstep(.46,1,i.uv.y));
      float ends=smoothstep(0,.055,i.uv.x)*(1-smoothstep(.92,1,i.uv.x));
      c=lerp(c,half3(.49,.34,1.32),smoothstep(.18,.91,i.uv.y))*(.75+.35*ribs);
      a=(hem*.82+cloud*.32*ribs)*ends;
    }else if(_RitualMode<4.5){
      // True material-independent coating: overlay references the tile's
      // current stage mesh, never replaces its MPB, material or collision.
      float top=smoothstep(.45,.88,normalize(i.normal).y);
      float2 p=i.world.xz*.52;
      float granules=NoiseR(p*6.7)*.53+NoiseR(p*1.3)*.47;
      float fissure=pow(saturate(1-abs(sin(dot(p,float2(1.7,.81))*3.2+NoiseR(p*.8)*5.5))),14);
      float frostFront=dot(i.world.xz,float2(.75,-.66))/max(_RitualParams.x,1);
      float front=smoothstep(frostFront-.22,frostFront+.12,-1.16+saturate((t-.28)/2.5)*2.46);
      float vein=exp(-abs(frostFront-(-1.16+saturate((t-.28)/2.5)*2.46))*26);
      c=lerp(half3(.37,.68,.83),half3(.87,1.04,1.08),smoothstep(.23,.82,granules))+
          fissure*half3(.15,.25,.40);
      c+=vein*half3(.28,.60,.63);
      a=top*front*(.26+.34*smoothstep(.32,.76,granules)+.08*fissure);
    }else if(_RitualMode>7.5){
      float3 n=normalize(i.normal);
      float lighting=.29+.71*saturate(dot(n,normalize(_ArcaneRitualSourceDir.xyz+float3(0,.0001,0))));
      float edge=pow(1-saturate(abs(dot(n,normalize(GetCameraPositionWS()-i.world)))),2.0);
      c=lerp(half3(.18,.37,.57),c,lighting)+edge*half3(.38,.71,.81);
      a=.78+.17*edge;
    }else{
      float radial=length(i.uv);
      float soft=max(0,1-radial);
      if(_RitualMode<5.5){
       c=lerp(c*.23,half3(2.25,.81,.20),pow(saturate(soft),.8));a=soft*.83;
      }else if(_RitualMode<6.5){
       float diamond=saturate(1-abs(i.uv.x)-abs(i.uv.y));c=lerp(c,half3(1.25,1.54,1.75),diamond);a=max(soft*.45,diamond*.87);
      }else{
       c=lerp(c,half3(1.55,.87,2.33),soft);a=soft*.83;
      }
    }
    a=saturate(a*i.fade*w);clip(a-.007);
    return half4(c,a);
   }
   ENDHLSL
  }
 }
}
