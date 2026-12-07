Shader "AlchemyForest/StylizedTerrain"
{
    Properties
    {
        _MeadowColor ("Meadow Moss Color", Color) = (0.34, 0.56, 0.31, 1)
        _MeadowDarkColor ("Meadow Deep Color", Color) = (0.24, 0.43, 0.25, 1)
        _DirtColor ("Clearing & Path Dirt Color", Color) = (0.62, 0.49, 0.35, 1)
        _MireColor ("Slime Mire Color", Color) = (0.22, 0.44, 0.34, 1)
        _MireGlowColor ("Mire Biolum Tint", Color) = (0.45, 0.32, 0.68, 1)
        _DenColor ("Shadow Den Pine Floor", Color) = (0.21, 0.25, 0.34, 1)
        _StoneColor ("Creek & Quarry Stone Color", Color) = (0.58, 0.60, 0.59, 1)
        _CliffColor ("Hillside Cliff Rock Color", Color) = (0.36, 0.40, 0.44, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.36, 0.44, 0.62, 1)
        _NoiseScale ("Terrain Brush Scale", Range(0.05, 2.0)) = 0.28
        _MicroDetailScale ("Micro Pebble Scale", Range(0.5, 12.0)) = 2.6
        _SlopeThreshold ("Cliff Slope Threshold", Range(0.4, 0.95)) = 0.78
        _CelSmoothness ("Cel Terminator Smoothness", Range(0.05, 0.8)) = 0.32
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
            half4 _MeadowColor;
            half4 _MeadowDarkColor;
            half4 _DirtColor;
            half4 _MireColor;
            half4 _MireGlowColor;
            half4 _DenColor;
            half4 _StoneColor;
            half4 _CliffColor;
            half4 _ShadowTint;
            float _NoiseScale;
            float _MicroDetailScale;
            float _SlopeThreshold;
            float _CelSmoothness;
        CBUFFER_END

        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float ValueNoise2D(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            float a = Hash21(i);
            float b = Hash21(i + float2(1.0, 0.0));
            float c = Hash21(i + float2(0.0, 1.0));
            float d = Hash21(i + float2(1.0, 1.0));
            return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
        }

        float Fbm2D(float2 p)
        {
            float v = ValueNoise2D(p) * 0.64;
            float2 rp = float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8) * 2.07 + float2(17.3, 9.1);
            v += ValueNoise2D(rp) * 0.36;
            return v;
        }

        float OrganicMask(float weight, float edgeNoise)
        {
            float w = saturate(weight);
            float transitionBand = 4.0 * w * (1.0 - w);
            float perturbed = saturate(w + edgeNoise * transitionBand);
            return smoothstep(0.14, 0.86, perturbed);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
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
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                half fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.color = IN.color;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                half3 N = normalize((half3)IN.normalWS);
                half3 V = normalize((half3)GetWorldSpaceViewDir(IN.positionWS));

                float2 macroP = IN.positionWS.xz * _NoiseScale;
                float warpA = Fbm2D(macroP * 0.52 + float2(3.7, 8.2));
                float warpB = Fbm2D(macroP * 0.52 + float2(19.4, 5.1));
                float2 warpedP = macroP + (float2(warpA, warpB) - 0.5) * 1.15;

                float brushMacro = Fbm2D(warpedP);
                float2 strokeP = float2(warpedP.x * 1.35 - warpedP.y * 0.65, warpedP.x * 0.65 + warpedP.y * 1.35) * 1.85 + float2(4.3, 11.7);
                float brushStroke = Fbm2D(strokeP);

                float microNoise = ValueNoise2D(IN.positionWS.xz * _MicroDetailScale + float2(warpA, warpB) * 0.65);
                float microFine = ValueNoise2D(IN.positionWS.xz * (_MicroDetailScale * 2.4) + float2(7.1, 13.7));

                float edgeNoise = (brushMacro - 0.5) * 0.42 + (brushStroke - 0.5) * 0.22;
                float wDirt = OrganicMask((float)IN.color.r, edgeNoise);
                float wMire = OrganicMask((float)IN.color.g, edgeNoise * 0.92 + (microNoise - 0.5) * 0.14);
                float wDen = OrganicMask((float)IN.color.b, edgeNoise * 1.05 - (brushStroke - 0.5) * 0.12);
                float wStone = OrganicMask((float)IN.color.a, edgeNoise * 0.88 + (microNoise - 0.5) * 0.16);

                float overlaySum = wDirt + wMire + wDen + wStone;
                if (overlaySum > 1.0)
                {
                    float invSum = rcp(overlaySum);
                    wDirt *= invSum;
                    wMire *= invSum;
                    wDen *= invSum;
                    wStone *= invSum;
                }
                float wMeadow = saturate(1.0 - (wDirt + wMire + wDen + wStone));

                half meadowBlend = (half)saturate(brushMacro * 0.65 + brushStroke * 0.35 + (microNoise - 0.5) * 0.12);
                half3 meadowCol = lerp(_MeadowDarkColor.rgb, _MeadowColor.rgb, meadowBlend);
                meadowCol *= (half)(0.94 + microFine * 0.12);

                half pebbleSpeck = (half)smoothstep(0.68, 0.90, microFine);
                half3 dirtCol = _DirtColor.rgb * (half)lerp(0.88, 1.12, brushStroke);
                dirtCol = lerp(dirtCol, dirtCol * 0.78h + half3(0.08h, 0.07h, 0.06h), pebbleSpeck * 0.55h);
                dirtCol *= (half)(0.95 + microNoise * 0.10);

                half sporeMask = (half)(smoothstep(0.50, 0.82, brushStroke) * (0.65 + 0.35 * microNoise));
                half sporeShimmer = (half)(0.85 + 0.15 * sin(_Time.y * 1.35 + warpedP.x * 2.1 + warpedP.y * 1.7));
                half3 mireCol = _MireColor.rgb * (half)lerp(0.82, 1.12, brushMacro);
                mireCol = lerp(mireCol, _MireGlowColor.rgb * 0.92h, sporeMask * 0.42h);

                float pineGrain = ValueNoise2D(float2(IN.positionWS.x * _MicroDetailScale * 1.9 + microNoise * 1.4, IN.positionWS.z * _MicroDetailScale * 2.8));
                half3 denCol = _DenColor.rgb * (half)(lerp(0.82, 1.16, pineGrain) * lerp(0.88, 1.08, brushMacro));

                half quartzFlecks = (half)smoothstep(0.74, 0.94, microFine);
                half mineralPits = (half)smoothstep(0.76, 0.96, 1.0 - microNoise);
                half3 stoneCol = _StoneColor.rgb * (half)lerp(0.86, 1.12, brushStroke);
                stoneCol = lerp(stoneCol, stoneCol * 1.16h + half3(0.04h, 0.04h, 0.04h), quartzFlecks * 0.5h);
                stoneCol *= (1.0h - mineralPits * 0.18h);

                half3 groundAlbedo = meadowCol * (half)wMeadow + dirtCol * (half)wDirt + mireCol * (half)wMire + denCol * (half)wDen + stoneCol * (half)wStone;

                float strataNoise = ValueNoise2D(float2((IN.positionWS.x + IN.positionWS.z) * _NoiseScale * 1.65, IN.positionWS.y * _MicroDetailScale * 0.92));
                half3 cliffCol = _CliffColor.rgb * (half)(lerp(0.80, 1.18, strataNoise) * lerp(0.88, 1.10, brushMacro));
                float slopeInput = (float)N.y + (brushStroke - 0.5) * 0.06;
                half slopeBlend = (half)(1.0 - smoothstep(_SlopeThreshold - 0.14, _SlopeThreshold + 0.04, slopeInput));
                half3 albedo = lerp(groundAlbedo, cliffCol, slopeBlend);

                half aoIndirect = 1.0h;
                half aoDirect = 1.0h;
                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    half aoSample = SampleAmbientOcclusion(screenUV);
                    half aoFactor = saturate(aoSample + (1.0h - (half)_AmbientOcclusionParam.x));
                    aoIndirect = aoFactor;
                    aoDirect = lerp(1.0h, aoFactor, (half)_AmbientOcclusionParam.w);
                #endif

                half celHalf = max((half)_CelSmoothness * 0.5h, 0.025h);
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                half3 mainL = normalize(mainLight.direction);
                half ndotl = dot(N, mainL);
                half celRamp = smoothstep(-celHalf, celHalf, ndotl - 0.08h);
                half litFactor = celRamp * mainLight.shadowAttenuation;

                half3 shCol = SampleSH(N);
                half shLum = max(dot(shCol, half3(0.299h, 0.587h, 0.114h)), 0.18h);
                half3 cooledShadow = lerp(shCol, _ShadowTint.rgb * (shLum * 1.45h), 0.72h);
                half3 ambient = albedo * lerp(cooledShadow, shCol, litFactor) * aoIndirect;

                half3 mainH = SafeNormalize(mainL + V);
                half wetness = ((half)wMire * 0.24h + (half)wStone * 0.10h) * (1.0h - slopeBlend);
                half spec = pow(max(saturate(dot(N, mainH)), 1e-4h), 24.0h) * wetness * litFactor;

                half3 lit = ambient + albedo * mainLight.color * (litFactor * mainLight.distanceAttenuation * aoDirect) + mainLight.color * spec;

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalizedScreenSpaceUV = screenUV;
                    #if USE_CLUSTER_LIGHT_LOOP
                        for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
                        {
                            Light dirLight = GetAdditionalLight(dirIndex, IN.positionWS, half4(1, 1, 1, 1));
                            half3 dL = normalize(dirLight.direction);
                            half dRamp = smoothstep(-celHalf, celHalf, dot(N, dL) - 0.05h);
                            half dAtten = dirLight.distanceAttenuation * dirLight.shadowAttenuation;
                            lit += albedo * dirLight.color * (dRamp * dAtten * aoDirect);
                        }
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, half4(1, 1, 1, 1));
                        half3 aL = normalize(addLight.direction);
                        half aRamp = smoothstep(-celHalf, celHalf, dot(N, aL) - 0.05h);
                        half aAtten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                        lit += albedo * addLight.color * (aRamp * aAtten * aoDirect);
                    LIGHT_LOOP_END
                #endif

                lit += _MireGlowColor.rgb * (sporeMask * sporeShimmer * (half)wMire * (1.0h - slopeBlend) * 0.22h);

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
            Cull Back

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

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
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
            Cull Back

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

                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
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
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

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

                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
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
