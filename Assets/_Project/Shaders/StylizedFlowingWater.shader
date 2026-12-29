Shader "ForestDecor/StylizedFlowingWater"
{
    Properties
    {
        _BaseColor ("Water Color", Color) = (0.36, 0.72, 0.92, 0.62)
        _CrestColor ("Crest Color", Color) = (0.86, 0.97, 1.0, 1.0)
        _FlowSpeed ("Flow Speed", Range(0.05, 3.0)) = 0.75
        _WaveScale ("Wave Scale", Range(0.2, 4.0)) = 1.1
        _WaveHeight ("Wave Height", Range(0.0, 0.15)) = 0.028
        _RippleStrength ("Ripple Strength", Range(0.0, 1.0)) = 0.55
        _FlowTime ("Flow Time", Float) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _CrestColor;
                float _FlowSpeed;
                float _WaveScale;
                float _WaveHeight;
                float _RippleStrength;
                float _FlowTime;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            float WaveField(float2 p, float t)
            {
                float a = sin(p.x * 2.1 + p.y * 0.7 - t * 1.9);
                float b = sin(p.y * 2.9 - p.x * 0.5 - t * 1.4);
                float c = sin((p.x + p.y) * 4.3 - t * 2.7);
                return a * 0.5 + b * 0.35 + c * 0.15;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float t = _FlowTime * _FlowSpeed;
                float w = WaveField(posWS.xz * _WaveScale, t);
                posWS.y += w * _WaveHeight;
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _FlowTime * _FlowSpeed;
                float2 p = IN.positionWS.xz * _WaveScale;
                float w = WaveField(p, t);
                float ripple = w * 0.5 + 0.5;
                float crest = smoothstep(0.62, 0.95, ripple);
                float streak = smoothstep(0.78, 0.99,
                    sin(p.x * 3.6 + p.y * 1.1 - t * 2.8) * 0.5 + 0.5);
                float highlight = saturate(crest * _RippleStrength + streak * 0.22);
                float3 col = lerp(_BaseColor.rgb, _CrestColor.rgb, highlight);
                float alpha = saturate(_BaseColor.a + crest * 0.14);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
