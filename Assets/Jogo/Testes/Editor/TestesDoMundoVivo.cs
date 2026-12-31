using System.IO;
using System.Linq;
using Jogo.Apresentacao;
using Jogo.Mapa;
using NUnit.Framework;
using UnityEngine;

namespace Jogo.Testes
{
    public sealed class TestesDoMundoVivo
    {
        DefinicaoDeMapa mapa;
        AguaNavegavel agua;

        [OneTimeSetUp]
        public void Ler()
        {
            mapa = DefinicaoDeMapa.Ler(File.ReadAllText("Assets/Jogo/Mapas/tradicional.json"));
            agua = new AguaNavegavel(mapa);
        }

        [Test]
        public void NaviosPassamLongeDeTerraEDeTropa()
        {
            var navios = agua.Navios();
            Assert.That(navios.Length, Is.InRange(3, 5));
            foreach (var volta in navios)
            {
                Assert.Greater(volta.Comprimento, 6f, "volta curta demais");
                Conferir(volta, 0.25f);
            }
        }

        [Test]
        public void GaivotasNaoPassamPertoDeNumero() => Conferir(agua.Gaivotas(), 0.65f);

        [Test]
        public void AvioesCruzamOMapaInteiroSemTaparNumero()
        {
            const float altura = 1.9f, inclinacao = 62f;
            var naTela = Vector2.up * (altura / Mathf.Tan(inclinacao * Mathf.Deg2Rad));
            var tropas = mapa.territorios.Select(mapa.LugarDaTropa).ToArray();
            var rotas = RotaAerea.Livres(mapa, altura, inclinacao, 14);
            Assert.AreEqual(14, rotas.Length);
            foreach (var rota in rotas) Assert.GreaterOrEqual(rota.Folga(tropas, naTela), RotaAerea.FolgaMinima);
            var meios = rotas.Select(r => r.Em(0.5f)).ToArray();
            Assert.Greater(meios.Max(m => m.x) - meios.Min(m => m.x), mapa.Area.width / 2f, "aviões todos do mesmo lado");
            Assert.Greater(meios.Max(m => m.y) - meios.Min(m => m.y), mapa.Area.height / 2f, "aviões todos na mesma faixa");
        }

        [Test]
        public void ViradasDosNaviosSaoSuaves()
        {
            foreach (var volta in agua.Navios())
                for (var andado = 0f; andado < volta.Comprimento; andado += 0.1f)
                    Assert.Less(Vector2.Angle(Rumo(volta, andado), Rumo(volta, andado + 0.1f)), 35f, $"quina em {volta.Em(andado)}");

            static Vector2 Rumo(Volta volta, float andado) => volta.Em(andado + 0.35f) - volta.Em(andado - 0.35f);
        }

        [Test]
        public void AltoMarTemLugarDeSobraELongeDeTudo()
        {
            var pontos = agua.AltoMar(1.3f);
            Assert.Greater(pontos.Length, 100);
            foreach (var ponto in pontos.Where((_, i) => i % 7 == 0)) Assert.Greater(Folga(ponto), 1f, ponto.ToString());
        }

        [Test]
        public void BalancoNuncaDesceNemPassaDoMaximo()
        {
            for (var tempo = 0f; tempo < 40f; tempo += 0.37f)
                for (var x = 0f; x < 27f; x += 1.7f)
                    Assert.That(new Balanco(tempo).Altura(new Vector2(x, 14f - x / 2f)), Is.InRange(0f, Balanco.Maximo));
        }

        [Test]
        public void TropaNoAltoDoBalancoFicaEmbaixoDaSeta()
        {
            const float aroDaBase = 0.06f * Miniaturas.Escala;
            Assert.Less(ParametrosDaPeca.Padrao.Altura + aroDaBase + Balanco.Maximo, SetaDeAtaque.AlturaDasPontas);
        }

        void Conferir(Volta volta, float folga)
        {
            for (var andado = 0f; andado < volta.Comprimento; andado += 0.1f)
                Assert.Greater(Folga(volta.Em(andado)), folga, volta.Em(andado).ToString());
        }

        /// <summary>Distância exata até a costa ou a beirada da base mais próxima, negativa dentro da terra.</summary>
        float Folga(Vector2 ponto)
        {
            var contornos = mapa.territorios.SelectMany(mapa.Contornos).ToArray();
            if (contornos.Any(c => Poligono.Contem(c, ponto))) return -1f;
            return Mathf.Min(contornos.Min(c => Poligono.DistanciaAoContorno(c, ponto)),
                mapa.territorios.Min(t => Vector2.Distance(mapa.LugarDaTropa(t), ponto)) - Miniaturas.DiametroDaBase / 2f);
        }
    }
}
