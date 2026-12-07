Shader "AlchemyForest/SunlitGradientSky"
{
    Properties
    {
        _TopColor ("Sky Zenith Color", Color) = (0.37, 0.66, 0.80, 1)
        _HorizonColor ("Horizon Mist Color", Color) = (0.88, 0.95, 0.85, 1)
        _GroundColor ("Ground Bounce Color", Color) = (0.17, 0.29, 0.16, 1)
        _SunColor ("Sun Core Color", Color) = (1.0, 0.95, 0.78, 1)
        _SunDirection ("Sun Direction", Vector) = (0.48, 0.56, 0.67, 0)
        _SunSize ("Sun Disc Size", Range(0.01, 0.25)) = 0.055
        _SunHaloIntensity ("Sun Halo Intensity", Range(0, 2)) = 0.65
        _NightFactor ("Night Weight", Range(0, 1)) = 0.0
        _MoonDirection ("Moon Direction", Vector) = (-0.42, 0.46, 0.78, 0)
        _MoonColor ("Moon Color", Color) = (0.86, 0.92, 1.0, 1)
        _CloudColor ("Cloud Color", Color) = (1.0, 0.96, 0.90, 0.55)
        _StarIntensity ("Star Intensity", Range(0, 2)) = 0.90
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _SunColor;
                float4 _SunDirection;
                float _SunSize;
                float _SunHaloIntensity;
                float _NightFactor;
                float4 _MoonDirection;
                half4 _MoonColor;
                half4 _CloudColor;
                float _StarIntensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash31(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float3 Hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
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

            float Fbm3(float3 p)
            {
                float sum = 0.0;
                float amp = 0.54;
                sum += ValueNoise3D(p) * amp;
                p = p * 2.07 + float3(13.1, 7.7, 5.3);
                amp *= 0.5;
                sum += ValueNoise3D(p) * amp;
                p = p * 2.11 + float3(4.9, 17.3, 9.1);
                amp *= 0.5;
                sum += ValueNoise3D(p) * amp;
                return sum;
            }

            half3 EvaluateStarLayer(float3 dir, float scale, float densityThreshold, float radius, float timeVal)
            {
                float3 p = dir * scale;
                float3 cell = floor(p);
                float3 local = frac(p);
                float3 jitter = 0.25 + 0.5 * Hash33(cell);
                float dist = length(local - jitter);
                float spawn = step(densityThreshold, Hash31(cell + float3(17.3, 41.7, 9.2)));
                float core = 1.0 - smoothstep(radius * 0.25, radius, dist);
                float twinklePhase = Hash31(cell + float3(3.7, 19.1, 27.9)) * 6.28318;
                float twinkleSpeed = 1.6 + Hash31(cell + float3(11.3, 5.9, 13.7)) * 3.0;
                float twinkle = 0.72 + 0.28 * sin(timeVal * twinkleSpeed + twinklePhase);
                float huePick = Hash31(cell + float3(29.4, 7.1, 15.8));
                half3 tint = lerp(half3(0.80h, 0.89h, 1.0h), half3(1.0h, 0.92h, 0.78h), (half)huePick);
                return tint * (half)(spawn * core * twinkle);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 dir = normalize(IN.dirWS);
                float h = dir.y;
                half3 skyUpper = lerp(_HorizonColor.rgb, _TopColor.rgb, (half)pow(max(saturate(h * 2.4), 1e-4), 0.50));
                half3 skyLower = lerp(_HorizonColor.rgb, _GroundColor.rgb, (half)pow(max(saturate(-h * 2.2), 1e-4), 0.7));
                half3 col = h >= 0.0 ? skyUpper : skyLower;

                float night = saturate(_NightFactor);

                float3 sunDir = length(_SunDirection.xyz) > 1e-4 ? normalize(_SunDirection.xyz) : float3(0.48, 0.56, 0.67);
                float sunHoriz = smoothstep(-0.08, 0.14, sunDir.y);
                float sunDiscVis = sunHoriz * saturate(1.0 - night * 1.25);
                float sunHaloVis = sunHoriz * (1.0 - night * 0.85);
                float sunDot = saturate(dot(dir, sunDir));
                float sunAngle = acos(clamp(sunDot, -1.0, 1.0));
                float sunDisc = 1.0 - smoothstep(_SunSize * 0.72, _SunSize, sunAngle);
                float sunHalo = pow(max(sunDot, 1e-4), 14.0) * _SunHaloIntensity;
                col += _SunColor.rgb * (half)(sunDisc * 1.45 * sunDiscVis + sunHalo * sunHaloVis);

                float3 moonDir = length(_MoonDirection.xyz) > 1e-4 ? normalize(_MoonDirection.xyz) : float3(-0.42, 0.46, 0.78);
                float moonVis = night * smoothstep(-0.05, 0.15, moonDir.y);
                float moonDot = saturate(dot(dir, moonDir));
                float moonAngle = acos(clamp(moonDot, -1.0, 1.0));
                float moonRadius = 0.044;
                float moonDisc = 1.0 - smoothstep(moonRadius * 0.85, moonRadius, moonAngle);
                float3 upRef = abs(moonDir.y) < 0.99 ? float3(0.0, 1.0, 0.0) : float3(1.0, 0.0, 0.0);
                float3 moonRight = normalize(cross(upRef, moonDir));
                float3 moonUp = cross(moonDir, moonRight);
                float2 moonUV = float2(dot(dir, moonRight), dot(dir, moonUp)) / moonRadius;
                float mare = ValueNoise3D(float3(moonUV * 2.3, 1.7));
                float mareShade = lerp(0.84, 1.04, smoothstep(0.32, 0.68, mare));
                float phaseShade = lerp(0.18, 1.0, smoothstep(-0.38, 0.48, moonUV.x * 0.78 + moonUV.y * 0.34 + 0.28));
                float moonHalo = pow(max(moonDot, 1e-4), 22.0) * 0.42 + pow(max(moonDot, 1e-4), 5.5) * 0.10;
                col += _MoonColor.rgb * (half)(moonVis * (moonDisc * mareShade * phaseShade * 1.35 + moonHalo));

                float starVis = night * _StarIntensity * smoothstep(0.02, 0.28, h) * (1.0 - moonDisc * moonVis);
                half3 stars = EvaluateStarLayer(dir, 68.0, 0.88, 0.095, _Time.y)
                    + EvaluateStarLayer(dir, 124.0, 0.80, 0.085, _Time.y) * 0.55h;
                col += stars * (half)starVis;

                float cloudProjY = max(dir.y, 0.14);
                float2 cloudUV = dir.xz / cloudProjY;
                float cloudHorizMask = smoothstep(0.01, 0.22, dir.y);
                float2 drift1 = cloudUV * 0.32 + float2(_Time.y * 0.006, _Time.y * 0.0025);
                float2 drift2 = cloudUV * 0.68 + float2(_Time.y * 0.012, -_Time.y * 0.0035);
                float c1 = Fbm3(float3(drift1, 0.4));
                float c2 = Fbm3(float3(drift2, 2.1));
                float cloudField = c1 * 0.68 + c2 * 0.32;
                float cloudMask = smoothstep(0.48, 0.77, cloudField) * cloudHorizMask * saturate(_CloudColor.a);

                half3 cloudBase = lerp(_CloudColor.rgb, _HorizonColor.rgb * 1.08h + _MoonColor.rgb * 0.22h, (half)(night * 0.78));
                half3 cloudUnder = lerp(_HorizonColor.rgb, _TopColor.rgb, 0.45h);
                half3 cloudCol = lerp(cloudUnder, cloudBase, (half)smoothstep(0.42, 0.78, c1));
                cloudCol += _SunColor.rgb * (half)(pow(max(sunDot, 1e-4), 4.0) * sunHaloVis * 0.48);
                cloudCol += _MoonColor.rgb * (half)(pow(max(moonDot, 1e-4), 6.0) * moonVis * 0.32);
                cloudCol = lerp(_HorizonColor.rgb, cloudCol, (half)smoothstep(0.02, 0.28, dir.y));

                col = lerp(col, cloudCol, (half)(cloudMask * 0.80));
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
