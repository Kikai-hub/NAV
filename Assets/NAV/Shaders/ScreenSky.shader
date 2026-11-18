// NAV/ScreenSky (2026-11-18): the main camera's sky = a texture rendered at a lower resolution by
// TenkokuClouds (the painted skybox with Tenkoku's ray-marched clouds over it), shown at its screen
// position. Ray-marching the clouds at full resolution cost too much; at half resolution, stretched
// back with bilinear filtering, it's ~4x cheaper and the shader's dither noise is smoothed out.
Shader "NAV/ScreenSky"
{
    Properties
    {
        [NoScaleOffset] _NavCloudSky("Sky Texture (set at runtime)", 2D) = "black" {}
        _NavSkyBlur("Blur (texels of the sky texture)", Range(0, 3)) = 2
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_NavCloudSky);
            SAMPLER(sampler_NavCloudSky);
            float4 _NavCloudSky_TexelSize;
            float _NavSkyBlur; // texels; 0 = sharp

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 screenPos : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.screenPos = ComputeScreenPos(output.positionCS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.screenPos.xy / input.screenPos.w;
                // A small 3x3 tent blur: the cloud shader's per-pixel dither (Tenkoku smooths it with
                // a temporal image effect URP can't run) turns into a soft cloud edge instead of grain.
                float2 o = _NavCloudSky_TexelSize.xy * _NavSkyBlur;
                half3 c = SAMPLE_TEXTURE2D(_NavCloudSky, sampler_NavCloudSky, uv).rgb * 4;
                c += SAMPLE_TEXTURE2D(_NavCloudSky, sampler_NavCloudSky, uv + float2(o.x, 0)).rgb * 2;
                c += SAMPLE_TEXTURE2D(_NavCloudSky, sampler_NavCloudSky, uv - float2(o.x, 0)).rgb * 2;
                c += SAMPLE_TEXTURE2D(_NavCloudSky, sampler_NavCloudSky, uv + float2(0, o.y)).rgb * 2;
                c += SAMPLE_TEXTURE2D(_NavCloudSky, sampler_NavCloudSky, uv - float2(0, o.y)).rgb * 2;
                c += SAMPLE_TEXTURE2D(_NavCloudSky, sampler_NavCloudSky, uv + o).rgb;
                c += SAMPLE_TEXTURE2D(_NavCloudSky, sampler_NavCloudSky, uv - o).rgb;
                c += SAMPLE_TEXTURE2D(_NavCloudSky, sampler_NavCloudSky, uv + float2(o.x, -o.y)).rgb;
                c += SAMPLE_TEXTURE2D(_NavCloudSky, sampler_NavCloudSky, uv + float2(-o.x, o.y)).rgb;
                return half4(c / 16, 1);
            }
            ENDHLSL
        }
    }
}
