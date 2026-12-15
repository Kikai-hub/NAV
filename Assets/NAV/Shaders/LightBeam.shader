// "Enlightenment" light from the sky (NAV, 2026-12-15): the skill level-up effect (SkillLevelUpGlow). Additive, no
// textures. _Mode 0 = the beam (a tapered open cylinder, uv.y 0 at the ground .. 1 at the top: soft at its rim seen
// from any side, fading out up high and into the ground, slow streaks running down); 1 = the glow on the ground (a
// disc, uv 0..1, a soft ring); 2 = the motes (particles: a soft dot, the particle's vertex colour). Fogged to black,
// so it melts into haze like additive light should.
Shader "NAV/LightBeam"
{
    Properties
    {
        [HDR] _Color("Colour", Color) = (3, 2.4, 1.4, 1)
        _Intensity("Intensity", Range(0, 2)) = 1
        [Enum(Beam,0,Ground,1,Mote,2)] _Mode("Mode", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "LightBeam"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                half _Mode;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half4 color : COLOR;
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
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half alpha;
                if (_Mode < 0.5)
                {
                    // Seen through its middle, faint at its rim - a volume of light, not a tube.
                    float3 view = normalize(GetCameraPositionWS() - input.positionWS);
                    float facing = abs(dot(normalize(input.normalWS), view));
                    float body = pow(facing, 1.6);
                    float height = input.uv.y;
                    float vertical = smoothstep(0.0, 0.06, height) * (1.0 - smoothstep(0.35, 1.0, height));
                    // Slow streaks running down the light.
                    float t = _Time.y;
                    float streaks = 0.7 + 0.3 * sin(input.uv.x * 6.2831 * 7.0 + height * 9.0 + t * 2.3)
                                        * sin(input.uv.x * 6.2831 * 3.0 - t * 1.1);
                    alpha = body * vertical * streaks;
                }
                else if (_Mode < 1.5)
                {
                    float r = length(input.uv - 0.5) * 2.0;
                    float disc = 1.0 - smoothstep(0.0, 1.0, r);
                    float ring = exp(-pow((r - 0.62) / 0.12, 2.0));
                    alpha = disc * 0.45 + ring * 0.8;
                }
                else
                {
                    float r = length(input.uv - 0.5) * 2.0;
                    alpha = pow(saturate(1.0 - r), 2.0) * input.color.a;
                }

                half3 colour = _Color.rgb * alpha * _Intensity * (_Mode > 1.5 ? input.color.rgb : 1.0);
                colour = MixFogColor(colour, half3(0, 0, 0), input.fogFactor);
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
