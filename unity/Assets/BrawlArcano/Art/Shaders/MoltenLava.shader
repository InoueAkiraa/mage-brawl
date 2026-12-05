Shader "BrawlArcano/MoltenLava"{
 Properties{
  _BaseColor("Molten pigment",Color)=(1,.93,.82,1)
  _Crust("Cooling basalt multiplier",Color)=(.75,.67,.69,1)
  _Scale("Plate scale",Float)=1
  _Rim("Seam/contact channel",Range(0,1))=0
  _Basin("Large geological drainage",Range(0,1))=0
  _Cooling("Cooled crust coverage",Range(0,1))=.75
  _FlowMap("Periodic seam and temperature field",2D)="gray"{}
  _RockMap("Basalt scan albedo",2D)="gray"{}
  _RockNormal("Basalt relief",2D)="bump"{}
  _RockSurface("Basalt smoothness",2D)="white"{}
  [HideInInspector]_Cull("Cull",Float)=0
  [HideInInspector]_Cutoff("Cutoff",Float)=.5
 }
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
  Pass{
   Name "Cooling basalt and molten seams" Tags{"LightMode"="UniversalForward"}
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #pragma target 3.5
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
   #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_FlowMap);SAMPLER(sampler_FlowMap);
   TEXTURE2D(_RockMap);SAMPLER(sampler_RockMap);
   TEXTURE2D(_RockNormal);TEXTURE2D(_RockSurface);
   // Leased by the Volcano live-event presenter only. Zero outside an event.
   float _ArcaneVolcanicPulse;
   CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor,_Crust;float _Scale,_Rim,_Cooling,_Basin;
   CBUFFER_END
   struct In{float4 positionOS:POSITION;float3 normalOS:NORMAL;};
   struct Out{float4 positionCS:SV_POSITION;float3 pos:TEXCOORD0;half3 normal:TEXCOORD1;half fog:TEXCOORD2;};
   Out Vert(In v){Out o;VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);o.positionCS=p.positionCS;o.pos=p.positionWS;o.normal=TransformObjectToWorldNormal(v.normalOS);o.fog=ComputeFogFactor(p.positionCS.z);return o;}
   half4 Frag(Out i,FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target{
    // Keep the cooled plates nearly stationary. Only the liquid advects
    // visibly beneath their broken edges, with a broad temperature gradient.
    float2 world=i.pos.xz+float2(i.pos.y*.41,i.pos.y*.63);
    float2 x=world*_Scale*.105;
    float2 uv=float2(x.x*.89+x.y*.46,-x.x*.46+x.y*.89);
    float time=_Time.y;
    float3 field=SAMPLE_TEXTURE2D(_FlowMap,sampler_FlowMap,uv+float2(time*.00065,-time*.00026)).rgb;
    float2 meltUV=uv*2.05+float2(time*.021,-time*.012);
    float melt=SAMPLE_TEXTURE2D(_FlowMap,sampler_FlowMap,meltUV).g;
    float2 rockUV=world*1.22+float2(field.b*.027,field.b*.019);
    half3 rock=SAMPLE_TEXTURE2D(_RockMap,sampler_RockMap,rockUV).rgb;
    half4 props=SAMPLE_TEXTURE2D(_RockSurface,sampler_RockMap,rockUV);
    half3 grainNormal=UnpackNormalScale(SAMPLE_TEXTURE2D(_RockNormal,sampler_RockMap,rockUV),1.35);
    // A channel is dark red at the contact, bright orange only in the core.
    // Mips/analytic transition prevent distant cracks from flashing.
    float threshold=lerp(.39,.065,saturate(_Cooling));
    float edge=field.r+(melt-.5)*.026;
    float aa=max(fwidth(edge),.022);
    float crust=smoothstep(threshold-aa,threshold+aa,edge)*(1-_Rim);
    // Six nonuniform channels cut into the actual scenic basin mesh.
    // The same analytic valley drives emission, so the whole caldera
    // isn't a flat ocean of luminous orange.
    float channel=1;
    [branch] if(_Basin>.5){
      float r=length(i.pos.xz),a=atan2(i.pos.z,i.pos.x);
      channel=1-smoothstep(.09,.35,abs(sin(a*3+r*.056+.58*sin(a*2+r*.09))));
      crust=lerp(.97,crust*.57,channel);
    }
    float core=1-smoothstep(0,threshold+aa,edge);
    core=lerp(core,.33+.48*melt,_Rim);
    float hot=saturate(core*.73+melt*.27);
    half3 emission=lerp(half3(.51,.025,.003),half3(2.4,.46,.023),pow(hot,1.8));
    emission+=half3(.55,.22,.035)*smoothstep(.84,.98,hot);
    // Basalt shoulders nearest the liquid are dull red-hot, not uniformly emissive.
    float bank=smoothstep(threshold-.03,threshold+.045,edge)*(1-smoothstep(threshold+.045,threshold+.17,edge));
    half3 stone=max(rock*_Crust.rgb*(.72+field.b*.49),half3(.024,.020,.025));
    stone*=lerp(.70,1.12,smoothstep(.13,.58,edge));
    half3 liquid=half3(.19,.044,.013)*(1+melt*.45);
    SurfaceData s=(SurfaceData)0;s.albedo=lerp(liquid,stone,crust);s.alpha=1;
    s.metallic=0;s.smoothness=lerp(.41,clamp(props.a,.12,.38),crust);
    s.occlusion=lerp(1,.78+.22*saturate(edge),crust);
    s.emission=(emission*(1-crust)+half3(.15,.019,.002)*bank*crust)*_BaseColor.rgb*lerp(1,.18+.82*channel,_Basin)*(1+.82*saturate(_ArcaneVolcanicPulse));
    half3 n=normalize(i.normal)*IS_FRONT_VFACE(face,1,-1);
    half3 t=normalize(cross(n,abs(n.z)<.88?half3(0,0,1):half3(1,0,0)));
    half3 b=cross(n,t);
    half3 nor=normalize(lerp(half3((melt-.5)*.20,.0,1),grainNormal,crust));
    s.normalTS=nor;
    InputData d=(InputData)0;d.positionWS=i.pos;d.positionCS=i.positionCS;
    half3 shadingNormal=TransformTangentToWorld(nor,half3x3(t,b,n));
    // Surface-gradient relief of the cooling lip: plate interiors stand a
    // few centimetres above the molten seam optically, with real scan detail.
    // No displacement of the authoritative collision/hazard plane.
    float relief=.045*smoothstep(threshold-.01,threshold+.16,edge)*crust*(1-_Rim);
    float3 dpdx=ddx(i.pos),dpdy=ddy(i.pos);
    float3 r1=cross(dpdy,n),r2=cross(n,dpdx);
    float det=dot(dpdx,r1);
    float3 gradient=sign(det)*(ddx(relief)*r1+ddy(relief)*r2);
    d.normalWS=NormalizeNormalPerPixel(shadingNormal-gradient/max(abs(det),1e-5));
    d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.pos);d.shadowCoord=TransformWorldToShadowCoord(i.pos);
    d.bakedGI=SampleSH(d.normalWS);d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
    d.shadowMask=half4(1,1,1,1);d.vertexLighting=VertexLighting(i.pos,d.normalWS);d.fogCoord=i.fog;
    half4 color=UniversalFragmentPBR(d,s);color.rgb=MixFog(color.rgb,i.fog);return color;
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }
}
