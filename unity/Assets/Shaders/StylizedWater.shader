Shader "AlchemyForest/StylizedWater"
{
    Properties
    {
        _ShallowColor ("Shallow Water Color", Color) = (0.28, 0.78, 0.76, 0.72)
        _DeepColor ("Deep Water Color", Color) = (0.09, 0.34, 0.46, 0.94)
        _FoamColor ("Shore Foam Color", Color) = (0.94, 0.98, 1.0, 1.0)
        _ReflectionColor ("Sky Reflection Tint", Color) = (0.70, 0.88, 0.98, 1.0)
        _DepthRange ("Water Depth Distance", Range(0.2, 6.0)) = 1.65
        _FoamDepth ("Shore Foam Width", Range(0.02, 1.5)) = 0.38
        _FoamCutoff ("Foam Sharpness", Range(0.1, 1.0)) = 0.52
        _WaveSpeed ("Wave & Flow Speed", Range(0.0, 4.0)) = 0.85
        _WaveAmp ("Vertex Ripple Height", Range(0.0, 0.12)) = 0.024
        _FlowDir ("Flow Direction XY", Vector) = (0.75, -0.45, 0, 0)
        _RefractionStrength ("Refraction Strength", Range(0.0, 0.08)) = 0.022
        _SpecPower ("Sun Sparkle Power", Range(8.0, 128.0)) = 56.0
        _SpecIntensity ("Sun Sparkle Intensity", Range(0.0, 2.5)) = 0.95
        _Transparency ("Global Opacity", Range(0.1, 1.0)) = 0.92
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _ShallowColor;
            half4 _DeepColor;
            half4 _FoamColor;
            half4 _ReflectionColor;
            float _DepthRange;
            float _FoamDepth;
            float _FoamCutoff;
            float _WaveSpeed;
            float _WaveAmp;
            float4 _FlowDir;
            float _RefractionStrength;
            float _SpecPower;
            float _SpecIntensity;
            float _Transparency;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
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
                float2 uv : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float3 posWS : TEXCOORD2;
                float3 normalWS : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float WaterHash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.53);
                return frac(p.x * p.y);
            }

            float2 WaterHash22(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.xx + p3.yz) * p3.zy);
            }

            float QuinticNoise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
                float a = WaterHash21(i);
                float b = WaterHash21(i + float2(1.0, 0.0));
                float c = WaterHash21(i + float2(0.0, 1.0));
                float d = WaterHash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float CellularFoam2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float minDist = 1.0;
                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 neighbor = float2((float)x, (float)y);
                        float2 cellPt = WaterHash22(i + neighbor);
                        float2 diff = neighbor + cellPt - f;
                        minDist = min(minDist, dot(diff, diff));
                    }
                }
                return saturate(sqrt(minDist));
            }

            float EvalRippleHeight(float2 p)
            {
                float a = QuinticNoise2D(p);
                float2 rp = float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8) * 1.93 + float2(5.2, 1.3);
                float b = QuinticNoise2D(rp);
                return a * 0.62 + b * 0.38;
            }

            float ComputeSceneEyeDepth(float rawDepth)
            {
                float perspDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                #if UNITY_REVERSED_Z
                    float orthoRaw = 1.0 - rawDepth;
                #else
                    float orthoRaw = rawDepth;
                #endif
                float orthoDepth = lerp(_ProjectionParams.y, _ProjectionParams.z, orthoRaw);
                return lerp(perspDepth, orthoDepth, unity_OrthoParams.w);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                float3 baseWS = TransformObjectToWorld(IN.positionOS.xyz);
                float flowLen = length(_FlowDir.xy);
                float2 flowDir = flowLen > 0.0001 ? (_FlowDir.xy / flowLen) : float2(0.0, 1.0);
                float2 orthoDir = float2(-flowDir.y, flowDir.x);

                float t = _Time.y * _WaveSpeed;
                float wave1 = sin(dot(baseWS.xz, flowDir) * 2.4 - t * 2.2);
                float wave2 = cos(dot(baseWS.xz, orthoDir) * 3.1 + t * 1.75);
                float3 posOS = IN.positionOS.xyz;
                posOS.y += (wave1 * 0.6 + wave2 * 0.4) * _WaveAmp;

                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.posWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.screenPos = ComputeScreenPos(posInputs.positionCS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float2 screenUV = IN.screenPos.xy / max(IN.screenPos.w, 0.0001);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = ComputeSceneEyeDepth(rawDepth);
                float surfaceEyeDepth = lerp(IN.screenPos.w, -TransformWorldToView(IN.posWS).z, unity_OrthoParams.w);
                float waterDepth = max(0.0, sceneEyeDepth - surfaceEyeDepth);

                float flowLen = length(_FlowDir.xy);
                float2 flowDir = flowLen > 0.0001 ? (_FlowDir.xy / flowLen) : float2(0.0, 1.0);
                float2 orthoDir = float2(-flowDir.y, flowDir.x);
                float flowTime = _Time.y * _WaveSpeed;

                float2 p1 = IN.posWS.xz * 1.15 - flowDir * (flowTime * 1.35);
                float2 p2 = float2(IN.posWS.x * 0.8 - IN.posWS.z * 0.6, IN.posWS.x * 0.6 + IN.posWS.z * 0.8) * 1.85 + (orthoDir * 0.55 - flowDir * 0.83) * (flowTime * 1.05);

                float eps = 0.08;
                float h1 = EvalRippleHeight(p1);
                float h1x = EvalRippleHeight(p1 + float2(eps, 0.0));
                float h1z = EvalRippleHeight(p1 + float2(0.0, eps));

                float h2 = EvalRippleHeight(p2);
                float h2x = EvalRippleHeight(p2 + float2(eps, 0.0));
                float h2z = EvalRippleHeight(p2 + float2(0.0, eps));

                float2 rippleGrad = (float2(h1x - h1, h1z - h1) + float2(h2x - h2, h2z - h2) * 0.72) / eps;
                half3 baseN = normalize((half3)IN.normalWS);
                half3 perturbedNormalWS = normalize(baseN + half3((half)(-rippleGrad.x * 0.22), 0.0h, (half)(-rippleGrad.y * 0.22)));

                float2 refractUV = clamp(screenUV + (float2)perturbedNormalWS.xz * (_RefractionStrength * saturate(waterDepth * 1.5)), 0.002, 0.998);
                float refractRawDepth = SampleSceneDepth(refractUV);
                float refractSceneDepth = ComputeSceneEyeDepth(refractRawDepth);
                float refractValid = step(surfaceEyeDepth, refractSceneDepth);
                float2 safeRefractUV = lerp(screenUV, refractUV, refractValid);
                float sampleDepth = lerp(waterDepth, max(0.0, refractSceneDepth - surfaceEyeDepth), refractValid);

                half3 underwaterCol = (half3)SampleSceneColor(safeRefractUV);

                half depthAtten = (half)exp(-sampleDepth / max(_DepthRange, 0.05));
                half shallowBlend = saturate((1.0h - depthAtten) * 1.45h + 0.16h) * _ShallowColor.a;
                half3 shallowWater = lerp(underwaterCol, _ShallowColor.rgb, shallowBlend);
                half deepBlend = (1.0h - smoothstep(0.08h, 0.68h, depthAtten)) * _DeepColor.a;
                half3 bodyCol = lerp(shallowWater, _DeepColor.rgb, deepBlend);

                float2 foamUV = IN.posWS.xz * 2.25 - flowDir * (flowTime * 0.95) + (float2)perturbedNormalWS.xz * 0.35;
                float cellA = CellularFoam2D(foamUV);
                float cellB = CellularFoam2D(foamUV * 1.72 + float2(7.3, -4.1) + orthoDir * (flowTime * 0.35));
                float foamNoise = saturate(cellA * 0.65 + cellB * 0.35);

                float shoreRatio = 1.0 - saturate(waterDepth / max(_FoamDepth, 0.01));
                float shoreRipple = 0.08 * sin(waterDepth * 16.0 - flowTime * 3.4);
                float shoreBand = saturate(shoreRatio + shoreRipple * shoreRatio);
                float foamThresh = lerp(1.04, _FoamCutoff * 0.85, shoreBand);
                float shoreFoam = smoothstep(foamThresh - 0.045, foamThresh + 0.045, foamNoise + shoreBand * 0.56) * smoothstep(0.0, 0.025, waterDepth);
                float contactFoam = (1.0 - smoothstep(0.015, 0.11, waterDepth)) * smoothstep(0.28, 0.48, foamNoise + 0.25) * smoothstep(0.0, 0.015, waterDepth);
                float streamRipples = smoothstep(0.84, 0.93, foamNoise) * (1.0 - shoreBand) * 0.32 * smoothstep(0.04, 0.16, waterDepth);
                half totalFoam = (half)saturate(max(shoreFoam, contactFoam) + streamRipples);

                half3 viewDirWS = normalize((half3)GetWorldSpaceViewDir(IN.posWS));
                half fresnel = pow(max(1.0h - saturate(dot(perturbedNormalWS, viewDirWS)), 1e-4h), 4.0h);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.posWS));
                half3 mainL = normalize(mainLight.direction);
                half3 mainH = SafeNormalize(mainL + viewDirWS);
                half mainNdoth = max(saturate(dot(perturbedNormalWS, mainH)), 1e-4h);
                half sunSparkle = pow(mainNdoth, (half)_SpecPower) * (half)_SpecIntensity * mainLight.shadowAttenuation;
                half sunGlint = smoothstep(0.65h, 0.85h, pow(mainNdoth, (half)_SpecPower * 1.25h)) * 0.35h * (half)_SpecIntensity * mainLight.shadowAttenuation;

                half3 waterCol = lerp(bodyCol, _ReflectionColor.rgb, fresnel * 0.48h);
                waterCol += mainLight.color * (sunSparkle + sunGlint);

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = IN.posWS;
                    inputData.normalizedScreenSpaceUV = screenUV;
                    half addSpecPower = max((half)_SpecPower * 0.65h, 12.0h);
                    #if USE_CLUSTER_LIGHT_LOOP
                        for (uint dirIndex = 0; dirIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); dirIndex++)
                        {
                            Light dirLight = GetAdditionalLight(dirIndex, IN.posWS, half4(1, 1, 1, 1));
                            half3 dL = normalize(dirLight.direction);
                            half3 dH = SafeNormalize(dL + viewDirWS);
                            half dAtten = dirLight.distanceAttenuation * dirLight.shadowAttenuation;
                            half dSpec = pow(max(saturate(dot(perturbedNormalWS, dH)), 1e-4h), addSpecPower) * (half)_SpecIntensity * 0.55h;
                            waterCol += dirLight.color * (dSpec * dAtten);
                        }
                    #endif
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Light addLight = GetAdditionalLight(lightIndex, IN.posWS, half4(1, 1, 1, 1));
                        half3 aL = normalize(addLight.direction);
                        half3 aH = SafeNormalize(aL + viewDirWS);
                        half aAtten = addLight.distanceAttenuation * addLight.shadowAttenuation;
                        half aSpec = pow(max(saturate(dot(perturbedNormalWS, aH)), 1e-4h), addSpecPower) * (half)_SpecIntensity * 0.55h;
                        waterCol += addLight.color * (aSpec * aAtten);
                    LIGHT_LOOP_END
                #endif

                half3 foamLit = _FoamColor.rgb * (SampleSH(perturbedNormalWS) * 0.55h + mainLight.color * (0.45h + 0.55h * mainLight.shadowAttenuation));
                half3 finalRGB = lerp(waterCol, foamLit, totalFoam * _FoamColor.a);
                finalRGB = MixFog(finalRGB, IN.fogFactor);

                half shoreFade = (half)smoothstep(0.0, 0.08, waterDepth);
                half finalAlpha = saturate(max(shoreFade * (half)_Transparency, totalFoam * _FoamColor.a * shoreFade));

                return half4(finalRGB, finalAlpha);
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/Unlit"
}
