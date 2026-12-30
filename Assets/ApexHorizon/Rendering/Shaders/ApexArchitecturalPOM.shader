Shader "ApexHorizon/URP/ArchitecturalPOM"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _NormalMap ("Normal Map", 2D) = "bump" {}
        _ORMMap ("ORM (R=AO G=Rough B=Metal)", 2D) = "white" {}
        _DripNoiseMap ("Weathering Noise", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (0.95, 0.93, 0.90, 1)
        _NormalScale ("Normal Scale", Range(0, 2)) = 1.2
        _ParallaxScale ("POM Scale", Range(0, 0.04)) = 0.016
        _ParallaxFadeDist ("POM Fade Distance", Range(10, 60)) = 32.0
        _GroundGrimeHeight ("Ground Dirt Height", Range(0, 8)) = 2.8
        _EmissiveWindowColor ("Night Window Glow", Color) = (1.8, 1.25, 0.65, 1)
        _WindowGlowAmount ("Window Glow Amount", Range(0, 3)) = 0.0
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
            TEXTURE2D(_DripNoiseMap); SAMPLER(sampler_DripNoiseMap);

            float _ApexGlobalNightFactor;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _NormalScale;
                float _ParallaxScale;
                float _ParallaxFadeDist;
                float _GroundGrimeHeight;
                half4 _EmissiveWindowColor;
                half _WindowGlowAmount;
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
                float2 uv : TEXCOORD3;
                float fogCoord : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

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
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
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

                float2 uv = IN.uv;
                float pomFade = saturate(1.0 - camDist / max(1.0, _ParallaxFadeDist));
                if (pomFade > 0.02 && _ParallaxScale > 0.0001)
                {
                    float3 viewTS = float3(dot(V, T), dot(V, B), max(0.25, dot(V, Ngeom)));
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

                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
                half3 orm = SAMPLE_TEXTURE2D(_ORMMap, sampler_ORMMap, uv).rgb;
                half ao = lerp(0.5, 1.0, orm.r);
                half smoothness = saturate(1.0 - orm.g);
                half metallic = orm.b;

                // Subtle ground-level dirt/drip weathering for realism
                half drip = SAMPLE_TEXTURE2D(_DripNoiseMap, sampler_DripNoiseMap, IN.positionWS.xy * 0.08 + IN.positionWS.zy * 0.08).r;
                half grime = saturate(1.0 - IN.positionWS.y / max(0.5, _GroundGrimeHeight)) * (0.45 + 0.55 * drip);
                albedo *= lerp(1.0, 0.68, grime * 0.65);

                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv), _NormalScale);
                float3 N = normalize(nTS.x * T + nTS.y * B + nTS.z * Ngeom);

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);
                float NdotL = saturate(dot(N, L));
                half atten = mainLight.shadowAttenuation * mainLight.distanceAttenuation;

                half3 diffuse = albedo * (1.0 - metallic * 0.6) * mainLight.color * NdotL * atten;
                float specPow = exp2(3.0 + smoothness * 7.0);
                half3 spec = mainLight.color * pow(saturate(dot(N, H)), specPow) * smoothness * 0.45 * atten;
                half3 env = GlossyEnvironmentReflection(reflect(-V, N), 1.0 - smoothness, ao) * lerp(0.04, 0.6, metallic + smoothness * 0.25);
                half3 ambient = SampleSH(N) * albedo * ao;

                // Warm HDR emissive windows at dusk/night
                half glow = max(_WindowGlowAmount, (half)_ApexGlobalNightFactor * 1.4);
                half3 emission = _EmissiveWindowColor.rgb * glow * step(0.85, smoothness);

                half3 color = ambient + diffuse + spec + env + emission;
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
