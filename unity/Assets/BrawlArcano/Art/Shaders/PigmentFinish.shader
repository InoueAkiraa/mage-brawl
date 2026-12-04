Shader "Hidden/BrawlArcano/PigmentFinish"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Permanent pigment and tonal dither"
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float Hash(float2 p) { return frac(sin(dot(p,float2(12.9898,78.233)))*43758.5453); }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 src=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,i.texcoord);
                float2 pixel=floor(i.positionCS.xy);
                float pigment=Hash(pixel)-0.5;
                float fiber=Hash(floor(pixel/3.0))-0.5;
                float lum=dot(src.rgb,float3(.2126,.7152,.0722));
                float strength=.012+.006*saturate(1-lum);
                src.rgb=max(0,src.rgb+(pigment+fiber*.25)*strength);
                return src;
            }
            ENDHLSL
        }
    }
}
