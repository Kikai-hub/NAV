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
#define NAV_TREE_WIND_HEIGHT 18.0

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

    return positionWS + offset;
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

#endif // NAV_TREE_WIND_INCLUDED
