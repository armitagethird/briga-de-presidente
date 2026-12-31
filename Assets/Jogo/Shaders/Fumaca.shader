Shader "Jogo/Fumaca"
{
    // Coluna que nasce embaixo do quadro e abre para cima: a fumaça do vulcão e o esguicho da baleia.
    Properties
    {
        _Cor ("Cor e opacidade", Color) = (0.34, 0.33, 0.34, 0.55)
        _Presenca ("Presença", Range(0, 1)) = 1
        _Frente ("Até onde já subiu", Range(0, 1)) = 1
        _Raiz ("Largura embaixo", Range(0, 0.5)) = 0.05
        _Topo ("Largura em cima", Range(0, 0.5)) = 0.24
        _Vento ("Quanto deita", Float) = 0.18
        _Subida ("Velocidade", Float) = 0.45
        _Detalhe ("Rolos", Float) = 6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertice
            #pragma fragment Fragmento
            #include "Comum.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half _Presenca;
                half _Frente;
                half _Raiz;
                half _Topo;
                half _Vento;
                float _Subida;
                float _Detalhe;
            CBUFFER_END

            half4 Fragmento(Meio meio) : SV_Target
            {
                float y = meio.uv.y, subindo = _Time.y * _Subida;
                float serpente = (Ruido(float2(y * 2.5 - subindo, 3.7)) - 0.5) * 0.22 * y;
                float x = meio.uv.x - 0.5 - _Vento * y * y - serpente;
                half rolos = Nuvem(float2(x * _Detalhe, y * _Detalhe * 1.6 - subindo * _Detalhe));
                float raio = lerp(_Raiz, _Topo, y);
                half corpo = smoothstep(raio, raio * 0.35, abs(x + (rolos - 0.47) * 0.45 * y));
                half some = smoothstep(0.0, 0.05, y) * saturate(1.0 - y / max(_Frente, 0.01));
                half cheia = smoothstep(0.25, 0.6, rolos + 0.3 * (1.0 - y));
                return half4(_Cor.rgb * (0.7 + 0.6 * rolos), corpo * some * cheia * _Cor.a * _Presenca);
            }
            ENDHLSL
        }
    }
}
