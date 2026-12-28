// NAV tree wind (2026-11-30, developer: "trees stand like posts - make them sway, leaves writhe in the wind").
// Included by NAV/TreeWind (a copy of URP Lit) after each pass's own include: every pass moves the vertex
// the same way first, so lit colour, shadows and depth stay together.
//
// Wind comes from NAV.Core.WorldWind (Shader global _NAV_Wind: xy = direction it blows towards, z = strength
// 0..1.5, w = 1 once set). Displacement is in world space, from the renderer's origin (all NAV tree prefabs
// have their pivot at the foot of the trunk, every LOD at the same origin):
//   - sway: the whole tree leans with the wind and rocks back, more the higher the vertex (h^2), with slow
//     gusts and a little side-to-side; the phase comes from the tree's position, so neighbours differ;
//   - leaves (_NAV_LEAVES, the crown/needle materials only): quick flutter per vertex and branches that bob
//     up and down further from the trunk - the "writhing" of the crown.
// The wood material gets only the sway, which equals the crown's at every point, so they never split apart.
#ifndef NAV_TREE_WIND_INCLUDED
#define NAV_TREE_WIND_INCLUDED

float4 _NAV_Wind;

// The height (m) at which a tree sways by the full amplitude; taller trees sway a bit more above it.
#if defined(NAV_PLANT)
// NAV/Undergrowth: a plant about a metre tall, moving by centimetres.
#define NAV_TREE_WIND_HEIGHT 1.2
#define NAV_TREE_WIND_SCALE 0.22
#else
#define NAV_TREE_WIND_HEIGHT 18.0
#define NAV_TREE_WIND_SCALE 1.0
#endif

float3 NAVTreeWindWS(float3 positionWS)
{
    float3 originWS = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    bool hasWind = _NAV_Wind.w > 0.5;
    float strength = hasWind ? _NAV_Wind.z : 0.35;
    float2 dir = hasWind ? _NAV_Wind.xy : float2(1.0, 0.0);
    float2 side = float2(-dir.y, dir.x);

    float height = max(0.0, positionWS.y - originWS.y);
    float h = height / NAV_TREE_WIND_HEIGHT;
    float bend = h * h;
    float t = _Time.y;
    float phase = frac(dot(originWS.xz, float2(0.0731, 0.0517))) * 6.2831853;

    // Lean + rocking: a calm day still breathes a little; gusts every ~10-20 s.
    float amplitude = 0.08 + strength * 0.7;
    float gust = 0.55 + 0.45 * sin(t * 0.41 + phase * 0.37) * sin(t * 0.173 + phase);
    float rock = sin(t * (1.1 + strength * 0.5) + phase) * 0.4;
    float3 offset = 0.0;
    offset.xz = dir * ((gust + rock) * amplitude * bend)
              + side * (sin(t * 0.83 + phase * 1.7) * amplitude * 0.25 * bend);
    // Keep the trunk's length roughly: what moves sideways comes down a little.
    offset.y = -dot(offset.xz, offset.xz) / max(2.0 * height, 1.0);

#if defined(_NAV_LEAVES)
    float crown = saturate(h * 2.5);
    float2 radial = positionWS.xz - originWS.xz;
    float reach = length(radial);
    float speed = 2.2 + strength * 3.5;
    float3 p = positionWS * 1.37;
    // Flutter: every leaf cluster on its own.
    float3 flutter = float3(sin(t * speed + p.x * 1.7 + p.y * 0.9),
                            sin(t * speed * 1.31 + p.z * 1.9 + p.y * 1.1),
                            sin(t * speed * 0.87 + p.z * 1.3 + p.x * 1.4));
    offset += flutter * ((0.02 + strength * 0.06) * crown);
    // Branches bob up and down, a wave running out along them.
    float bob = sin(t * (1.4 + strength) + phase + reach * 0.9 + height * 0.25);
    offset.y += bob * (0.03 + strength * 0.12) * saturate(reach / 3.0) * crown;
    offset.xz += dir * (max(0.0, bob) * strength * 0.08 * saturate(reach / 3.0) * crown);
#endif

    return positionWS + offset * NAV_TREE_WIND_SCALE;
}

float3 NAVTreeWindOS(float3 positionOS)
{
    return TransformWorldToObject(NAVTreeWindWS(TransformObjectToWorld(positionOS)));
}

// Vertex entry points: the pass's own function on a wind-moved vertex.
#if defined(UNIVERSAL_FORWARD_LIT_PASS_INCLUDED) && !defined(NAV_WIND_FORWARD)
#define NAV_WIND_FORWARD
Varyings NAVWindLitPassVertex(Attributes input)
{
    input.positionOS.xyz = NAVTreeWindOS(input.positionOS.xyz);
    return LitPassVertex(input);
}
#endif

#if defined(UNIVERSAL_SHADOW_CASTER_PASS_INCLUDED) && !defined(NAV_WIND_SHADOW)
#define NAV_WIND_SHADOW
Varyings NAVWindShadowPassVertex(Attributes input)
{
    input.positionOS.xyz = NAVTreeWindOS(input.positionOS.xyz);
    return ShadowPassVertex(input);
}
#endif

#if defined(UNIVERSAL_DEPTH_ONLY_PASS_INCLUDED) && !defined(NAV_WIND_DEPTH)
#define NAV_WIND_DEPTH
Varyings NAVWindDepthOnlyVertex(Attributes input)
{
    input.position.xyz = NAVTreeWindOS(input.position.xyz);
    return DepthOnlyVertex(input);
}
#endif

#if defined(UNIVERSAL_FORWARD_LIT_DEPTH_NORMALS_PASS_INCLUDED) && !defined(NAV_WIND_DEPTH_NORMALS)
#define NAV_WIND_DEPTH_NORMALS
Varyings NAVWindDepthNormalsVertex(Attributes input)
{
    input.positionOS.xyz = NAVTreeWindOS(input.positionOS.xyz);
    return DepthNormalsVertex(input);
}
#endif

#if defined(UNIVERSAL_LIT_GBUFFER_PASS_INCLUDED) && !defined(NAV_WIND_GBUFFER)
#define NAV_WIND_GBUFFER
Varyings NAVWindLitGBufferPassVertex(Attributes input)
{
    input.positionOS.xyz = NAVTreeWindOS(input.positionOS.xyz);
    return LitGBufferPassVertex(input);
}
#endif

// ---- Seasons (2026-12-04, stage 1b N5): deciduous crowns (_NAV_DECIDUOUS - birch, oak, the NSK trees and
// bushes; spruce, cedar and larch keep their needles) thin out from autumn, stand bare in winter and leaf
// again in spring (SeasonSystem's _NAV_FoliageAmount), turning by _NAV_FoliageTint. Clumps of leaves go,
// not single pixels (noise over the leaf texture), each tree a little earlier or later than its neighbours.
// The same clip runs in every pass, so fallen leaves cast no shadow and write no depth. Without a season
// system (the menu, the editor) _NAV_SeasonOn is 0 and the crowns stay full.
float _NAV_SeasonOn;
float _NAV_FoliageAmount;
float4 _NAV_FoliageTint;

float NAVLeafHash(float2 p)
{
    p = frac(p * float2(233.34, 851.73));
    p += dot(p, p + 23.45);
    return frac(p.x * p.y);
}

float NAVLeafNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(NAVLeafHash(i), NAVLeafHash(i + float2(1, 0)), f.x),
                lerp(NAVLeafHash(i + float2(0, 1)), NAVLeafHash(i + float2(1, 1)), f.x), f.y);
}

// > 0 keeps the leaf texel, < 0 drops it.
float NAVSeasonLeafKeep(float2 uv)
{
#if defined(_NAV_DECIDUOUS)
    if (_NAV_SeasonOn < 0.5)
    {
        return 1.0;
    }

    // Winter: no leaves at all (2026-12-06: the birch's crown blobs carry one UV each, so the noise below is one value
    // per tree and some trees kept whole brown crowns all winter).
    if (_NAV_FoliageAmount <= 0.02)
    {
        return -1.0;
    }

    float3 origin = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    float tree = frac(dot(origin.xz, float2(0.0137, 0.0291)));
    float amount = saturate(_NAV_FoliageAmount * 1.15 - 0.05 + (tree - 0.5) * 0.25);
    float n = NAVLeafNoise(uv * 9.0 + tree * 17.0) * 0.8 + NAVLeafHash(floor(uv * 64.0)) * 0.2;
    return amount >= 0.999 ? 1.0 : amount - n;
#else
    return 1.0;
#endif
}

// Recolours a leaf by the season: towards its own brightness x the tint, as far as the tint is from white -
// green turns gold and rust in autumn rather than muddy (a plain multiply would).
half3 NAVSeasonLeafColor(half3 colour)
{
#if defined(_NAV_DECIDUOUS)
    if (_NAV_SeasonOn < 0.5)
    {
        return colour;
    }

    half3 tint = _NAV_FoliageTint.rgb;
    half luminance = dot(colour, half3(0.3, 0.59, 0.11));
    half turn = saturate(length(tint - 1.0) * 1.6);
    return lerp(colour * tint, luminance * tint * 2.1, turn);
#else
    return colour;
#endif
}

// Needles and leaves between the camera and the player dissolve (2026-12-27, developer: "some trees vanish when
// you come up to them" - the whole tree used to be hidden once the camera was in its crown). x..y = distance (m)
// from the camera over which they come back, w = 1 when on; set by CanopyCameraFade. Shadows are not touched.
float4 _NAV_CameraClear;

void NAVCameraClear(float4 positionCS)
{
#if defined(_NAV_LEAVES) && !defined(NAV_PLANT)
    if (_NAV_CameraClear.w > 0.5)
    {
        // SV_Position.w is the distance along the view.
        float keep = saturate((positionCS.w - _NAV_CameraClear.x) / max(_NAV_CameraClear.y - _NAV_CameraClear.x, 0.01));
        float noise = frac(52.9829189 * frac(dot(floor(positionCS.xy), float2(0.06711056, 0.00583715))));
        // Whole needles (keep = 1) are never cut: noise above 0.999 used to punch single-pixel holes through every layer of
        // the crown, bright dots with the sky behind them (2026-12-28).
        clip(keep >= 1.0 ? 1.0 : keep - noise - 0.001);
    }
#endif
}

#if defined(UNIVERSAL_FORWARD_LIT_PASS_INCLUDED) && !defined(NAV_SEASON_FORWARD)
#define NAV_SEASON_FORWARD
void NAVLitPassFragment(
    Varyings input
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    NAVCameraClear(input.positionCS);
    clip(NAVSeasonLeafKeep(input.uv));
    LitPassFragment(input, outColor
#ifdef _WRITE_RENDERING_LAYERS
        , outRenderingLayers
#endif
    );
    outColor.rgb = NAVSeasonLeafColor(outColor.rgb);
#if defined(_NAV_DECIDUOUS)
    // 2026-12-15 (developer: far small-tree crowns "glow" pale green in the haze and stop when you walk up):
    // past the shadow distance (90 m) a crown loses its own shadows and is lit through and through, so it
    // shone against the near, self-shadowed crowns. Out there it's darkened by about what its shadows take
    // in the sun, fading in with URP's shadow fade; scaled by the sun's strength (night, overcast: ~none).
    // Applied under the fog already mixed in: fogged * k + (1 - k) * (1 - fog) * fogColour.
    float3 positionWS = input.positionWS;
    half fade = GetMainLightShadowFade(positionWS);
    half sun = saturate(dot(_MainLightColor.rgb, half3(0.3, 0.59, 0.11)) / 1.5);
    half k = 1.0 - 0.4 * fade * sun;
    half fogKeep = ComputeFogIntensity(ComputeFogFactor(TransformWorldToHClip(positionWS).z));
    outColor.rgb = outColor.rgb * k + (1.0 - k) * (1.0 - fogKeep) * unity_FogColor.rgb;
#endif
}
#endif

#if defined(UNIVERSAL_SHADOW_CASTER_PASS_INCLUDED) && !defined(NAV_SEASON_SHADOW)
#define NAV_SEASON_SHADOW
half4 NAVShadowPassFragment(Varyings input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
#if defined(_ALPHATEST_ON)
    clip(NAVSeasonLeafKeep(input.uv));
#endif
    return ShadowPassFragment(input);
}
#endif

#if defined(UNIVERSAL_DEPTH_ONLY_PASS_INCLUDED) && !defined(NAV_SEASON_DEPTH)
#define NAV_SEASON_DEPTH
half NAVDepthOnlyFragment(Varyings input) : SV_TARGET
{
    UNITY_SETUP_INSTANCE_ID(input);
    NAVCameraClear(input.positionCS);
#if defined(_ALPHATEST_ON)
    clip(NAVSeasonLeafKeep(input.uv));
#endif
    return DepthOnlyFragment(input);
}
#endif

#if defined(UNIVERSAL_FORWARD_LIT_DEPTH_NORMALS_PASS_INCLUDED) && !defined(NAV_SEASON_DEPTH_NORMALS)
#define NAV_SEASON_DEPTH_NORMALS
void NAVDepthNormalsFragment(
    Varyings input
    , out half4 outNormalWS : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(input);
    NAVCameraClear(input.positionCS);
#if defined(REQUIRES_UV_INTERPOLATOR)
    clip(NAVSeasonLeafKeep(input.uv));
#endif
    DepthNormalsFragment(input, outNormalWS
#ifdef _WRITE_RENDERING_LAYERS
        , outRenderingLayers
#endif
    );
}
#endif

#if defined(UNIVERSAL_LIT_GBUFFER_PASS_INCLUDED) && !defined(NAV_SEASON_GBUFFER)
#define NAV_SEASON_GBUFFER
GBufferFragOutput NAVLitGBufferPassFragment(Varyings input)
{
    UNITY_SETUP_INSTANCE_ID(input);
    clip(NAVSeasonLeafKeep(input.uv));
    return LitGBufferPassFragment(input);
}
#endif

#endif // NAV_TREE_WIND_INCLUDED
