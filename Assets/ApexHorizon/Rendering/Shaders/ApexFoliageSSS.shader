Shader "ApexHorizon/URP/FoliageSSS"
{
    Properties
    {
        _BaseColor ("Leaf Color", Color) = (0.18, 0.40, 0.14, 1)
        _TipColor ("Sunlit Tip Color", Color) = (0.34, 0.56, 0.18, 1)
        _TranslucencyColor ("SSS Translucency Color", Color) = (0.55, 0.78, 0.22, 1)
        _TranslucencyStrength ("Translucency Strength", Range(0, 2)) = 0.85
        _WindSpeed ("Wind Speed", Range(0, 4)) = 1.4
        _WindStrength ("Wind Sway Strength", Range(0, 0.35)) = 0.08
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                half4 _TranslucencyColor;
                half _TranslucencyStrength;
                float _WindSpeed;
                float _WindStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogCoord : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float sway = sin(_Time.y * _WindSpeed + posWS.x * 0.7 + posWS.z * 0.5) * _WindStrength * saturate(IN.uv.y);
                posWS.x += sway;
                posWS.z += sway * 0.6;
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.fogCoord = ComputeFogFactor(OUT.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 N = normalize(IN.normalWS) * (isFrontFace ? 1.0 : -1.0);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                half3 albedo = lerp(_BaseColor.rgb, _TipColor.rgb, saturate(IN.uv.y));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                half atten = mainLight.shadowAttenuation * mainLight.distanceAttenuation;

                // Wrap-diffuse SSS approximation for soft organic foliage shading
                half wrapNdotL = saturate((dot(N, L) + 0.45) / 1.45);
                half3 diffuse = albedo * mainLight.color * wrapNdotL * atten;

                // Back-lit leaf translucency when looking toward the sun through the canopy
                float3 backLightDir = normalize(L + N * 0.45);
                half sss = pow(saturate(dot(V, -backLightDir)), 3.0) * _TranslucencyStrength;
                half3 translucency = _TranslucencyColor.rgb * mainLight.color * sss * (0.35 + 0.65 * atten);

                half3 ambient = SampleSH(N) * albedo * 0.85;
                half3 color = ambient + diffuse + translucency;
                color = MixFog(color, IN.fogCoord);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
