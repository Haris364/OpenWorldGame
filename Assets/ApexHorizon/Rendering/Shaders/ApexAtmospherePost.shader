Shader "Hidden/ApexHorizon/AtmosphereVolumetricFogAndGodRays"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off Cull Off ZTest Always

        Pass
        {
            Name "ApexAtmospherePass"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float _ApexFogDensity;
            float _ApexFogHeightFalloff;
            float4 _ApexFogColor;
            float4 _ApexSunScatterColor;
            float _ApexGodRayIntensity;
            float4 _ApexSunScreenPos; // xy = UV, z = visible (0..1)

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                half4 col = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                float rawDepth = SampleSceneDepth(uv);
                bool isSky = rawDepth <= 0.00001;
                #if UNITY_REVERSED_Z
                    isSky = rawDepth <= 0.00001;
                #else
                    isSky = rawDepth >= 0.99999;
                #endif

                float3 posWS = ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP);
                float3 viewVec = posWS - _WorldSpaceCameraPos;
                float dist = length(viewVec);
                float3 viewDir = viewVec / max(0.0001, dist);

                Light sun = GetMainLight();
                float3 sunDir = normalize(sun.direction);
                float sunCos = saturate(dot(viewDir, sunDir));

                // 1. Volumetric Height + Distance Fog with Henyey-Greenstein sun in-scattering
                if (!isSky && _ApexFogDensity > 0.00001)
                {
                    float heightFactor = exp(-max(0.0, posWS.y) * max(0.005, _ApexFogHeightFalloff));
                    float fogAmount = 1.0 - exp(-dist * _ApexFogDensity * (0.45 + 0.55 * heightFactor));
                    fogAmount = saturate(fogAmount);
                    float scatter = pow(sunCos, 6.0) * 0.65;
                    half3 fogCol = lerp(_ApexFogColor.rgb, _ApexSunScatterColor.rgb, scatter);
                    col.rgb = lerp(col.rgb, fogCol, fogAmount);
                }

                // 2. Subtle depth-occluded Crepuscular God Rays around the sun
                if (_ApexGodRayIntensity > 0.005 && _ApexSunScreenPos.z > 0.05)
                {
                    float2 sunUV = _ApexSunScreenPos.xy;
                    float2 delta = (uv - sunUV) / 10.0;
                    float2 sampleUV = uv;
                    float illumination = 0.0;
                    float decay = 1.0;

                    [unroll]
                    for (int i = 0; i < 10; i++)
                    {
                        sampleUV -= delta;
                        if (sampleUV.x >= 0.0 && sampleUV.x <= 1.0 && sampleUV.y >= 0.0 && sampleUV.y <= 1.0)
                        {
                            float d = SampleSceneDepth(sampleUV);
                            #if UNITY_REVERSED_Z
                                float skyMask = step(d, 0.0001);
                            #else
                                float skyMask = step(0.9999, d);
                            #endif
                            illumination += skyMask * decay * 0.1;
                        }
                        decay *= 0.86;
                    }

                    float radialFalloff = saturate(1.0 - length(uv - sunUV) * 1.15);
                    col.rgb += _ApexSunScatterColor.rgb * illumination * radialFalloff * _ApexGodRayIntensity * _ApexSunScreenPos.z;
                }

                return col;
            }
            ENDHLSL
        }
    }
}
