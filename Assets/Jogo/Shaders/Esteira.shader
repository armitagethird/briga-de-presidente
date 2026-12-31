Shader "Jogo/Esteira"
{
    Properties
    {
        _Cor ("Cor do vapor", Color) = (0.80, 0.88, 0.95, 0.55)
        _Presenca ("Presença", Range(0, 1)) = 1
        _Vao ("Distância dos riscos ao meio", Range(0, 1)) = 0.45
    }

    // Dois riscos de vapor atrás de um avião. No quadro, uv.y cresce para a frente.
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VerticeDaEsteira
            #pragma fragment Fragmento
            #include "Comum.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half _Presenca;
                half _Vao;
            CBUFFER_END

            struct MeioDaEsteira
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 lugar : TEXCOORD1;
            };

            MeioDaEsteira VerticeDaEsteira(float4 posicao : POSITION, float2 uv : TEXCOORD0)
            {
                MeioDaEsteira saida;
                float3 mundo = TransformObjectToWorld(posicao.xyz);
                saida.positionCS = TransformWorldToHClip(mundo);
                saida.uv = float2(uv.x * 2.0 - 1.0, 1.0 - uv.y);
                saida.lugar = mundo.xz;
                return saida;
            }

            half4 Fragmento(MeioDaEsteira meio) : SV_Target
            {
                float atras = meio.uv.y;
                float risco = (abs(meio.uv.x) - _Vao) / (0.10 + 0.32 * atras);
                half vapor = exp(-risco * risco) * smoothstep(0.0, 0.03, atras) * pow(1.0 - atras, 1.5);
                vapor *= lerp(1.0, smoothstep(0.15, 0.75, Nuvem(meio.lugar * 5.0)), atras);
                return half4(_Cor.rgb, saturate(vapor) * _Cor.a * _Presenca);
            }
            ENDHLSL
        }
    }
}
