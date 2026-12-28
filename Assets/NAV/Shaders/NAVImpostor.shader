// Far-away tree impostor (WorldGenerator.Impostors): an instanced quad that turns to face the
// camera around its own vertical axis and shows whichever of the atlas' N baked side views is
// closest to the angle it's seen from (frame k = the tree seen from k * 360/N degrees around
// its local forward - ImpostorBaker). Alpha-clipped, lit by the current sun colour and sky
// ambient (the atlas holds evenly lit colour), fogged like everything else, no shadows.
// 2026-12-04: DepthOnly and DepthNormals passes (the screen-space snow read the ground through far trees and
// painted them over - "some trees disappear"), and the seasons for deciduous trees (_NAV_DECIDUOUS, set by
// NAV > World > Set Up Season Foliage): their leaves thin out
// from autumn to the leafless second row of the atlas, the rest tinted like the near crowns (TreeWind.hlsl).
Shader "NAV/Impostor"
{
    Properties
    {
        _Atlas ("Atlas", 2D) = "white" {}
        _Frames ("Frames", Float) = 8
        _Rows ("Rows (2 = with a leafless one above)", Float) = 1
        _Size ("Size (width, height) m", Vector) = (8, 12, 0, 0)
        _BaseY ("Bottom (m below pivot)", Float) = 0
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.4
        _Brightness ("Brightness", Float) = 1
        _SunSide ("Darker against the sun (closed crowns: birch)", Range(0, 1)) = 0
        [Toggle(_NAV_DECIDUOUS)] _NAVDeciduous ("NAV Deciduous (seasons: leaves fall)", Float) = 0
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    TEXTURE2D(_Atlas);
    SAMPLER(sampler_Atlas);

    CBUFFER_START(UnityPerMaterial)
        float4 _Atlas_ST;
        float _Frames;
        float _Rows;
        float4 _Size;
        float _BaseY;
        float _Cutoff;
        float _Brightness;
        float _SunSide;
        float _NAVDeciduous;
    CBUFFER_END

    float _NAV_SeasonOn;
    float _NAV_FoliageAmount;
    float4 _NAV_FoliageTint;

    struct Attributes
    {
        float4 positionOS : POSITION;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float2 uv : TEXCOORD0;
        float fogFactor : TEXCOORD1;
        float3 normalWS : TEXCOORD2;
        float tree : TEXCOORD3;
    };

    Varyings Vert(Attributes input)
    {
        UNITY_SETUP_INSTANCE_ID(input);
        Varyings output;

        // Instance pivot (the tree's base), uniform scale and facing from its matrix.
        float3 pivot = TransformObjectToWorld(float3(0, 0, 0));
        float3 forward = TransformObjectToWorldDir(float3(0, 0, 1), false);
        float scale = length(forward);
        forward /= max(scale, 1e-4);
        float3 right = float3(forward.z, 0, -forward.x);

        float3 toCamera = _WorldSpaceCameraPos - pivot;
        toCamera.y = 0;
        toCamera = normalize(toCamera + float3(1e-4, 0, 0));
        // The viewer's right (the baked image's +u): cross(toCamera, up).
        float3 faceRight = normalize(cross(toCamera, float3(0, 1, 0)));

        // Seen-from angle around the tree's own axis -> nearest baked frame.
        float angle = atan2(dot(toCamera, right), dot(toCamera, forward));
        float frame = fmod(round(angle / (6.2831853 / _Frames)) + _Frames, _Frames);

        float3 world = pivot
            + faceRight * (input.positionOS.x * _Size.x * scale)
            + float3(0, 1, 0) * ((_BaseY + input.positionOS.y * _Size.y) * scale);

        output.positionCS = TransformWorldToHClip(world);
        output.uv = float2((frame + input.positionOS.x + 0.5) / _Frames, input.positionOS.y);
        output.fogFactor = ComputeFogFactor(output.positionCS.z);
        output.normalWS = toCamera;
        output.tree = frac(dot(pivot.xz, float2(0.0137, 0.0291)));
        return output;
    }

    float ImpHash(float2 p)
    {
        p = frac(p * float2(233.34, 851.73));
        p += dot(p, p + 23.45);
        return frac(p.x * p.y);
    }

    float ImpNoise(float2 p)
    {
        float2 i = floor(p);
        float2 f = frac(p);
        f = f * f * (3.0 - 2.0 * f);
        return lerp(lerp(ImpHash(i), ImpHash(i + float2(1, 0)), f.x),
                    lerp(ImpHash(i + float2(0, 1)), ImpHash(i + float2(1, 1)), f.x), f.y);
    }

    // The atlas texel, clipped by alpha. Deciduous trees have a second row above, the same view without leaves: as the
    // foliage thins, clumps of the first row give way to the second, and in winter only that one is left (2026-12-28;
    // leaves used to be told by their green, which olive and shaded ones don't have).
    half4 SampleTree(Varyings input)
    {
        float2 uv = float2(input.uv.x, input.uv.y / _Rows);
        half4 colour = SAMPLE_TEXTURE2D(_Atlas, sampler_Atlas, uv);
    #if defined(_NAV_DECIDUOUS)
        if (_NAV_SeasonOn > 0.5 && _Rows > 1.5)
        {
            half4 bare = SAMPLE_TEXTURE2D(_Atlas, sampler_Atlas, float2(uv.x, uv.y + 0.5));
            float amount = saturate(_NAV_FoliageAmount * 1.15 - 0.05 + (input.tree - 0.5) * 0.25);
            // None before a quarter of the leaves is gone: the near crowns look whole until then.
            amount = _NAV_FoliageAmount <= 0.02 ? -1.0 : saturate(amount / 0.75);
            float n = ImpNoise(input.uv * float2(_Frames * 14.0, 14.0) + input.tree * 17.0);
            bool wood = bare.a > _Cutoff;
            if (amount < 0.999 && n > amount)
            {
                colour = bare;
            }
            else
            {
                // Bark that shows between the leaves keeps its colour.
                half leaf = wood ? saturate(length(colour.rgb - bare.rgb) * 8.0) : 1.0;
                half3 tint = _NAV_FoliageTint.rgb;
                half luminance = dot(colour.rgb, half3(0.3, 0.59, 0.11));
                half3 turned = lerp(colour.rgb * tint, luminance * tint * 2.1, saturate(length(tint - 1.0) * 1.6));
                colour.rgb = lerp(colour.rgb, turned, leaf); // as the near crowns (TreeWind.hlsl NAVSeasonLeafColor)
            }
        }
    #endif
        clip(colour.a - _Cutoff);
        return colour;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _NAV_DECIDUOUS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half4 Frag(Varyings input) : SV_Target
            {
                half4 colour = SampleTree(input);

                // The atlas is already evenly lit; this only follows the time of day and weather.
                // Main light colour carries its intensity (above 1 by day) - capped, or noon
                // turns the far forest white.
                Light sun = GetMainLight();
                // Capped as a whole: channel by channel the warm sun turned white and the far trees blue-green (2026-12-28).
                half3 sunColour = sun.color / max(1.0, max(sun.color.r, max(sun.color.g, sun.color.b)));
                // A closed crown shows its lit side with the sun behind the viewer and its shaded one against it.
                half side = 1.0 + _SunSide * dot(input.normalWS, sun.direction);
                half3 light = SampleSH(half3(0, 1, 0)) * 0.5 + sunColour * 0.45 * side;
                colour.rgb *= min(light, 1.0) * _Brightness;
                colour.rgb = MixFog(colour.rgb, input.fogFactor);
                return half4(colour.rgb, 1);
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
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _NAV_DECIDUOUS

            half Frag(Varyings input) : SV_Target
            {
                SampleTree(input);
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
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma shader_feature_local_fragment _NAV_DECIDUOUS
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"

            half4 Frag(Varyings input) : SV_Target
            {
                SampleTree(input);
                float3 normal = normalize(input.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 octNormalWS = PackNormalOctQuadEncode(normal);
                float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                return half4(PackFloat2To888(remappedOctNormalWS), 0.0);
            #else
                return half4(normal, 0.0);
            #endif
            }
            ENDHLSL
        }
    }
}
