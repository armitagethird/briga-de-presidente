#ifndef JOGO_COMUM_INCLUDED
#define JOGO_COMUM_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float Aleatorio(float2 p)
{
    float3 q = frac(float3(p.xyx) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float Ruido(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Aleatorio(i), Aleatorio(i + float2(1, 0)), f.x),
                lerp(Aleatorio(i + float2(0, 1)), Aleatorio(i + 1.0), f.x), f.y);
}

float Nuvem(float2 p)
{
    float soma = 0.0, peso = 0.5;
    for (int i = 0; i < 4; i++)
    {
        soma += Ruido(p) * peso;
        p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p);
        peso *= 0.5;
    }
    return soma;
}

struct Entrada
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
};

struct Meio
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS : TEXCOORD1;
    float2 uv : TEXCOORD2;
};

Meio Vertice(Entrada entrada)
{
    Meio saida;
    saida.positionWS = TransformObjectToWorld(entrada.positionOS.xyz);
    saida.positionCS = TransformWorldToHClip(saida.positionWS);
    saida.normalWS = TransformObjectToWorldNormal(entrada.normalOS);
    saida.uv = entrada.uv;
    return saida;
}

half4 Iluminar(Meio meio, float3 normal, half3 cor, half metal, half liso, half3 brilho, half oclusao)
{
    InputData dados = (InputData)0;
    dados.positionWS = meio.positionWS;
    dados.positionCS = meio.positionCS;
    dados.normalWS = normalize(normal);
    dados.viewDirectionWS = GetWorldSpaceNormalizeViewDir(meio.positionWS);
    dados.shadowCoord = TransformWorldToShadowCoord(meio.positionWS);
    dados.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(meio.positionCS);
    dados.bakedGI = SampleSH(dados.normalWS);
    dados.shadowMask = 1;

    SurfaceData superficie = (SurfaceData)0;
    superficie.albedo = cor;
    superficie.metallic = metal;
    superficie.smoothness = liso;
    superficie.emission = brilho;
    superficie.occlusion = oclusao;
    superficie.normalTS = half3(0, 0, 1);
    superficie.alpha = 1;
    return UniversalFragmentPBR(dados, superficie);
}

#endif
