Shader "BrawlArcano/ConjuredIce" {
 Properties{
  _BaseColor("Tint",Color)=(.58,.85,.97,1)
  _Integrity("Crystalline integrity",Range(0,1))=1
  _Frost("Frost content",Range(0,1))=.12
  [HDR]_EmissionColor("Reaction",Color)=(0,0,0,0)
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass{
   Tags{"LightMode"="UniversalForward"} Cull Back ZWrite On
   HLSLPROGRAM
   #pragma target 3.0
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor,_EmissionColor;float _Integrity,_Frost;
   CBUFFER_END
   struct A{float4 pos:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
   struct V{float4 pos:SV_POSITION;float3 world:TEXCOORD0;half3 n:TEXCOORD1;float3 local:TEXCOORD2;half fog:TEXCOORD3;};
   V Vert(A v){V o;VertexPositionInputs p=GetVertexPositionInputs(v.pos.xyz);o.pos=p.positionCS;o.world=p.positionWS;o.n=TransformObjectToWorldNormal(v.normal);o.local=v.pos.xyz;o.fog=ComputeFogFactor(o.pos.z);return o;}
   float H(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
   float N(float2 p){float2 q=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(H(q),H(q+float2(1,0)),f.x),lerp(H(q+float2(0,1)),H(q+1),f.x),f.y);}
   float CellEdge(float2 p){
    float2 q=floor(p),f=frac(p);float d=10,second=10;
    [unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++){
     float2 k=float2(x,y),c=q+k;float2 jitter=float2(H(c),H(c+17.7));
     float v=dot(k+jitter-f,k+jitter-f);if(v<d){second=d;d=v;}else second=min(v,second);
    }
    return max(0,second-d);
   }
   half4 Frag(V i):SV_Target{
    half3 n=normalize(i.n),view=normalize(GetWorldSpaceViewDir(i.world));
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
    float3 ref=reflect(-view,n);
    float fres=pow(1-saturate(dot(n,view)),3.3);
    float reflection=pow(saturate(dot(ref,sun.direction)),48)*sun.shadowAttenuation;
    float4x4 model=GetObjectToWorldMatrix();
    float3 meter=i.local*float3(length(model._m00_m10_m20),length(model._m01_m11_m21),length(model._m02_m12_m22));
    float2 p=float2(meter.x+meter.z*.81,meter.y);
    float coarse=N(p*2.3),fine=N(p*12.4+meter.z*.84);
    float internalVein=1-smoothstep(.015,.065,CellEdge(p*2.65+view.xy*.21+coarse*.24));
    float fault=1-smoothstep(.045,.10,CellEdge(p*(4+3*(1-_Integrity))+float2(coarse*.31,meter.z*.27)));
    float deepCrack=fault*smoothstep(.04,.56,1-_Integrity)*smoothstep(.18,.44,N(p*3.1+4));
    float frost=saturate(_Frost+pow(saturate(n.y),3)*.25+smoothstep(.60,.91,fine)*.23+internalVein*.19);
    half3 body=lerp(half3(.022,.12,.23),half3(.23,.58,.71),coarse*.58+fine*.19+fres*.20);
    body=lerp(body,half3(.63,.79,.84),frost*.85)*_BaseColor.rgb;
    half3 direct=body*(SampleSH(n)*.75+sun.color*(.30+.62*saturate(dot(n,sun.direction)))*(.45+.55*sun.shadowAttenuation));
    half3 rim=lerp(half3(.09,.23,.35),half3(.37,.64,.75),saturate(ref.y*.5+.5))*fres;
    half3 col=direct+rim*.73+half3(.035,.16,.27)*internalVein*(.65+coarse*.35)+reflection*half3(1.7,2.2,2.55);
    col=lerp(col,half3(.012,.045,.095),deepCrack*.88)+deepCrack*half3(.02,.11,.22);
    return half4(MixFog(col+_EmissionColor.rgb*.40,i.fog),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
