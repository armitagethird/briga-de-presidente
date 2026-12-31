Shader "Jogo/Mar"
{
    Properties
    {
        _Fundo ("Água funda", Color) = (0.014, 0.070, 0.150, 1)
        _Crista ("Crista", Color) = (0.035, 0.330, 0.500, 1)
        _Raso ("Água rasa", Color) = (0.050, 0.580, 0.720, 1)
        _Espuma ("Espuma", Color) = (0.75, 0.92, 0.92, 1)
        [HDR] _Atmosfera ("Atmosfera", Color) = (0.080, 0.210, 0.360, 1)
        [NoScaleOffset] _Distancias ("Distâncias", 2D) = "white" {}
        _Area ("Área do mapa: x, z, largura, altura", Vector) = (0, 0, 1, 1)
        _Alcance ("Alcance das distâncias", Float) = 1
    }

    SubShader
    {
        // Depois das peças, para o que elas cobrem ser descartado antes de colorir.
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }

        HLSLINCLUDE
        #pragma target 4.5
        #include "Comum.hlsl"
        #include "Ondas.hlsl"

        TEXTURE2D(_Distancias);
        SAMPLER(sampler_Distancias);

        CBUFFER_START(UnityPerMaterial)
            half4 _Fundo;
            half4 _Crista;
            half4 _Raso;
            half4 _Espuma;
            half4 _Atmosfera;
            float4 _Area;
            float _Alcance;
        CBUFFER_END

        float3 NormalDaOnda(float3 normalDaMalha, float2 inclinacao)
        {
            return normalize(normalDaMalha - float3(inclinacao.x, 0.0, inclinacao.y));
        }

        /// Em uv vai o ponto da água em repouso: a espuma e as cores andam com ela, e a costa não treme.
        Meio VerticeDoMar(Entrada entrada)
        {
            Meio saida;
            float3 parado = TransformObjectToWorld(entrada.positionOS.xyz);
            float verde = SAMPLE_TEXTURE2D_LOD(_Distancias, sampler_Distancias, (parado.xz - _Area.xy) / _Area.zw, 3.0).g;
            float forca = ForcaDasOndas(Costa(verde, _Alcance, parado.xz, _Area));
            saida.positionWS = parado + MoverNaOnda(parado.xz, forca);
            saida.positionCS = TransformWorldToHClip(saida.positionWS);
            saida.normalWS = TransformObjectToWorldNormal(entrada.normalOS);
            saida.uv = parado.xz;
            return saida;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex VerticeDoMar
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

            /// Fila de ondas que rolam: em x o quanto a água clareia subindo até a crista, em y a espuma dela e em z a sombra logo à frente.
            /// Cada onda da fila tem tamanho e falhas próprias, para nenhuma atravessar o mar inteiro.
            half3 Rolar(float2 p, float angulo, float comprimento, half miuda)
            {
                float2 direcao = float2(cos(angulo), sin(angulo));
                float fase = dot(direcao, p) / comprimento, lado = dot(float2(-direcao.y, direcao.x), p) / comprimento;
                // Medida antes de repartir em ondas, senão a emenda entre elas vira um risco.
                float borda = max(length(fwidth(p)) / comprimento, 0.004);
                fase -= _Time.y * 0.17 / sqrt(comprimento);
                float qual = floor(fase), s = fase - qual;
                float forca = smoothstep(0.42, 0.78, Ruido(float2(lado * 0.42 + qual * 7.31, qual * 3.7 + _Time.y * 0.07)));
                float quebra = 1.0 - smoothstep(1.0 - borda * 2.0, 1.0, s);
                float largura = (0.035 + 0.11 * miuda) * forca;
                half espuma = smoothstep(1.0 - largura - borda, 1.0 - largura + borda, s) * quebra * smoothstep(0.10, 0.45, forca);
                return half3(s * s * s * quebra * forca, espuma, exp(-s * 7.0) * forca);
            }

            half4 Fragmento(Meio meio) : SV_Target
            {
                float2 p = meio.uv;
                float verde = SAMPLE_TEXTURE2D(_Distancias, sampler_Distancias, (p - _Area.xy) / _Area.zw).g;
                float costa = Costa(verde, _Alcance, p, _Area);
                float3 onda = InclinarNaOnda(p, ForcaDasOndas(costa));

                // O vento curva as frentes de onda; a miúda arrepia a água e come a beirada da espuma.
                float2 vento = float2(Ruido(p * 0.42 + _Time.y * 0.02), Ruido(p * 0.42 + 31.7 - _Time.y * 0.016)) - 0.5;
                half miuda = Nuvem(p * float2(3.0, 5.5) + vento * 3.0 + _Time.y * float2(-0.10, 0.22));
                float2 curva = p + vento * 1.1;
                half3 grande = Rolar(curva, -1.20, 1.75, miuda), media = Rolar(curva + 9.4, -0.72, 1.10, miuda);
                half aberto = smoothstep(0.12, 0.85, costa);
                half subida = saturate(grande.x + media.x * 0.6) * lerp(0.25, 1.0, aberto);

                half3 cor = _Fundo.rgb * (0.70 + 0.65 * miuda + 0.5 * vento.x);
                cor *= 1.0 - 0.45 * saturate(grande.z + media.z * 0.6) * aberto;
                cor = lerp(cor, _Crista.rgb, 0.85 * subida);
                half espuma = saturate(grande.y + media.y * 0.7) * 0.80 * aberto;

                UNITY_BRANCH
                if (costa < 2.4)
                {
                    // O brilho em volta dos países, menos o que sobra em 2.4, para não aparecer degrau.
                    half raso = max(exp(-costa * 1.9) - 0.0105, 0.0);
                    cor = lerp(cor, _Raso.rgb * (0.80 + 0.45 * miuda), raso);
                    // Ondas que chegam na praia em linhas finas.
                    half chegando = smoothstep(0.88, 0.99, sin((costa + 0.10 * vento.y) * 15.0 + _Time.y * 0.9)) * exp(-costa * 3.6);
                    espuma = max(espuma, max(chegando * 0.8, smoothstep(0.045, 0.0, costa) * 0.5));
                    // Embaixo da terra a distância é zero: escurece o vão entre dois países.
                    cor *= smoothstep(0.0, 0.008, costa);
                }
                cor = lerp(cor, _Espuma.rgb, espuma);

                half4 agua = Iluminar(meio, NormalDaOnda(meio.normalWS, onda.xy), cor, 0, 0.25, 0, 1);

                // Longe do centro o mar se perde no ar, até virar a cor de fundo da câmera.
                float longe = length((p - _Area.xy) / _Area.zw * 2.0 - 1.0);
                half veu = 0.5 * smoothstep(0.95, 2.0, longe) + 0.5 * smoothstep(1.8, 3.2, longe);
                return half4(lerp(agua.rgb, _Atmosfera.rgb, veu), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex VerticeDoMar
            #pragma fragment FragmentoProfundidade

            half4 FragmentoProfundidade(Meio meio) : SV_Target { return meio.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex VerticeDoMar
            #pragma fragment FragmentoNormais

            half4 FragmentoNormais(Meio meio) : SV_Target { return half4(normalize(meio.normalWS), 0); }
            ENDHLSL
        }
    }
}
