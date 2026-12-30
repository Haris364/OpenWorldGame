Shader "ApexHorizon/URP/ClearcoatCarPaint"
{
    Properties
    {
        _BaseColor ("Paint Base Color", Color) = (0.72, 0.04, 0.07, 1)
        _FlopColor ("Grazing Flop Color", Color) = (0.28, 0.01, 0.03, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0.85
        _Smoothness ("Base Smoothness", Range(0, 1)) = 0.62
        _FlakeColor ("Metallic Flake Tint", Color) = (1.0, 0.45, 0.42, 1)
        _FlakeScale ("Flake Density", Range(50, 800)) = 320.0
        _FlakeStrength ("Flake Sparkle", Range(0, 1)) = 0.38
        _CoatStrength ("Clearcoat Strength", Range(0, 1)) = 1.0
        _CoatSmoothness ("Clearcoat Smoothness", Range(0.5, 1)) = 0.96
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float fogCoord : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _FlopColor;
                half _Metallic;
                half _Smoothness;
                half4 _FlakeColor;
                float _FlakeScale;
                half _FlakeStrength;
                half _CoatStrength;
                half _CoatSmoothness;
            CBUFFER_END

            float3 hash33(float3 p)
            {
                p = frac(p * float3(443.897, 441.423, 437.195));
                p += dot(p, p.yxz + 19.19);
                return frac((p.xxy + p.yxx) * p.zyx) * 2.0 - 1.0;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                OUT.positionOS = IN.positionOS.xyz;
                OUT.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float NdotV = saturate(dot(N, V));

                // Automotive Fresnel paint flop (darker/richer at grazing angles)
                half fresnel = pow(1.0 - NdotV, 4.0);
                half3 paintAlbedo = lerp(_BaseColor.rgb, _FlopColor.rgb, pow(1.0 - NdotV, 1.8));

                // Procedural 3D metallic micro-flakes perturbed normal
                float3 flakeCell = floor(IN.positionOS * _FlakeScale);
                float3 flakeRand = hash33(flakeCell);
                float3 Nflake = normalize(N + flakeRand * (0.22 * _FlakeStrength));

                // Main directional light + shadows
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);
                float NdotL = saturate(dot(N, L));
                half atten = mainLight.shadowAttenuation * mainLight.distanceAttenuation;

                // Base metallic diffuse + micro-flake specular sparkle
                half3 diffuse = paintAlbedo * (1.0 - _Metallic * 0.72) * (mainLight.color * NdotL * atten);
                float baseSpecPow = exp2(4.0 + _Smoothness * 7.0);
                half baseSpec = pow(saturate(dot(Nflake, H)), baseSpecPow) * (0.4 + _Smoothness);
                half flakeSparkle = pow(saturate(dot(Nflake, H)), 96.0) * _FlakeStrength * 2.2;
                half3 baseSpecular = (lerp(paintAlbedo, _FlakeColor.rgb, 0.55) * baseSpec + _FlakeColor.rgb * flakeSparkle) * mainLight.color * atten;

                // Clearcoat top specular lobe (sharp white specular highlight)
                float coatPow = exp2(6.0 + _CoatSmoothness * 7.0);
                half coatSpec = pow(saturate(dot(N, H)), coatPow) * _CoatStrength * 1.45;
                half3 clearcoatSpecular = mainLight.color * coatSpec * atten;

                // Environment IBL reflection (box-projected reflection probe + sky hemisphere fallback)
                float3 R = reflect(-V, N);
                half3 skyFallback = lerp(half3(0.16, 0.17, 0.20), half3(0.65, 0.78, 0.96), saturate(R.y * 0.75 + 0.25));
                half3 envBase = max(GlossyEnvironmentReflection(R, 1.0 - _Smoothness, 1.0), skyFallback * 0.55);
                half3 envCoat = max(GlossyEnvironmentReflection(R, 1.0 - _CoatSmoothness, 1.0), skyFallback * 0.85);
                half3 sh = max(SampleSH(N), lerp(half3(0.18, 0.18, 0.20), half3(0.45, 0.52, 0.64), N.y * 0.5 + 0.5));
                half3 ambient = sh * paintAlbedo * (1.0 - _Metallic * 0.45);

                half3 envRefl = envBase * paintAlbedo * _Metallic * 0.65 + envCoat * lerp(0.08, 0.95, fresnel) * _CoatStrength;

                half3 color = ambient + diffuse + baseSpecular + clearcoatSpecular + envRefl;

                // Additional lights (streetlights, showroom spots)
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light addL = GetAdditionalLight(i, IN.positionWS);
                    float3 aL = normalize(addL.direction);
                    float3 aH = normalize(aL + V);
                    float aNdotL = saturate(dot(N, aL));
                    half aAtten = addL.distanceAttenuation * addL.shadowAttenuation;
                    half aCoat = pow(saturate(dot(N, aH)), coatPow) * _CoatStrength;
                    color += (paintAlbedo * aNdotL * 0.4 + aCoat * 0.85) * addL.color * aAtten;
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
