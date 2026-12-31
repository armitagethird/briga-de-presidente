using System.Linq;
using Jogo.Apresentacao;
using Jogo.Mapa;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Jogo.Testes
{
    public sealed class TestesDasTropas
    {
        [TestCase(1, Tropa.Soldado)]
        [TestCase(4, Tropa.Soldado)]
        [TestCase(5, Tropa.Tanque)]
        [TestCase(9, Tropa.Tanque)]
        [TestCase(10, Tropa.Aviao)]
        [TestCase(37, Tropa.Aviao)]
        public void APecaMostraAMaiorUnidade(int exercitos, Tropa esperada) =>
            Assert.AreEqual(esperada, TerritorioVisual.PecaPara(exercitos));

        [Test]
        public void BaseFicaNaTerraOuInteiraNoMar()
        {
            var mapa = DefinicaoDeMapa.Ler(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Jogo/Mapas/tradicional.json").text);
            var terras = mapa.territorios.SelectMany(mapa.Contornos).ToArray();
            foreach (var territorio in mapa.territorios)
            {
                var pontos = Enumerable.Range(0, 48).Select(i => mapa.LugarDaTropa(territorio)
                    + (Vector2)(Quaternion.Euler(0f, 0f, i * 7.5f) * Vector3.right) * (Miniaturas.DiametroDaBase / 2f * (1 + i % 3) / 3f)).ToArray();
                if (mapa.TemPorto(territorio))
                    Assert.IsFalse(pontos.Any(p => terras.Any(t => Poligono.Contem(t, p))), territorio.id + " tem porto em cima da terra");
                else
                    Assert.Greater(pontos.Count(p => mapa.Contornos(territorio).Any(c => Poligono.Contem(c, p))), 48 * 0.8f, territorio.id + " precisa de porto");
            }
        }

        [Test]
        public void BasesNaoSeEncostamECabemNoMapa()
        {
            var mapa = DefinicaoDeMapa.Ler(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Jogo/Mapas/tradicional.json").text);
            var bases = mapa.territorios.Select(t => (t.id, lugar: mapa.LugarDaTropa(t))).ToArray();
            foreach (var (id, lugar) in bases)
            {
                Assert.IsTrue(mapa.Area.Contains(lugar), id);
                foreach (var outra in bases.Where(b => b.id != id))
                    Assert.Greater(Vector2.Distance(lugar, outra.lugar), Miniaturas.DiametroDaBase, $"{id} e {outra.id}");
            }
        }
    }
}
