using System.Collections.Generic;
using System.Linq;
using Jogo.Apresentacao;
using Jogo.Mapa;
using NUnit.Framework;
using UnityEngine;

namespace Jogo.Testes
{
    public sealed class TestesDaCurvatura
    {
        static readonly Curvatura Mundo = new(new Rect(0f, 0f, 27f, 14f));

        [Test]
        public void CaiDevagarDoMeioParaAsBeiradas()
        {
            Assert.AreEqual(0f, Mundo.Altura(new Vector2(13.5f, 7f)), 0.0001f);
            Assert.That(Mundo.Altura(new Vector2(0f, 7f)), Is.InRange(-2.2f, -0.8f), "leve, mas visível");
            Assert.AreEqual(Mundo.Altura(new Vector2(0f, 7f)), Mundo.Altura(new Vector2(27f, 7f)), 0.0001f);
        }

        [Test]
        public void QuemSeApoiaFicaEmPeSobreASuperficie()
        {
            var ponto = new Vector2(3f, 11f);
            var pose = Mundo.Apoiar(ponto, 0.5f);
            var chao = new Vector3(ponto.x, Mundo.Altura(ponto), ponto.y);
            Assert.AreEqual(0.5f, Vector3.Distance(chao, pose.position), 0.0001f);
            foreach (var passo in new[] { Vector2.right, Vector2.up })
            {
                var vizinho = ponto + passo * 0.01f;
                var tangente = new Vector3(vizinho.x, Mundo.Altura(vizinho), vizinho.y) - chao;
                Assert.AreEqual(0f, Vector3.Dot(tangente.normalized, pose.up), 0.001f);
            }
        }

        /// <summary>De nenhum lugar a que a câmera vai pode aparecer a beirada do mar.</summary>
        [Test]
        public void MarCobreTudoQueACameraVe([Values(4f / 3f, 16f / 9f, 21f / 9f)] float proporcao, [Values(0.42f, 0.7f, 1f)] float zoom)
        {
            var area = new Rect(0f, 0f, 27f, 14f);
            var mar = MalhaDoMar.Alcance(area);
            var camera = new GameObject("Câmera de teste").AddComponent<Camera>();
            try
            {
                camera.fieldOfView = 32f;
                camera.aspect = proporcao;
                var enquadramento = camera.gameObject.AddComponent<Enquadramento>();
                enquadramento.Configurar(area);
                // Com zoom, a câmera anda até quase a borda do mapa.
                var folga = zoom < 1f ? AguaAberta.Margem / 2f : -area.height;
                foreach (var foco in new[] { new Vector2(-folga, -folga), new Vector2(27f + folga, 14f + folga), new Vector2(-folga, 14f + folga) })
                {
                    enquadramento.Fixar(zoom < 1f ? foco : area.center, zoom);
                    foreach (var canto in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one })
                    {
                        var raio = camera.ViewportPointToRay(canto);
                        var ponto = raio.origin;
                        // Anda pelo raio até furar a superfície curva.
                        while (ponto.y > Mundo.Altura(new Vector2(ponto.x, ponto.z)) && Vector3.Distance(ponto, raio.origin) < 200f) ponto += raio.direction * 0.1f;
                        Assert.IsTrue(mar.Contains(new Vector2(ponto.x, ponto.z)), $"beirada à vista em {ponto}, foco {foco}, mar {mar}");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
            }
        }

        [Test]
        public void DobrarDivideOsTriangulosGrandesSemAbrirFresta()
        {
            var malha = GeradorDePeca.Gerar(new List<Vector2> { new(1f, 1f), new(9f, 1f), new(9f, 6f), new(1f, 6f) }, ParametrosDaPeca.Padrao);
            Mundo.Dobrar(malha);
            var v = malha.vertices;
            var t = malha.triangles;
            var arestas = new Dictionary<(Vector3, Vector3), int>();
            for (var i = 0; i < t.Length; i += 3)
                for (var k = 0; k < 3; k++)
                {
                    Vector3 a = v[t[i + k]], b = v[t[i + (k + 1) % 3]];
                    Assert.LessOrEqual(Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)), Curvatura.MaiorAresta + 0.001f);
                    arestas[(a, b)] = arestas.GetValueOrDefault((a, b)) + 1;
                }
            // Cada aresta de dentro aparece nos dois sentidos; só o anel de baixo fica aberto.
            var soltas = arestas.Keys.Where(e => !arestas.ContainsKey((e.Item2, e.Item1))).ToArray();
            Assert.IsTrue(soltas.All(e => Mathf.Abs(e.Item1.y - Mundo.Altura(new Vector2(e.Item1.x, e.Item1.z))) < 0.001f), "abriu fresta");
            Assert.IsTrue(malha.normals.All(n => Mathf.Abs(n.magnitude - 1f) < 0.001f));
        }
    }
}
