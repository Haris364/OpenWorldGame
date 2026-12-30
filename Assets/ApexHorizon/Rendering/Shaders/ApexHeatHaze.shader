Shader "ApexHorizon/URP/HeatHaze"
{
    Properties
    {
        _DistortionStrength ("Refraction Strength", Range(0, 0.03)) = 0.008
        _RiseSpeed ("Heat Rise Speed", Range(0.5, 8.0)) = 3.2
        _NoiseScale ("Distortion Scale", Range(2, 24)) = 10.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _DistortionStrength;
                float _RiseSpeed;
                float _NoiseScale;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 screenPos : TEXCOORD1; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.uv = IN.uv;
                OUT.screenPos = ComputeScreenPos(posInputs.positionCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = IN.uv * 2.0 - 1.0;
                float mask = saturate(1.0 - dot(centered, centered));
                mask *= mask;

                float2 screenUV = IN.screenPos.xy / max(0.0001, IN.screenPos.w);
                float t = _Time.y * _RiseSpeed;
                float2 wave;
                wave.x = sin(IN.uv.y * _NoiseScale - t) * cos(IN.uv.x * _NoiseScale * 0.7 + t * 0.6);
                wave.y = cos(IN.uv.y * _NoiseScale * 1.3 - t * 1.1);

                float2 refractedUV = saturate(screenUV + wave * _DistortionStrength * mask);
                half3 sceneCol = SampleSceneColor(refractedUV);
                return half4(sceneCol, 1.0);
            }
            ENDHLSL
        }
    }
}
