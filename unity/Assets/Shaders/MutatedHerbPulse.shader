Shader "AlchemyForest/MutatedHerbPulse"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.22, 0.72, 0.88, 1)
        [HDR] _MutatedGlowColor ("Mutated Glow Color", Color) = (0.95, 0.28, 0.85, 1)
        _MutationAmount ("Mutation Amount", Range(0, 1)) = 0.0
        _HueShiftSpeed ("Mutation Hue Speed", Range(0, 2)) = 0.35
        _HueShiftRange ("Mutation Hue Range", Range(0, 1)) = 0.42
        _PulseAmplitude ("Vertex Pulse Amplitude", Range(0, 0.1)) = 0.025
        _PulseSpeed ("Pulse Speed", Range(0.5, 10)) = 3.2
        _Shininess ("Specular Power", Range(2, 64)) = 18.0
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 2.6
        _WindStrength ("Wind Sway Strength", Range(0, 0.25)) = 0.035
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _MutatedGlowColor;
            float _MutationAmount;
            float _HueShiftSpeed;
            float _HueShiftRange;
            float _PulseAmplitude;
            float _PulseSpeed;
            float _Shininess;
            float _FresnelPower;
            float _WindStrength;
        CBUFFER_END

        float3 ComputeHerbPulseOffset(float3 posOS, float3 normalOS)
        {
            float breathe = sin(_Time.y * _PulseSpeed + posOS.y * 5.0) * 0.5 + 0.5;
            float3 pulseOffset = normalOS * (_MutationAmount * _PulseAmplitude * breathe);

            float3 originWS = GetObjectToWorldMatrix()._m03_m13_m23;
            float phase = originWS.x * 0.73 + originWS.z * 1.17 + posOS.y * 2.4;
            float swayMask = saturate(posOS.y * 2.0);
            float swayMain = sin(_Time.y * 1.9 + phase);
            float swayGust = sin(_Time.y * 3.3 + phase * 1.7) * 0.35;
            float3 windOffset = float3(swayMain + swayGust, 0.0, cos(_Time.y * 1.6 + phase * 0.85) * 0.65) * (_WindStrength * swayMask);

            return pulseOffset + windOffset;
        }

        half EvaluateHerbCelBand(half ndotl, half shadowAtten)
        {
            half halfLambert = ndotl * 0.5h + 0.5h;
            return smoothstep(0.22h, 0.44h, halfLambert) * shadowAtten;
        }

        half3 EvaluateHerbSoftCelLight(Light light, half3 N, half3 V, half3 albedo, half shininess, half aoDirect)
        {
            half3 L = normalize((half3)light.direction);
            half distAtten = (half)light.distanceAttenuation;
            half shadowAtten = (half)light.shadowAttenuation;
            half ndotlRaw = dot(N, L);
            half ndotlWrap = saturate((ndotlRaw + 0.35h) / 1.35h) * shadowAtten;
            half celBand = EvaluateHerbCelBand(ndotlRaw, shadowAtten);
            half diffuseTerm = lerp(ndotlWrap, celBand, 0.65h) * distAtten * aoDirect;

            half3 H = SafeNormalize(L + V);
            half ndoth = max(saturate(dot(N, H)), 1e-4h);
            half specRaw = pow(ndoth, shininess);
            half specCel = smoothstep(0.30h, 0.46h, specRaw);
            half specGate = step(0.0h, ndotlRaw + 0.1h);
            half specTerm = lerp(specRaw, specCel, 0.60h) * 0.28h * distAtten * shadowAtten * specGate * aoDirect;

            return (albedo * diffuseTerm + specTerm) * (half3)light.color;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float localHeight : TEXCOORD2;
                half3 vertexSH : TEXCOORD3;
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    half3 vertexLighting : TEXCOORD4;
                    half fogFactor : TEXCOORD5;
                #else
                    half fogFactor : TEXCOORD4;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 AlchemyRgbToHsv(float3 c)
            {
                float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
                float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
                float d = q.x - min(q.w, q.y);
                float e = 1.0e-6;
                return float3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
            }

            float3 AlchemyHsvToRgb(float3 c)
            {
                float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
                float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 displacedOS = IN.positionOS.xyz + ComputeHerbPulseOffset(IN.positionOS.xyz, IN.normalOS);
                VertexPositionInputs posInputs = GetVertexPositionInputs(displacedOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.localHeight = saturate(IN.positionOS.y * 2.2);
                OUT.vertexSH = SampleSHVertex((half3)normInputs.normalWS);
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    OUT.vertexLighting = VertexLighting(posInputs.positionWS, (half3)normInputs.normalWS);
                #endif
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 hsv = AlchemyRgbToHsv((float3)_BaseColor.rgb);
                float hueWave = _MutationAmount * (_HueShiftRange + 0.15 * sin(_Time.y * _HueShiftSpeed * 6.28318));
                hsv.x = frac(hsv.x + hueWave);
                hsv.y = saturate(hsv.y + _MutationAmount * 0.35);
                hsv.z = saturate(hsv.z + _MutationAmount * 0.18);
                half3 shiftedAlbedo = (half3)AlchemyHsvToRgb(hsv);

                half3 N = normalize((half3)IN.normalWS);
                half3 V = normalize((half3)GetWorldSpaceViewDir(IN.positionWS));

                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                AmbientOcclusionFactor aoFactor;
                aoFactor.indirectAmbientOcclusion = 1.0h;
                aoFactor.directAmbientOcclusion = 1.0h;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    aoFactor = GetScreenSpaceAmbientOcclusion(screenUV);
                #endif

                half4 shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS), IN.positionWS, shadowMask);
                half3 bakedGI = SampleSHPixel(IN.vertexSH, N);
                half mainCel = EvaluateHerbCelBand(dot(N, normalize((half3)mainLight.direction)), (half)mainLight.shadowAttenuation) * (half)mainLight.distanceAttenuation;
                half3 shadowTint = lerp(half3(0.40h, 0.46h, 0.66h), half3(1.0h, 1.0h, 1.0h), saturate(mainCel * 0.75h + 0.25h));

                half3 lit = shiftedAlbedo * bakedGI * shadowTint * aoFactor.indirectAmbientOcclusion;
                lit += EvaluateHerbSoftCelLight(mainLight, N, V, shiftedAlbedo, (half)_Shininess, aoFactor.directAmbientOcclusion);

                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    lit += IN.vertexLighting * shiftedAlbedo * aoFactor.directAmbientOcclusion;
                #endif

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalizedScreenSpaceUV = screenUV;
                    #if USE_CLUSTER_LIGHT_LOOP
                        [loop] for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
                        {
                            Light dirLight = GetAdditionalLight(dirIndex, IN.positionWS, shadowMask);
                            lit += EvaluateHerbSoftCelLight(dirLight, N, V, shiftedAlbedo, (half)_Shininess, aoFactor.directAmbientOcclusion);
                        }
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, shadowMask);
                        lit += EvaluateHerbSoftCelLight(addLight, N, V, shiftedAlbedo, (half)_Shininess, aoFactor.directAmbientOcclusion);
                    LIGHT_LOOP_END
                #endif

                half pulse = (half)(0.65 + 0.35 * sin(_Time.y * _PulseSpeed + IN.localHeight * 3.14));
                half fresnel = pow(max(1.0h - saturate(dot(N, V)), 1e-4h), (half)_FresnelPower);
                lit += _MutatedGlowColor.rgb * ((half)_MutationAmount * (fresnel * 1.4h + 0.35h * (half)IN.localHeight) * pulse);

                return half4(MixFog(lit, IN.fogFactor), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttr
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVar
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            ShadowVar ShadowVert(ShadowAttr IN)
            {
                ShadowVar OUT = (ShadowVar)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 displacedOS = IN.positionOS.xyz + ComputeHerbPulseOffset(IN.positionOS.xyz, IN.normalOS);
                float3 posWS = TransformObjectToWorld(displacedOS);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirWS = normalize(_LightPosition - posWS);
                #else
                    float3 lightDirWS = _LightDirection;
                #endif
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDirWS));
                OUT.positionCS = ApplyShadowClamping(posCS);
                return OUT;
            }

            half4 ShadowFrag(ShadowVar IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                return 0;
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
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct DepthAttr
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthVar
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            DepthVar DepthVert(DepthAttr IN)
            {
                DepthVar OUT = (DepthVar)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 displacedOS = IN.positionOS.xyz + ComputeHerbPulseOffset(IN.positionOS.xyz, IN.normalOS);
                OUT.positionCS = TransformObjectToHClip(displacedOS);
                return OUT;
            }

            half4 DepthFrag(DepthVar IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer

            struct DepthNormalsAttr
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthNormalsVar
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            DepthNormalsVar DepthNormalsVert(DepthNormalsAttr IN)
            {
                DepthNormalsVar OUT = (DepthNormalsVar)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 displacedOS = IN.positionOS.xyz + ComputeHerbPulseOffset(IN.positionOS.xyz, IN.normalOS);
                OUT.positionCS = TransformObjectToHClip(displacedOS);
                OUT.normalWS = (half3)TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            void DepthNormalsFrag(
                DepthNormalsVar IN,
                out half4 outNormalWS : SV_Target0
                #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
                #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                half3 n = normalize(IN.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormalWS = PackNormalOctQuadEncode((float3)n);
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                    half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);
                    outNormalWS = half4(packedNormalWS, 0.0h);
                #else
                    outNormalWS = half4(NormalizeNormalPerPixel(n), 0.0h);
                #endif

                #ifdef _WRITE_RENDERING_LAYERS
                    outRenderingLayers = EncodeMeshRenderingLayer();
                #endif
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/Lit"
}
