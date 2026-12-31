using System;
using System.Collections.Generic;
using System.Linq;
using Jogo.Regras;
using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>
    /// Mapa lido de JSON. Os contornos são feitos de arcos (longitude, latitude) compartilhados entre vizinhos,
    /// para que a fronteira dos dois lados seja exatamente a mesma linha.
    /// </summary>
    [Serializable]
    public sealed class DefinicaoDeMapa
    {
        [Serializable]
        public sealed class Arco
        {
            public string id;
            public bool litoral;
            public float[] pontos;
        }

        /// <summary>Uma porção de terra. Territórios com ilhas têm várias.</summary>
        [Serializable]
        public sealed class Parte
        {
            /// <summary>Ids em sequência, com "-" na frente quando o arco é percorrido ao contrário.</summary>
            public string[] arcos;
        }

        [Serializable]
        public sealed class DefinicaoDeTerritorio
        {
            public string id;
            public string nome;
            public string continente;
            public Parte[] partes;
            public float[] ancora;
            /// <summary>Lugar da tropa no mar, para o país em que ela não cabe. Vazio nos outros.</summary>
            public float[] porto;
        }

        [Serializable]
        public sealed class DefinicaoDeContinente
        {
            public string id;
            public string nome;
            public int bonus;
        }

        [Serializable]
        public sealed class Vizinhos
        {
            public string a;
            public string b;
            public bool mar;
        }

        const float Espacamento = 0.06f;

        public string nome;
        /// <summary>
        /// Pares (longitude, x) e (latitude, z) do desenho aberto. Entre dois pares a escala é constante,
        /// o que permite ampliar a Europa como nos tabuleiros.
        /// </summary>
        public float[] meridianos;
        public float[] paralelos;
        public DefinicaoDeContinente[] continentes;
        public Arco[] arcos;
        public DefinicaoDeTerritorio[] territorios;
        public Vizinhos[] vizinhos;
        public Objetivo[] objetivos;
        public int minimoDeJogadores, maximoDeJogadores;

        readonly Dictionary<string, List<Vector2>> linhas = new();

        public static DefinicaoDeMapa Ler(string json) => JsonUtility.FromJson<DefinicaoDeMapa>(json);

        public DefinicaoDeTerritorio Territorio(string id) => Array.Find(territorios, t => t.id == id);

        public Continente[] Continentes() => Array.ConvertAll(continentes, c =>
            new Continente(c.id, c.nome, c.bonus, territorios.Where(t => t.continente == c.id).Select(t => t.id).ToArray()));

        public Regulamento Regulamento() => new(Array.ConvertAll(territorios, t => t.id), Array.ConvertAll(vizinhos, v => (v.a, v.b)), Continentes(), objetivos, minimoDeJogadores, maximoDeJogadores);

        public Vector2 Ancora(DefinicaoDeTerritorio territorio) => Projetar(territorio.ancora[0], territorio.ancora[1]);

        public bool TemPorto(DefinicaoDeTerritorio territorio) => territorio.porto is { Length: 2 };

        public Vector2 LugarDaTropa(DefinicaoDeTerritorio territorio) =>
            TemPorto(territorio) ? Projetar(territorio.porto[0], territorio.porto[1]) : Ancora(territorio);

        public List<Vector2>[] Contornos(DefinicaoDeTerritorio territorio) => Array.ConvertAll(territorio.partes, Contorno);

        List<Vector2> Contorno(Parte parte)
        {
            var contorno = new List<Vector2>();
            foreach (var referencia in parte.arcos)
            {
                var aoContrario = referencia[0] == '-';
                var linha = Linha(aoContrario ? referencia[1..] : referencia);
                var trecho = aoContrario ? Enumerable.Reverse(linha) : linha;
                contorno.AddRange(trecho.Take(linha.Count - 1));
            }
            return contorno;
        }

        public Rect Area => Rect.MinMaxRect(meridianos[1], paralelos[1], meridianos[^1], paralelos[^1]);

        public Curvatura Curvatura => new(Area);

        public Vector2 Projetar(float longitude, float latitude) =>
            new(Interpolar(meridianos, longitude, 0), Interpolar(paralelos, latitude, 0));

        /// <summary>Longitude e latitude de um ponto do desenho.</summary>
        public Vector2 Localizar(Vector2 ponto) => new(Interpolar(meridianos, ponto.x, 1), Interpolar(paralelos, ponto.y, 1));

        static float Interpolar(float[] pares, float valor, int entrada)
        {
            var saida = 1 - entrada;
            var i = 0;
            while (i + 4 < pares.Length && valor > pares[i + 2 + entrada]) i += 2;
            var t = (valor - pares[i + entrada]) / (pares[i + 2 + entrada] - pares[i + entrada]);
            return Mathf.LerpUnclamped(pares[i + saida], pares[i + 2 + saida], t);
        }

        List<Vector2> Linha(string id)
        {
            if (linhas.TryGetValue(id, out var pronta)) return pronta;
            var arco = Array.Find(arcos, a => a.id == id) ?? throw new ArgumentException($"O mapa '{nome}' não tem o arco '{id}'.");
            var pontos = new List<Vector2>();
            for (var i = 0; i < arco.pontos.Length; i += 2) pontos.Add(Projetar(arco.pontos[i], arco.pontos[i + 1]));
            return linhas[id] = Desenhar(pontos, arco.litoral ? 0.02f : 0.012f, Semente(id));
        }

        /// <summary>Suaviza com Catmull-Rom, espaça por igual e treme um pouco a linha, menos nas pontas.</summary>
        static List<Vector2> Desenhar(List<Vector2> pontos, float tremor, float semente)
        {
            var curva = new List<Vector2> { pontos[0] };
            for (var i = 0; i < pontos.Count - 1; i++)
            {
                Vector2 antes = pontos[Mathf.Max(i - 1, 0)], depois = pontos[Mathf.Min(i + 2, pontos.Count - 1)];
                var partes = Mathf.Max(2, Mathf.CeilToInt(Vector2.Distance(pontos[i], pontos[i + 1]) / 0.02f));
                for (var k = 1; k <= partes; k++) curva.Add(CatmullRom(antes, pontos[i], pontos[i + 1], depois, k / (float)partes));
            }

            var comprimento = 0f;
            for (var i = 1; i < curva.Count; i++) comprimento += Vector2.Distance(curva[i - 1], curva[i]);
            var trechos = Mathf.Max(2, Mathf.RoundToInt(comprimento / Espacamento));
            var linha = new List<Vector2>(trechos + 1) { curva[0] };
            var indice = 1;
            var percorrido = 0f;
            for (var t = 1; t < trechos; t++)
            {
                var alvo = comprimento * t / trechos;
                while (percorrido + Vector2.Distance(curva[indice - 1], curva[indice]) < alvo)
                    percorrido += Vector2.Distance(curva[indice - 1], curva[indice++]);
                var direcao = curva[indice] - curva[indice - 1];
                var ponto = curva[indice - 1] + direcao.normalized * (alvo - percorrido);
                var normal = new Vector2(-direcao.y, direcao.x).normalized;
                var perto = Mathf.Clamp01(Mathf.Min(alvo, comprimento - alvo) / 0.3f);
                linha.Add(ponto + normal * (Ruido(alvo, semente) * tremor * perto));
            }
            linha.Add(curva[^1]);
            return linha;
        }

        static float Ruido(float distancia, float semente) =>
            (Mathf.PerlinNoise(distancia * 2.3f, semente) - 0.5f) * 2f + (Mathf.PerlinNoise(distancia * 6.1f, semente + 7.7f) - 0.5f) * 0.9f;

        static Vector2 CatmullRom(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        /// <summary>O GetHashCode de string pode mudar entre execuções. Esta soma não muda.</summary>
        static float Semente(string id) => id.Aggregate(17, (soma, letra) => (soma * 31 + letra) % 9973) * 0.137f;
    }
}
