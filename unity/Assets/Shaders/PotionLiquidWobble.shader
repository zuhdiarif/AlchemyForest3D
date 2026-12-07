Shader "AlchemyForest/PotionLiquidWobble"
{
    Properties
    {
        _BaseColor ("Shallow Liquid Color", Color) = (0.14, 0.78, 0.74, 1)
        _DeepColor ("Deep Core Color", Color) = (0.04, 0.24, 0.36, 1)
        _SwirlColor ("Swirl Highlight Color", Color) = (0.48, 1.0, 0.88, 1)
        _RimColor ("Surface Rim Color", Color) = (0.65, 1.0, 0.96, 1)
        _WobbleAmplitude ("Wobble Amplitude", Range(0, 0.15)) = 0.032
        _WobbleFrequency ("Wobble Frequency", Range(0.5, 24)) = 7.0
        _WobbleSpeed ("Wobble Speed", Range(0.1, 12)) = 2.8
        _SwirlSpeed ("Swirl Speed", Range(0.1, 8)) = 1.6
        _SwirlScale ("Swirl Scale", Range(1, 20)) = 6.5
        _GlowIntensity ("Glow Intensity", Range(0, 4)) = 1.35
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 2.8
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
            half4 _DeepColor;
            half4 _SwirlColor;
            half4 _RimColor;
            float _WobbleAmplitude;
            float _WobbleFrequency;
            float _WobbleSpeed;
            float _SwirlSpeed;
            float _SwirlScale;
            float _GlowIntensity;
            float _FresnelPower;
        CBUFFER_END

        float3 ComputeWobbleOffset(float3 posOS)
        {
            float t = _Time.y * _WobbleSpeed;
            float w1 = sin(posOS.x * _WobbleFrequency + t) * cos(posOS.z * _WobbleFrequency * 0.9 - t * 0.8);
            float w2 = sin((posOS.x + posOS.z) * _WobbleFrequency * 1.3 + t * 1.35) * 0.5;
            return float3(0.0, (w1 + w2) * _WobbleAmplitude, 0.0);
        }

        half3 EvaluateLiquidLight(Light light, half3 N, half3 V, half3 liquidCol, half aoDirect)
        {
            half3 L = normalize((half3)light.direction);
            half distAtten = (half)light.distanceAttenuation;
            half shadowAtten = (half)light.shadowAttenuation;
            half ndotlWrap = saturate(dot(N, L) * 0.5h + 0.5h);
            half celBand = smoothstep(0.24h, 0.52h, ndotlWrap) * shadowAtten;
            half diffTerm = lerp(ndotlWrap * shadowAtten, celBand, 0.55h) * distAtten * aoDirect;

            half3 H = SafeNormalize(L + V);
            half specRaw = pow(max(saturate(dot(N, H)), 1e-4h), 36.0h);
            half specCel = smoothstep(0.28h, 0.45h, specRaw);
            half specTerm = lerp(specRaw, specCel, 0.65h) * 0.52h * distAtten * shadowAtten * aoDirect;

            return (liquidCol * diffTerm * 0.42h + specTerm) * (half3)light.color;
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
                float3 positionOS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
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

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 displacedOS = IN.positionOS.xyz + ComputeWobbleOffset(IN.positionOS.xyz);
                VertexPositionInputs posInputs = GetVertexPositionInputs(displacedOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.positionOS = displacedOS;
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

                half3 N = normalize((half3)IN.normalWS);
                half3 V = normalize((half3)GetWorldSpaceViewDir(IN.positionWS));

                float2 p = IN.positionOS.xz;
                float r = length(p);
                float safeX = p.x >= 0.0 ? max(p.x, 1e-6) : min(p.x, -1e-6);
                float theta = atan2(p.y, safeX);
                float spiral = sin(r * _SwirlScale * 3.14159 - _Time.y * _SwirlSpeed * 2.5 + theta * 2.0) * 0.5 + 0.5;
                float bubbles = pow(max(saturate(sin(p.x * 26.0 + _Time.y * 2.1) * cos(p.y * 26.0 - _Time.y * 1.7)), 1e-4), 6.0);

                half radialMask = saturate((half)(r * 2.2));
                half3 liquidCol = lerp(_DeepColor.rgb, _BaseColor.rgb, radialMask * 0.75h + 0.25h);
                liquidCol = lerp(liquidCol, _SwirlColor.rgb, (half)(spiral * 0.55));
                liquidCol += _SwirlColor.rgb * (half)(bubbles * 0.65);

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

                half3 finalCol = liquidCol * ((half)_GlowIntensity * lerp(0.65h, 1.0h, aoFactor.indirectAmbientOcclusion) + bakedGI * 0.22h * aoFactor.indirectAmbientOcclusion);
                finalCol += EvaluateLiquidLight(mainLight, N, V, liquidCol, aoFactor.directAmbientOcclusion);

                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    finalCol += IN.vertexLighting * liquidCol * 0.42h * aoFactor.directAmbientOcclusion;
                #endif

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalizedScreenSpaceUV = screenUV;
                    #if USE_CLUSTER_LIGHT_LOOP
                        [loop] for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
                        {
                            Light dirLight = GetAdditionalLight(dirIndex, IN.positionWS, shadowMask);
                            finalCol += EvaluateLiquidLight(dirLight, N, V, liquidCol, aoFactor.directAmbientOcclusion);
                        }
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, shadowMask);
                        finalCol += EvaluateLiquidLight(addLight, N, V, liquidCol, aoFactor.directAmbientOcclusion);
                    LIGHT_LOOP_END
                #endif

                half fresnel = pow(max(1.0h - saturate(dot(N, V)), 1e-4h), (half)_FresnelPower);
                half sheen = lerp(fresnel, smoothstep(0.32h, 0.64h, fresnel), 0.55h);
                finalCol += _RimColor.rgb * sheen * 0.92h * lerp(0.60h, 1.0h, aoFactor.indirectAmbientOcclusion);

                finalCol = MixFog(finalCol, IN.fogFactor);
                return half4(finalCol, 1.0h);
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

                float3 displacedOS = IN.positionOS.xyz + ComputeWobbleOffset(IN.positionOS.xyz);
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

                float3 displacedOS = IN.positionOS.xyz + ComputeWobbleOffset(IN.positionOS.xyz);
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

                float3 displacedOS = IN.positionOS.xyz + ComputeWobbleOffset(IN.positionOS.xyz);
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
