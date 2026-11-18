// NAV/MossyRock (2026-11-18, report V3): the PolyOne stylised rocks were pale beige and bare - in the
// concept art boulders are dark, faceted and mossy on top. Lit like URP Lit (PBR, shadows, additional
// lights, fog, SH ambient); moss grows on faces that look up (world normal), its edge broken by a world-
// space noise so neighbouring rocks don't get the same cap, its colour varying between two greens.
// Shadow, depth and depth-normals passes come from URP Lit.
Shader "NAV/MossyRock"
{
    Properties
    {
        _BaseMap("Rock Texture", 2D) = "white" {}
        _BaseColor("Rock Tint", Color) = (0.62, 0.62, 0.66, 1)
        _Smoothness("Rock Smoothness", Range(0, 1)) = 0.12

        [Header(Moss)]
        _MossColor("Moss Colour (light)", Color) = (0.36, 0.44, 0.14, 1)
        _MossColorDark("Moss Colour (dark)", Color) = (0.18, 0.25, 0.08, 1)
        _MossAmount("Moss Amount", Range(0, 1)) = 0.45
        _MossSharpness("Moss Edge Sharpness", Range(1, 20)) = 7
        _MossNoiseScale("Moss Noise Scale (per m)", Float) = 1.6
        _MossSmoothness("Moss Smoothness", Range(0, 1)) = 0.05

        // URP Lit's passes below read these.
        [HideInInspector] _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.5
        [HideInInspector] _Cull("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Smoothness;
                half4 _MossColor;
                half4 _MossColorDark;
                half _MossAmount;
                half _MossSharpness;
                float _MossNoiseScale;
                half _MossSmoothness;
                half _Cutoff;
                half _Cull;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normal = GetVertexNormalInputs(input.normalOS);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = normal.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            float Hash3(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            // Smooth value noise in world space.
            float ValueNoise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = Hash3(i), n100 = Hash3(i + float3(1, 0, 0));
                float n010 = Hash3(i + float3(0, 1, 0)), n110 = Hash3(i + float3(1, 1, 0));
                float n001 = Hash3(i + float3(0, 0, 1)), n101 = Hash3(i + float3(1, 0, 1));
                float n011 = Hash3(i + float3(0, 1, 1)), n111 = Hash3(i + float3(1, 1, 1));
                return lerp(lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y),
                            lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 rock = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                float3 normalWS = normalize(input.normalWS);

                float3 p = input.positionWS * _MossNoiseScale;
                float noise = ValueNoise(p) * 0.65 + ValueNoise(p * 2.7) * 0.35;
                // Faces looking up get moss; the noise breaks its edge.
                float moss = saturate((normalWS.y - (1.0 - _MossAmount) + (noise - 0.5) * 0.5) * _MossSharpness);
                half3 mossColor = lerp(_MossColorDark.rgb, _MossColor.rgb, noise);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(rock.rgb, mossColor, moss);
                surface.alpha = 1;
                surface.smoothness = lerp(_Smoothness, _MossSmoothness, moss);
                surface.occlusion = 1;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surface);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }

    FallBack "Universal Render Pipeline/Lit"
}
