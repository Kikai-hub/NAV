// SnowVolume's map work (NAV, 2026-12-04), all drawn by command buffers outside the camera:
//  0 Carry   - the trail map into its next buffer: moved with the area (_Shift, in uv) and filled in by
//              falling snow (_Fill, subtracted); what leaves the area is gone.
//  1 Stamp   - a print: a soft ellipse on a quad drawn from above, kept by BlendOp Max.
//  2 Terrain - one terrain tile's heightmap into the area's height map as world heights.
Shader "Hidden/NAV/SnowTrail"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        Pass
        {
            Name "Carry"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); // CommandBuffer.Blit's source
            float4 _Shift; // xy = uv offset into the previous map
            float _Fill;   // trail filled in this step

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V2F { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            V2F Vert(Attributes input)
            {
                V2F output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float4 Frag(V2F input) : SV_Target
            {
                float2 uv = input.uv + _Shift.xy;
                if (any(uv < 0.0) || any(uv > 1.0))
                {
                    return 0;
                }

                float trail = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).r;
                return max(0.0, trail - _Fill);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Stamp"
            BlendOp Max
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _Strength;

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V2F { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            V2F Vert(Attributes input)
            {
                V2F output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float4 Frag(V2F input) : SV_Target
            {
                float d = length(input.uv * 2.0 - 1.0);
                return (1.0 - smoothstep(0.55, 1.0, d)) * _Strength;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Terrain"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Heightmap); SAMPLER(sampler_Heightmap);
            float4 _HeightmapTexel; // x = 1 / resolution, y = (resolution - 1) / resolution
            float _TerrainY;        // the tile's world height
            float _HeightScale;     // world metres for a heightmap value of 1

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V2F { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            V2F Vert(Attributes input)
            {
                V2F output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            float4 Frag(V2F input) : SV_Target
            {
                // The heightmap's samples sit on the tile's corners: map 0..1 onto texel centres.
                float2 uv = input.uv * _HeightmapTexel.y + 0.5 * _HeightmapTexel.x;
                float h = SAMPLE_TEXTURE2D_LOD(_Heightmap, sampler_Heightmap, uv, 0).r;
                return _TerrainY + h * _HeightScale;
            }
            ENDHLSL
        }
    }
}
