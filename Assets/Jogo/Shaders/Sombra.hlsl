#ifndef JOGO_SOMBRA_INCLUDED
#define JOGO_SOMBRA_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#include "Balanco.hlsl"

float3 _LightDirection;
float3 _LightPosition;

struct EntradaSimples
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
#ifdef BALANCA
    float2 uv : TEXCOORD0;
#endif
};

struct MeioSimples
{
    float4 positionCS : SV_POSITION;
    float3 normalWS : TEXCOORD0;
};

float3 PosicaoNoMundo(EntradaSimples entrada)
{
    float3 posicao = TransformObjectToWorld(entrada.positionOS.xyz);
#ifdef BALANCA
    posicao.y += BalancarPeca(posicao.xz, entrada.uv).y;
#endif
    return posicao;
}

MeioSimples VerticeSombra(EntradaSimples entrada)
{
    MeioSimples saida;
    float3 posicao = PosicaoNoMundo(entrada);
    saida.normalWS = TransformObjectToWorldNormal(entrada.normalOS);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 direcao = normalize(_LightPosition - posicao);
#else
    float3 direcao = _LightDirection;
#endif
    saida.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(posicao, saida.normalWS, direcao)));
    return saida;
}

half4 FragmentoSombra(MeioSimples entrada) : SV_Target { return 0; }

MeioSimples VerticeProfundidade(EntradaSimples entrada)
{
    MeioSimples saida;
    saida.positionCS = TransformWorldToHClip(PosicaoNoMundo(entrada));
    saida.normalWS = TransformObjectToWorldNormal(entrada.normalOS);
    return saida;
}

half4 FragmentoProfundidade(MeioSimples entrada) : SV_Target { return entrada.positionCS.z; }

half4 FragmentoNormais(MeioSimples entrada) : SV_Target { return half4(normalize(entrada.normalWS), 0); }

#endif
