Shader "AlchemyForest/GroundRingAura"
{
    Properties
    {
        [HDR] [MainColor] _BaseColor ("Ring Color", Color) = (0.25, 0.90, 1.0, 0.88)
        _InnerAlpha ("Inner Fill Alpha", Range(0, 1)) = 0.16
        _RimWidth ("Rim Width", Range(0.01, 0.35)) = 0.085
        _RingRadius ("Ring Radius", Range(0.1, 0.5)) = 0.45
        _PulseSpeed ("Pulse Speed", Range(0, 10)) = 2.6
        _DashCount ("Dash Count", Range(0, 32)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _InnerAlpha;
                float _RimWidth;
                float _RingRadius;
                float _PulseSpeed;
                float _DashCount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half fogFactor : TEXCOORD1;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = IN.uv - 0.5;
                float r = length(centered);
                float safeX = centered.x >= 0.0 ? max(centered.x, 1e-6) : min(centered.x, -1e-6);
                float angle = atan2(centered.y, safeX);
                float aa = max(fwidth(r), 0.0025);

                float edgeSafety = 1.0 - smoothstep(0.475, 0.498, r);
                float outerEnd = min(_RingRadius, 0.492);
                float innerStart = max(0.0, outerEnd - _RimWidth);

                float insideMask = 1.0 - smoothstep(outerEnd - aa, outerEnd + aa, r);
                float rimInnerMask = smoothstep(innerStart - aa, innerStart + aa, r);
                float rimBand = rimInnerMask * insideMask;

                float dashN = max(1.0, floor(_DashCount + 0.5));
                float dashWave = cos((angle + _Time.y * 0.35) * dashN);
                float dashAA = max(fwidth(dashWave), 0.08);
                float dashPattern = smoothstep(-dashAA, dashAA, dashWave - 0.06);
                float hasDashes = step(1.0, _DashCount);
                float dashMask = lerp(1.0, dashPattern, hasDashes);

                float pulse = 0.86 + 0.14 * sin(_Time.y * _PulseSpeed);
                float rippleT = frac(_Time.y * max(_PulseSpeed * 0.32, 0.0001)) * step(0.001, _PulseSpeed);
                float rippleRadius = rippleT * outerEnd;
                float rippleWidth = max(_RimWidth * 0.85, 0.032);
                float d = (r - rippleRadius) / max(rippleWidth, 1e-4);
                float rippleWave = exp(-(d * d)) * (1.0 - rippleT) * insideMask * step(0.001, _PulseSpeed);

                float radialGrad = lerp(0.55, 1.0, saturate(r / max(outerEnd, 0.001)));
                float innerFill = insideMask * radialGrad * _InnerAlpha * pulse;
                float rimAlpha = rimBand * dashMask * (0.92 + 0.14 * sin(_Time.y * _PulseSpeed));
                float rippleAlpha = rippleWave * max(_InnerAlpha * 1.75, 0.24);

                float totalMask = saturate(max(rimAlpha, innerFill + rippleAlpha)) * edgeSafety;
                half3 finalRgb = _BaseColor.rgb * (half)(1.0 + rimBand * 0.22 + rippleWave * 0.35);
                finalRgb = MixFog(finalRgb, IN.fogFactor);
                half finalAlpha = saturate(_BaseColor.a * (half)totalMask);
                return half4(finalRgb, finalAlpha);
            }
            ENDHLSL
        }
    }
}
