// Snow cover for SnowCoverFeature (NAV, 2026-12-04, stage 1b N4): one fullscreen pass after the opaques
// and the sky that whitens every surface facing the sky by _NAV_SnowCover (SnowCover: the season's most,
// gathered by snowfall). The pixel's world position comes from the depth, its normal from the depth too
// (flat low-poly facets; the neighbour with the smaller depth step is used, so silhouettes stay clean) -
// so every opaque thing gets the same snow without touching a single material. Patchy while thin
// (world-space noise), steeper faces only once it is deep. Not on: the sky, characters (SnowMask:
// renderers with the NoSnow rendering layer, drawn into _BlitTexture), anything under a roof (the roof
// height map, SnowSurfaces). Lit by the main light with its shadows and the ambient probe, fogged like
// the scene; alpha-blended over the frame.
Shader "Hidden/NAV/SnowCover"
{
    HLSLINCLUDE
    #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
    #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
    #pragma multi_compile_fog

    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
    #include "SnowDetail.hlsl"

    float4x4 _SnowInvViewProj;
    float4 _SnowSun;             // global: rgb = main light colour x intensity (linear)
    float4 _SnowSunDir;          // global: xyz = towards the main light
    float4 _SnowAmbient;         // global: rgb = ambient light on a surface facing up
    float4 _SnowCamera;          // xyz = camera position
    float4 _SnowColor;           // rgb = snow albedo
    float _NAV_SnowCover;        // 0..1, SnowCover
    TEXTURE2D(_NAV_SnowRoofMap); // world height of the highest roof/floor above each texel (SnowSurfaces)
    SAMPLER(sampler_NAV_SnowRoofMap);
    float4x4 _NAV_SnowRoofVP;    // world -> the roof map's clip space
    float _NAV_SnowRoofOn;       // 1 when the map is valid
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        Pass
        {
            Name "SnowCover"
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float3 WorldAt(float2 uv, float depth)
            {
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                float4 clip = float4(uv * 2.0 - 1.0, depth, 1.0);
                #if UNITY_UV_STARTS_AT_TOP
                    clip.y = -clip.y;
                #endif
                float4 world = mul(_SnowInvViewProj, clip);
                return world.xyz / world.w;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash(i);
                float b = Hash(i + float2(1, 0));
                float c = Hash(i + float2(0, 1));
                float d = Hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float cover = saturate(_NAV_SnowCover);
                if (cover <= 0.001)
                {
                    return 0;
                }

                float2 uv = input.texcoord;
                // Characters keep their own look (SnowMask).
                if (SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).r > 0.5)
                {
                    return 0;
                }

                float depth = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    if (depth <= 0.000001) return 0;
                #else
                    if (depth >= 0.999999) return 0;
                #endif

                float3 position = WorldAt(uv, depth);

                // The normal from the depth: of the two neighbours on each axis, the one nearer in depth
                // (the same surface), so edges against the background don't tilt.
                float2 texel = _ScreenSize.zw;
                float3 right = WorldAt(uv + float2(texel.x, 0), SampleSceneDepth(uv + float2(texel.x, 0)));
                float3 left = WorldAt(uv - float2(texel.x, 0), SampleSceneDepth(uv - float2(texel.x, 0)));
                float3 up = WorldAt(uv + float2(0, texel.y), SampleSceneDepth(uv + float2(0, texel.y)));
                float3 down = WorldAt(uv - float2(0, texel.y), SampleSceneDepth(uv - float2(0, texel.y)));
                float3 dx = abs(right.y - position.y) + length(right - position) < abs(position.y - left.y) + length(position - left) ? right - position : position - left;
                float3 dy = length(up - position) < length(position - down) ? up - position : position - down;
                float3 normal = normalize(cross(dy, dx));
                if (dot(normal, _SnowCamera.xyz - position) < 0) normal = -normal;

                // Under a roof (or a floor above): no snow.
                if (_NAV_SnowRoofOn > 0.5)
                {
                    float4 roofClip = mul(_NAV_SnowRoofVP, float4(position, 1.0));
                    float2 roofUv = roofClip.xy / roofClip.w * 0.5 + 0.5;
                    if (all(roofUv > 0.0) && all(roofUv < 1.0))
                    {
                        float roof = SAMPLE_TEXTURE2D_LOD(_NAV_SnowRoofMap, sampler_NAV_SnowRoofMap, roofUv, 0).r;
                        if (position.y < roof - 0.35)
                        {
                            return 0;
                        }
                    }
                }

                // Faces turned to the sky; deep snow climbs steeper ones.
                float facing = saturate((normal.y - lerp(0.85, 0.62, cover)) / 0.2);
                float patches = Noise(position.xz * 0.12) * 0.65 + Noise(position.xz * 1.1) * 0.35;
                // Thin snow lies in patches (world noise); the facing gates it, so walls and trunks stay bare.
                float threshold = 1.05 - cover * 1.25;
                float alpha = smoothstep(threshold, threshold + 0.18, 0.45 + 0.55 * patches) * facing;
                if (alpha <= 0.001)
                {
                    return 0;
                }

                // Lit like the scene: the main light (sun or moon) with its shadows, plus the ambient light -
                // both handed in by the feature (a fullscreen pass has no per-object probe).
                // NAV 2026-12-15: the scanned snow's colour and relief (SnowDetail.hlsl), as on SnowVolume.
                half3 albedo = _SnowColor.rgb;
                NavSnowDetail(position, distance(position, _SnowCamera.xyz), albedo, normal);
                float shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(position));
                float lambert = saturate(dot(normal, _SnowSunDir.xyz)) * shadow;
                half3 colour = albedo * (_SnowAmbient.rgb * lerp(0.75, 1.0, saturate(normal.y)) + _SnowSun.rgb * lambert);

                float fog = ComputeFogFactor(TransformWorldToHClip(position).z);
                colour = MixFog(colour, fog);
                return half4(colour, alpha * 0.96);
            }
            ENDHLSL
        }
    }
}
