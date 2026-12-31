using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>Caminho fechado, percorrido em velocidade constante.</summary>
    public sealed class Volta
    {
        readonly Vector2[] pontos;
        public float Comprimento { get; }

        public Volta(Vector2[] pontos, float comprimento) => (this.pontos, Comprimento) = (pontos, comprimento);

        public Vector2 Em(float andado)
        {
            var t = Mathf.Repeat(andado / Comprimento, 1f) * pontos.Length;
            var i = (int)t;
            return Vector2.Lerp(pontos[i % pontos.Length], pontos[(i + 1) % pontos.Length], t - i);
        }
    }

    /// <summary>
    /// Grade do mar com a distância de cada ponto até a terra ou a tropa mais próxima. É cara de montar:
    /// serve para planejar uma vez, na abertura, por onde navios, gaivotas, baleia e tempestade podem passar.
    /// </summary>
    public sealed class AguaNavegavel
    {
        const float Passo = 0.2f;
        const float Margem = 1.5f;
        const float Conforto = 1.2f;

        /// <summary>Pares (longitude, latitude) por onde cada navio dá a volta. Cada um tem o seu mar, então nunca se cruzam.</summary>
        static readonly float[][] LinhasDosNavios =
        {
            new[] { -62f, 35f, -44f, 42f, -30f, 42f, -24f, 30f, -28f, 12f, -48f, 13f, -66f, 24f },
            new[] { -24f, -10f, -4f, -2f, 8f, -38f, -10f, -52f, -44f, -48f },
            new[] { 66f, 0f, 84f, -3f, 104f, -24f, 98f, -50f, 62f, -50f },
            new[] { -162f, 34f, -136f, 32f, -104f, -14f, -98f, -48f, -156f, -48f },
        };
        static readonly float[] LinhaDasGaivotas = { 144f, 14f, 172f, 34f, 188f, 32f, 188f, -16f, 174f, -16f };

        readonly DefinicaoDeMapa mapa;
        readonly Vector2 canto;
        readonly int largura, altura;
        readonly float[] folgas;

        public AguaNavegavel(DefinicaoDeMapa mapa)
        {
            this.mapa = mapa;
            canto = mapa.Area.min - Vector2.one * Margem;
            largura = Mathf.CeilToInt((mapa.Area.width + Margem * 2f) / Passo);
            altura = Mathf.CeilToInt((mapa.Area.height + Margem * 2f) / Passo);
            folgas = new float[largura * altura];

            var contornos = mapa.territorios.Select(mapa.Contornos).ToArray();
            var donos = MapaDeDistancias.Rasterizar(contornos, new Rect(canto, new Vector2(largura, altura) * Passo), largura, altura);
            for (var i = 0; i < folgas.Length; i++) folgas[i] = donos[i] < 0 ? float.MaxValue : 0f;
            // A grade é grossa: ilha e península finas caem entre dois pontos dela, mas a linha da costa não.
            foreach (var ponto in contornos.SelectMany(c => c).SelectMany(c => c)) folgas[Indice(ponto)] = 0f;
            foreach (var territorio in mapa.territorios)
                for (var y = -2; y <= 2; y++)
                    for (var x = -2; x <= 2; x++)
                        folgas[Indice(mapa.LugarDaTropa(territorio) + new Vector2(x, y) * (Miniaturas.DiametroDaBase / 4f))] = 0f;
            Espalhar();
        }

        public Volta[] Navios() => Array.ConvertAll(LinhasDosNavios, linha => Contornar(linha, 0.45f));

        /// <summary>Longe o bastante das tropas para, vistas voando, as gaivotas não ficarem na frente de um número.</summary>
        public Volta Gaivotas() => Contornar(LinhaDasGaivotas, 0.9f);

        /// <summary>Pontos do mapa com pelo menos esta distância de terra e de tropa.</summary>
        public Vector2[] AltoMar(float folga) =>
            Enumerable.Range(0, folgas.Length).Where(i => folgas[i] >= folga).Select(Centro).Where(mapa.Area.Contains).ToArray();

        Volta Contornar(float[] linha, float folga)
        {
            var escalas = Enumerable.Range(0, linha.Length / 2).Select(i => MaisPerto(mapa.Projetar(linha[i * 2], linha[i * 2 + 1]), folga)).ToArray();
            var pontos = new List<Vector2>();
            for (var i = 0; i < escalas.Length; i++) pontos.AddRange(Caminho(escalas[i], escalas[(i + 1) % escalas.Length], folga));
            Alisar(pontos, folga);
            return Espacar(pontos);
        }

        /// <summary>Caminho mais curto pela água, com preferência por passar longe da costa. Não inclui a chegada.</summary>
        List<Vector2> Caminho(int saida, int chegada, float folga)
        {
            var custos = new float[folgas.Length];
            Array.Fill(custos, float.MaxValue);
            var seguinte = new int[folgas.Length];
            custos[chegada] = 0f;
            var fila = new Queue<int>();
            fila.Enqueue(chegada);
            while (fila.Count > 0)
            {
                var atual = fila.Dequeue();
                for (var dy = -1; dy <= 1; dy++)
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        int x = atual % largura + dx, y = atual / largura + dy, vizinho = y * largura + x;
                        if (x < 0 || y < 0 || x >= largura || y >= altura || folgas[vizinho] < folga) continue;
                        var custo = custos[atual] + Mathf.Sqrt(dx * dx + dy * dy) * (1f + 2f * Mathf.Max(0f, Conforto - folgas[vizinho]));
                        if (custo >= custos[vizinho] - 1e-4f) continue;
                        (custos[vizinho], seguinte[vizinho]) = (custo, atual);
                        fila.Enqueue(vizinho);
                    }
            }
            if (custos[saida] == float.MaxValue) throw new InvalidOperationException($"No mapa '{mapa.nome}' não há água entre {Centro(saida)} e {Centro(chegada)}.");
            var caminho = new List<Vector2>();
            for (var i = saida; i != chegada; i = seguinte[i]) caminho.Add(Centro(i));
            return caminho;
        }

        /// <summary>Arredonda as quinas da volta sem deixar ponto nenhum chegar perto demais da costa.</summary>
        void Alisar(List<Vector2> pontos, float folga)
        {
            for (var rodada = 0; rodada < 30; rodada++)
                for (var i = 0; i < pontos.Count; i++)
                {
                    var liso = (pontos[(i + pontos.Count - 1) % pontos.Count] + pontos[i] * 2f + pontos[(i + 1) % pontos.Count]) / 4f;
                    if (folgas[Indice(liso)] >= folga) pontos[i] = liso;
                }
        }

        static Volta Espacar(List<Vector2> pontos)
        {
            var comprimento = pontos.Select((p, i) => Vector2.Distance(p, pontos[(i + 1) % pontos.Count])).Sum();
            var iguais = new Vector2[Mathf.CeilToInt(comprimento / Passo)];
            var trecho = 0;
            var antes = 0f;
            for (var i = 0; i < iguais.Length; i++)
            {
                var alvo = comprimento * i / iguais.Length;
                float tamanho;
                while (antes + (tamanho = Vector2.Distance(pontos[trecho], pontos[(trecho + 1) % pontos.Count])) < alvo && trecho < pontos.Count - 1)
                {
                    antes += tamanho;
                    trecho++;
                }
                iguais[i] = Vector2.MoveTowards(pontos[trecho], pontos[(trecho + 1) % pontos.Count], alvo - antes);
            }
            return new Volta(iguais, comprimento);
        }

        /// <summary>Distância até o obstáculo mais próximo em duas varreduras. Erra até 8% para mais, que as folgas pedidas cobrem.</summary>
        void Espalhar()
        {
            for (var i = 0; i < folgas.Length; i++) Comparar(i, -1);
            for (var i = folgas.Length - 1; i >= 0; i--) Comparar(i, 1);

            void Comparar(int i, int sentido)
            {
                int x = i % largura, y = i / largura;
                Olhar(x + sentido, y, 1f);
                for (var dx = -1; dx <= 1; dx++) Olhar(x + dx, y + sentido, dx == 0 ? 1f : 1.4142f);

                void Olhar(int vx, int vy, float passos)
                {
                    if (vx >= 0 && vy >= 0 && vx < largura && vy < altura) folgas[i] = Mathf.Min(folgas[i], folgas[vy * largura + vx] + passos * Passo);
                }
            }
        }

        int MaisPerto(Vector2 ponto, float folga) =>
            Enumerable.Range(0, folgas.Length).Where(i => folgas[i] >= folga).OrderBy(i => (Centro(i) - ponto).sqrMagnitude).First();

        Vector2 Centro(int i) => canto + new Vector2(i % largura + 0.5f, i / largura + 0.5f) * Passo;

        int Indice(Vector2 ponto)
        {
            var celula = (ponto - canto) / Passo;
            return Mathf.Clamp((int)celula.y, 0, altura - 1) * largura + Mathf.Clamp((int)celula.x, 0, largura - 1);
        }
    }
}
