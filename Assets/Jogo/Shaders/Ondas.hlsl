#ifndef JOGO_ONDAS_INCLUDED
#define JOGO_ONDAS_INCLUDED

#define QUANTAS_ONDAS 4
#define AGUDEZA 2.5

// Direção (x, z), número de onda e amplitude. A menor tem uns 4 vértices da grade por comprimento.
static const float4 ListaDeOndas[QUANTAS_ONDAS] =
{
    float4(0.940, 0.342, 1.85, 0.022),
    float4(0.966, -0.259, 2.73, 0.014),
    float4(0.669, 0.743, 3.93, 0.009),
    float4(0.848, -0.530, 5.70, 0.006),
};

/// Até onde a costa mais próxima, somando o que falta para entrar na textura: fora do mapa vira mar aberto sem emenda.
float Costa(float verde, float alcance, float2 p, float4 area)
{
    return verde * alcance + distance(p, clamp(p, area.xy, area.xy + area.zw));
}

/// O mar se acalma até parar na praia, para a onda não cobrir a borda dos países.
float ForcaDasOndas(float costa)
{
    return smoothstep(0.15, 1.3, costa);
}

float FaseDaOnda(float4 onda, float2 p)
{
    return dot(onda.xy, p) * onda.z - 0.55 * sqrt(onda.z) * _Time.y;
}

/// Soma de Gerstner: quanto o ponto da água em repouso anda em x, y e z.
float3 MoverNaOnda(float2 p, float forca)
{
    float3 soma = 0.0;
    for (int i = 0; i < QUANTAS_ONDAS; i++)
    {
        float4 onda = ListaDeOndas[i];
        float fase = FaseDaOnda(onda, p);
        soma += onda.w * float3(onda.xy * (AGUDEZA * cos(fase)), sin(fase)).xzy;
    }
    return soma * forca;
}

/// Inclinação da mesma soma em x e z, e em z quanto a água está espremida: 1 na crista mais alta possível.
float3 InclinarNaOnda(float2 p, float forca)
{
    float2 inclinacao = 0.0;
    float aperto = 0.0, limite = 0.0;
    for (int i = 0; i < QUANTAS_ONDAS; i++)
    {
        float4 onda = ListaDeOndas[i];
        float fase = FaseDaOnda(onda, p), rampa = onda.z * onda.w;
        inclinacao += onda.xy * (rampa * cos(fase));
        aperto += rampa * sin(fase);
        limite += rampa;
    }
    return float3(inclinacao * forca / (1.0 - AGUDEZA * aperto * forca), aperto * forca / limite);
}

#endif
