Shader "Jogo/Globo"
{
    Properties
    {
        [NoScaleOffset] _Terra ("Terra", 2D) = "black" {}
        [NoScaleOffset] _Donos ("Território de cada ponto", 2D) = "black" {}
        _CorDoJogador ("Cor do jogador", Color) = (0.05, 0.3, 1, 1)
        _Giro ("Giro em voltas", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vertice
            #pragma fragment Fragmento
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Terra);
            SAMPLER(sampler_Terra);
            TEXTURE2D(_Donos);
            SAMPLER(sampler_Donos);
            half4 _CorDoJogador;
            float _Giro;
            // Um valor por território: 1 quando é do jogador. O índice 0 é o mar.
            float _Meus[64];

            struct Meio
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Meio Vertice(float4 posicao : POSITION, float2 uv : TEXCOORD0)
            {
                Meio saida;
                saida.positionCS = float4(posicao.xy * 2.0 - 1.0, 0.0, 1.0);
                #if UNITY_UV_STARTS_AT_TOP
                saida.positionCS.y = -saida.positionCS.y;
                #endif
                saida.uv = uv;
                return saida;
            }

            float Meu(float2 lugar)
            {
                return _Meus[(int)round(SAMPLE_TEXTURE2D_LOD(_Donos, sampler_Donos, lugar, 0).r * 255.0)];
            }

            half4 Fragmento(Meio meio) : SV_Target
            {
                float2 p = (meio.uv * 2.0 - 1.0) * 1.14;
                float raio = length(p);
                half3 atmosfera = half3(0.16, 0.45, 1.0);
                float fora = saturate(1.0 - (raio - 1.0) / 0.13);
                half4 halo = half4(atmosfera, 0.75 * fora * fora);
                if (raio > 1.0) return halo;

                float3 normal = float3(p, sqrt(1.0 - raio * raio));
                // Eixo inclinado como o da Terra, com um pouco mais de hemisfério norte à vista.
                float s, c;
                sincos(0.38, s, c);
                float3 n = float3(normal.x, normal.y * c + normal.z * s, normal.z * c - normal.y * s);
                float2 lugar = float2(atan2(n.x, n.z) / TWO_PI + 0.5 + _Giro, asin(clamp(n.y, -1.0, 1.0)) / PI + 0.5);

                half3 cor = SAMPLE_TEXTURE2D_LOD(_Terra, sampler_Terra, lugar, 0.6).rgb;
                float2 e = float2(0.0011, 0.0022);
                float meu = 0.25 * (Meu(lugar + e) + Meu(lugar - e) + Meu(lugar + float2(e.x, -e.y)) + Meu(lugar + float2(-e.x, e.y)));
                half claro = sqrt(dot(cor, half3(0.3, 0.55, 0.15)));

                half luz = saturate(dot(normal, normalize(float3(-0.55, 0.5, 0.75))));
                cor = lerp(cor, _CorDoJogador.rgb * (0.45 + 1.1 * claro), 0.78 * meu);
                cor *= 0.10 + 1.75 * luz;
                cor += _CorDoJogador.rgb * meu * 0.22;
                cor += pow(saturate(dot(reflect(-normalize(float3(-0.55, 0.5, 0.75)), normal), float3(0, 0, 1))), 24.0) * 0.12;
                half beira = pow(1.0 - normal.z, 3.0);
                cor = lerp(cor, atmosfera * (0.25 + luz), 0.75 * beira);
                float cobertura = smoothstep(1.0, 0.985, raio);
                return half4(lerp(halo.rgb, cor, cobertura), lerp(halo.a, 1.0, cobertura));
            }
            ENDHLSL
        }
    }
}
