Shader "BrawlArcano/ArcaneVfx"
{
    Properties { _BaseColor("Tint", Color)=(1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; };
            Varyings Vert(Attributes v) {
                Varyings o; o.positionCS=TransformObjectToHClip(v.positionOS.xyz);
                o.color=v.color*_BaseColor;o.uv=v.uv;return o;
            }
            half4 Frag(Varyings i):SV_Target { half edge=pow(saturate(1-abs(i.uv.y*2-1)),.55);return half4(i.color.rgb,i.color.a*edge); }
            ENDHLSL
        }
    }
}
