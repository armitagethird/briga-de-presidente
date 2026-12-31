Shader "Jogo/Gaivota"
{
    Properties
    {
        _Cor ("Pena", Color) = (0.50, 0.52, 0.53, 1)
        _Ponta ("Ponta da asa", Color) = (0.09, 0.10, 0.11, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VerticeDaAve
            #pragma fragment Fragmento
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half4 _Ponta;
            CBUFFER_END

            struct MeioDaAve
            {
                float4 positionCS : SV_POSITION;
                half2 asa : TEXCOORD0;
            };

            // uv.x é 0 no corpo e 1 na ponta da asa; uv.y é o compasso, diferente em cada ave.
            MeioDaAve VerticeDaAve(float4 posicao : POSITION, float2 uv : TEXCOORD0)
            {
                float compasso = uv.y * TWO_PI;
                // Bate as asas por um tempo e depois plana com elas um pouco erguidas.
                float esforco = smoothstep(-0.2, 0.5, sin(_Time.y * 0.8 + compasso));
                float batida = sin(_Time.y * 11.0 + compasso * 3.0 - uv.x * 0.9) * esforco;
                posicao.y += uv.x * (0.012 + 0.045 * batida) + 0.015 * sin(_Time.y * 1.3 + compasso);
                MeioDaAve saida;
                saida.positionCS = TransformObjectToHClip(posicao.xyz);
                saida.asa = half2(uv.x, batida);
                return saida;
            }

            half4 Fragmento(MeioDaAve meio) : SV_Target
            {
                half3 cor = lerp(_Cor.rgb, _Ponta.rgb, smoothstep(0.72, 0.88, meio.asa.x));
                return half4(cor * (0.88 + 0.14 * meio.asa.y * meio.asa.x), 1);
            }
            ENDHLSL
        }
    }
}
