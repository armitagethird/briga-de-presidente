Shader "Jogo/Nuvem"
{
    // Serve para o fiapo, para a sombra dele no chão e para a tempestade: um quadro deitado com ruído dentro.
    Properties
    {
        _Cor ("Cor e opacidade", Color) = (0.62, 0.68, 0.76, 0.13)
        [HDR] _CorDoClarao ("Cor do clarão", Color) = (0.40, 0.55, 0.85, 1)
        _Clarao ("Clarão", Range(0, 1)) = 0
        _Presenca ("Presença", Range(0, 1)) = 1
        _Escala ("Tamanho dos flocos", Float) = 1.1
        _Cobertura ("Céu aberto", Range(0, 1)) = 0.34
        _Maciez ("Maciez", Range(0.05, 1)) = 0.35
        _Altura ("Altura sobre o chão", Float) = 0
        _Semente ("Semente", Vector) = (0, 0, 0, 0)
        [NoScaleOffset] _Numeros ("Onde ficam os números", 2D) = "white" {}
        _Area ("Área do mapa: x, z, largura, altura", Vector) = (0, 0, 1, 1)
    }

    SubShader
    {
        // Antes das rotas e dos números, que são Transparent e assim ficam sempre por cima.
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-40" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VerticeDaNuvem
            #pragma fragment Fragmento
            #include "Comum.hlsl"

            TEXTURE2D(_Numeros);
            SAMPLER(sampler_Numeros);

            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half4 _CorDoClarao;
                float4 _Semente;
                float4 _Area;
                half _Clarao;
                half _Presenca;
                float _Escala;
                half _Cobertura;
                half _Maciez;
                float _Altura;
            CBUFFER_END

            struct MeioDaNuvem
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float2 lugar : TEXCOORD2;
            };

            MeioDaNuvem VerticeDaNuvem(float4 posicao : POSITION, float2 uv : TEXCOORD0)
            {
                MeioDaNuvem saida;
                saida.positionWS = TransformObjectToWorld(posicao.xyz);
                saida.positionCS = TransformWorldToHClip(saida.positionWS);
                saida.uv = uv * 2.0 - 1.0;
                // Em unidades do mapa, para os flocos terem o mesmo tamanho em nuvem grande e pequena.
                float4x4 objeto = GetObjectToWorldMatrix();
                saida.lugar = posicao.xz * float2(length(objeto._m00_m10_m20), length(objeto._m02_m12_m22)) * _Escala + _Semente.xy;
                return saida;
            }

            half4 Fragmento(MeioDaNuvem meio) : SV_Target
            {
                float2 p = meio.lugar + _Time.y * float2(0.020, -0.013);
                half floco = Nuvem(p);
                half beirada = dot(meio.uv, meio.uv);
                half corpo = smoothstep(_Cobertura, _Cobertura + _Maciez, floco - 0.45 * beirada) * smoothstep(1.0, 0.45, beirada);

                // O sol bate de noroeste: o floco que cai para esse lado fica claro e o outro, na sombra.
                half luz = saturate(0.6 + 1.6 * (floco - Nuvem(p + float2(-0.18, 0.16))));
                half3 cor = _Cor.rgb * lerp(0.6, 1.1, luz) + _CorDoClarao.rgb * (_Clarao * floco);

                // Onde a câmera, através da nuvem, vê uma tropa, a nuvem se abre.
                float3 raio = meio.positionWS - GetCameraPositionWS();
                float2 chao = meio.positionWS.xz + raio.xz * (_Altura / max(-raio.y, 0.001));
                half livre = SAMPLE_TEXTURE2D(_Numeros, sampler_Numeros, (chao - _Area.xy) / _Area.zw).r;
                return half4(cor, corpo * _Presenca * livre * saturate(_Cor.a + 0.3 * _Clarao));
            }
            ENDHLSL
        }
    }
}
