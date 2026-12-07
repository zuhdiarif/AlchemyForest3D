Shader "AlchemyForest/EnemyDissolve"
{
    Properties
    {
        _BaseColor ("Body Color", Color) = (0.36, 0.24, 0.64, 1)
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
        _FrostColor ("Frost Tint", Color) = (0.35, 0.85, 1.0, 1)
        _FrostAmount ("Frost Amount", Range(0, 1)) = 0.0
        _DissolveAmount ("Dissolve Amount", Range(0, 1)) = 0.0
        _EdgeWidth ("Dissolve Edge Width", Range(0.01, 0.25)) = 0.09
        [HDR] _EdgeColor ("Dissolve Edge Color", Color) = (0.45, 2.2, 2.6, 1)
        _NoiseScale ("Dissolve Noise Scale", Range(1, 24)) = 7.5
        _Shininess ("Specular Power", Range(2, 64)) = 20.0
        _RimColor ("Rim Color", Color) = (0.72, 0.42, 0.96, 1)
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
            half4 _EmissionColor;
            half4 _FrostColor;
            half4 _EdgeColor;
            half4 _RimColor;
            float _FrostAmount;
            float _DissolveAmount;
            float _EdgeWidth;
            float _NoiseScale;
            float _Shininess;
        CBUFFER_END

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

        float EvaluateDissolve(float3 posOS)
        {
            float n = ValueNoise3D(posOS * _NoiseScale) * 0.72 + ValueNoise3D(posOS * (_NoiseScale * 2.3)) * 0.28;
            float threshold = _DissolveAmount * 1.05 - 0.02;
            return n - threshold;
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.positionOS = IN.positionOS.xyz;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half3 EvaluateDissolveLight(Light light, half3 N, half3 V, half3 albedo, half3 specTint, half shininess, half specStrength, half aoDirect)
            {
                half3 L = normalize(light.direction);
                half atten = light.distanceAttenuation * light.shadowAttenuation;
                half ndotl = saturate((dot(N, L) + 0.35h) / 1.35h);
                half3 H = SafeNormalize(L + V);
                half spec = pow(max(saturate(dot(N, H)), 1e-4h), shininess) * specStrength;
                return albedo * light.color * ndotl * atten * aoDirect + specTint * light.color * spec * atten;
            }

            half4 frag(Varyings IN, FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float diff = EvaluateDissolve(IN.positionOS);
                clip(diff);

                half faceSign = IS_FRONT_VFACE(facing, 1.0h, -1.0h);
                half3 N = normalize((half3)IN.normalWS) * faceSign;
                half3 V = normalize((half3)GetWorldSpaceViewDir(IN.positionWS));
                half frost = saturate((half)_FrostAmount);
                half icyBoost = frost > 0.05h ? frost : 0.0h;
                half3 albedo = lerp(_BaseColor.rgb, _FrostColor.rgb, frost * 0.75h);

                half aoIndirect = 1.0h;
                half aoDirect = 1.0h;
                float2 screenUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    half aoSample = SampleAmbientOcclusion(screenUV);
                    half aoFactor = saturate(aoSample + (1.0h - (half)_AmbientOcclusionParam.x));
                    aoIndirect = aoFactor;
                    aoDirect = lerp(1.0h, aoFactor, (half)_AmbientOcclusionParam.w);
                #endif

                half shininess = lerp((half)_Shininess, max((half)_Shininess, 48.0h), icyBoost);
                half specStrength = 0.32h + icyBoost * 0.68h;
                half3 specTint = lerp(half3(1.0h, 1.0h, 1.0h), _FrostColor.rgb * 1.4h, icyBoost);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                half3 lit = albedo * SampleSH(N) * aoIndirect;
                lit += EvaluateDissolveLight(mainLight, N, V, albedo, specTint, shininess, specStrength, aoDirect);

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.positionWS;
                    inputData.normalizedScreenSpaceUV = screenUV;
                    #if USE_CLUSTER_LIGHT_LOOP
                        for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
                        {
                            Light dirLight = GetAdditionalLight(dirIndex, IN.positionWS, half4(1, 1, 1, 1));
                            lit += EvaluateDissolveLight(dirLight, N, V, albedo, specTint, shininess, specStrength, aoDirect);
                        }
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light addLight = GetAdditionalLight(lightIndex, IN.positionWS, half4(1, 1, 1, 1));
                        lit += EvaluateDissolveLight(addLight, N, V, albedo, specTint, shininess, specStrength, aoDirect);
                    LIGHT_LOOP_END
                #endif

                half rimPower = lerp(3.0h, 2.2h, icyBoost);
                half fresnel = pow(max(1.0h - saturate(dot(N, V)), 1e-4h), rimPower);
                half3 rimTint = lerp(_RimColor.rgb, _FrostColor.rgb * (1.0h + icyBoost * 0.45h), frost);
                lit += rimTint * fresnel * (0.45h + frost * 0.75h + icyBoost * 0.55h);
                lit += _EmissionColor.rgb * (1.0h - frost * 0.7h);

                float edgeMask = step(diff, _EdgeWidth) * step(0.001, _DissolveAmount);
                lit = lerp(lit, _EdgeColor.rgb, (half)edgeMask);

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
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttr
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct ShadowVar
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            ShadowVar ShadowVert(ShadowAttr IN)
            {
                ShadowVar OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirWS = normalize(_LightPosition - posWS);
                #else
                    float3 lightDirWS = _LightDirection;
                #endif
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDirWS));
                OUT.positionCS = ApplyShadowClamping(posCS);
                OUT.positionOS = IN.positionOS.xyz;
                return OUT;
            }

            half4 ShadowFrag(ShadowVar IN) : SV_Target
            {
                clip(EvaluateDissolve(IN.positionOS));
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

            struct DepthAttr
            {
                float4 positionOS : POSITION;
            };

            struct DepthVar
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            DepthVar DepthVert(DepthAttr IN)
            {
                DepthVar OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.positionOS = IN.positionOS.xyz;
                return OUT;
            }

            half4 DepthFrag(DepthVar IN) : SV_Target
            {
                clip(EvaluateDissolve(IN.positionOS));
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
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            struct DepthNormalsAttr
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct DepthNormalsVar
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            DepthNormalsVar DepthNormalsVert(DepthNormalsAttr IN)
            {
                DepthNormalsVar OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.positionOS = IN.positionOS.xyz;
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
                clip(EvaluateDissolve(IN.positionOS));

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
