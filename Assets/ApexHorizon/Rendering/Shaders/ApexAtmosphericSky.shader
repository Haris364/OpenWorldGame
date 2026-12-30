Shader "ApexHorizon/URP/AtmosphericSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.14, 0.38, 0.80, 1)
        _HorizonColor ("Horizon Color", Color) = (0.64, 0.80, 0.96, 1)
        _GroundColor ("Ground Haze Color", Color) = (0.28, 0.31, 0.35, 1)
        _SunColor ("Sun Disk Color", Color) = (2.8, 2.45, 1.95, 1)
        _SunHaloIntensity ("Mie Scattering Halo", Range(0, 2)) = 0.72
        _NightStars ("Night Star Intensity", Range(0, 1)) = 0.0
        _CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.42
        _CloudBrightness ("Cloud Brightness", Range(0.2, 1.8)) = 1.05
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _SunColor;
                half _SunHaloIntensity;
                half _NightStars;
                half _CloudCoverage;
                half _CloudBrightness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dirWS : TEXCOORD0; };

            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 uv)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbmClouds(float2 uv)
            {
                float v = 0.0;
                float a = 0.52;
                float2x2 rot = float2x2(0.80, -0.60, 0.60, 0.80);
                for (int i = 0; i < 4; i++)
                {
                    v += a * valueNoise(uv);
                    uv = mul(rot, uv) * 2.05 + float2(7.3, 4.1);
                    a *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dirWS);
                Light sun = GetMainLight();
                float3 sunDir = normalize(sun.direction);

                float up = dir.y;
                half3 sky = up >= 0.0
                    ? lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(saturate(up), 0.58))
                    : lerp(_HorizonColor.rgb, _GroundColor.rgb, pow(saturate(-up), 0.45));

                // Mie forward-scattering horizon glow & HDR sun disk
                float sunCos = saturate(dot(dir, sunDir));
                float dayMask = saturate(sunDir.y * 3.8 + 0.28);
                half mieHalo = pow(sunCos, 12.0) * 0.36 * _SunHaloIntensity;
                half sunDisk = smoothstep(0.9983, 0.9994, sunCos);
                sky += _SunColor.rgb * (mieHalo + sunDisk * 2.0) * dayMask;

                // Natural drifting procedural cumulus cloud layer above horizon
                if (up > 0.03 && _CloudCoverage > 0.02)
                {
                    float2 cloudUV = dir.xz / (up + 0.18) * 1.15 + float2(_Time.y * 0.008, _Time.y * 0.003);
                    float n = fbmClouds(cloudUV);
                    float threshold = lerp(0.74, 0.34, _CloudCoverage);
                    float cloudMask = smoothstep(threshold, threshold + 0.24, n);
                    float horizonFade = smoothstep(0.03, 0.22, up);
                    cloudMask *= horizonFade;

                    // Cloud lighting: silver lining near sun, cool ambient base
                    half3 cloudLight = lerp(half3(0.55, 0.62, 0.72), half3(0.98, 0.97, 0.95), dayMask);
                    cloudLight += _SunColor.rgb * pow(sunCos, 6.0) * 0.22 * dayMask;
                    half3 cloudDark = lerp(_HorizonColor.rgb * 0.62, _ZenithColor.rgb * 0.75, 0.35);
                    half3 cloudCol = lerp(cloudDark, cloudLight, saturate(n * 1.25)) * _CloudBrightness;
                    sky = lerp(sky, cloudCol, cloudMask * 0.85);
                }

                // Subtle stars at night
                if (_NightStars > 0.02 && up > 0.05)
                {
                    float star = step(0.9965, hash31(floor(dir * 260.0)));
                    sky += star * _NightStars * saturate(up * 2.0) * 1.4;
                }

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
