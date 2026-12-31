using System.Collections.Generic;
using UnityEngine;

namespace Jogo.Mapa
{
    public readonly struct ParametrosDaPeca
    {
        public readonly float Altura;
        public readonly float Chanfro;
        public readonly float Folga;

        public ParametrosDaPeca(float altura, float chanfro, float folga)
        {
            Altura = altura;
            Chanfro = chanfro;
            Folga = folga;
        }

        /// <summary>Folga é metade do vão deixado entre peças vizinhas.</summary>
        public static readonly ParametrosDaPeca Padrao = new(0.13f, 0.028f, 0.006f);
    }

    /// <summary>
    /// Transforma um contorno em peça grossa de borda arredondada. uv.x vai de 0 na base a 1 no topo.
    /// </summary>
    public static class GeradorDePeca
    {
        const int SegmentosDoChanfro = 4;

        public static Mesh Gerar(IReadOnlyList<Vector2> contorno, ParametrosDaPeca p)
        {
            var n = contorno.Count;
            var vertices = new List<Vector3>();
            var normais = new List<Vector3>();
            var uvs = new List<Vector2>();

            var parede = Poligono.Recuar(contorno, p.Folga);
            AdicionarAnel(parede, 0f, 0f, new Vector2(0f, 0f));
            // Cada anel parte do anterior: assim uma ponta fina que se fecha continua fechada nos seguintes.
            var ultimo = parede;
            var recuado = 0f;
            for (var k = 0; k <= SegmentosDoChanfro; k++)
            {
                var angulo = Mathf.PI / 2f * k / SegmentosDoChanfro;
                var recuo = p.Chanfro * (1f - Mathf.Cos(angulo));
                ultimo = Poligono.Recuar(ultimo, recuo - recuado);
                recuado = recuo;
                AdicionarAnel(ultimo, p.Altura - p.Chanfro * (1f - Mathf.Sin(angulo)), angulo, new Vector2(0.5f + 0.5f * k / SegmentosDoChanfro, 0f));
            }

            var triangulos = new List<int>();
            var aneis = vertices.Count / n;
            for (var anel = 0; anel < aneis - 1; anel++)
                for (var i = 0; i < n; i++)
                {
                    int j = (i + 1) % n, a = anel * n + i, b = anel * n + j, c = a + n, d = b + n;
                    triangulos.AddRange(new[] { a, c, b, b, c, d });
                }
            var tampa = Poligono.Triangular(ultimo);
            var inicio = (aneis - 1) * n;
            // O Unity usa sentido horário visto de cima, o contrário do contorno.
            for (var i = 0; i < tampa.Count; i += 3)
                triangulos.AddRange(new[] { inicio + tampa[i], inicio + tampa[i + 2], inicio + tampa[i + 1] });

            var malha = new Mesh { name = "Peca" };
            malha.SetVertices(vertices);
            malha.SetNormals(normais);
            malha.SetUVs(0, uvs);
            malha.SetTriangles(triangulos, 0);
            malha.RecalculateBounds();
            return malha;

            void AdicionarAnel(Vector2[] anel, float altura, float angulo, Vector2 uv)
            {
                for (var i = 0; i < n; i++)
                {
                    var fora = Poligono.NormalParaFora(contorno, i);
                    vertices.Add(new Vector3(anel[i].x, altura, anel[i].y));
                    normais.Add(new Vector3(fora.x * Mathf.Cos(angulo), Mathf.Sin(angulo), fora.y * Mathf.Cos(angulo)));
                    uvs.Add(uv);
                }
            }
        }
    }
}
