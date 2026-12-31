using System.Linq;
using Jogo.Regras;
using NUnit.Framework;

namespace Jogo.Testes
{
    public sealed class TestesDasCartas
    {
        const Simbolo T = Simbolo.Triangulo, Q = Simbolo.Quadrado, C = Simbolo.Circulo, X = Simbolo.Coringa;
        static readonly string[] Nomes = Enumerable.Range(0, 42).Select(i => $"t{i}").ToArray();

        /// <summary>Tira sempre a primeira carta do monte.</summary>
        static Cartas Novas() => new(Cartas.Baralho(Nomes), 3, _ => 0);

        /// <summary>O que não for dito é do jogador 2.</summary>
        static Tabuleiro Tabuleiro(params (string territorio, int dono)[] casas)
        {
            var tabuleiro = new Tabuleiro(new (string, string)[0]);
            foreach (var id in Nomes) tabuleiro.Colocar(id, 2, 1);
            foreach (var (territorio, dono) in casas) tabuleiro.Colocar(territorio, dono, 1);
            return tabuleiro;
        }

        [Test]
        public void BaralhoTem14DeCadaSimboloE2Coringas()
        {
            var baralho = Cartas.Baralho(Nomes).ToArray();
            Assert.AreEqual(44, baralho.Length);
            foreach (var simbolo in new[] { T, Q, C }) Assert.AreEqual(14, baralho.Count(c => c.Simbolo == simbolo));
            Assert.AreEqual(2, baralho.Count(c => c.Simbolo == X && c.Territorio == null));
        }

        [TestCase(T, T, T, true)]
        [TestCase(T, Q, C, true)]
        [TestCase(T, T, Q, false)]
        [TestCase(T, T, X, true)]
        [TestCase(T, Q, X, true)]
        [TestCase(C, X, X, true)]
        public void TresIguaisOuTresDiferentes(Simbolo a, Simbolo b, Simbolo c, bool vale) =>
            Assert.AreEqual(vale, Cartas.Combinam(new[] { a, b, c }.Select(s => new Carta(s, null)).ToArray()));

        [Test]
        public void SoTresCartasFazemTroca() =>
            Assert.IsFalse(Cartas.Combinam(new[] { new Carta(T, "a"), new Carta(T, "b") }));

        [Test]
        public void ValorSobePelaMesaToda()
        {
            var cartas = Novas();
            var tabuleiro = Tabuleiro(("t0", 2));
            foreach (var valor in new[] { 4, 6, 8, 10, 12, 15, 20, 25, 30 })
            {
                Assert.AreEqual(valor, cartas.ValorDaTroca);
                for (var i = 0; i < 3; i++) cartas.Comprar(0);
                Assert.AreEqual(valor, cartas.Trocar(0, new[] { 0, 1, 2 }, tabuleiro).Exercitos);
            }
        }

        [Test]
        public void PaisDoJogadorNaCartaGanhaDois()
        {
            var cartas = Novas();
            foreach (var id in new[] { "t0", "t1", "t2" }) cartas.Entregar(1, id);
            var tabuleiro = Tabuleiro(("t0", 1), ("t1", 0), ("t2", 1));
            var troca = cartas.Trocar(1, new[] { 0, 1, 2 }, tabuleiro);
            CollectionAssert.AreEqual(new[] { "t0", "t2" }, troca.Reforcados);
            Assert.AreEqual((3, 1, 3), (tabuleiro.Exercitos("t0"), tabuleiro.Exercitos("t1"), tabuleiro.Exercitos("t2")));
            Assert.IsEmpty(cartas.Mao(1));
        }

        [Test]
        public void TrocaQueNaoValeNaoMexeEmNada()
        {
            var cartas = Novas();
            foreach (var id in new[] { "t0", "t3", "t1" }) cartas.Entregar(0, id);
            var tabuleiro = Tabuleiro(("t0", 0));
            Assert.Throws<JogadaInvalida>(() => cartas.Trocar(0, new[] { 0, 1, 2 }, tabuleiro));
            Assert.Throws<JogadaInvalida>(() => cartas.Trocar(0, new[] { 0, 0, 0 }, tabuleiro), "a mesma carta não vale por três");
            Assert.AreEqual((3, 4, 1), (cartas.Mao(0).Count, cartas.ValorDaTroca, tabuleiro.Exercitos("t0")));
        }

        [Test]
        public void ObrigatoriaComCincoESempreHaOQueTrocar()
        {
            var cartas = Novas();
            foreach (var id in new[] { "t0", "t3", "t1", "t4" }) cartas.Entregar(0, id);
            var tabuleiro = Tabuleiro(("t0", 1));
            Assert.IsFalse(cartas.TrocaObrigatoria(0));
            Assert.IsEmpty(cartas.Sugerir(0, tabuleiro));
            cartas.Entregar(0, "t2");
            Assert.IsTrue(cartas.TrocaObrigatoria(0));
            Assert.AreEqual(3, cartas.Sugerir(0, tabuleiro).Length);
        }

        /// <summary>A sugestão aproveita os países do jogador e guarda o coringa para depois.</summary>
        [Test]
        public void SugestaoPrefereOQueRendeMais()
        {
            var cartas = Novas();
            foreach (var id in new[] { null, "t0", "t1", "t2", "t5" }) cartas.Entregar(0, id);
            CollectionAssert.AreEqual(new[] { 1, 2, 4 }, cartas.Sugerir(0, Tabuleiro(("t5", 0), ("t0", 1), ("t1", 1), ("t2", 1))));
        }

        [Test]
        public void MonteVazioReaproveitaODescarte()
        {
            var cartas = Novas();
            for (var i = 0; i < 44; i++) cartas.Comprar(1);
            cartas.Comprar(0);
            Assert.IsEmpty(cartas.Mao(0), "não há carta nenhuma sobrando");
            var tabuleiro = Tabuleiro(("t0", 2));
            cartas.Trocar(1, cartas.Sugerir(1, tabuleiro), tabuleiro);
            cartas.Comprar(0);
            Assert.AreEqual((1, 41), (cartas.Mao(0).Count, cartas.Mao(1).Count));
        }

        [Test]
        public void QuemEliminaHerdaENoFimDaVezFicaComCinco()
        {
            var cartas = Novas();
            for (var i = 0; i < 4; i++) cartas.Comprar(0);
            for (var i = 0; i < 3; i++) cartas.Comprar(1);
            cartas.Herdar(1, 0);
            Assert.AreEqual((7, 0), (cartas.Mao(0).Count, cartas.Mao(1).Count));
            cartas.DescartarSobra(0);
            Assert.AreEqual(5, cartas.Mao(0).Count);
        }

        [Test]
        public void TrocaEntraNoReforcoDaVez()
        {
            var reforco = new Reforco(Tabuleiro(("t0", 0)), new Continente[0], 0);
            reforco.Somar(4);
            Assert.AreEqual(7, reforco.Restam);
        }
    }
}
