Shader "Jogo/Comandante"
{
    Properties
    {
        _CorDoJogador ("Cor do jogador", Color) = (0.05, 0.3, 1, 1)
        _Contraluz ("Força da contraluz", Float) = 1.3
        _Rubor ("Rubor: -1 pálido, 1 vermelho", Range(-1, 1)) = 0
    }

    // Desenhado direto na textura do retrato, fora das câmeras: a luz é própria, presa à vista, e não depende da cena.
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _CorDoJogador;
            half _Contraluz;
            half _Rubor;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "Busto"
            // As peças do lado esquerdo são as do direito espelhadas, o que inverte o sentido dos triângulos.
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertice
            #pragma fragment Fragmento

            struct Entrada
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 cor : COLOR;
            };

            struct Meio
            {
                float4 positionCS : SV_POSITION;
                float3 normalVS : TEXCOORD0;
                half4 cor : COLOR;
            };

            Meio Vertice(Entrada entrada)
            {
                Meio saida;
                saida.positionCS = TransformWorldToHClip(TransformObjectToWorld(entrada.positionOS.xyz));
                saida.normalVS = mul((float3x3)UNITY_MATRIX_V, TransformObjectToWorldNormal(entrada.normalOS));
                saida.cor = entrada.cor;
                return saida;
            }

            // O alfa do vértice é o acabamento: 0 pele, 0.5 pano ou cabelo, 1 polido.
            half4 Fragmento(Meio meio) : SV_Target
            {
                half3 n = normalize(meio.normalVS);
                half pele = saturate(1.0 - 2.0 * meio.cor.a);
                half polido = saturate(2.0 * meio.cor.a - 1.0);
                half3 cor = meio.cor.rgb;
                cor = lerp(cor, cor * half3(1.05, 0.42, 0.34), pele * saturate(_Rubor));
                cor = lerp(cor, dot(cor, half3(0.3, 0.6, 0.1)) * half3(0.92, 1.06, 1.12), 0.6 * pele * saturate(-_Rubor));

                // A luz principal dá a volta na forma, para a sombra ser macia e o rosto não ficar meio apagado.
                half3 principal = normalize(half3(-0.50, 0.62, 0.60));
                half luz = saturate((dot(n, principal) + 0.40) / 1.40);
                luz *= luz;
                half3 iluminacao = lerp(half3(0.13, 0.12, 0.15), half3(0.40, 0.44, 0.54), 0.5 * n.y + 0.5) + half3(1.18, 1.08, 0.94) * luz;
                iluminacao += pele * (1.0 - luz) * luz * half3(0.55, 0.16, 0.08);
                half3 saida = cor * iluminacao;

                half reflexo = saturate(dot(n, normalize(principal + half3(0, 0, 1))));
                saida += polido * (pow(reflexo, 60.0) * 0.9 + pow(reflexo, 8.0) * 0.35 * cor);
                saida += pele * pow(reflexo, 18.0) * 0.07;

                half beira = pow(1.0 - saturate(n.z), 2.2) * smoothstep(-0.55, 0.35, n.y + 0.6 * abs(n.x));
                saida += _CorDoJogador.rgb * (_Contraluz * beira);
                return half4(saida, 1);
            }
            ENDHLSL
        }

        // Recorta o busto como um adesivo: uma linha de tinta em volta e outra clara por fora.
        Pass
        {
            Name "Contorno"
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertice
            #pragma fragment Fragmento

            TEXTURE2D(_Busto);
            float4 _Busto_TexelSize;

            struct Meio
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Meio Vertice(uint indice : SV_VertexID)
            {
                Meio saida;
                saida.positionCS = GetFullScreenTriangleVertexPosition(indice);
                saida.uv = GetFullScreenTriangleTexCoord(indice);
                return saida;
            }

            half4 Fragmento(Meio meio) : SV_Target
            {
                half4 busto = SAMPLE_TEXTURE2D(_Busto, sampler_LinearClamp, meio.uv);
                half tinta = 0, papel = 0;
                for (int i = 0; i < 20; i++)
                {
                    float2 direcao;
                    sincos(i * TWO_PI / 20.0, direcao.y, direcao.x);
                    direcao *= _Busto_TexelSize.xy;
                    tinta = max(tinta, SAMPLE_TEXTURE2D(_Busto, sampler_LinearClamp, meio.uv + direcao * 5.0).a);
                    papel = max(papel, SAMPLE_TEXTURE2D(_Busto, sampler_LinearClamp, meio.uv + direcao * 11.0).a);
                }
                // O busto chega multiplicado pela cobertura; o painel espera a cor cheia.
                half fora = 1.0 - busto.a;
                half3 cor = busto.rgb + fora * (tinta * half3(0.005, 0.006, 0.020) + (1.0 - tinta) * papel * half3(1.0, 0.97, 0.87));
                half alfa = busto.a + fora * (tinta + (1.0 - tinta) * papel);
                return half4(cor / max(alfa, 0.001), alfa);
            }
            ENDHLSL
        }
    }
}
