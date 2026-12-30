Shader "ApexHorizon/URP/VolumetricSmoke"
{
    Properties
    {
        _BaseColor ("Smoke Color", Color) = (0.78, 0.80, 0.84, 0.55)
        _SoftFade ("Depth Soft Fade", Range(0.1, 3.0)) = 1.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _SoftFade;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.screenPos = ComputeScreenPos(posInputs.positionCS);
                OUT.color = IN.color;
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 centered = IN.uv * 2.0 - 1.0;
                float r2 = dot(centered, centered);
                half puff = saturate(1.0 - r2);
                puff = puff * puff;

                // Soft depth intersection fade so smoke never clips harshly into road or car
                float2 screenUV = IN.screenPos.xy / max(0.0001, IN.screenPos.w);
                float sceneRawDepth = SampleSceneDepth(screenUV);
                float sceneEye = LinearEyeDepth(sceneRawDepth, _ZBufferParams);
                float partEye = IN.screenPos.w;
                half depthFade = saturate((sceneEye - partEye) / max(0.05, _SoftFade));

                // Directional sun-lit volumetric puff shading
                Light sun = GetMainLight();
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                half forwardScatter = pow(saturate(dot(V, -sun.direction)), 2.5) * 0.45;
                half3 litColor = _BaseColor.rgb * IN.color.rgb * (SampleSH(float3(0, 1, 0)) * 0.7 + sun.color * (0.55 + forwardScatter));

                half alpha = puff * _BaseColor.a * IN.color.a * depthFade;
                return half4(litColor, alpha);
            }
            ENDHLSL
        }
    }
}
