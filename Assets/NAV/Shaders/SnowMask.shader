// SnowCoverFeature's character mask (NAV, 2026-12-04): renderers on the NoSnow rendering layer (the player,
// creatures - SnowSurfaces marks them) are drawn as 1 where they are visible (depth-tested against the
// camera's depth), so the snow pass leaves them as they are.
Shader "Hidden/NAV/SnowMask"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "SnowMask"
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            float4 Vert(Attributes input) : SV_POSITION
            {
                return TransformObjectToHClip(input.positionOS.xyz);
            }

            half4 Frag() : SV_Target
            {
                return 1;
            }
            ENDHLSL
        }
    }
}
