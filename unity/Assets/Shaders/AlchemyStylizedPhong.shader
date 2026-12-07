Shader "AlchemyForest/StylizedPhong"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0, 2)) = 1.0
        _MetallicSmoothnessMap ("Metallic Smoothness Map", 2D) = "black" {}
        _UsePackedMetallic ("Use Packed Metallic Map", Range(0, 1)) = 0.0
        _Metallic ("Metallic", Range(0, 1)) = 0.0
        _SpecularColor ("Specular Color", Color) = (1, 0.96, 0.88, 1)
        _Shininess ("Specular Power (f)", Range(1, 128)) = 22.0
        _SpecularIntensity ("Specular Intensity", Range(0, 2)) = 0.28
        _DiffuseWrap ("Half-Lambert Wrap", Range(0, 1)) = 0.35
        _AmbientBoost ("Ambient Boost", Range(0, 2)) = 1.0
        _RimColor ("Rim Color", Color) = (0.35, 0.80, 0.78, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.6
        _RimIntensity ("Rim Intensity", Range(0, 2)) = 0.25
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.38, 0.44, 0.62, 1)
        _CelSmoothness ("Cel Terminator Smoothness", Range(0.02, 0.8)) = 0.24
        _MacroNoiseScale ("Macro Brush Scale", Range(0.2, 8.0)) = 1.65
        _MacroNoiseStrength ("Macro Brush Strength", Range(0.0, 0.25)) = 0.08
        _HeightGradStrength ("Vertical Gradient Strength", Range(0.0, 0.35)) = 0.14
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
            float4 _BaseMap_ST;
            float4 _BumpMap_ST;
            half4 _BaseColor;
            half4 _SpecularColor;
            half4 _RimColor;
            half4 _EmissionColor;
            half4 _ShadowTint;
            float _BumpScale;
            float _UsePackedMetallic;
            float _Metallic;
            float _Shininess;
            float _SpecularIntensity;
            float _DiffuseWrap;
            float _AmbientBoost;
            float _RimPower;
            float _RimIntensity;
            float _CelSmoothness;
            float _MacroNoiseScale;
            float _MacroNoiseStrength;
            float _HeightGradStrength;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap);
        SAMPLER(sampler_BumpMap);
        TEXTURE2D(_MetallicSmoothnessMap);
        SAMPLER(sampler_MetallicSmoothnessMap);

        float Hash31(float3 p)
        {
            p = frac(p * float3(0.1031, 0.1030, 0.0973));
            p += dot(p, p.yxz + 33.33);
            return frac((p.x + p.y) * p.z);
        }

        float ValueNoise3D(float3 x)
        {
            float3 i = floor(x);
            float3 f = frac(x);
            f = f * f * (3.0 - 2.0 * f);

            float n000 = Hash31(i + float3(0.0, 0.0, 0.0));
            float n100 = Hash31(i + float3(1.0, 0.0, 0.0));
            float n010 = Hash31(i + float3(0.0, 1.0, 0.0));
            float n110 = Hash31(i + float3(1.0, 1.0, 0.0));
            float n001 = Hash31(i + float3(0.0, 0.0, 1.0));
            float n101 = Hash31(i + float3(1.0, 0.0, 1.0));
            float n011 = Hash31(i + float3(0.0, 1.0, 1.0));
            float n111 = Hash31(i + float3(1.0, 1.0, 1.0));

            float nx00 = lerp(n000, n100, f.x);
            float nx10 = lerp(n010, n110, f.x);
            float nx01 = lerp(n001, n101, f.x);
            float nx11 = lerp(n011, n111, f.x);
            float nxy0 = lerp(nx00, nx10, f.y);
            float nxy1 = lerp(nx01, nx11, f.y);
            return lerp(nxy0, nxy1, f.z);
        }

        half3 EvaluateNormalWS(float2 uv, float3 normalWS, float3 tangentWS, float3 bitangentWS)
        {
            half3 n = normalize((half3)normalWS);
            float tanLenSq = dot(tangentWS, tangentWS);
            float bitanLenSq = dot(bitangentWS, bitangentWS);
            if (tanLenSq > 1e-5 && bitanLenSq > 1e-5)
            {
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), (half)_BumpScale);
                half3 t = (half3)(tangentWS * rsqrt(tanLenSq));
                half3 b = (half3)(bitangentWS * rsqrt(bitanLenSq));
                half3x3 tbn = half3x3(t, b, n);
                n = normalize(mul(normalTS, tbn));
            }
            return n;
        }

        half EvaluateCelBand(half ndotl, half shadowAtten, half celSmoothness)
        {
            half halfLambert = ndotl * 0.5h + 0.5h;
            half halfWidth = max(celSmoothness * 0.5h, 0.01h);
            return smoothstep(0.32h - halfWidth, 0.32h + halfWidth, halfLambert) * shadowAtten;
        }

        half3 EvaluatePainterlyCelLight(Light light, half3 N, half3 V, half3 diffAlbedo, half3 specTint, half shininess, half wrap, half celSmoothness, half aoDirect)
        {
            half3 L = normalize((half3)light.direction);
            half distAtten = (half)light.distanceAttenuation;
            half shadowAtten = (half)light.shadowAttenuation;
            half ndotlRaw = dot(N, L);
            half ndotlWrap = saturate((ndotlRaw + wrap) / (1.0h + wrap)) * shadowAtten;
            half celBand = EvaluateCelBand(ndotlRaw, shadowAtten, celSmoothness);
            half diffuseTerm = lerp(ndotlWrap, celBand, 0.65h) * distAtten * aoDirect;

            half3 H = SafeNormalize(L + V);
            half ndoth = max(saturate(dot(N, H)), 1e-4h);
            half specRaw = pow(ndoth, shininess);
            half specCel = smoothstep(0.28h, 0.44h, specRaw);
            half specGate = step(0.0h, ndotlRaw + wrap * 0.25h);
            half specTerm = lerp(specRaw, specCel, 0.65h) * distAtten * shadowAtten * specGate * aoDirect;

            return (diffAlbedo * diffuseTerm + specTint * specTerm) * (half3)light.color;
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
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ SHADOWS_SHADOWMASK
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
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float2 staticLightmapUV : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 tangentWS : TEXCOORD3;
                float3 bitangentWS : TEXCOORD4;
                float3 positionOS : TEXCOORD5;
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 6);
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    half3 vertexLighting : TEXCOORD7;
                    half fogFactor : TEXCOORD8;
                #else
                    half fogFactor : TEXCOORD7;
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

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.tangentWS = normInputs.tangentWS;
                OUT.bitangentWS = normInputs.bitangentWS;
                OUT.positionOS = IN.positionOS.xyz;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUTPUT_LIGHTMAP_UV(IN.staticLightmapUV, unity_LightmapST, OUT.staticLightmapUV);
                OUTPUT_SH((half3)normInputs.normalWS, OUT.vertexSH);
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

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                float macroNoise = ValueNoise3D(IN.positionWS * _MacroNoiseScale);
                half brushMod = (half)(1.0 + (macroNoise - 0.5) * 2.0 * _MacroNoiseStrength);
                half heightGrad = (half)lerp(1.0 - _HeightGradStrength, 1.0 + _HeightGradStrength * 0.35, saturate(IN.positionOS.y * 0.45 + 0.35));
                half3 albedo = texCol.rgb * _BaseColor.rgb * brushMod * heightGrad;

                half3 N = EvaluateNormalWS(IN.uv, IN.normalWS, IN.tangentWS, IN.bitangentWS);
                half3 V = normalize((half3)GetWorldSpaceViewDir(IN.positionWS));

                half4 packedMS = SAMPLE_TEXTURE2D(_MetallicSmoothnessMap, sampler_MetallicSmoothnessMap, IN.uv);
                half metallic = lerp((half)_Metallic, packedMS.r, (half)_UsePackedMetallic);
                half mapShininess = lerp(4.0h, 96.0h, packedMS.a);
                half shininess = lerp((half)_Shininess, mapShininess, (half)_UsePackedMetallic);
                half3 specTint = lerp(_SpecularColor.rgb * (half)_SpecularIntensity, albedo * (half)max(_SpecularIntensity, 0.35), metallic);
                half3 diffAlbedo = albedo * (1.0h - metallic * 0.65h);

                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                AmbientOcclusionFactor aoFactor;
                aoFactor.indirectAmbientOcclusion = 1.0h;
                aoFactor.directAmbientOcclusion = 1.0h;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    aoFactor = GetScreenSpaceAmbientOcclusion(screenUV);
                #endif

                #if defined(LIGHTMAP_ON)
                    half3 bakedGI = SampleLightmap(IN.staticLightmapUV, 0, N);
                #else
                    half3 bakedGI = SampleSHPixel(IN.vertexSH, N);
                #endif

                #if defined(SHADOWS_SHADOWMASK) && defined(LIGHTMAP_ON)
                    half4 shadowMask = SAMPLE_SHADOWMASK(IN.staticLightmapUV);
                #else
                    half4 shadowMask = half4(1.0h, 1.0h, 1.0h, 1.0h);
                #endif

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord, IN.positionWS, shadowMask);

                half mainNdotL = dot(N, normalize((half3)mainLight.direction));
                half mainCel = EvaluateCelBand(mainNdotL, (half)mainLight.shadowAttenuation, (half)_CelSmoothness) * (half)mainLight.distanceAttenuation;
                half3 indirectTint = lerp(_ShadowTint.rgb * 1.15h, half3(1.0h, 1.0h, 1.0h), saturate(mainCel * 0.75h + 0.25h));
                half sceneEnergy = saturate((half)Luminance((real3)mainLight.color) * 0.45h + (half)Luminance((real3)bakedGI) * 0.55h);
                half3 shadowFill = _ShadowTint.rgb * (1.0h - mainCel) * 0.18h * sceneEnergy;

                half3 totalLight = _EmissionColor.rgb + diffAlbedo * (bakedGI * indirectTint * (half)_AmbientBoost + shadowFill) * aoFactor.indirectAmbientOcclusion;
                totalLight += EvaluatePainterlyCelLight(mainLight, N, V, diffAlbedo, specTint, shininess, (half)_DiffuseWrap, (half)_CelSmoothness, aoFactor.directAmbientOcclusion);

                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                    totalLight += IN.vertexLighting * diffAlbedo * aoFactor.directAmbientOcclusion;
                #endif

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalizedScreenSpaceUV = screenUV;
                    #if USE_CLUSTER_LIGHT_LOOP
                        [loop] for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
                        {
                            Light dirLight = GetAdditionalLight(dirIndex, IN.positionWS, shadowMask);
                            totalLight += EvaluatePainterlyCelLight(dirLight, N, V, diffAlbedo, specTint, shininess, (half)_DiffuseWrap, (half)_CelSmoothness, aoFactor.directAmbientOcclusion);
                        }
                    #endif
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, shadowMask);
                        totalLight += EvaluatePainterlyCelLight(addLight, N, V, diffAlbedo, specTint, shininess, (half)_DiffuseWrap, (half)_CelSmoothness, aoFactor.directAmbientOcclusion);
                    LIGHT_LOOP_END
                #endif

                half skyGate = saturate(N.y * 0.5h + 0.5h);
                half fresnel = pow(max(1.0h - saturate(dot(N, V)), 1e-4h), (half)_RimPower);
                half rim = lerp(fresnel, smoothstep(0.25h, 0.72h, fresnel), 0.55h) * skyGate * aoFactor.indirectAmbientOcclusion;
                totalLight += _RimColor.rgb * rim * (half)_RimIntensity;

                half3 finalCol = MixFog(totalLight, IN.fogFactor);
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
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthNormalsVar
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 tangentWS : TEXCOORD2;
                float3 bitangentWS : TEXCOORD3;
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
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);
                OUT.normalWS = normInputs.normalWS;
                OUT.tangentWS = normInputs.tangentWS;
                OUT.bitangentWS = normInputs.bitangentWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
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

                half3 n = EvaluateNormalWS(IN.uv, IN.normalWS, IN.tangentWS, IN.bitangentWS);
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
