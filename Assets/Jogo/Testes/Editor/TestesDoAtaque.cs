using System.Linq;
using Jogo.Apresentacao;
using Jogo.Dados;
using Jogo.Mapa;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Jogo.Testes
{
    public sealed class TestesDoAtaque
    {
        static DefinicaoDeMapa Mapa() => DefinicaoDeMapa.Ler(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Jogo/Mapas/tradicional.json").text);

        [Test]
        public void DadosCaemSoEmAguaAberta()
        {
            var mapa = Mapa();
            var tamanho = MaoDeDados.Espaco;
            var areas = AguaAberta.Areas(mapa, tamanho);
            Assert.IsNotEmpty(areas);
            var costas = mapa.territorios.SelectMany(mapa.Contornos).ToArray();
            foreach (var area in areas)
            {
                Assert.AreEqual(tamanho, area.size);
                Assert.IsFalse(costas.SelectMany(c => c).Any(area.Contains), "tem terra na área dos dados");
                Assert.IsFalse(costas.Any(c => Poligono.Contem(c, area.center)));
                Assert.IsFalse(mapa.territorios.Any(t => area.Contains(mapa.LugarDaTropa(t))), "tem peça na área dos dados");
            }
        }

        [Test]
        public void TodoAtaqueTemAguaPertoParaOsDados()
        {
            var mapa = Mapa();
            var areas = AguaAberta.Areas(mapa, MaoDeDados.Espaco);
            var distancias = mapa.territorios.Select(t => areas.Min(a => Vector2.Distance(a.center, mapa.LugarDaTropa(t)))).OrderBy(d => d).ToArray();
            TestContext.WriteLine($"mediana {distancias[21]:0.0}, pior {distancias[^1]:0.0}");
            Assert.Less(distancias[21], 5f);
            Assert.Less(distancias[^1], 8f);
        }

        [Test]
        public void CadaFaceDoDadoTemOsPontosDoSeuValor([NUnit.Framework.Range(1, 6)] int valor)
        {
            var normal = OrientacaoDoDado.Normal(OrientacaoDoDado.FaceDo(valor));
            var pontos = OrientacaoDoDado.Pontos(valor);
            Assert.AreEqual(valor, pontos.Length);
            foreach (var ponto in pontos) Assert.AreEqual(0.5f, Vector3.Dot(ponto, normal), 0.001f);
            Assert.AreEqual(valor, pontos.Distinct().Count());
        }

        [Test]
        public void SetaCresceAteOAlvo()
        {
            Vector3 origem = new(1f, 0.2f, 1f), alvo = new(4f, 0.2f, 3f);
            Assert.AreEqual(origem, SetaDeAtaque.Ponto(origem, alvo, 0f));
            Assert.AreEqual(alvo, SetaDeAtaque.Ponto(origem, alvo, 1f));
            Assert.Greater(SetaDeAtaque.Ponto(origem, alvo, 0.5f).y, 0.6f);
        }

        [Test]
        public void SetaDoAlascaSaiPelaBeirada()
        {
            var mapa = Mapa();
            var trechos = SetaDeAtaque.Trechos(mapa, "alasca", "vladivostok");
            Assert.AreEqual(2, trechos.Length);
            Assert.Less(trechos[0].fim.x, mapa.Area.xMin);
            Assert.Greater(trechos[1].inicio.x, mapa.Area.xMax);
            Assert.AreEqual(1, SetaDeAtaque.Trechos(mapa, "brasil", "argelia_nigeria").Length);
        }

        [Test]
        public void SonsNaoEstouramETerminamEmSilencio([Values] Som som)
        {
            var onda = Sons.Onda(som, 0);
            Assert.IsTrue(onda.All(a => Mathf.Abs(a) <= 1f), "estourou ou deu número inválido");
            Assert.Greater(onda.Max(Mathf.Abs), 0.2f, "quase mudo");
            Assert.Less(Mathf.Abs(onda[^1]), 0.01f, "termina com estalo");
        }
    }
}
