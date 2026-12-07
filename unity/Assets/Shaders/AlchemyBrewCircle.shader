Shader "AlchemyForest/BrewCircleVfx"
{
    Properties
    {
        _PrimaryHue ("Primary Hue", Range(0, 1)) = 0.50
        _SecondaryHue ("Secondary Hue", Range(0, 1)) = 0.78
        _Intensity ("Glow Intensity", Range(0, 5)) = 1.65
        _Progress ("Reveal Progress", Range(0, 1)) = 1.0
        _PetalSymmetry ("Petal Symmetry", Range(3, 12)) = 8.0
        _SpinSpeed ("Spin Speed", Range(-6, 6)) = 1.4
        _RingMode ("Ring Mode", Range(0, 3)) = 0.0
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

            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _PrimaryHue;
                float _SecondaryHue;
                float _Intensity;
                float _Progress;
                float _PetalSymmetry;
                float _SpinSpeed;
                float _RingMode;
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
            };

            float3 AlchemyCircleHsvToRgb(float3 c)
            {
                float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
                float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.uv * 2.0 - 1.0;
                float r = length(p);
                float theta = atan2(p.y, p.x);

                float spin = _Time.y * _SpinSpeed;
                float chaosStep = step(2.5, _RingMode);
                float paradoxStep = step(1.5, _RingMode) * (1.0 - chaosStep);
                float dualStep = step(0.5, _RingMode) * (1.0 - step(1.5, _RingMode));

                float jitter = sin(theta * 17.0 + _Time.y * 9.0) * 0.045 * chaosStep;
                float waveRadius = 0.72 + 0.08 * sin(theta * _PetalSymmetry + spin * 2.2) + jitter;

                float outerRing = exp(-abs(r - waveRadius) * 28.0);
                float innerRadius = 0.44 + 0.05 * cos(theta * (_PetalSymmetry * 0.5) - spin * (1.8 + paradoxStep * 2.0));
                float innerRing = exp(-abs(r - innerRadius) * 32.0);
                float coreGlow = exp(-r * 3.8) * 0.45;

                float spokeAngle = theta + spin * (1.0 - 2.0 * paradoxStep);
                float spokes = pow(abs(sin(spokeAngle * (_PetalSymmetry * 0.5))), 6.0) * smoothstep(0.18, 0.45, r) * (1.0 - smoothstep(0.75, 0.98, r));

                float pattern = (outerRing + innerRing * (0.85 + dualStep * 0.35) + spokes * 0.65 + coreGlow);
                float radiusFade = 1.0 - smoothstep(0.88, 1.0, r);
                float revealMask = smoothstep(r - 0.15, r + 0.02, _Progress * 1.15);

                float3 colPrimary = AlchemyCircleHsvToRgb(float3(_PrimaryHue, 0.85, 1.0));
                float3 colSecondary = AlchemyCircleHsvToRgb(float3(_SecondaryHue, 0.88, 1.0));
                float blendFac = saturate(innerRing + paradoxStep * 0.5 * sin(theta * 4.0 - spin * 3.0) + 0.25);
                float3 finalCol = lerp(colPrimary, colSecondary, blendFac) * pattern * _Intensity;

                float alpha = saturate(pattern * radiusFade * revealMask);
                return half4((half3)finalCol, (half)alpha);
            }
            ENDHLSL
        }
    }
}
