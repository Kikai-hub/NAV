// Surface detail of the lying snow (NAV, 2026-12-15, developer: give the snow the texture of the scans): two
// Megascans snows - fresh (A) and wind-swept (B) - mixed in soft patches by world noise, projected from above
// (snow lies on the faces that look at the sky). Used by NAV/SnowVolume (the walkable snow round the player)
// and Hidden/NAV/SnowCover (the screen-space snow further out), so both look the same where they meet.
// Globals set by SnowCover (World/Weather/SnowCover.cs); with _NAV_SnowDetail.w = 0 nothing changes.
#ifndef NAV_SNOW_DETAIL_INCLUDED
#define NAV_SNOW_DETAIL_INCLUDED

TEXTURE2D(_NAV_SnowAlbedoA); TEXTURE2D(_NAV_SnowNormalA); TEXTURE2D(_NAV_SnowMaskA);
TEXTURE2D(_NAV_SnowAlbedoB); TEXTURE2D(_NAV_SnowNormalB); TEXTURE2D(_NAV_SnowMaskB);
SAMPLER(sampler_NAV_SnowAlbedoA); // trilinear + repeat, aniso from the importer
float4 _NAV_SnowDetail;        // x = 1 / tile size (m), y = normal strength, z = albedo strength, w = 1 when on
float4 _NAV_SnowDetailMean;    // rgb = the two albedos' mean (linear) - the detail only varies around it
float4 _NAV_SnowDetailFade;    // x..y = distance (m) over which the detail fades out (no shimmer far off)

float NavSnowPatch(float2 xz)
{
    // Value noise, ~25 m blobs: which snow lies where.
    float2 p = xz * 0.04;
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = frac(sin(dot(i, float2(127.1, 311.7))) * 43758.5453);
    float b = frac(sin(dot(i + float2(1, 0), float2(127.1, 311.7))) * 43758.5453);
    float c = frac(sin(dot(i + float2(0, 1), float2(127.1, 311.7))) * 43758.5453);
    float d = frac(sin(dot(i + float2(1, 1), float2(127.1, 311.7))) * 43758.5453);
    return smoothstep(0.35, 0.65, lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y));
}

// Changes albedo (multiplies in the scan's variation and crevice shade) and normal (tilts it by the scan's
// relief) at a world position seen from the given distance. normal = the smooth snow surface's normal.
void NavSnowDetail(float3 positionWS, float distance, inout half3 albedo, inout float3 normal)
{
    if (_NAV_SnowDetail.w < 0.5)
    {
        return;
    }

    float fade = 1.0 - smoothstep(_NAV_SnowDetailFade.x, _NAV_SnowDetailFade.y, distance);
    if (fade <= 0.001)
    {
        return;
    }

    float2 uv = positionWS.xz * _NAV_SnowDetail.x;
    float mixB = NavSnowPatch(positionWS.xz);
    half3 colour = lerp(SAMPLE_TEXTURE2D(_NAV_SnowAlbedoA, sampler_NAV_SnowAlbedoA, uv).rgb,
                        SAMPLE_TEXTURE2D(_NAV_SnowAlbedoB, sampler_NAV_SnowAlbedoA, uv).rgb, mixB);
    half ao = lerp(SAMPLE_TEXTURE2D(_NAV_SnowMaskA, sampler_NAV_SnowAlbedoA, uv).g,
                   SAMPLE_TEXTURE2D(_NAV_SnowMaskB, sampler_NAV_SnowAlbedoA, uv).g, mixB);
    half3 variation = colour / max(_NAV_SnowDetailMean.rgb, 0.05) * lerp(1.0, ao, 0.6);
    albedo *= lerp(1.0, variation, _NAV_SnowDetail.z * fade);

    half3 tangent = lerp(UnpackNormal(SAMPLE_TEXTURE2D(_NAV_SnowNormalA, sampler_NAV_SnowAlbedoA, uv)),
                         UnpackNormal(SAMPLE_TEXTURE2D(_NAV_SnowNormalB, sampler_NAV_SnowAlbedoA, uv)), mixB);
    // Projected from above: texture x -> world x, texture y -> world z (whiteout blend on the smooth normal).
    float strength = _NAV_SnowDetail.y * fade;
    normal = normalize(float3(normal.x + tangent.x * strength, normal.y, normal.z + tangent.y * strength));
}

#endif
