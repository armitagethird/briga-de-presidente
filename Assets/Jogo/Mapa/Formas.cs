using System.Collections.Generic;
using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>Malhas simples geradas por código: torneados e caixas de canto arredondado.</summary>
    public static class Formas
    {
        /// <summary>Gira um perfil (raio, altura), de baixo para cima, em volta do eixo vertical.</summary>
        public static Mesh Tornear(IReadOnlyList<Vector2> perfil, int lados)
        {
            var vertices = new List<Vector3>();
            var normais = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangulos = new List<int>();
            for (var trecho = 0; trecho + 1 < perfil.Count; trecho++)
            {
                Vector2 a = perfil[trecho], b = perfil[trecho + 1];
                var direcao = (b - a).normalized;
                var inicio = vertices.Count;
                for (var i = 0; i <= lados; i++)
                {
                    var angulo = i * Mathf.PI * 2f / lados;
                    var fora = new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo));
                    var normal = (fora * direcao.y + Vector3.down * direcao.x).normalized;
                    vertices.Add(fora * a.x + Vector3.up * a.y);
                    vertices.Add(fora * b.x + Vector3.up * b.y);
                    normais.Add(normal);
                    normais.Add(normal);
                    uvs.Add(Vector2.one);
                    uvs.Add(Vector2.one);
                    if (i == lados) continue;
                    var v = inicio + i * 2;
                    triangulos.AddRange(new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3 });
                }
            }
            return Montar("Torneado", vertices, normais, uvs, triangulos);
        }

        /// <summary>Caixa arredondada. Cada face ocupa um sexto da largura da textura, na ordem +X, -X, +Y, -Y, +Z, -Z.</summary>
        public static Mesh CaixaArredondada(Vector3 tamanho, float raio, int divisoes)
        {
            var vertices = new List<Vector3>();
            var normais = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangulos = new List<int>();
            Vector3 metade = tamanho / 2f, miolo = metade - Vector3.one * raio;
            Vector3[] frentes = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            for (var face = 0; face < 6; face++)
            {
                var frente = frentes[face];
                var cima = Mathf.Abs(frente.y) > 0.5f ? Vector3.forward : Vector3.up;
                var lado = Vector3.Cross(cima, frente);
                var inicio = vertices.Count;
                for (var y = 0; y <= divisoes; y++)
                    for (var x = 0; x <= divisoes; x++)
                    {
                        // Concentra as divisões nos cantos, onde está a curva.
                        float u = Curvar(x / (float)divisoes), v = Curvar(y / (float)divisoes);
                        var naCaixa = Vector3.Scale(frente + lado * u + cima * v, metade);
                        var centro = new Vector3(
                            Mathf.Clamp(naCaixa.x, -miolo.x, miolo.x), Mathf.Clamp(naCaixa.y, -miolo.y, miolo.y), Mathf.Clamp(naCaixa.z, -miolo.z, miolo.z));
                        var normal = (naCaixa - centro).normalized;
                        vertices.Add(centro + normal * raio);
                        normais.Add(normal);
                        uvs.Add(new Vector2((face + (u + 1f) / 2f) / 6f, (v + 1f) / 2f));
                        if (x == divisoes || y == divisoes) continue;
                        int i = inicio + y * (divisoes + 1) + x, acima = i + divisoes + 1;
                        triangulos.AddRange(new[] { i, i + 1, acima, acima, i + 1, acima + 1 });
                    }
            }
            return Montar("Caixa", vertices, normais, uvs, triangulos);

            static float Curvar(float t)
            {
                var s = t * 2f - 1f;
                return Mathf.Sign(s) * (1f - Mathf.Pow(1f - Mathf.Abs(s), 2f));
            }
        }

        static Mesh Montar(string nome, List<Vector3> vertices, List<Vector3> normais, List<Vector2> uvs, List<int> triangulos)
        {
            var malha = new Mesh { name = nome };
            malha.SetVertices(vertices);
            malha.SetNormals(normais);
            malha.SetUVs(0, uvs);
            malha.SetTriangles(triangulos, 0);
            malha.RecalculateBounds();
            return malha;
        }
    }
}
