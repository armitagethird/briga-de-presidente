using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>Fitas em arco que ligam, pelo mar, territórios vizinhos que não se encostam.</summary>
    public static class RotasMaritimas
    {
        const float MeiaLargura = 0.03f;

        public static Mesh Gerar(DefinicaoDeMapa mapa, float altura)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangulos = new List<int>();
            foreach (var vizinho in mapa.vizinhos.Where(v => v.mar))
            {
                var (a, b) = MaisProximos(mapa, vizinho.a, vizinho.b);
                if (Vector2.Distance(a, b) < mapa.Area.width / 2f)
                {
                    Fita(a, b, Vector2.Perpendicular(b - a) * 0.16f);
                    continue;
                }
                // Os dois lados do mundo: a rota sai por uma beirada e volta pela outra.
                foreach (var id in new[] { vizinho.a, vizinho.b })
                {
                    var (costa, beirada) = AteABeirada(mapa, id);
                    Fita(costa, beirada, Vector2.zero);
                }
            }
            var malha = new Mesh { name = "Rotas" };
            malha.SetVertices(vertices);
            malha.SetUVs(0, uvs);
            malha.SetTriangles(triangulos, 0);
            malha.RecalculateBounds();
            return malha;

            void Fita(Vector2 de, Vector2 ate, Vector2 curva)
            {
                const int partes = 24;
                var percorrido = 0f;
                var anterior = de;
                for (var i = 0; i <= partes; i++)
                {
                    var t = i / (float)partes;
                    var ponto = Vector2.Lerp(de, ate, t) + curva * (4f * t * (1f - t));
                    percorrido += Vector2.Distance(anterior, ponto);
                    anterior = ponto;
                    var direcao = ate - de + curva * (4f - 8f * t);
                    var lado = Vector2.Perpendicular(direcao).normalized * MeiaLargura;
                    vertices.Add(new Vector3(ponto.x + lado.x, altura, ponto.y + lado.y));
                    vertices.Add(new Vector3(ponto.x - lado.x, altura, ponto.y - lado.y));
                    uvs.Add(new Vector2(percorrido, -1f));
                    uvs.Add(new Vector2(percorrido, 1f));
                    if (i == partes) continue;
                    var v = vertices.Count - 2;
                    triangulos.AddRange(new[] { v, v + 2, v + 1, v + 1, v + 2, v + 3 });
                }
            }
        }

        /// <summary>Do ponto do território mais perto de uma beirada do mapa até um pouco além dela.</summary>
        public static (Vector2 costa, Vector2 beirada) AteABeirada(DefinicaoDeMapa mapa, string id)
        {
            var lado = mapa.Ancora(mapa.Territorio(id)).x < mapa.Area.center.x ? -1f : 1f;
            var costa = mapa.Contornos(mapa.Territorio(id)).SelectMany(c => c).OrderByDescending(p => p.x * lado).First();
            return (costa, new Vector2((lado < 0f ? mapa.Area.xMin : mapa.Area.xMax) + lado * 0.9f, costa.y));
        }

        static (Vector2, Vector2) MaisProximos(DefinicaoDeMapa mapa, string a, string b)
        {
            var melhor = (Vector2.zero, Vector2.zero);
            var menor = float.MaxValue;
            foreach (var p in mapa.Contornos(mapa.Territorio(a)).SelectMany(c => c))
                foreach (var q in mapa.Contornos(mapa.Territorio(b)).SelectMany(c => c))
                {
                    var distancia = (p - q).sqrMagnitude;
                    if (distancia >= menor) continue;
                    menor = distancia;
                    melhor = (p, q);
                }
            return melhor;
        }
    }
}
