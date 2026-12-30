Shader "ApexHorizon/URP/WetAsphaltRoad"
{
    Properties
    {
        _BaseMap ("Asphalt BaseColor", 2D) = "gray" {}
        _NormalMap ("Asphalt Normal", 2D) = "bump" {}
        _ORMMap ("ORM (R=AO G=Rough B=Metal)", 2D) = "white" {}
        _WearMap ("Wear / Drips Noise", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (0.85, 0.86, 0.88, 1)
        _Tiling ("World UV Tiling", Float) = 0.14
        _NormalScale ("Normal Intensity", Range(0, 2)) = 1.15
        _ParallaxScale ("POM Height Scale", Range(0, 0.05)) = 0.015
        _ParallaxFadeDist ("POM Fade Distance", Range(10, 60)) = 28.0
        _Wetness ("Road Wetness", Range(0, 1)) = 0.0
        _PuddleCoverage ("Puddle Coverage", Range(0, 1)) = 0.45
        _RainIntensity ("Rain Ripple Intensity", Range(0, 1)) = 0.0
        _PlanarReflectionStrength ("Planar Reflection Strength", Range(0, 1)) = 0.65
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_ORMMap); SAMPLER(sampler_ORMMap);
            TEXTURE2D(_WearMap); SAMPLER(sampler_WearMap);
            TEXTURE2D(_PlanarReflectionTex); SAMPLER(sampler_PlanarReflectionTex);

            float _ApexGlobalWetness;
            float _ApexGlobalRainIntensity;
            float _ApexPlanarReflectionEnabled;
            float _ApexGlobalNightFactor;

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Tiling;
                half _NormalScale;
                float _ParallaxScale;
                float _ParallaxFadeDist;
                half _Wetness;
                half _PuddleCoverage;
                half _RainIntensity;
                half _PlanarReflectionStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
                float fogCoord : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Animated concentric raindrop ripples in puddle surfaces
            float2 ComputeRainRipples(float2 worldXZ, float time, float rainAmt)
            {
                if (rainAmt <= 0.01) return float2(0, 0);
                float2 total = float2(0, 0);
                [unroll]
                for (int layer = 0; layer < 2; layer++)
                {
                    float scale = (layer == 0) ? 1.65 : 2.85;
                    float2 uv = worldXZ * scale + float2(layer * 3.7, layer * 5.3);
                    float2 cell = floor(uv);
                    float2 local = frac(uv) - 0.5;
                    float seed = hash21(cell + layer * 17.0);
                    float t = frac(time * 0.85 + seed);
                    float2 center = (float2(hash21(cell + 1.3), hash21(cell + 7.9)) - 0.5) * 0.45;
                    float2 diff = local - center;
                    float dist = length(diff);
                    float ring = sin((dist - t * 0.55) * 42.0) * exp(-dist * 7.5) * (1.0 - t) * smoothstep(0.0, 0.12, t);
                    total += normalize(diff + 1e-4) * ring;
                }
                return total * rainAmt * 0.28;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.tangentWS = float4(normInputs.tangentWS, IN.tangentOS.w);
                OUT.screenPos = ComputeScreenPos(posInputs.positionCS);
                OUT.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 Ngeom = normalize(IN.normalWS);
                float3 T = normalize(IN.tangentWS.xyz);
                float3 B = cross(Ngeom, T) * IN.tangentWS.w;
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float camDist = length(_WorldSpaceCameraPos - IN.positionWS);

                // World-space UV prevents stretching and hides tiling across road segments
                float2 uv = IN.positionWS.xz * _Tiling;

                // Distance-faded Parallax Occlusion Mapping (4 steps near camera, fades out smoothly)
                float pomFade = saturate(1.0 - camDist / max(1.0, _ParallaxFadeDist));
                if (pomFade > 0.02 && _ParallaxScale > 0.0001)
                {
                    float3 viewTS = float3(dot(V, T), dot(V, B), max(0.2, dot(V, Ngeom)));
                    float2 stepUV = (viewTS.xy / viewTS.z) * (_ParallaxScale * pomFade * 0.25);
                    float curLayer = 0.0;
                    [unroll]
                    for (int s = 0; s < 4; s++)
                    {
                        float h = 1.0 - SAMPLE_TEXTURE2D(_ORMMap, sampler_ORMMap, uv).g;
                        if (curLayer < h) uv -= stepUV;
                        curLayer += 0.25;
                    }
                }

                // Multi-scale procedural asphalt wear, grime & puddle mask
                float macroNoise = noise2D(IN.positionWS.xz * 0.045) * 0.65 + noise2D(IN.positionWS.xz * 0.16) * 0.35;
                half wear = SAMPLE_TEXTURE2D(_WearMap, sampler_WearMap, IN.positionWS.xz * 0.03).r;
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
                albedo *= lerp(0.76, 1.12, macroNoise * 0.7 + wear * 0.3);

                // ORM -> URP Smoothness conversion (R=AO, G=Roughness, B=Metallic)
                half3 orm = SAMPLE_TEXTURE2D(_ORMMap, sampler_ORMMap, uv).rgb;
                half ao = lerp(0.55, 1.0, orm.r);
                half drySmoothness = saturate(1.0 - orm.g) * 0.55;

                // Combine local material wetness with global weather wetness
                half wetness = max(_Wetness, (half)_ApexGlobalWetness);
                half rainAmt = max(_RainIntensity, (half)_ApexGlobalRainIntensity);
                half puddleMask = saturate((macroNoise - (1.0 - _PuddleCoverage)) * 4.5) * wetness;

                // Darken porous wet asphalt & flatten normals in puddles + raindrop ripples
                albedo *= lerp(1.0, 0.46, wetness * 0.7 + puddleMask * 0.3);
                half smoothness = lerp(drySmoothness, 0.72, wetness);
                smoothness = lerp(smoothness, 0.96, puddleMask);

                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv), _NormalScale * (1.0 - puddleMask * 0.88));
                float2 ripples = ComputeRainRipples(IN.positionWS.xz, _Time.y, rainAmt * puddleMask);
                nTS.xy += ripples;
                float3 N = normalize(nTS.x * T + nTS.y * B + nTS.z * Ngeom);

                // Lighting + Cascaded Shadows
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);
                float NdotL = saturate(dot(N, L));
                float NdotV = saturate(dot(N, V));
                half atten = mainLight.shadowAttenuation * mainLight.distanceAttenuation;

                half3 diffuse = albedo * mainLight.color * NdotL * atten;
                float specPow = exp2(3.0 + smoothness * 8.0);
                half spec = pow(saturate(dot(N, H)), specPow) * (0.15 + smoothness * 0.85);
                half3 specular = mainLight.color * spec * atten * lerp(0.25, 1.35, wetness);

                // Environment reflections + Selective Planar Reflection on wet road/puddles
                float3 R = reflect(-V, N);
                half3 skyHemi = lerp(half3(0.14, 0.15, 0.18), half3(0.55, 0.68, 0.88), saturate(R.y * 0.7 + 0.3)) * (1.0 - _ApexGlobalNightFactor * 0.78);
                half3 envRefl = max(GlossyEnvironmentReflection(R, 1.0 - smoothness, ao), skyHemi * (0.45 + 0.55 * smoothness));
                if (_ApexPlanarReflectionEnabled > 0.5 && wetness > 0.05)
                {
                    float2 reflUV = IN.screenPos.xy / max(0.0001, IN.screenPos.w);
                    reflUV += nTS.xy * 0.035;
                    half3 planarCol = SAMPLE_TEXTURE2D(_PlanarReflectionTex, sampler_PlanarReflectionTex, saturate(reflUV)).rgb;
                    envRefl = lerp(envRefl, planarCol, saturate(puddleMask * 0.85 + wetness * 0.35) * _PlanarReflectionStrength);
                }

                half fresnel = pow(1.0 - NdotV, 3.5);
                half reflWeight = lerp(0.08, 0.92, fresnel) * lerp(0.28, 1.0, wetness) * (0.45 + puddleMask * 0.55);

                half3 shAmbient = max(SampleSH(N), lerp(half3(0.12, 0.13, 0.15), half3(0.38, 0.44, 0.54), N.y * 0.5 + 0.5) * (1.0 - _ApexGlobalNightFactor * 0.75));
                half3 ambient = shAmbient * albedo * ao;
                half3 color = ambient + diffuse + specular + envRefl * reflWeight;

                #ifdef _ADDITIONAL_LIGHTS
                uint count = GetAdditionalLightsCount();
                for (uint i = 0u; i < count; ++i)
                {
                    Light aLight = GetAdditionalLight(i, IN.positionWS);
                    float3 aL = normalize(aLight.direction);
                    float3 aH = normalize(aL + V);
                    half aAtten = aLight.distanceAttenuation * aLight.shadowAttenuation;
                    half aSpec = pow(saturate(dot(N, aH)), specPow) * lerp(0.2, 1.4, wetness);
                    color += (albedo * saturate(dot(N, aL)) + aSpec) * aLight.color * aAtten;
                }
                #endif

                color = MixFog(color, IN.fogCoord);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
