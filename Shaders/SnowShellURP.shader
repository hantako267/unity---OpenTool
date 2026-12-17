Shader "Winter/Cover/SnowShellURP"
{
    Properties
    {
        _SnowColor("Snow Color", Color) = (0.95, 0.97, 1, 1)
        _SnowAmount("Snow Amount", Range(0,1)) = 0.95
        _SnowThreshold("Snow Slope Threshold", Range(-0.5,1)) = 0.25
        _SnowSoftness("Snow Edge Softness", Range(0.01,0.6)) = 0.2
        _SnowNoiseScale("Snow Noise Scale", Float) = 2.0
        _SnowNoiseStrength("Snow Noise Strength", Range(0,1)) = 0.3
        _ShellOffset("Shell Offset", Float) = 0.01
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        LOD 300

        Pass
        {
            Name "SnowShell"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back
            Offset -1, -1

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SnowColor;
                half _SnowAmount;
                half _SnowThreshold;
                half _SnowSoftness;
                half _SnowNoiseScale;
                half _SnowNoiseStrength;
                half _ShellOffset;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 nWS = TransformObjectToWorldNormal(IN.normalOS);
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz) + nWS * _ShellOffset;
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = nWS;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 nWS = normalize(IN.normalWS);

                float2 p = IN.positionWS.xz * _SnowNoiseScale;
                float n = ValueNoise2(p) * 0.6 + ValueNoise2(p * 2.7 + 13.1) * 0.4;

                half up = nWS.y + (n - 0.5) * _SnowNoiseStrength;
                half snowMask = smoothstep(_SnowThreshold - _SnowSoftness, _SnowThreshold + _SnowSoftness, up);
                snowMask *= _SnowAmount;

                if (snowMask < 0.01) discard;

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half nl = saturate(dot(nWS, mainLight.direction));
                half3 ambient = SampleSH(nWS);
                half3 lit = _SnowColor.rgb * (ambient + mainLight.color * (nl * mainLight.shadowAttenuation));

                return half4(lit, snowMask);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
