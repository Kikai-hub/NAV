// SnowSurfaces' roof height map (NAV, 2026-12-04): building pieces drawn from straight above, each texel
// keeping the highest world height of anything built over it (BlendOp Max). The snow pass leaves bare
// whatever lies clearly below it - floors and the ground inside a house.
Shader "Hidden/NAV/SnowRoofHeight"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "RoofHeight"
            ZWrite Off
            ZTest Always
            Cull Off
            BlendOp Max
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float height : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.height = world.y;
                return output;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                return input.height;
            }
            ENDHLSL
        }
    }
}
