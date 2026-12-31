Shader "Jogo/Territorio"
{
    Properties
    {
        _Cor ("Cor do dono", Color) = (0.7, 0.2, 0.15, 1)
        _CorNova ("Cor de quem conquista", Color) = (0.2, 0.4, 0.8, 1)
        _Frente ("Frente da conquista: x, z, raio", Vector) = (0, 0, 0, 0)
        _Destaque ("Destaque", Range(0, 1)) = 0
        [HDR] _CorDestaque ("Cor do destaque", Color) = (1, 0.8, 0.4, 1)
        [NoScaleOffset] _Satelite ("Imagem de satélite", 2D) = "gray" {}
        [NoScaleOffset] _Relevo ("Inclinação do relevo", 2D) = "linearGrey" {}
        [NoScaleOffset] _Distancias ("Distâncias", 2D) = "white" {}
        _Area ("Área do mapa: x, z, largura, altura", Vector) = (0, 0, 1, 1)
        _Alcance ("Alcance das distâncias", Float) = 1
        _Apoio ("Lugar da tropa: x, z", Vector) = (999, 999, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VerticeDaTerra
            #pragma fragment Fragmento
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #include "Comum.hlsl"
            #include "Balanco.hlsl"

            TEXTURE2D(_Distancias);
            SAMPLER(sampler_Distancias);
            TEXTURE2D(_Satelite);
            SAMPLER(sampler_Satelite);
            TEXTURE2D(_Relevo);
            SAMPLER(sampler_Relevo);

            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half4 _CorNova;
                half4 _CorDestaque;
                float4 _Frente;
                float4 _Area;
                float4 _Apoio;
                half _Destaque;
                float _Alcance;
            CBUFFER_END

            Meio VerticeDaTerra(Entrada entrada)
            {
                Meio saida = Vertice(entrada);
                float3 balanco = BalancarPeca(saida.positionWS.xz, entrada.uv);
                saida.positionWS.y += balanco.y;
                saida.normalWS -= float3(balanco.x, 0, balanco.z);
                saida.positionCS = TransformWorldToHClip(saida.positionWS);
                return saida;
            }

            half4 Fragmento(Meio meio) : SV_Target
            {
                float2 p = meio.positionWS.xz;
                float2 uv = (p - _Area.xy) / _Area.zw;
                float borda = SAMPLE_TEXTURE2D(_Distancias, sampler_Distancias, uv).r * _Alcance;
                half topo = smoothstep(0.55, 0.95, meio.uv.x);

                // Conquista: a cor nova se espalha em círculo, com a beirada irregular e acesa.
                float frente = _Frente.z - distance(p, _Frente.xy) + (Nuvem(p * 4.0) - 0.5) * 0.5;
                half novo = _Frente.z > 0.0 ? smoothstep(0.0, 0.06, frente) : 0.0;
                half fogo = _Frente.z > 0.0 ? exp(-abs(frente) * 12.0) : 0.0;
                half3 dono = lerp(_Cor.rgb, _CorNova.rgb, novo);

                // O terreno fica natural; o dono aparece no contorno aceso, que se apaga para dentro.
                half3 terra = SAMPLE_TEXTURE2D(_Satelite, sampler_Satelite, uv).rgb;
                terra = lerp(dot(terra, half3(0.2126, 0.7152, 0.0722)).xxx, terra, 0.88);
                terra *= 1.0 - 0.45 * smoothstep(0.55, 0.28, distance(p, _Apoio.xy));
                half linha = smoothstep(0.075, 0.045, borda);
                half halo = exp(-borda * 10.0);
                half3 cor = lerp(terra * (1.0 - 0.45 * halo), dono, linha);
                cor = lerp(dono * 0.35, cor, topo);

                float2 inclinacao = (SAMPLE_TEXTURE2D(_Relevo, sampler_Relevo, uv).rg - 0.5) * 12.0;
                float3 normal = meio.normalWS - float3(inclinacao.x, 0, inclinacao.y) * 0.16 * topo * (1.0 - linha);

                half3 brilho = dono * (linha * 1.9 + halo * 0.65) * topo
                    + dono * 0.35 * (1.0 - topo)
                    + _CorDestaque.rgb * (_Destaque * (0.05 + 1.3 * linha + 0.22 * halo) * topo)
                    + half3(3.4, 1.4, 0.35) * fogo * topo;
                return Iluminar(meio, normal, cor, 0, 0.22, brilho, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VerticeSombra
            #pragma fragment FragmentoSombra
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #define BALANCA
            #include "Sombra.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half4 _CorNova;
                half4 _CorDestaque;
                float4 _Frente;
                float4 _Area;
                float4 _Apoio;
                half _Destaque;
                float _Alcance;
            CBUFFER_END
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VerticeProfundidade
            #pragma fragment FragmentoProfundidade
            #define BALANCA
            #include "Sombra.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half4 _CorNova;
                half4 _CorDestaque;
                float4 _Frente;
                float4 _Area;
                float4 _Apoio;
                half _Destaque;
                float _Alcance;
            CBUFFER_END
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VerticeProfundidade
            #pragma fragment FragmentoNormais
            #define BALANCA
            #include "Sombra.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half4 _CorNova;
                half4 _CorDestaque;
                float4 _Frente;
                float4 _Area;
                float4 _Apoio;
                half _Destaque;
                float _Alcance;
            CBUFFER_END
            ENDHLSL
        }
    }
}
