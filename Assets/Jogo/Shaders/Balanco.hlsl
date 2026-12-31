#ifndef JOGO_BALANCO_INCLUDED
#define JOGO_BALANCO_INCLUDED

// Mandadas por Apresentacao/Balanco.cs, que faz a mesma conta para as tropas. Zeradas fora do jogo, o mapa fica parado.
float4 _OndaLonga, _OndaCurta;

/// Altura em y e a inclinação da onda em x e z.
float3 Balancar(float2 p)
{
    float3 soma = 0.0;
    float4 ondas[2] = { _OndaLonga, _OndaCurta };
    for (int i = 0; i < 2; i++)
    {
        float s, c;
        sincos(dot(p, ondas[i].xy) + ondas[i].z, s, c);
        soma += ondas[i].w * float3(ondas[i].x * c, 1.0 + s, ondas[i].y * c);
    }
    return soma;
}

/// Só o topo da peça sobe; a base fica presa embaixo da água e a parede estica, sem abrir vão. uv.x é 0 na base e de 0.5 a 1 na borda.
float3 BalancarPeca(float2 p, float2 uv)
{
    return Balancar(p) * saturate(uv.x * 2.0);
}

#endif
