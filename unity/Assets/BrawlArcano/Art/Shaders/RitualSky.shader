Shader "BrawlArcano/RitualSky"{
 Properties{
  _MainTex("Original sky panorama",2D)="gray"{}
  _Exposure("Exposure",Float)=.75 _Rotation("Degrees",Float)=0
  _RitualStyle("1 meteor, 2 astral, 3 frost",Float)=1 _Strength("Intensity",Range(0,1))=1
 }
 SubShader{
  Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
  Pass{Cull Off ZWrite Off
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
    float _Exposure,_Rotation,_RitualStyle,_Strength;
   CBUFFER_END
   struct In{float4 vertex:POSITION;};struct Out{float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
   Out Vert(In v){Out o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.dir=v.vertex.xyz;return o;}
   float H(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float N(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(H(i),H(i+float2(1,0)),f.x),lerp(H(i+float2(0,1)),H(i+1),f.x),f.y);}
   float F(float2 p){return N(p)*.56+N(p*2.07)*.28+N(p*4.21)*.16;}
   half4 Frag(Out i):SV_Target{
    float3 d=normalize(i.dir);float lon=atan2(d.z,d.x),lat=asin(d.y);
    float2 uv=float2(frac(.5-lon/6.283185+_Rotation/360),.5+lat/3.141593);
    float3 base=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb*_Exposure;
    float t=_Time.y;float2 p=float2(d.x*1.6+d.y*.58,d.z*1.6+d.y*1.45);
    float clouds=F(p*4.5+float2(t*.065,-t*.045));
    float high=smoothstep(-.08,.45,d.y);
    half3 altered=base;
    if(_RitualStyle<1.5){
      float flare=pow(saturate(clouds*1.5-.25),2.3);
      float ash=smoothstep(.37,.65,clouds);
      altered=base*.26+half3(.18,.035,.023)+half3(1.15,.20,.035)*flare*(.42+high*.65);
      altered*=.75+ash*.39;
      // Distant meteoric streaks decorate the heavens. Only the marked
      // ground event in RitualController can hurt a player or the arena.
      float streaks=0;
      [unroll] for(int k=0;k<16;k++){
        float ka=k*1.0;float x=frac(H(float2(ka,7.0))+t*(.025+.018*H(float2(ka,11.0))));
        float y=.64+.25*H(float2(ka,4.0))-frac(t*.25+ka*.273)*.22;
        float2 delta=float2(frac(uv.x-x+.5)-.5,uv.y-y);
        float2 dir=normalize(float2(-.6,.8));float along=dot(delta,dir);
        float cross=abs(dot(delta,float2(dir.y,-dir.x)));
        float tail=.023+.024*H(float2(ka,21.0));
        float core=(1-smoothstep(.0007,.0027,cross))*smoothstep(-.004,.002,along)*(1-smoothstep(.008,tail,along));
        float glow=(1-smoothstep(.001,.005,cross))*smoothstep(-.006,.002,along)*(1-smoothstep(.01,tail*1.3,along));
        float s=core*.84+glow*.25;
        streaks+=s;
      }
      altered+=half3(3.6,1.20,.12)*streaks*high;
    }else if(_RitualStyle<2.5){
      float nebula=pow(saturate(F(p*7.5+float2(.38,t*.07))*1.35-.20),2);
      float stars=step(.994,H(floor(uv*float2(1380,720))))*high;
      altered=base*.16+half3(.035,.009,.11)+half3(.37,.065,.72)*nebula+stars*.6;
      float3 target=normalize(float3(-.42,.38,-.86));
      float angle=acos(clamp(dot(d,target),-1,1));
      float disk=1-smoothstep(.155,.168,angle);
      float rim=exp(-abs(angle-.166)*83);
      float rays=pow(saturate(.5+.5*sin(lon*21+lat*17+t*.8+clouds*5)),4);
      float halo=exp(-abs(angle-.195)*17)*rays;
      altered=lerp(altered,half3(.002,.001,.008),disk);
      altered+=half3(2.7,.39,4.6)*rim+half3(.48,.08,.90)*halo;
      float lens=exp(-abs(angle-.31- .018*sin(lon*21+t*2))*64)*(.54+.46*clouds);
      altered+=half3(.33,.10,.63)*lens;
    }else{
      float lum=dot(base,half3(.2126,.7152,.0722));
      altered=lerp(base*.49,half3(.43,.58,.70)*(.55+lum*.72),.77);
      altered+=half3(.26,.38,.49)*clouds;
      float arc=.43+.11*sin(lon*2.0+t*.23)+.085*sin(lon*5.0+clouds*2);
      float aurora=exp(-abs(lat-arc)*12)*(.36+.64*F(float2(d.x*11+d.y*5+t*.15,d.z*11+d.y*3)));
      float ribbon=exp(-abs(lat-arc-.125)*19)*clouds;
      altered+=half3(.21,1.15,.88)*aurora*high+half3(.37,.72,1.08)*ribbon*high;
    }
    return half4(lerp(base,altered,saturate(_Strength)),1);
   }
   ENDHLSL
  }
 }
}
