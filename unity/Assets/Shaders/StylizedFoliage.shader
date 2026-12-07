Shader "AlchemyForest/StylizedFoliage"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.32, 0.56, 0.26, 1)
        _TipColor ("Crown Warm Tint", Color) = (0.58, 0.78, 0.36, 1)
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0, 2)) = 1.0
        _MetallicSmoothnessMap ("Metallic Smoothness Map", 2D) = "black" {}
        _UsePackedMetallic ("Use Packed Metallic Map", Range(0, 1)) = 0.0
        _Metallic ("Metallic", Range(0, 1)) = 0.0
        _SpecularColor ("Specular Color", Color) = (1, 0.96, 0.88, 1)
        _Shininess ("Specular Power (f)", Range(1, 128)) = 18.0
        _SpecularIntensity ("Specular Intensity", Range(0, 2)) = 0.18
        _DiffuseWrap ("Half-Lambert Wrap", Range(0, 1)) = 0.45
        _AmbientBoost ("Ambient Boost", Range(0, 2)) = 1.0
        _RimColor ("Rim Color", Color) = (0.45, 0.82, 0.44, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.2
        _RimIntensity ("Rim Intensity", Range(0, 2)) = 0.22
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.34, 0.42, 0.58, 1)
        _BacklitColor ("Subsurface Backlit Color", Color) = (0.74, 0.95, 0.42, 1)
        _BacklitIntensity ("Backlit Intensity", Range(0, 1.5)) = 0.65
        _WindSpeed ("Wind Speed", Range(0, 5)) = 1.65
        _WindStrength ("Wind Strength", Range(0, 0.35)) = 0.09
        _WindHeightStart ("Wind Height Start", Range(0, 3)) = 0.18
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
            half4 _TipColor;
            half4 _SpecularColor;
            half4 _RimColor;
            half4 _EmissionColor;
            half4 _ShadowTint;
            half4 _BacklitColor;
            float _BumpScale;
            float _UsePackedMetallic;
            float _Metallic;
            float _Shininess;
            float _SpecularIntensity;
            float _DiffuseWrap;
            float _AmbientBoost;
            float _RimPower;
            float _RimIntensity;
            float _BacklitIntensity;
            float _WindSpeed;
            float _WindStrength;
            float _WindHeightStart;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap);
        SAMPLER(sampler_BumpMap);
        TEXTURE2D(_MetallicSmoothnessMap);
        SAMPLER(sampler_MetallicSmoothnessMap);

        float3 ComputeFoliageWind(float3 posOS, float3 posWSOrigin)
        {
            float heightMask = smoothstep(_WindHeightStart, _WindHeightStart + 1.4, posOS.y);
            float phase = posWSOrigin.x * 0.73 + posWSOrigin.z * 0.57 + posOS.x * 0.9 + posOS.z * 0.85;
            float t = _Time.y * _WindSpeed;
            float swayMain = sin(t + phase);
            float swayGust = sin(t * 1.73 + phase * 1.45 + posOS.y * 1.6) * 0.42;
            float flutter = cos(t * 3.1 + posOS.x * 4.2 + posOS.z * 3.8 + phase) * 0.18;
            float dispX = (swayMain + swayGust) * _WindStrength * heightMask;
            float dispZ = (cos(t * 0.87 + phase * 1.15) * 0.75 + flutter) * _WindStrength * heightMask;
            float dispY = -abs(dispX + dispZ) * 0.14 * heightMask;
            return posOS + float3(dispX, dispY, dispZ);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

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
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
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
                float localHeight : TEXCOORD5;
                half fogFactor : TEXCOORD6;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 posWSOrigin = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float3 windOS = ComputeFoliageWind(IN.positionOS.xyz, posWSOrigin);

                VertexPositionInputs posInputs = GetVertexPositionInputs(windOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.tangentWS = normInputs.tangentWS;
                OUT.bitangentWS = normInputs.bitangentWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.localHeight = max(0.0, IN.positionOS.y);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half3 EvaluateFoliageLight(Light light, half3 N, half3 V, half3 albedo, half3 specTint, half shininess, half wrap, half aoDirect)
            {
                half3 L = normalize(light.direction);
                half atten = light.distanceAttenuation * light.shadowAttenuation;
                half ndotlRaw = dot(N, L);
                half ndotlWrapped = saturate((ndotlRaw + wrap) / (1.0h + wrap));
                half3 diffuse = albedo * light.color * (ndotlWrapped * atten * aoDirect);

                half3 H = SafeNormalize(L + V);
                half ndoth = max(saturate(dot(N, H)), 1e-4h);
                half specGate = step(0.0h, ndotlRaw + wrap * 0.25h);
                half3 specular = specTint * light.color * (pow(ndoth, shininess) * atten * specGate);

                return diffuse + specular;
            }

            half4 frag(Varyings IN, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half faceSign = IS_FRONT_VFACE(facing, 1.0h, -1.0h);

                half3 worldN = normalize((half3)IN.normalWS);
                half tanLenSq = dot((half3)IN.tangentWS, (half3)IN.tangentWS);
                half bitanLenSq = dot((half3)IN.bitangentWS, (half3)IN.bitangentWS);
                half3 N = worldN;
                if (tanLenSq > 1e-4h && bitanLenSq > 1e-4h)
                {
                    half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), (half)_BumpScale);
                    half3x3 tbn = half3x3((half3)IN.tangentWS * rsqrt(tanLenSq), (half3)IN.bitangentWS * rsqrt(bitanLenSq), worldN);
                    N = normalize(mul(normalTS, tbn));
                }
                N *= faceSign;
                half3 V = normalize((half3)GetWorldSpaceViewDir(IN.positionWS));

                half tipMask = (half)saturate(smoothstep(0.08, 1.65, IN.localHeight) * 0.85 + 0.15 * saturate((float)N.y));
                half3 baseAlbedo = texCol.rgb * _BaseColor.rgb;
                half3 tipAlbedo = texCol.rgb * _TipColor.rgb;
                half3 albedo = lerp(baseAlbedo, tipAlbedo, tipMask * 0.72h);

                half4 packedMS = SAMPLE_TEXTURE2D(_MetallicSmoothnessMap, sampler_MetallicSmoothnessMap, IN.uv);
                half metallic = lerp((half)_Metallic, packedMS.r, (half)_UsePackedMetallic);
                half mapShininess = lerp(4.0h, 96.0h, packedMS.a);
                half shininess = lerp((half)_Shininess, mapShininess, (half)_UsePackedMetallic);
                half3 specTint = lerp(_SpecularColor.rgb * (half)_SpecularIntensity, albedo * (half)max(_SpecularIntensity, 0.35), metallic);
                half3 diffAlbedo = albedo * (1.0h - metallic * 0.65h);

                half aoIndirect = 1.0h;
                half aoDirect = 1.0h;
                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    half aoSample = SampleAmbientOcclusion(screenUV);
                    half aoFactor = saturate(aoSample + (1.0h - (half)_AmbientOcclusionParam.x));
                    aoIndirect = aoFactor;
                    aoDirect = lerp(1.0h, aoFactor, (half)_AmbientOcclusionParam.w);
                #endif

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                half3 mainL = normalize(mainLight.direction);
                half mainWrap = saturate((dot(N, mainL) + (half)_DiffuseWrap) / (1.0h + (half)_DiffuseWrap));
                half shadowMix = saturate(mainWrap * mainLight.shadowAttenuation);

                half3 shCol = SampleSH(N) * (half)_AmbientBoost;
                half shLum = max(dot(shCol, half3(0.299h, 0.587h, 0.114h)), 0.16h);
                half3 cooledShadow = lerp(shCol, _ShadowTint.rgb * (shLum * 1.45h), 0.68h);
                half3 ambient = diffAlbedo * lerp(cooledShadow, shCol, shadowMix) * aoIndirect;

                half3 totalLight = _EmissionColor.rgb + ambient;
                totalLight += EvaluateFoliageLight(mainLight, N, V, diffAlbedo, specTint, shininess, (half)_DiffuseWrap, aoDirect);

                half backlitView = pow(max(saturate(dot(V, -mainL)), 1e-4h), 3.0h);
                half backlitWrap = saturate(dot(-N, mainL) * 0.5h + 0.5h);
                half backlitShadow = lerp(0.35h, 1.0h, mainLight.shadowAttenuation);
                totalLight += _BacklitColor.rgb * (backlitView * (0.45h + 0.55h * backlitWrap) * (half)_BacklitIntensity * backlitShadow * mainLight.color);

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalizedScreenSpaceUV = screenUV;
                    #if USE_CLUSTER_LIGHT_LOOP
                        for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
                        {
                            Light dirLight = GetAdditionalLight(dirIndex, IN.positionWS, half4(1, 1, 1, 1));
                            totalLight += EvaluateFoliageLight(dirLight, N, V, diffAlbedo, specTint, shininess, (half)_DiffuseWrap, aoDirect);
                        }
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, half4(1, 1, 1, 1));
                        totalLight += EvaluateFoliageLight(addLight, N, V, diffAlbedo, specTint, shininess, (half)_DiffuseWrap, aoDirect);
                        half3 aL = normalize(addLight.direction);
                        half aBacklit = pow(max(saturate(dot(V, -aL)), 1e-4h), 3.0h) * addLight.distanceAttenuation * addLight.shadowAttenuation;
                        totalLight += _BacklitColor.rgb * (aBacklit * (half)_BacklitIntensity * 0.4h * addLight.color);
                    LIGHT_LOOP_END
                #endif

                half fresnel = pow(max(1.0h - saturate(dot(N, V)), 1e-4h), (half)_RimPower);
                totalLight += _RimColor.rgb * (fresnel * (half)_RimIntensity);

                return half4(MixFog(totalLight, IN.fogFactor), 1.0h);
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
            Cull Off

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

                float3 posWSOrigin = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float3 windOS = ComputeFoliageWind(IN.positionOS.xyz, posWSOrigin);
                float3 posWS = TransformObjectToWorld(windOS);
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
            Cull Off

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

                float3 posWSOrigin = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float3 windOS = ComputeFoliageWind(IN.positionOS.xyz, posWSOrigin);
                OUT.positionCS = TransformObjectToHClip(windOS);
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
            Cull Off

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

                float3 posWSOrigin = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float3 windOS = ComputeFoliageWind(IN.positionOS.xyz, posWSOrigin);
                OUT.positionCS = TransformObjectToHClip(windOS);
                OUT.normalWS = (half3)TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            void DepthNormalsFrag(
                DepthNormalsVar IN,
                FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC,
                out half4 outNormalWS : SV_Target0
                #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
                #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                half faceSign = IS_FRONT_VFACE(facing, 1.0h, -1.0h);
                half3 n = normalize(IN.normalWS) * faceSign;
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
