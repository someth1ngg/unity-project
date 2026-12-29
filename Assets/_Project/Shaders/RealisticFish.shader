Shader "ForestDecor/RealisticFish"
{
    Properties
    {
        _BaseColor ("Body Color", Color) = (0.95, 0.38, 0.14, 1.0)
        _BellyColor ("Belly Color", Color) = (1.0, 0.94, 0.85, 1.0)
        _ScaleTex ("Scale Pattern", 2D) = "white" {}
        _SwimTime ("Swim Time", Float) = 0.0
        _SwimPhase ("Swim Phase", Float) = 0.0
        _SwimFreq ("Tail Frequency", Float) = 7.0
        _SwimAmplitude ("Tail Amplitude", Float) = 0.085
        _ScaleStrength ("Scale Detail", Range(0.0, 1.0)) = 0.45
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite On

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
                float4 _BellyColor;
                float _SwimTime;
                float _SwimPhase;
                float _SwimFreq;
                float _SwimAmplitude;
                float _ScaleStrength;
            CBUFFER_END

            TEXTURE2D(_ScaleTex);
            SAMPLER(sampler_ScaleTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 color : COLOR;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 pos = IN.positionOS.xyz;

                // Travelling sine wave along the body: head steady, tail swings most.
                float tailFactor = saturate((0.42 - pos.z) / 0.95);
                float wave = sin(_SwimTime * _SwimFreq + _SwimPhase + pos.z * 3.8);
                pos.x += wave * tailFactor * tailFactor * _SwimAmplitude;

                float3 posWS = TransformObjectToWorld(pos);
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 L = normalize(float3(0.45, 0.82, 0.36));
                float3 V = normalize(_WorldSpaceCameraPos - IN.positionWS);
                float3 H = normalize(L + V);

                float ndl = max(dot(N, L), 0.0);
                float spec = pow(max(dot(N, H), 0.0), 42.0) * 0.38;
                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.0) * 0.16;

                float4 scaleSample = SAMPLE_TEXTURE2D(_ScaleTex, sampler_ScaleTex, IN.uv * float2(3.0, 6.0));
                float scaleMod = lerp(1.0, scaleSample.r, _ScaleStrength);

                float bellyMask = saturate(IN.color.r);
                float3 base = lerp(_BaseColor.rgb * IN.color.g, _BellyColor.rgb, bellyMask);
                float3 rim = float3(spec + fresnel, spec + fresnel, spec + fresnel);
                float3 col = base * scaleMod * (0.58 + 0.62 * ndl) + rim;

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
