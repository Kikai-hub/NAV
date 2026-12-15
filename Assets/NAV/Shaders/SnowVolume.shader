// The snow you walk in (NAV, 2026-12-04): SnowVolume's grid round the player, laid on the terrain (the
// terrain height map it composes on the GPU) and raised by the snow's depth - _NAV_SnowCover x MaxDepth,
// thinning to nothing at the grid's edge (beyond it the screen-space SnowCover takes over) and under roofs.
// Where something walked (the trail map: footprints, tracks) the snow is pressed almost to the ground;
// the surface normal comes from the terrain and trail maps per pixel, so prints have walls, shadows and
// ambient occlusion. Thin snow lies in the same patches as the screen-space snow. The "NAVSnowMask" pass
// tells SnowCoverFeature where this mesh is, so the flat snow isn't painted over it again.
Shader "NAV/SnowVolume"
{
    Properties
    {
        _Color("Snow Colour", Color) = (0.92, 0.95, 1, 1)
        _MaxDepth("Depth at Full Cover (m)", Float) = 0.36
        _PressedDepth("Depth Left in a Print (share)", Range(0, 1)) = 0.04
        _Rim("Rim of Pushed Snow (share of depth)", Range(0, 1)) = 0.35
        _EdgeFade("Edge Fade (m)", Float) = 8
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    CBUFFER_START(UnityPerMaterial)
    float4 _Color;
    float _MaxDepth;
    float _PressedDepth;
    float _EdgeFade;
    float _Rim;
    CBUFFER_END

    TEXTURE2D(_NAV_SnowTerrainHeight); SAMPLER(sampler_NAV_SnowTerrainHeight);
    TEXTURE2D(_NAV_SnowTrails); SAMPLER(sampler_NAV_SnowTrails);
    float4 _NAV_SnowArea;        // xy = world min corner (x, z), z = size (m), w = 1 / size
    float4 _NAV_SnowTexel;       // x = terrain map texel (uv), y = trail map texel (uv)
    float _NAV_SnowCover;
    float _NAV_SnowSeaLevel;
    TEXTURE2D(_NAV_SnowRoofMap); SAMPLER(sampler_NAV_SnowRoofMap);
    float4x4 _NAV_SnowRoofVP;
    float _NAV_SnowRoofOn;
    float4 _SnowSun;             // SnowCoverFeature's globals: the same light as the screen-space snow
    float4 _SnowSunDir;
    float4 _SnowAmbient;

    float SnowHash(float2 p)
    {
        p = frac(p * float2(123.34, 456.21));
        p += dot(p, p + 45.32);
        return frac(p.x * p.y);
    }

    float SnowNoise(float2 p)
    {
        float2 i = floor(p);
        float2 f = frac(p);
        f = f * f * (3.0 - 2.0 * f);
        float a = SnowHash(i);
        float b = SnowHash(i + float2(1, 0));
        float c = SnowHash(i + float2(0, 1));
        float d = SnowHash(i + float2(1, 1));
        return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
    }

    float TerrainAt(float2 uv)
    {
        return SAMPLE_TEXTURE2D_LOD(_NAV_SnowTerrainHeight, sampler_NAV_SnowTerrainHeight, uv, 0).r;
    }

    float TrailAt(float2 uv)
    {
        return SAMPLE_TEXTURE2D_LOD(_NAV_SnowTrails, sampler_NAV_SnowTrails, uv, 0).r;
    }

    // 0..1: how much snow may lie here at all (cover, patches, the grid's edge, roofs, water).
    float SnowAmount(float2 xz, float terrain)
    {
        float cover = saturate(_NAV_SnowCover);
        float2 local = xz - _NAV_SnowArea.xy;
        float edge = min(min(local.x, local.y), min(_NAV_SnowArea.z - local.x, _NAV_SnowArea.z - local.y));
        float amount = saturate(edge / max(_EdgeFade, 0.01));

        // The same patches as the screen-space snow (SnowCover.shader), so thin snow matches.
        float patches = SnowNoise(xz * 0.12) * 0.65 + SnowNoise(xz * 1.1) * 0.35;
        float threshold = 1.05 - cover * 1.25;
        amount *= smoothstep(threshold, threshold + 0.18, 0.45 + 0.55 * patches);

        if (terrain < _NAV_SnowSeaLevel + 0.15 || terrain < -1000.0)
        {
            amount = 0;
        }

        if (_NAV_SnowRoofOn > 0.5)
        {
            float4 roofClip = mul(_NAV_SnowRoofVP, float4(xz.x, terrain, xz.y, 1.0));
            float2 roofUv = roofClip.xy / roofClip.w * 0.5 + 0.5;
            if (all(roofUv > 0.0) && all(roofUv < 1.0))
            {
                float roof = SAMPLE_TEXTURE2D_LOD(_NAV_SnowRoofMap, sampler_NAV_SnowRoofMap, roofUv, 0).r;
                if (terrain < roof - 0.35) amount = 0;
            }
        }

        return amount;
    }

    // How pressed the snow is (2026-12-05, developer: deeper and more visible prints): the print itself, minus a
    // rim of snow pushed up round it (the trail around minus the trail here) - negative = raised.
    float PressAt(float2 uv)
    {
        float r = _NAV_SnowTexel.y * 2.5;
        float trail = TrailAt(uv);
        float around = (TrailAt(uv + float2(r, 0)) + TrailAt(uv - float2(r, 0)) + TrailAt(uv + float2(0, r)) + TrailAt(uv - float2(0, r))) * 0.25;
        return trail - saturate(around - trail) * _Rim;
    }

    float DepthAt(float amount, float trail)
    {
        return _MaxDepth * saturate(_NAV_SnowCover) * amount * lerp(1.0, _PressedDepth, trail); // trail = PressAt: < 0 on the rim
    }

    struct Attributes
    {
        float4 positionOS : POSITION;
    };

    struct SnowVaryings
    {
        float4 positionCS : SV_POSITION;
        float3 positionWS : TEXCOORD0;
        float2 uv : TEXCOORD1;
        float amount : TEXCOORD2;
    };

    SnowVaryings SnowVert(Attributes input)
    {
        SnowVaryings output;
        float3 world = TransformObjectToWorld(input.positionOS.xyz);
        float2 uv = (world.xz - _NAV_SnowArea.xy) * _NAV_SnowArea.w;
        float terrain = TerrainAt(uv);
        float amount = SnowAmount(world.xz, terrain);
        world.y = terrain + DepthAt(amount, PressAt(uv));
        output.positionWS = world;
        output.positionCS = TransformWorldToHClip(world);
        output.uv = uv;
        output.amount = amount;
        return output;
    }

    // The snow surface's normal from the terrain and the trails around the pixel.
    float3 SnowNormal(float2 uv, float amount)
    {
        // The terrain's slope over +-1 m (4 texels): its heightmap is a 2 m grid, and a finer step shows its facets.
        float2 t = _NAV_SnowTexel.xx * 4.0;
        float2 p = _NAV_SnowTexel.yy;
        float metres = _NAV_SnowArea.z;
        float hx = (TerrainAt(uv + float2(t.x, 0)) - TerrainAt(uv - float2(t.x, 0))) / (2.0 * t.x * metres);
        float hz = (TerrainAt(uv + float2(0, t.y)) - TerrainAt(uv - float2(0, t.y))) / (2.0 * t.y * metres);
        float depth = _MaxDepth * saturate(_NAV_SnowCover) * amount * (1.0 - _PressedDepth);
        float dx = -(PressAt(uv + float2(p.x, 0)) - PressAt(uv - float2(p.x, 0))) * depth / (2.0 * p.x * metres);
        float dz = -(PressAt(uv + float2(0, p.y)) - PressAt(uv - float2(0, p.y))) * depth / (2.0 * p.y * metres);
        return normalize(float3(-(hx + dx), 1.0, -(hz + dz)));
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+1" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex SnowVert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/AmbientOcclusion.hlsl"
            #include "SnowDetail.hlsl"

            half4 Frag(SnowVaryings input) : SV_Target
            {
                clip(input.amount - 0.04);
                float3 normal = SnowNormal(input.uv, input.amount);
                float trail = TrailAt(input.uv);
                // Pressed snow is packed and a little greyer.
                half3 albedo = _Color.rgb * lerp(1.0, 0.62, saturate(trail));
                // NAV 2026-12-15: the scanned snow's colour and relief (SnowDetail.hlsl) - less in a packed print.
                half3 detailed = albedo;
                float3 detailNormal = normal;
                NavSnowDetail(input.positionWS, distance(input.positionWS, GetCameraPositionWS()), detailed, detailNormal);
                float packed = saturate(trail);
                albedo = lerp(detailed, albedo, packed * 0.7);
                normal = normalize(lerp(detailNormal, normal, packed * 0.7));

                // Lit exactly like the screen-space snow (SnowCover.shader), so the two meet unseen.
                float shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(input.positionWS));
                float lambert = saturate(dot(normal, _SnowSunDir.xyz)) * shadow;
                half3 ambient = _SnowAmbient.rgb * lerp(0.75, 1.0, saturate(normal.y));
                float2 screenUv = GetNormalizedScreenSpaceUV(input.positionCS);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(screenUv);
                half3 colour = albedo * (ambient * ao.indirectAmbientOcclusion + _SnowSun.rgb * lambert * ao.directAmbientOcclusion);
                // A faint sparkle-free sheen towards the light.
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float3 halfway = normalize(view + _SnowSunDir.xyz);
                colour += _SnowSun.rgb * pow(saturate(dot(normal, halfway)), 48.0) * 0.08 * shadow;
                colour = MixFog(colour, ComputeFogFactor(TransformWorldToHClip(input.positionWS).z)); // clip z, not SV_Position.z
                return half4(colour, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex SnowVert
            #pragma fragment Frag
            half4 Frag(SnowVaryings input) : SV_Target
            {
                clip(input.amount - 0.04);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex SnowVert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            half4 Frag(SnowVaryings input) : SV_Target
            {
                clip(input.amount - 0.04);
                float3 normal = SnowNormal(input.uv, input.amount);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormalWS = PackNormalOctQuadEncode(normal);
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                    return half4(PackFloat2To888(remappedOctNormalWS), 0.0);
                #else
                    return half4(NormalizeNormalPerPixel(normal), 0.0);
                #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "NAVSnowMask"
            Tags { "LightMode" = "NAVSnowMask" }
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex SnowVert
            #pragma fragment Frag
            half4 Frag(SnowVaryings input) : SV_Target
            {
                clip(input.amount - 0.04);
                return 1;
            }
            ENDHLSL
        }
    }
}
