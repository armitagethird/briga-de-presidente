Shader "Jogo/Rastro"
{
    Properties
    {
        _Cor ("Cor da espuma", Color) = (0.52, 0.68, 0.72, 0.5)
        _Presenca ("Presença", Range(0, 1)) = 1
        _Folga ("Quanto passa na frente da onda", Float) = 0.15
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VerticeDoRastro
            #pragma fragment Fragmento
            #include "Comum.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half _Presenca;
                float _Folga;
            CBUFFER_END

            struct MeioDoRastro
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 lugar : TEXCOORD1;
            };

            MeioDoRastro VerticeDoRastro(float4 posicao : POSITION, float2 uv : TEXCOORD0)
            {
                MeioDoRastro saida;
                float3 mundo = TransformObjectToWorld(posicao.xyz);
                saida.positionCS = TransformWorldToHClip(mundo);
                // Fica onde está na tela, mas vence o teste de profundidade contra a crista da onda.
                float4 perto = TransformWorldToHClip(mundo + normalize(GetCameraPositionWS() - mundo) * _Folga);
                saida.positionCS.z = perto.z / perto.w * saida.positionCS.w;
                saida.uv = float2(uv.x * 2.0 - 1.0, 1.0 - uv.y);
                saida.lugar = mundo.xz;
                return saida;
            }

            // uv.y é 0 na proa e 1 no fim. O corpo de quem passa ocupa o primeiro terço do meio, que fica vazio.
            half4 Fragmento(MeioDoRastro meio) : SV_Target
            {
                float lado = abs(meio.uv.x), atras = meio.uv.y;
                half quebra = Nuvem(meio.lugar * 7.0);
                float braco = (lado - 0.24 - 0.62 * atras) / (0.035 + 0.11 * atras);
                half espuma = exp(-braco * braco) * 0.8;
                espuma += smoothstep(0.24 + 0.12 * atras, 0.0, lado) * smoothstep(0.32, 0.42, atras) * 0.7;
                half some = smoothstep(0.0, 0.10, atras) * (1.0 - atras) * (1.0 - atras);
                return half4(_Cor.rgb, saturate(espuma * smoothstep(0.25, 0.65, quebra) * some * 1.8) * _Cor.a * _Presenca);
            }
            ENDHLSL
        }
    }
}
