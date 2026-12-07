Shader "AlchemyForest/SlashArcVfx"
{
    Properties
    {
        [HDR] [MainColor] _BaseColor ("Arc Color", Color) = (0.55, 1.25, 1.5, 1)
        _Progress ("Swipe Progress", Range(0, 1)) = 0.25
        _ArcWidth ("Arc Thickness", Range(0.02, 0.45)) = 0.22
        _Flip ("Flip Horizontal", Range(0, 1)) = 0.0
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
            Name "ForwardAdditive"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Progress;
                float _ArcWidth;
                float _Flip;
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

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;
                if (_Flip > 0.5)
                {
                    uv.x = 1.0 - uv.x;
                }
                float2 q = float2((uv.x - 0.5) * 2.0, (uv.y - 0.14) * 1.35);
                float r = length(q);
                float safeY = q.y >= 0.0 ? max(q.y, 1e-6) : min(q.y, -1e-6);
                float ang = atan2(q.x, safeY);
                float arcPos = saturate(ang / 3.14159265 + 0.5);

                float prog = saturate(_Progress);
                float fadeIn = smoothstep(0.0, 0.06, prog + 0.02);
                float fadeOut = 1.0 - smoothstep(0.72, 1.0, prog);

                float head = lerp(0.28, 1.14, smoothstep(0.0, 0.68, prog));
                float tail = lerp(-0.12, 0.96, smoothstep(0.14, 1.0, prog));
                float span = max(head - tail, 0.001);
                float localU = saturate((arcPos - tail) / span);

                float headMask = 1.0 - smoothstep(head - 0.06, head + 0.015, arcPos);
                float tailBase = smoothstep(tail, tail + span * 0.58, arcPos);
                float tailMask = pow(max(tailBase, 1e-4), 1.25) * saturate(tailBase * 1000.0);

                float crescentProfile = pow(max(sin(saturate(localU) * 3.14159265), 1e-4), 0.72) * lerp(0.08, 1.0, pow(max(localU, 1e-4), 0.7));
                float thickness = max(_ArcWidth * crescentProfile, 0.0015);
                float outerR = 0.82;
                float innerR = outerR - thickness * 1.85;

                float outerEdge = 1.0 - smoothstep(outerR - 0.028, outerR + 0.015, r);
                float innerEdge = smoothstep(innerR - 0.04, innerR + 0.015, r);
                float arcAngleMask = smoothstep(-1.52, -1.14, ang) * (1.0 - smoothstep(1.14, 1.52, ang)) * smoothstep(-0.02, 0.12, q.y);

                float quadEdgeX = smoothstep(0.0, 0.075, uv.x) * (1.0 - smoothstep(0.925, 1.0, uv.x));
                float quadEdgeY = smoothstep(0.0, 0.075, uv.y) * (1.0 - smoothstep(0.925, 1.0, uv.y));
                float quadMask = quadEdgeX * quadEdgeY;

                float bandMask = outerEdge * innerEdge * arcAngleMask * headMask * tailMask * quadMask * fadeIn * fadeOut;
                float coreStreak = exp(-abs(r - (outerR - thickness * 0.42)) / max(thickness * 0.45, 0.014)) * bandMask;

                half3 finalCol = _BaseColor.rgb * (half)(bandMask * (1.05 + coreStreak * 1.45));
                half finalAlpha = saturate(_BaseColor.a * (half)(bandMask * (0.78 + coreStreak * 0.45)));
                return half4(finalCol, finalAlpha);
            }
            ENDHLSL
        }
    }
}
