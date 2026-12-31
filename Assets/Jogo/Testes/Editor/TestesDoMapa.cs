using System.IO;
using System.Linq;
using Jogo.Mapa;
using NUnit.Framework;
using UnityEngine;

namespace Jogo.Testes
{
    public class TestesDoMapa
    {
        static DefinicaoDeMapa Mapa() => DefinicaoDeMapa.Ler(File.ReadAllText("Assets/Jogo/Mapas/tradicional.json"));

        [Test]
        public void VizinhosExistemESaoOsDoTabuleiro()
        {
            var mapa = Mapa();
            Assert.AreEqual(42, mapa.territorios.Length);
            Assert.AreEqual(79, mapa.vizinhos.Length);
            CollectionAssert.AreEquivalent(new[] { 9, 4, 7, 6, 12, 4 }, mapa.Continentes().Select(c => c.Territorios.Count));
            Assert.AreEqual(24, mapa.Continentes().Sum(c => c.Bonus));
            foreach (var vizinho in mapa.vizinhos)
            {
                Assert.IsNotNull(mapa.Territorio(vizinho.a), vizinho.a);
                Assert.IsNotNull(mapa.Territorio(vizinho.b), vizinho.b);
                Assert.AreNotEqual(vizinho.a, vizinho.b);
            }
            foreach (var territorio in mapa.territorios)
                Assert.IsTrue(mapa.vizinhos.Any(v => v.a == territorio.id || v.b == territorio.id), territorio.id);
        }

        [Test]
        public void VizinhosPorTerraSaoOsQueDividemUmaLinha()
        {
            var mapa = Mapa();
            var donos = mapa.territorios
                .SelectMany(t => t.partes.SelectMany(p => p.arcos).Select(arco => (arco: arco.TrimStart('-'), t.id)))
                .GroupBy(par => par.arco, par => par.id);
            var encostam = donos.Select(g => g.Distinct().OrderBy(id => id).ToArray()).Where(g => g.Length == 2).Select(g => $"{g[0]} {g[1]}").Distinct();
            var declarados = mapa.vizinhos.Where(v => !v.mar).Select(v => string.Join(" ", new[] { v.a, v.b }.OrderBy(id => id)));
            CollectionAssert.AreEquivalent(declarados, encostam);
        }

        [Test]
        public void LocalizarDesfazProjetar()
        {
            var mapa = Mapa();
            foreach (var lugar in new[] { new Vector2(-51.7f, 4.2f), new Vector2(12f, 48f), new Vector2(175f, 66f), new Vector2(-160f, -50f) })
                Assert.Less(Vector2.Distance(lugar, mapa.Localizar(mapa.Projetar(lugar.x, lugar.y))), 0.001f);
        }

        [Test]
        public void RotaQueDaAVoltaNoMundoNaoPassaPorCimaDePais()
        {
            var mapa = Mapa();
            var (alasca, beirada) = RotasMaritimas.AteABeirada(mapa, "alasca");
            Assert.Less(beirada.x, mapa.Area.xMin);
            var terras = mapa.territorios.SelectMany(mapa.Contornos).ToArray();
            for (var i = 1; i < 20; i++)
                Assert.IsFalse(terras.Any(t => Poligono.Contem(t, Vector2.Lerp(alasca, beirada, i / 20f))));
        }

        [Test]
        public void ContornosFechamGiramNoMesmoSentidoEContemAAncora()
        {
            var mapa = Mapa();
            foreach (var territorio in mapa.territorios)
            {
                var contornos = mapa.Contornos(territorio);
                Assert.IsTrue(contornos.Any(c => Poligono.Contem(c, mapa.Ancora(territorio))), territorio.id);
                foreach (var contorno in contornos)
                {
                    Assert.Greater(Poligono.AreaComSinal(contorno), 0f, territorio.id);
                    for (var i = 0; i < contorno.Count; i++)
                        Assert.Less(Vector2.Distance(contorno[i], contorno[(i + 1) % contorno.Count]), 0.25f, $"{territorio.id} abre em {i}");
                }
            }
        }

        [Test]
        public void PecasTemTopoInteiroEViradoParaCima()
        {
            var mapa = Mapa();
            foreach (var territorio in mapa.territorios)
            foreach (var contorno in mapa.Contornos(territorio))
            {
                var malha = GeradorDePeca.Gerar(contorno, ParametrosDaPeca.Padrao);
                var vertices = malha.vertices;
                var triangulos = malha.triangles;
                var topo = 0f;
                for (var i = 0; i < triangulos.Length; i += 3)
                {
                    Vector3 a = vertices[triangulos[i]], b = vertices[triangulos[i + 1]], c = vertices[triangulos[i + 2]];
                    var normal = Vector3.Cross(b - a, c - a);
                    var plano = Mathf.Min(a.y, b.y, c.y) > ParametrosDaPeca.Padrao.Altura - 1e-4f;
                    if (!plano) continue;
                    Assert.GreaterOrEqual(normal.y, -1e-5f, $"{territorio.id}: triângulo do topo virado para baixo");
                    topo += normal.y / 2f;
                }
                var area = Poligono.AreaComSinal(contorno);
                var perimetro = contorno.Select((ponto, i) => Vector2.Distance(ponto, contorno[(i + 1) % contorno.Count])).Sum();
                var recuo = ParametrosDaPeca.Padrao.Folga + ParametrosDaPeca.Padrao.Chanfro;
                Assert.That(topo, Is.InRange(area - perimetro * recuo * 1.15f, area), territorio.id);
                Object.DestroyImmediate(malha);
            }
        }
    }
}
