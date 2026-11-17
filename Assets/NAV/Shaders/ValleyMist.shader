// Valley mist for ValleyMistFeature (NAV, 2026-11-16): exponential height fog in screen space.
// The pixel's world position comes from the depth; the mist along the camera->pixel ray is integrated
// analytically for a density d0 * exp(-(y - base) / falloff), skipping the first Start Distance metres.
// Alpha-blended over the frame, so the scene colour is never read.
Shader "Hidden/NAV/ValleyMist"
{
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

    float4x4 _ValleyMistInvViewProj;
    float4 _ValleyMistCamera;  // xyz = camera position, w = far plane
    float4 _ValleyMistParams;  // x = density, y = base height (world), z = falloff (m), w = start distance (m)
    float4 _ValleyMistColor;   // rgb = colour, a = max opacity
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        Pass
        {
            Name "ValleyMist"
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float depth = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    bool sky = depth <= 0.000001;
                #else
                    bool sky = depth >= 0.999999;
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif

                float4 clip = float4(uv * 2.0 - 1.0, depth, 1.0);
                #if UNITY_UV_STARTS_AT_TOP
                    clip.y = -clip.y;
                #endif
                float4 world = mul(_ValleyMistInvViewProj, clip);
                float3 position = world.xyz / world.w;

                float3 camera = _ValleyMistCamera.xyz;
                float3 ray = position - camera;
                float length0 = length(ray);
                float3 dir = ray / max(length0, 0.0001);
                // The sky: a ray as long as the far plane (softens the horizon a little).
                float distance = sky ? _ValleyMistCamera.w : length0;

                float start = _ValleyMistParams.w;
                float travelled = max(0.0, distance - start);
                if (travelled <= 0.0)
                {
                    return 0;
                }

                // Integral of d0 * exp(-(y - base) / h) along the ray from the start distance on.
                float h = _ValleyMistParams.z;
                // Clamped: a camera far below the base (a beach, underwater) would blow the exponent up.
                float y0 = max(camera.y + dir.y * start - _ValleyMistParams.y, -2.0 * h);
                float k = dir.y * travelled / h;
                float along = abs(k) > 0.0001 ? (1.0 - exp(-k)) / k : 1.0;
                float optical = _ValleyMistParams.x * exp(-y0 / h) * travelled * along;
                float amount = (1.0 - exp(-max(optical, 0.0))) * _ValleyMistColor.a;
                return half4(_ValleyMistColor.rgb, saturate(amount));
            }
            ENDHLSL
        }
    }
}
