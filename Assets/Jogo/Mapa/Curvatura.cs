using System.Collections.Generic;
using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>
    /// A leve curva do mundo. O mapa é projetado plano e só a altura cai do meio para as beiradas, então x e z valem o mesmo nos dois.
    /// </summary>
    public readonly struct Curvatura
    {
        /// <summary>Triângulo maior que isto é dividido antes de dobrar, senão o meio dos países grandes ficaria reto.</summary>
        public const float MaiorAresta = 0.9f;
        const float RaioPorLargura = 2.4f;

        readonly Vector2 centro;
        readonly float raio;
        /// <summary>Daqui para fora a descida é reta. Se continuasse curvando, os cantos de uma tela larga veriam além do horizonte.</summary>
        readonly float limite;

        public Curvatura(Rect area) => (centro, raio, limite) = (area.center, area.width * RaioPorLargura, area.width * 0.55f);

        public float Altura(Vector2 ponto)
        {
            var distancia = Vector2.Distance(ponto, centro);
            var curvo = Mathf.Min(distancia, limite);
            return -curvo * (distancia - curvo / 2f) / raio;
        }

        /// <summary>Lugar e inclinação de algo em pé sobre a superfície, a uma altura dela.</summary>
        public Pose Apoiar(Vector2 ponto, float altura)
        {
            var cima = Inclinar(Vector3.up, ponto);
            return new Pose(new Vector3(ponto.x, Altura(ponto), ponto.y) + cima * altura, Quaternion.FromToRotation(Vector3.up, cima));
        }

        Vector3 Inclinar(Vector3 normal, Vector2 ponto)
        {
            var queda = Vector2.ClampMagnitude(ponto - centro, limite) / raio;
            return new Vector3(normal.x + normal.y * queda.x, normal.y, normal.z + normal.y * queda.y).normalized;
        }

        /// <summary>Curva uma malha que foi feita plana.</summary>
        public void Dobrar(Mesh malha)
        {
            List<Vector3> vertices = new(), normais = new();
            var uvs = new List<Vector2>();
            malha.GetVertices(vertices);
            malha.GetNormals(normais);
            malha.GetUVs(0, uvs);
            var triangulos = new List<int>(malha.triangles);
            while (Dividir(vertices, normais, uvs, ref triangulos)) { }
            for (var i = 0; i < vertices.Count; i++)
            {
                var ponto = new Vector2(vertices[i].x, vertices[i].z);
                vertices[i] += Vector3.up * Altura(ponto);
                if (normais.Count > 0) normais[i] = Inclinar(normais[i], ponto);
            }
            malha.Clear();
            if (vertices.Count > ushort.MaxValue) malha.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            malha.SetVertices(vertices);
            if (normais.Count > 0) malha.SetNormals(normais);
            malha.SetUVs(0, uvs);
            malha.SetTriangles(triangulos, 0);
            malha.RecalculateBounds();
        }

        /// <summary>
        /// Corta ao meio toda aresta grande. A decisão depende só da aresta, então os dois triângulos que a dividem cortam no mesmo ponto.
        /// </summary>
        static bool Dividir(List<Vector3> vertices, List<Vector3> normais, List<Vector2> uvs, ref List<int> triangulos)
        {
            var meios = new Dictionary<(int, int), int>();
            var novos = new List<int>(triangulos.Count);
            for (var i = 0; i < triangulos.Count; i += 3)
            {
                int a = triangulos[i], b = triangulos[i + 1], c = triangulos[i + 2];
                int ab = Meio(a, b), bc = Meio(b, c), ca = Meio(c, a);
                // Gira o triângulo até os cortes caírem num dos quatro casos abaixo.
                for (var giro = 0; giro < 2 && !(ab >= 0 && (ca < 0 || bc >= 0)); giro++) (a, b, c, ab, bc, ca) = (b, c, a, bc, ca, ab);
                if (ab < 0) novos.AddRange(new[] { a, b, c });
                else if (bc < 0) novos.AddRange(new[] { a, ab, c, ab, b, c });
                else if (ca < 0) novos.AddRange(new[] { ab, b, bc, a, ab, bc, a, bc, c });
                else novos.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
            }
            triangulos = novos;
            return meios.Count > 0;

            int Meio(int p, int q)
            {
                var d = vertices[p] - vertices[q];
                if (d.x * d.x + d.z * d.z <= MaiorAresta * MaiorAresta) return -1;
                var chave = p < q ? (p, q) : (q, p);
                if (meios.TryGetValue(chave, out var meio)) return meio;
                vertices.Add((vertices[p] + vertices[q]) / 2f);
                if (normais.Count > 0) normais.Add((normais[p] + normais[q]).normalized);
                uvs.Add((uvs[p] + uvs[q]) / 2f);
                return meios[chave] = vertices.Count - 1;
            }
        }
    }
}
