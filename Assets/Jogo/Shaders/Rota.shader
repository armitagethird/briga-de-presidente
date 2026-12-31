Shader "Jogo/Rota"
{
    Properties
    {
        [HDR] _Cor ("Cor", Color) = (0.75, 0.72, 0.62, 0.6)
        [NoScaleOffset] _Distancias ("Distâncias", 2D) = "white" {}
        _Area ("Área do mapa: x, z, largura, altura", Vector) = (0, 0, 1, 1)
        _Alcance ("Alcance das distâncias", Float) = 1
    }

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
            #pragma vertex Vertice
            #pragma fragment Fragmento
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Ondas.hlsl"

            TEXTURE2D(_Distancias);
            SAMPLER(sampler_Distancias);

            CBUFFER_START(UnityPerMaterial)
                half4 _Cor;
                float4 _Area;
                float _Alcance;
            CBUFFER_END

            struct Meio
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            // Boia na mesma onda que o mar: a conta é igual, então a folga entre os dois não muda.
            Meio Vertice(float4 posicao : POSITION, float2 uv : TEXCOORD0)
            {
                Meio saida;
                float3 parado = TransformObjectToWorld(posicao.xyz);
                float verde = SAMPLE_TEXTURE2D_LOD(_Distancias, sampler_Distancias, (parado.xz - _Area.xy) / _Area.zw, 3.0).g;
                float forca = ForcaDasOndas(Costa(verde, _Alcance, parado.xz, _Area));
                saida.positionCS = TransformWorldToHClip(parado + MoverNaOnda(parado.xz, forca));
                saida.uv = uv;
                return saida;
            }

            // uv.x é a distância percorrida, uv.y vai de -1 a 1 na largura.
            half4 Fragmento(Meio meio) : SV_Target
            {
                float x = abs(frac(meio.uv.x * 5.5) - 0.5) * 2.0;
                half traco = smoothstep(0.62, 0.50, x) * smoothstep(1.0, 0.6, abs(meio.uv.y));
                return half4(_Cor.rgb, _Cor.a * traco);
            }
            ENDHLSL
        }
    }
}
