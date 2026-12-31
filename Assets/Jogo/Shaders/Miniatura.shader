Shader "Jogo/Miniatura"
{
    Properties
    {
        _Cor ("Cor do dono", Color) = (0.7, 0.2, 0.15, 1)
        _Aceso ("Brilho do aro", Float) = 1.9
        _Apagado ("Apagado", Range(0, 1)) = 0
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
            #pragma vertex VerticePintado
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

            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half _Aceso;
                half _Apagado;
            CBUFFER_END

            struct EntradaPintada
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 acabamento : COLOR;
            };

            struct MeioPintado
            {
                Meio meio;
                half4 acabamento : COLOR;
            };

            MeioPintado VerticePintado(EntradaPintada entrada)
            {
                Entrada simples;
                simples.positionOS = entrada.positionOS;
                simples.normalOS = entrada.normalOS;
                simples.uv = 0;
                MeioPintado saida;
                saida.meio = Vertice(simples);
                saida.acabamento = entrada.acabamento;
                return saida;
            }

            // Acabamento: r é a pintura do dono, g é o que fica aceso, b é metal, alfa zero é marfim e o resto é o corpo escuro.
            half4 Fragmento(MeioPintado entrada) : SV_Target
            {
                half3 a = entrada.acabamento.rgb;
                float3 normal = normalize(entrada.meio.normalWS);
                half contraluz = pow(1.0 - saturate(dot(normal, GetWorldSpaceNormalizeViewDir(entrada.meio.positionWS))), 3.0);
                half3 cor = half3(0.018, 0.024, 0.040);
                cor = lerp(cor, half3(0.085, 0.095, 0.11), a.b);
                cor = lerp(cor, _Cor.rgb * (0.85 + 0.12 * saturate(normal.y)), a.r);
                cor = lerp(cor, _Cor.rgb, a.g);
                half marfim = 1.0 - entrada.acabamento.a;
                cor = lerp(cor, half3(0.92, 0.86, 0.72), marfim);
                half3 brilho = _Cor.rgb * (_Aceso * a.g + 0.45 * contraluz * a.r) + half3(0.55, 0.50, 0.40) * marfim;
                half vivo = 1.0 - 0.82 * _Apagado;
                cor *= vivo;
                brilho *= vivo;
                return Iluminar(entrada.meio, normal, cor, 0.6 * a.b, lerp(0.12 + 0.35 * a.b, 0.32, a.r), brilho, 1);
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
            #include "Sombra.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half _Aceso;
                half _Apagado;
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
            #include "Sombra.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half _Aceso;
                half _Apagado;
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
            #include "Sombra.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                half _Aceso;
                half _Apagado;
            CBUFFER_END
            ENDHLSL
        }
    }
}
