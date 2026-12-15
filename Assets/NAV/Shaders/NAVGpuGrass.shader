// NAV copy of the Procedural Grass pack's "ProceduralGrass/Grass" (Aletuno), 2026-11-18. Changes, all
// marked "NAV:": the scene fog (AtmosphereFog's RenderSettings fog - far grass faded into the haze, the
// pack's shader had none), specular highlights fading out with distance (far blades take the ground's
// normal and were glaring in the sun), and blades sinking into the ground towards the draw distance
// (no visible line where the grass ends). GpuGrassRenderer sets _FadeStart/_FadeEnd from the profile.
// 2026-12-04 (seasons): blades sink under the lying snow (_NAV_SnowCover) and their tips dry to straw.
Shader "NAV/GpuGrass"
{
       Properties
    {
        [Header(NAV Distance)]
        _FadeStart("Height Fade Start (m)", Float) = 55
        _FadeEnd("Height Fade End (m)", Float) = 75
        _SpecFadeStart("Specular Fade Start (m)", Float) = 12
        _SpecFadeEnd("Specular Fade End (m)", Float) = 35

        [Header(NAV Ground Colour and Light)]
        _NAV_GroundTintAmount("Ground Colour Amount", Range(0, 1)) = 0.85
        _NAV_GroundMip("Ground Texture Mip (detail of the colour under a blade)", Range(0, 10)) = 4
        _NAV_GroundRootShade("Root Shade", Range(0, 1.5)) = 0.7
        _NAV_GroundTipShade("Tip Shade", Range(0, 2)) = 1.3
        _NAV_GroundNormal("Light Normal To Ground", Range(0, 1)) = 0.7
        _NAV_Translucency("Back Light Translucency", Range(0, 1)) = 0.35

        [Header(Grass Properties)]
        _BaseMap("Albedo Texture", 2D) = "white" {}
        _TaperAmount("Taper Tip Amount", Range(0.0, 1.0)) = 0
        _TaperInverseAmount("Taper Base Amount", Range(0.0, 1.0)) = 0
        _BlendSurfaceNormalDistLower("Normal Blending Distance Min", Float) = 10
        _BlendSurfaceNormalDistUpper("Normal Blending Distance Max", Float) = 20

        [Header(Wind)]
        [Toggle(_StaticWind)] _StaticWind("Static Wind", Float) = 0
        _WindAmplitude("Wind Amplitude", Float) = 2
        _WindSpeed("Wind Speed", Float) = 100
        _WindPower("Wind Power", Range(0.0, 1.0)) = 1
        _SinOffset("Wind Sin Offset", Range(0.0, 3.0)) = 1
        _PushTipOscillationForward("Tip Forward", Float) = 1

        [Header(Illumination)]
        [Toggle(_Unlit)] _Unlit("_Unlit", Float) = 0
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.5
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _CurvedNormalDegrees("Grass Normal Curving Degrees", Float) = 0
        _AmbientStrength("Ambient Strength", Float) = 1
        _ColorAlbedoStrength("Color Albedo Strength", Range(0.0, 1.0)) = 0.9
        [ToggleOff] _SpecularHighlights("Regular Specular Highlights", Float) = 0.0
        [Toggle(_WhiteAmbient)] _WhiteAmbient("White Ambient", Float) = 1
        [Toggle(_ExtraSpecular)] _ExtraSpecular("Extra Specular", Float) = 1
        [Toggle(_ExtraSpecularMonoColor)] _ExtraSpecularMonoColor("Extra Specular Single Color", Float) = 0
        _ExtraSpecStrength("Extra Specular Strength", Float) = 3
        _ExtraSpecColor("Extra Specular Color", Color) = (1, 1, 1)
        _ExtraSpecMap("Extra Specular Texture", 2D) = "white" {}

        _RenderFaces("Face Rendering", Float) = 0.0 // TODO UI

        [Toggle] _ReceiveShadows("Receive Shadows", Float) = 1.0 // TODO

        [HideInInspector] _GrassBladesPerPoint ("Grass Blades Per Point", Int) = 1
        [HideInInspector] _VerticesPerBlade ("Vertices Per Blade", Int) = 0
        [HideInInspector] _Exponent ("Vertices Per Blade", Int) = 0.6
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "UniversalMaterialType" = "Lit"
            "IgnoreProjector" = "True"
        }
        // NAV 2026-12-06: the blade geometry is shared by the colour and the depth passes (the developer saw the grass
        // turn "ghostly" looking along the ground: without depth passes it was missing from the depth texture, so the
        // screen-space haze, fog, snow and SSAO treated it as the far background behind it).
        HLSLINCLUDE
            #define UNITY_INDIRECT_DRAW_ARGS IndirectDrawIndexedArgs
            #include "UnityIndirect.cginc"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 normal : TEXCOORD3;
                float3 worldPos : TEXCOORD4;
                float fogCoord : TEXCOORD5; // NAV
            };

            struct GrassBlade {
                float3 position;
                float height;
                float width;
                float rotationAngle;
                float rotationAngleCurrent;
                float hash;
                float tilt;
                float bend;
                float windStrength;
                float3 surfaceNorm;
                float clumpBaseToSecondaryRatio;
            };
            struct GrassInteractorPoint {
                float3 position; 
                float radius;
                float force;
            };
            StructuredBuffer<GrassBlade> _GrassBlades;
            StructuredBuffer<GrassInteractorPoint> _GrassInteractorPoints;
            StructuredBuffer<float4> _DefaultColors;
            StructuredBuffer<float4> _SecondaryColors;
            uint _GrassBladesPerPoint;
            uint _VerticesPerBlade;
            uint _GrassSegments;

            float _WindAmplitude;
            float _WindSpeed;
            float _WindPower;
            float _SinOffset;
            float _PushTipOscillationForward;
            float _TaperAmount;
            float _TaperInverseAmount;
            float _BlendSurfaceNormalDistUpper;
            float _BlendSurfaceNormalDistLower;
            float4 _ExtraSpecColor;
            float _Metallic;
            float _Smoothness;
            float _AmbientStrength;
            float _ExtraSpecStrength;
            float _CurvedNormalDegrees;
            float _Exponent;
            float _FadeStart;      // NAV
            float _FadeEnd;        // NAV
            float _SpecFadeStart;  // NAV
            float _SpecFadeEnd;    // NAV
            float _NAV_SnowCover;  // NAV 2026-12-04: snow lying (SnowCover) - blades sink under it
            float _NAV_SeasonOn;   // NAV 2026-12-04: 1 while a SeasonSystem runs
            float4 _NAV_GrassTint; // NAV 2026-12-04: the season's grass colour (SeasonSystem)
            StructuredBuffer<float4> _NAV_GrassBlockers; // NAV 2026-12-06: building pieces (min, max) - no grass inside
            int _NAV_GrassBlockerCount;
            float _ColorAlbedoStrength;
            float _MaxInteractors;
            // NAV 2026-12-15: colour of the ground texture under the blades (GpuGrassRenderer, per
            // patch: xy = texture origin in world xz, z = 1 / its world size), lighting closer to the ground's.
            TEXTURE2D(_NAV_GroundColor);
            SAMPLER(sampler_NAV_GroundColor);
            float4 _NAV_GroundRect;
            // NAV 2026-12-15: the ground textures themselves under each blade (GpuGrassRenderer.BuildLayerWeights):
            // the patch's 4 main terrain layers, their weights on the same 1 m grid as _NAV_GroundColor, their
            // tiling (1 / tile size) from the terrain tile's corner, their tint (diffuse remap max).
            TEXTURE2D(_NAV_LayerWeights);
            TEXTURE2D(_NAV_Layer0);
            TEXTURE2D(_NAV_Layer1);
            TEXTURE2D(_NAV_Layer2);
            TEXTURE2D(_NAV_Layer3);
            SAMPLER(sampler_linear_repeat);
            float4 _NAV_LayerTint0;
            float4 _NAV_LayerTint1;
            float4 _NAV_LayerTint2;
            float4 _NAV_LayerTint3;
            float4 _NAV_LayerScale;
            float4 _NAV_TerrainOrigin;
            float _NAV_LayerCount;
            float _NAV_GroundMip;
            float4 _NAV_Widen; // x..y = distance range over which blades widen to z (thinned points)
            float _NAV_GroundTintAmount;
            float _NAV_GroundRootShade;
            float _NAV_GroundTipShade;
            float _NAV_GroundNormal;
            float _NAV_Translucency;

            float3 _WSpaceCameraPos;
            sampler2D _BaseMap;
            sampler2D _ExtraSpecMap;

            float3x3 AngleAxis3x3(float angle, float3 axis) //Returns a Rotation matrix of a angle in a axis.
	        {
		        float c, s;
		        sincos(angle, s, c);

		        float t = 1 - c;
		        float x = axis.x;
		        float y = axis.y;
		        float z = axis.z;

		        return float3x3(
			        t * x * x + c, t * x * y - s * z, t * x * z + s * y,
			        t * x * y + s * z, t * y * y + c, t * y * z - s * x,
			        t * x * z - s * y, t * y * z + s * x, t * z * z + c
			        );
	        }

            float3 cubicBezier(float3 p0, float3 p1, float3 p2, float3 p3, float t ){ // Returns the position of a point of a bezier curve t (0-1 of the curve) of 4 points.
                float3 a = lerp(p0, p1, t);
                float3 b = lerp(p2, p3, t);
                float3 c = lerp(p1, p2, t);
                float3 d = lerp(a, c, t);
                float3 e = lerp(c, b, t);
                return lerp(d,e,t); 
            }
            float3 bezierTangent(float3 p0, float3 p1, float3 p2, float3 p3, float t ){
            
                float omt = 1-t;
                float omt2 = omt*omt;
                float t2= t*t;

                float3 tangent = 
                    p0* (-omt2) +
                    p1 * (3 * omt2 - 2 *omt) +
                    p2 * (-3 * t2 + 2 * t) +
                    p3 * (t2);
                     
                return normalize(tangent);
            }
            v2f vert(uint svVertexID: SV_VertexID, uint svInstanceID : SV_InstanceID) // asumes only one command. error otherwise.
            {
                // Init Blade
                InitIndirectDrawArgs(0); //this might be useless, was in documentation
                v2f o;
                float3 pos;
                uint bladeIndex = svInstanceID * _GrassBladesPerPoint + (svVertexID/_VerticesPerBlade);
                uint vertexBladeIndex = svVertexID % _VerticesPerBlade;
                GrassBlade blade = _GrassBlades[bladeIndex];

                // Calculate Exponential vertex height
                float linearValue = (vertexBladeIndex/2)/(float)(_GrassSegments);
                float exponentialValue = pow(linearValue, _Exponent);
                float vertexHeight0_1 = exponentialValue;
                


                //Calculate Bezier Points
                float tilt = blade.tilt;
                bool continueProcessing = true;

                // Tilt depending on interactors            
                for (int i = 0; i < _MaxInteractors && continueProcessing; ++i) {
                    GrassInteractorPoint interactor = _GrassInteractorPoints[i];

                    // Check if the interactor has a non-zero radius
                    if (interactor.radius > 0.0) {
                        float distance = length(blade.position - interactor.position);

                        if (distance <= interactor.radius) {
                            // Calculate a linear falloff factor based on distance
                            float falloffFactor = 1.0 - (distance / interactor.radius);

                            // Apply the adjusted force based on falloff
                            tilt += interactor.force * falloffFactor;
                        }
                    } else {
                        // If radius is 0, set continueProcessing to false to break out of the loop
                        continueProcessing = false;
                    }
                }
                if (tilt >= 1) tilt = 1;
                // NAV: blades sink into the ground towards the draw distance - no line where the grass ends.
                float bladeCamDist = distance(blade.position, _WSpaceCameraPos);
                float height = blade.height * (1 - smoothstep(_FadeStart, _FadeEnd, bladeCamDist));
                // NAV: under the snow - gone completely once ~70 % lies (2026-12-15: the 8 % left before poked out of
                // the snow as grey speckle in 32 m squares).
                height *= saturate(1 - saturate(_NAV_SnowCover) * 1.4);
                for (int bi = 0; bi < _NAV_GrassBlockerCount; bi++) // NAV: not through floors, walls, stations
                {
                    float3 bmin = _NAV_GrassBlockers[bi * 2].xyz;
                    float3 bmax = _NAV_GrassBlockers[bi * 2 + 1].xyz;
                    if (all(blade.position.xz > bmin.xz - 0.05) && all(blade.position.xz < bmax.xz + 0.05)
                        && blade.position.y > bmin.y - 1.0 && blade.position.y < bmax.y)
                    {
                        height = 0;
                    }
                }
                float bend = blade.bend;
                float p3x = tilt * height;
                float p3y = height - tilt * height;
                float3 p3 =  float3(p3x, p3y, 0);



                float2 bladeDir = normalize(p3);
                float3 bezCtrlOffsetDir = normalize(float3(-bladeDir.y, bladeDir.x,0)); // Direction of bend, based on tilt.

                float3 p0 = float3(0,0,0); // blade origin
                float3 p1 = 0.33 * p3; // same direction as p3, smaller values
                float3 p2 = 0.66 * p3; // same direction as p3, smaller values

                p1 += bezCtrlOffsetDir * bend; // Might Add Flexibility, so p1 and p2 have different bends.
                p2 += bezCtrlOffsetDir * bend;

                float p1Weight = 0.33;
                float p2Weight = 0.66;
                float p3Weight = 1;

                float hash= blade.hash;
                float mult = 1-bend;
                
                float windStrength = blade.windStrength;

                #ifdef _StaticWind
                    float p1ffset = pow(p1Weight,_WindPower)*(_WindAmplitude/100) * sin((_Time+hash*2*3.1415)*_WindSpeed +p1Weight*2*3.1415*_SinOffset); 
                    float p2ffset = pow(p2Weight,_WindPower)*(_WindAmplitude/100) * sin((_Time+hash*2*3.1415)*_WindSpeed +p2Weight*2*3.1415*_SinOffset); 
                    float p3ffset = pow(p3Weight,_WindPower)*(_WindAmplitude/100) * sin((_Time+hash*2*3.1415)*_WindSpeed +p3Weight*2*3.1415*_SinOffset); 
                #else
                    float p1ffset = pow(p1Weight,_WindPower)*(_WindAmplitude/100) * sin((_Time+hash*2*3.1415)*_WindSpeed +p1Weight*2*3.1415*_SinOffset) * windStrength; 
                    float p2ffset = pow(p2Weight,_WindPower)*(_WindAmplitude/100) * sin((_Time+hash*2*3.1415)*_WindSpeed +p2Weight*2*3.1415*_SinOffset) * windStrength; 
                    float p3ffset = pow(p3Weight,_WindPower)*(_WindAmplitude/100) * sin((_Time+hash*2*3.1415)*_WindSpeed +p3Weight*2*3.1415*_SinOffset) * windStrength; 
                #endif

                p3ffset = (p3ffset) -  _PushTipOscillationForward*mult*(pow(p3Weight,_WindPower)*_WindAmplitude/100)/2;
                p1 += bezCtrlOffsetDir*  p1ffset;
                p2 += bezCtrlOffsetDir*  p2ffset;
                p3 += bezCtrlOffsetDir*  p3ffset;

                float width = (blade.width) * (1-_TaperAmount*vertexHeight0_1);
                width = width * (1 - _TaperInverseAmount * (1 - vertexHeight0_1));
                // NAV: thinned far points draw wider blades - the meadow keeps its fullness.
                width *= lerp(1, max(_NAV_Widen.z, 1), smoothstep(_NAV_Widen.x, _NAV_Widen.y, bladeCamDist));

                float3 vertexPos = cubicBezier(p0,p1,p2,p3,vertexHeight0_1);
                pos = vertexPos;
                if (vertexBladeIndex % 2 == 0){
                    pos.z += width/2;
                }else{
                    pos.z -= width/2;
                }
                o.uv = float2((vertexBladeIndex+1) % 2,vertexHeight0_1);
                if(vertexBladeIndex == _VerticesPerBlade-1){
                    pos.z = 0;
                    o.uv.x = 0.5f;
                }

                float3x3 rotMatrix = AngleAxis3x3(radians(blade.rotationAngleCurrent), float3(0,1,0));
                float3x3 rotMatrixNormalRight = AngleAxis3x3(radians(-blade.rotationAngleCurrent)+_CurvedNormalDegrees, float3(0,1,0));
                float3x3 rotMatrixNormalLeft = AngleAxis3x3(radians(-blade.rotationAngleCurrent)-_CurvedNormalDegrees, float3(0,1,0));
                pos = mul(rotMatrix, pos);
                pos += blade.position;
                o.worldPos = pos;
                o.pos = mul(UNITY_MATRIX_VP, float4(pos,1));
                o.fogCoord = ComputeFogFactor(o.pos.z); // NAV
                o.color = lerp(_DefaultColors[vertexBladeIndex/2],_SecondaryColors[vertexBladeIndex/2],blade.clumpBaseToSecondaryRatio);
                // NAV 2026-12-15: the blade takes the ground texture's colour (darker root, lighter tip,
                // a little per-blade variation); the pack's gradient only keeps a trace of its hue.
                if (_NAV_GroundRect.z > 0)
                {
                    float2 groundUV = (blade.position.xz - _NAV_GroundRect.xy) * _NAV_GroundRect.z;
                    float3 ground = SAMPLE_TEXTURE2D_LOD(_NAV_GroundColor, sampler_NAV_GroundColor, groundUV, 0).rgb;
                    if (_NAV_LayerCount > 0.5)
                    {
                        // The texel of the ground under this blade's root (a few cm across - _NAV_GroundMip),
                        // so the grass follows the texture's own patches of moss, dirt, leaves.
                        float4 w = SAMPLE_TEXTURE2D_LOD(_NAV_LayerWeights, sampler_NAV_GroundColor, groundUV, 0);
                        float2 local = blade.position.xz - _NAV_TerrainOrigin.xy;
                        float3 c = 0;
                        c += w.x * SAMPLE_TEXTURE2D_LOD(_NAV_Layer0, sampler_linear_repeat, local * _NAV_LayerScale.x, _NAV_GroundMip).rgb * _NAV_LayerTint0.rgb;
                        if (_NAV_LayerCount > 1.5) c += w.y * SAMPLE_TEXTURE2D_LOD(_NAV_Layer1, sampler_linear_repeat, local * _NAV_LayerScale.y, _NAV_GroundMip).rgb * _NAV_LayerTint1.rgb;
                        if (_NAV_LayerCount > 2.5) c += w.z * SAMPLE_TEXTURE2D_LOD(_NAV_Layer2, sampler_linear_repeat, local * _NAV_LayerScale.z, _NAV_GroundMip).rgb * _NAV_LayerTint2.rgb;
                        if (_NAV_LayerCount > 3.5) c += w.w * SAMPLE_TEXTURE2D_LOD(_NAV_Layer3, sampler_linear_repeat, local * _NAV_LayerScale.w, _NAV_GroundMip).rgb * _NAV_LayerTint3.rgb;
                        ground = c;
                    }
                    float shade = lerp(_NAV_GroundRootShade, _NAV_GroundTipShade, vertexHeight0_1) * lerp(0.85, 1.15, frac(blade.hash * 7.31));
                    o.color.rgb = lerp(o.color.rgb, ground * shade, _NAV_GroundTintAmount);
                }
                if (_NAV_SeasonOn > 0.5) o.color.rgb *= _NAV_GrassTint.rgb; // NAV: the season's tone
                o.color.rgb = lerp(o.color.rgb, float3(0.62, 0.6, 0.48), saturate(_NAV_SnowCover) * 0.6); // NAV: dry winter tips

                float3 tangent = normalize(bezierTangent(p0, p1,p2,p3, vertexHeight0_1));
                float3 curvedNormal = normalize(cross(tangent, float3(0,0,-1))) ;      
                float3 surfaceNorm = blade.surfaceNorm;

                if (vertexBladeIndex % 2 == 0){
                    curvedNormal = mul(curvedNormal,rotMatrixNormalRight);
                }else{
                    curvedNormal = mul(curvedNormal,rotMatrixNormalLeft);
                }
                float distToCam = distance(pos, _WSpaceCameraPos);
                float surfaceNormalBlendSmoothstep = smoothstep(_BlendSurfaceNormalDistLower,_BlendSurfaceNormalDistUpper, distToCam);
                // NAV 2026-12-15: lit mostly like the ground under it - upright blades with sideways normals
                // caught almost no sun from above and the meadow looked shaded.
                o.normal = normalize(lerp(curvedNormal, surfaceNorm, max(surfaceNormalBlendSmoothstep, _NAV_GroundNormal)));

                return o;
            }
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags
            {
                "LightMode" = "UniversalForward"
            }
            Cull[_RenderFaces]

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF

            // -------------------------------------
            // Universal Pipeline keywords
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            // NAV 2026-12-15: no SSAO on the blades - inside a dense meadow it darkened all of it. No light
            // layers either: the indirect draw has no renderer rendering-layer mask, so with _LIGHT_LAYERS the
            // sun never matched and the meadow was lit by the sky alone - "тёмная, как будто под тенью".
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma shader_feature _Unlit
            #pragma shader_feature _StaticWind
            #pragma multi_compile_fog // NAV


            // NAV 2026-12-15: lighting rewritten (the developer: "редкая и тёмная, как будто под тенью"). The pack lit
            // the blades with occlusion 0 (no sky light at all), a black baked GI, back faces with flipped (downward)
            // normals and a constant max() "ambient". Now: sky light from the SH, mild root occlusion, the sun with
            // its real shadow (the grass casts none itself) and a soft back-light glow when looking towards the sun.
            float4 frag(v2f i, float facing : VFACE) : SV_Target
            {
                float4 baseTex = tex2D(_BaseMap, i.uv);
                #ifdef _Unlit
                    float4 unlitColor = i.color * baseTex;
                    unlitColor.rgb = MixFog(unlitColor.rgb, i.fogCoord);
                    return unlitColor;
                #endif
                float specFade = 1 - smoothstep(_SpecFadeStart, _SpecFadeEnd, distance(i.worldPos, _WSpaceCameraPos));
                float3 normalWS = normalize(i.normal); // mostly the ground's normal - not flipped for back faces

                InputData inputData = (InputData)0;
                inputData.positionWS = i.worldPos;
                inputData.positionCS = i.pos;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = normalize(_WSpaceCameraPos - i.worldPos);
                inputData.shadowCoord = TransformWorldToShadowCoord(i.worldPos);
                inputData.fogCoord = 0.0;
                inputData.vertexLighting = half3(0, 0, 0);
                inputData.bakedGI = SampleSH(normalWS) * _AmbientStrength;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos);
                inputData.shadowMask = half4(1, 1, 1, 1);
                inputData.tangentToWorld = half3x3(1, 0, 0, 0, 1, 0, 0, 0, 1);

                SurfaceData surfaceData = (SurfaceData)0;
                float3 albedo = (lerp(float4(1, 1, 1, 1), i.color, _ColorAlbedoStrength) * baseTex).rgb;
                surfaceData.albedo = albedo;
                surfaceData.specular = float3(0, 0, 0);
                surfaceData.metallic = _Metallic;
                surfaceData.smoothness = _Smoothness * specFade;
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.emission = half3(0, 0, 0);
                surfaceData.occlusion = lerp(0.65, 1.0, saturate(i.uv.y)); // a little darker at the roots
                surfaceData.alpha = 1.0;

                // Own lighting (URP's UniversalFragmentPBR skipped the sun for this indirect draw - its renderer
                // has no rendering-layer mask): sky light from the SH, the sun with its real shadow and a soft wrap
                // (blades are thin and let light through), a back-light glow towards the sun, then point and
                // spot lights (the campfire at night) through the Forward+ light loop.
                Light mainLight = GetMainLight(inputData.shadowCoord, i.worldPos, inputData.shadowMask);
                float3 lighting = inputData.bakedGI * surfaceData.occlusion;
                // Not * distanceAttenuation: for the main light that is the per-object unity_LightData.z, which an
                // indirect draw doesn't get (0) - that alone kept the sun off the grass.
                float sunShadow = mainLight.shadowAttenuation;
                float wrap = saturate((dot(normalWS, mainLight.direction) + 0.3) / 1.3);
                lighting += mainLight.color * sunShadow * wrap;
                float back = pow(saturate(dot(-mainLight.direction, inputData.viewDirectionWS)), 3);
                lighting += mainLight.color * sunShadow * back * _NAV_Translucency * saturate(i.uv.y);
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightsCount = GetAdditionalLightsCount(); // the loop macros read "inputData"
                LIGHT_LOOP_BEGIN(lightsCount)
                    Light extra = GetAdditionalLight(lightIndex, i.worldPos, inputData.shadowMask);
                    float extraWrap = saturate((dot(normalWS, extra.direction) + 0.3) / 1.3);
                    lighting += extra.color * (extra.distanceAttenuation * extra.shadowAttenuation) * extraWrap;
                LIGHT_LOOP_END
                #endif
                half4 litColor = half4(albedo * lighting, 1);

                litColor.rgb = MixFog(litColor.rgb, i.fogCoord);
                return litColor;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull[_RenderFaces]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragDepth
            half4 fragDepth(v2f i) : SV_Target { return half4(i.pos.z, 0, 0, 0); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull[_RenderFaces]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragNormals
            half4 fragNormals(v2f i, float facing : VFACE) : SV_Target
            {
                float3 n = normalize(i.normal) * (facing > 0 ? 1.0 : -1.0);
                return half4(n, 0.0);
            }
            ENDHLSL
        }
    }
}