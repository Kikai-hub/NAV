// NAV/SoftMist (2026-11-18): the morning ground-mist puffs (WindEffects). URP's particle shaders blend
// premultiplied and add the scene fog to the colour of every texel - in the clear corners of a sprite
// too - so each big puff showed as a pale square in the haze. Here the fog is mixed into the colour
// and the result is blended by the texture's own alpha (SrcAlpha / OneMinusSrcAlpha), so a clear texel
// stays clear. Lit simply: the main light (sun/moon) and the ambient (SH), so the mist is golden at
// sunrise and grey in the shade. Soft against the ground (depth) and faded near the camera.
Shader "NAV/SoftMist"
{
    Properties
    {
        _BaseMap("Puff Texture", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _LightAmount("Sun/Moon Light", Range(0, 2)) = 0.7
        _SoftFade("Soft Fade at the Ground (m)", Float) = 3
        _CameraFadeNear("Camera Fade Start (m)", Float) = 4
        _CameraFadeFar("Camera Fade End (m)", Float) = 14
        _SunTrace("Own Lit Colour vs Haze Colour", Range(0, 1)) = 0.3
        _DistanceFade("Distance Fade (x start, y end, m)", Vector) = (40, 70, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardUnlitMist"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _LightAmount;
                float _SoftFade;
                float _CameraFadeNear;
                float _CameraFadeFar;
                half _SunTrace;
                float4 _DistanceFade;
            CBUFFER_END

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.screenPos = ComputeScreenPos(position.positionCS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half4 color = tex * _BaseColor * input.color;

                Light mainLight = GetMainLight();
                half3 light = SampleSH(half3(0, 1, 0)) + mainLight.color * _LightAmount;
                color.rgb *= light;
                // NAV 2026-12-15 (the developer's "засветы на горизонте в тумане"): each puff lit by the low
                // morning sun came out a warm golden-brown, brighter than the haze around it, and the 10-18 m
                // sprites read as separate stains far off and from above. Now the mist takes most of its colour
                // from the scene haze (unity_FogColor) - a trace of the sun stays - and fades out with distance
                // (the far haze is ValleyMist's job) and when looked at from above.
                color.rgb = lerp(unity_FogColor.rgb, color.rgb, _SunTrace);
                color.rgb = MixFog(color.rgb, input.fogFactor);

                // Soft where the puff meets the ground; gone right in front of the camera.
                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float puffDepth = input.screenPos.w;
                float soft = saturate((sceneDepth - puffDepth) / max(_SoftFade, 0.01));
                float near = saturate((puffDepth - _CameraFadeNear) / max(_CameraFadeFar - _CameraFadeNear, 0.01));
                float far = 1.0 - smoothstep(_DistanceFade.x, _DistanceFade.y, puffDepth);
                float3 view = normalize(input.positionWS - GetCameraPositionWS());
                float side = 1.0 - smoothstep(0.25, 0.6, -view.y); // looking down onto the puff
                color.a *= soft * near * far * side;
                return color;
            }
            ENDHLSL
        }
    }
}
