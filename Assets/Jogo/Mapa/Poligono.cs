using System.Collections.Generic;
using UnityEngine;

namespace Jogo.Mapa
{
    public static class Poligono
    {
        /// <summary>Positiva quando o contorno gira no sentido anti-horário visto de cima.</summary>
        public static float AreaComSinal(IReadOnlyList<Vector2> pontos)
        {
            var soma = 0f;
            for (int i = 0, j = pontos.Count - 1; i < pontos.Count; j = i++) soma += Cruz(pontos[j], pontos[i]);
            return soma / 2f;
        }

        public static bool Contem(IReadOnlyList<Vector2> pontos, Vector2 p)
        {
            var dentro = false;
            for (int i = 0, j = pontos.Count - 1; i < pontos.Count; j = i++)
            {
                Vector2 a = pontos[i], b = pontos[j];
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) dentro = !dentro;
            }
            return dentro;
        }

        public static float DistanciaAoContorno(IReadOnlyList<Vector2> pontos, Vector2 p)
        {
            var menor = float.MaxValue;
            for (int i = 0, j = pontos.Count - 1; i < pontos.Count; j = i++)
            {
                Vector2 a = pontos[j], ab = pontos[i] - a;
                var t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
                menor = Mathf.Min(menor, Vector2.Distance(p, a + ab * t));
            }
            return menor;
        }

        /// <summary>
        /// Recua o contorno para dentro sem mudar a quantidade de vértices. Onde o recuo inverteria uma aresta
        /// (pontas e reentrâncias mais finas que o recuo), os dois vértices dela se fundem. Laços que sobrem viram um ponto.
        /// </summary>
        public static Vector2[] Recuar(IReadOnlyList<Vector2> contorno, float distancia)
        {
            const float passoMaximo = 0.01f;
            var n = contorno.Count;
            var atual = new Vector2[n];
            for (var i = 0; i < n; i++) atual[i] = contorno[i];
            var passos = Mathf.CeilToInt(distancia / passoMaximo);
            for (var passo = 0; passo < passos; passo++)
            {
                var proximo = new Vector2[n];
                for (var i = 0; i < n; i++) proximo[i] = atual[i] - NormalParaFora(atual, i) * (distancia / passos);
                for (var rodada = 0; rodada < 4; rodada++)
                    for (var i = 0; i < n; i++)
                    {
                        var j = (i + 1) % n;
                        if (Vector2.Dot(proximo[j] - proximo[i], contorno[j] - contorno[i]) > 0f) continue;
                        proximo[i] = proximo[j] = (proximo[i] + proximo[j]) / 2f;
                    }
                atual = proximo;
            }
            DesfazerLacos(atual);
            return atual;
        }

        static void DesfazerLacos(Vector2[] pontos)
        {
            var n = pontos.Length;
            for (var i = 0; i < n; i++)
                for (var passo = n / 2; passo >= 2; passo--)
                {
                    var j = (i + passo) % n;
                    if (!Cruzam(pontos[i], pontos[(i + 1) % n], pontos[j], pontos[(j + 1) % n], out var cruzamento)) continue;
                    for (var k = 1; k <= passo; k++) pontos[(i + k) % n] = cruzamento;
                    break;
                }
        }

        static bool Cruzam(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out Vector2 cruzamento)
        {
            Vector2 ab = b - a, cd = d - c;
            var divisor = Cruz(ab, cd);
            float t = Cruz(c - a, cd) / divisor, u = Cruz(c - a, ab) / divisor;
            cruzamento = a + ab * t;
            return divisor != 0f && t > 0f && t < 1f && u > 0f && u < 1f;
        }

        public static Vector2 NormalParaFora(IReadOnlyList<Vector2> pontos, int i)
        {
            var n = pontos.Count;
            Vector2 antes = Vector2.zero, depois = Vector2.zero;
            for (var k = 1; k < n && antes.sqrMagnitude < 1e-10f; k++) antes = pontos[i] - pontos[(i - k + n) % n];
            for (var k = 1; k < n && depois.sqrMagnitude < 1e-10f; k++) depois = pontos[(i + k) % n] - pontos[i];
            var tangente = antes.normalized + depois.normalized;
            if (tangente.sqrMagnitude < 1e-6f) tangente = depois;
            return new Vector2(tangente.y, -tangente.x).normalized;
        }

        /// <summary>Corte de orelhas. Devolve índices no sentido anti-horário visto de cima.</summary>
        public static List<int> Triangular(IReadOnlyList<Vector2> pontos)
        {
            var restantes = new List<int>(pontos.Count);
            for (var i = 0; i < pontos.Count; i++)
                if (restantes.Count == 0 || (pontos[i] - pontos[restantes[^1]]).sqrMagnitude > 1e-10f) restantes.Add(i);
            while (restantes.Count > 3 && (pontos[restantes[0]] - pontos[restantes[^1]]).sqrMagnitude <= 1e-10f)
                restantes.RemoveAt(restantes.Count - 1);

            var triangulos = new List<int>((restantes.Count - 2) * 3);
            while (restantes.Count > 3)
            {
                var orelha = MelhorOrelha(pontos, restantes);
                var n = restantes.Count;
                AdicionarTriangulo(pontos, triangulos, restantes[(orelha - 1 + n) % n], restantes[orelha], restantes[(orelha + 1) % n]);
                restantes.RemoveAt(orelha);
            }
            AdicionarTriangulo(pontos, triangulos, restantes[0], restantes[1], restantes[2]);
            return triangulos;
        }

        static void AdicionarTriangulo(IReadOnlyList<Vector2> pontos, List<int> triangulos, int a, int b, int c)
        {
            if (Cruz(pontos[b] - pontos[a], pontos[c] - pontos[a]) <= 0f) return;
            triangulos.Add(a);
            triangulos.Add(b);
            triangulos.Add(c);
        }

        static int MelhorOrelha(IReadOnlyList<Vector2> pontos, List<int> restantes)
        {
            var n = restantes.Count;
            var melhor = -1;
            var menorDiagonal = float.MaxValue;
            var menosPior = 0;
            var maiorCruz = float.MinValue;
            for (var i = 0; i < n; i++)
            {
                Vector2 a = pontos[restantes[(i - 1 + n) % n]], b = pontos[restantes[i]], c = pontos[restantes[(i + 1) % n]];
                var cruz = Cruz(b - a, c - a);
                if (cruz > maiorCruz) (maiorCruz, menosPior) = (cruz, i);
                if (cruz < 0f || (c - a).sqrMagnitude >= menorDiagonal || TemPontoDentro(pontos, restantes, a, b, c)) continue;
                menorDiagonal = (c - a).sqrMagnitude;
                melhor = i;
            }
            return melhor >= 0 ? melhor : menosPior;
        }

        static bool TemPontoDentro(IReadOnlyList<Vector2> pontos, List<int> restantes, Vector2 a, Vector2 b, Vector2 c)
        {
            foreach (var indice in restantes)
            {
                var p = pontos[indice];
                if (p == a || p == b || p == c) continue;
                if (Cruz(b - a, p - a) >= 0f && Cruz(c - b, p - b) >= 0f && Cruz(a - c, p - c) >= 0f) return true;
            }
            return false;
        }

        static float Cruz(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
