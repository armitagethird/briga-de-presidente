using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Jogo.Mapa.Miniaturas;

namespace Jogo.Mapa
{
    /// <summary>O que vive no mar. Tudo aponta para +Z e tem o nível da água em y = 0.</summary>
    public static class MalhasDoMundo
    {
        /// <summary>O casco desce bastante, para a onda não mostrar o fundo dele.</summary>
        public static Mesh Navio()
        {
            Vector2[] casco = { new(0f, 0.21f), new(-0.035f, 0.16f), new(-0.05f, 0.08f), new(-0.05f, -0.19f), new(0.05f, -0.19f), new(0.05f, 0.08f), new(0.035f, 0.16f) };
            var partes = new List<CombineInstance>();
            Juntar(partes, Metal, Chapa(0.13f, casco), Vector3.down * 0.07f);
            Juntar(partes, Pintura, Chapa(0.012f, casco.Select(p => p * 0.84f).ToArray()), Vector3.up * 0.054f);
            Juntar(partes, Pintura, Caixa(0.078f, 0.07f, 0.045f, 0.012f), new Vector3(0f, 0.095f, -0.14f));
            Juntar(partes, Metal, Caixa(0.026f, 0.05f, 0.026f, 0.008f), new Vector3(0f, 0.145f, -0.148f));
            for (var i = 0; i < 4; i++)
                Juntar(partes, i % 2 == 0 ? Metal : Pintura, Caixa(0.07f, i % 3 == 0 ? 0.03f : 0.045f, 0.042f, 0.006f), new Vector3(0f, 0.08f, -0.085f + i * 0.05f));
            return Fechar("Navio", partes, Quaternion.identity);
        }

        /// <summary>O meio do casco fica em y = 0.</summary>
        public static Mesh Submarino()
        {
            var deitado = Quaternion.Euler(90f, 0f, 0f);
            var partes = new List<CombineInstance>();
            Juntar(partes, Pintura, Torno(18, 0f, -0.30f, 0.018f, -0.27f, 0.052f, -0.12f, 0.058f, 0.05f, 0.054f, 0.18f, 0.034f, 0.26f, 0f, 0.29f), Vector3.zero, deitado);
            Juntar(partes, Pintura, Caixa(0.040f, 0.10f, 0.13f, 0.018f), new Vector3(0f, 0.075f, 0.04f));
            Juntar(partes, Pintura, Caixa(0.15f, 0.010f, 0.045f, 0.004f), new Vector3(0f, 0.085f, 0.06f));
            Juntar(partes, Pintura, Caixa(0.012f, 0.13f, 0.05f, 0.004f), new Vector3(0f, 0.02f, -0.24f));
            Juntar(partes, Metal, Torno(10, 0.007f, 0f, 0.007f, 0.10f, 0f, 0.10f), new Vector3(0f, 0.12f, 0.055f));
            Juntar(partes, Marfim, Caixa(0.016f, 0.016f, 0.026f, 0.005f), new Vector3(0f, 0.222f, 0.062f));
            return Fechar("Submarino", partes, Quaternion.identity);
        }

        /// <summary>Só o cone de pedra, estreito para não cobrir a borda da Islândia. A fumaça é do shader.</summary>
        public static Mesh Cratera()
        {
            var partes = new List<CombineInstance>();
            Juntar(partes, Pintura, Torno(14, 0.07f, 0f, 0.052f, 0.03f, 0.032f, 0.085f, 0.022f, 0.09f), Vector3.zero);
            Juntar(partes, Escuro, Torno(14, 0.022f, 0.09f, 0f, 0.07f), Vector3.zero);
            return Fechar("Cratera", partes, Quaternion.identity);
        }

        /// <summary>Risco aceso de y = 0 até y = 1, de frente para a câmera, que fica em -Z.</summary>
        public static Mesh Raio()
        {
            var vertices = new List<Vector3>();
            var triangulos = new List<int>();
            Riscar(0.022f, new(0.02f, 1f), new(-0.07f, 0.78f), new(0.05f, 0.62f), new(-0.05f, 0.38f), new(0.04f, 0.24f), new(-0.01f, 0f));
            Riscar(0.012f, new(0.05f, 0.62f), new(0.15f, 0.47f), new(0.12f, 0.36f), new(0.2f, 0.2f));
            Riscar(0.01f, new(-0.05f, 0.38f), new(-0.14f, 0.26f), new(-0.13f, 0.14f));
            var malha = new Mesh { name = "Raio" };
            malha.SetVertices(vertices);
            malha.SetNormals(Enumerable.Repeat(Vector3.back, vertices.Count).ToArray());
            malha.SetColors(Enumerable.Repeat(Aceso, vertices.Count).ToArray());
            malha.SetTriangles(triangulos, 0);
            malha.RecalculateBounds();
            return malha;

            // De cima para baixo, afinando.
            void Riscar(float meia, params Vector2[] pontos)
            {
                for (var i = 0; i < pontos.Length; i++)
                {
                    var largura = meia * (1f - 0.8f * i / (pontos.Length - 1));
                    vertices.Add(pontos[i] + Vector2.left * largura);
                    vertices.Add(pontos[i] + Vector2.right * largura);
                    if (i == 0) continue;
                    var v = vertices.Count - 4;
                    triangulos.AddRange(new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3 });
                }
            }
        }

        /// <summary>O bando inteiro numa malha só. uv.x vai de 0 no corpo a 1 na ponta da asa e uv.y é o compasso de cada ave.</summary>
        public static Mesh Gaivotas()
        {
            Vector3[] lugares =
            {
                new(0f, 0f, 0.16f), new(-0.13f, 0.02f, 0.05f), new(0.14f, -0.02f, 0.02f), new(-0.27f, 0.03f, -0.1f), new(0.25f, 0.05f, -0.13f), new(-0.4f, -0.01f, -0.21f), new(0.05f, 0.04f, -0.2f),
            };
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangulos = new List<int>();
            for (var ave = 0; ave < lugares.Length; ave++)
            {
                var compasso = ave * 0.618f % 1f;
                Triangulo(new(-0.009f, 0f, -0.01f), new(0f, 0f, 0.036f), new(0.009f, 0f, -0.01f), 0f, 0f, 0f);
                Triangulo(new(0.009f, 0f, -0.01f), new(0f, 0f, -0.036f), new(-0.009f, 0f, -0.01f), 0f, 0f, 0f);
                foreach (var lado in new[] { -1f, 1f })
                {
                    Triangulo(new(lado * 0.005f, 0f, 0.016f), new(lado * 0.045f, 0f, 0.024f), new(lado * 0.005f, 0f, -0.012f), 0f, 0.5f, 0f);
                    Triangulo(new(lado * 0.005f, 0f, -0.012f), new(lado * 0.045f, 0f, 0.024f), new(lado * 0.042f, 0f, 0f), 0f, 0.5f, 0.5f);
                    Triangulo(new(lado * 0.045f, 0f, 0.024f), new(lado * 0.1f, 0f, -0.012f), new(lado * 0.042f, 0f, 0f), 0.5f, 1f, 0.5f);
                }

                void Triangulo(Vector3 a, Vector3 b, Vector3 c, float asaA, float asaB, float asaC)
                {
                    foreach (var (ponto, asa) in new[] { (a, asaA), (b, asaB), (c, asaC) })
                    {
                        triangulos.Add(vertices.Count);
                        vertices.Add(lugares[ave] + ponto);
                        uvs.Add(new Vector2(asa, compasso));
                    }
                }
            }
            var malha = new Mesh { name = "Gaivotas" };
            malha.SetVertices(vertices);
            malha.SetUVs(0, uvs);
            malha.SetTriangles(triangulos, 0);
            malha.RecalculateBounds();
            return malha;
        }

        /// <summary>Quadrado de lado 1 deitado, para nuvem, sombra, rastro e fumaça. uv.y cresce para +Z.</summary>
        public static Mesh Quadro()
        {
            var malha = new Mesh { name = "Quadro" };
            malha.SetVertices(new Vector3[] { new(-0.5f, 0f, -0.5f), new(-0.5f, 0f, 0.5f), new(0.5f, 0f, -0.5f), new(0.5f, 0f, 0.5f) });
            malha.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
            malha.SetUVs(0, new Vector2[] { new(0f, 0f), new(0f, 1f), new(1f, 0f), new(1f, 1f) });
            malha.SetTriangles(new[] { 0, 1, 2, 2, 1, 3 }, 0);
            malha.RecalculateBounds();
            return malha;
        }
    }
}
