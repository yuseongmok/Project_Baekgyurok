Shader "Baekgyurok/VillageSealImpact"
{
    Properties { _MainTex ("Scene", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            float _Impact;
            float4 frag(Varyings i):SV_Target
            {
                float3 rgb=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_PointClamp,i.texcoord).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb=LinearToSRGB(rgb);
                #endif
                float luma=dot(rgb,float3(.25,.65,.1));
                float3 muted=lerp(rgb,luma.xxx,.68)*.58;
                float ink=.012+.27*smoothstep(.33,.49,luma)+.70*smoothstep(.69,.81,luma);
                rgb=lerp(muted,ink.xxx,_Impact);
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb=SRGBToLinear(rgb);
                #endif
                return float4(rgb,1);
            }
            ENDHLSL
        }
    }
}