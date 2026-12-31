using System.Collections.Generic;
using System.Linq;
using Jogo.Regras;
using NUnit.Framework;

namespace Jogo.Testes
{
    /// <summary>Reforço e movimento, num mapa em linha: a b c (norte) d e (sul).</summary>
    public sealed class TestesDoTurno
    {
        static readonly Continente[] Continentes = { new("norte", "Norte", 5, new[] { "a", "b", "c" }), new("sul", "Sul", 2, new[] { "d", "e" }) };

        static Tabuleiro Tabuleiro(params (string territorio, int dono, int exercitos)[] casas)
        {
            var tabuleiro = new Tabuleiro(new[] { ("a", "b"), ("b", "c"), ("c", "d"), ("d", "e") });
            foreach (var (territorio, dono, exercitos) in casas) tabuleiro.Colocar(territorio, dono, exercitos);
            return tabuleiro;
        }

        [Test]
        public void ReforcoSoEntraEmPaisDoJogadorEAcaba()
        {
            var tabuleiro = Tabuleiro(("a", 0, 1), ("b", 1, 1), ("c", 0, 1), ("d", 1, 1), ("e", 1, 1));
            var reforco = new Reforco(tabuleiro, Continentes, 0);
            Assert.AreEqual(3, reforco.Restam);
            Assert.IsFalse(reforco.Pode("b"));
            Assert.Throws<JogadaInvalida>(() => reforco.Por("b"));
            for (var i = 0; i < 3; i++) reforco.Por("a");
            Assert.AreEqual((4, 0), (tabuleiro.Exercitos("a"), reforco.Restam));
            Assert.Throws<JogadaInvalida>(() => reforco.Por("a"));
        }

        [Test]
        public void BonusDoContinenteSoEntraNele()
        {
            var tabuleiro = Tabuleiro(("a", 0, 1), ("b", 1, 1), ("c", 1, 1), ("d", 0, 1), ("e", 0, 1));
            var reforco = new Reforco(tabuleiro, Continentes, 0);
            Assert.AreEqual(5, reforco.Restam);
            for (var i = 0; i < 3; i++) reforco.Por("a");
            Assert.IsFalse(reforco.Pode("a"), "os 2 que sobram são do Sul");
            Assert.AreEqual(("Sul", 2), reforco.Presos.Single());
            reforco.Por("d");
            reforco.Por("e");
            Assert.AreEqual((0, 2, 2), (reforco.Restam, tabuleiro.Exercitos("d"), tabuleiro.Exercitos("e")));
        }

        /// <summary>Quem começa pelo continente gasta primeiro o que está preso nele, para não perder os livres.</summary>
        [Test]
        public void DentroDoContinenteOBonusSaiPrimeiro()
        {
            var tabuleiro = Tabuleiro(("a", 0, 1), ("b", 1, 1), ("c", 1, 1), ("d", 0, 1), ("e", 0, 1));
            var reforco = new Reforco(tabuleiro, Continentes, 0);
            reforco.Por("d");
            reforco.Por("d");
            Assert.IsEmpty(reforco.Presos);
            Assert.IsTrue(reforco.Pode("a"));
        }

        [Test]
        public void MovimentoSoEntreVizinhosDoJogadorEDeixaUm()
        {
            var tabuleiro = Tabuleiro(("a", 0, 3), ("b", 0, 1), ("c", 0, 1), ("d", 1, 5), ("e", 0, 4));
            var movimento = new Movimento(tabuleiro, 0, new Dictionary<string, int>());
            Assert.IsFalse(movimento.Pode("a", "c"), "não são vizinhos");
            Assert.IsFalse(movimento.Pode("e", "d"), "não é do jogador");
            Assert.IsFalse(movimento.PodeSair("e"));
            Assert.IsFalse(movimento.PodeSair("b"), "só tem 1");
            movimento.Mover("a", "b");
            movimento.Mover("a", "b");
            Assert.AreEqual((1, 3), (tabuleiro.Exercitos("a"), tabuleiro.Exercitos("b")));
            Assert.Throws<JogadaInvalida>(() => movimento.Mover("a", "b"));
        }

        [Test]
        public void CadaExercitoAndaUmaVezSo()
        {
            var tabuleiro = Tabuleiro(("a", 0, 3), ("b", 0, 2), ("c", 0, 1), ("d", 1, 1), ("e", 1, 1));
            var movimento = new Movimento(tabuleiro, 0, new Dictionary<string, int>());
            movimento.Mover("a", "b");
            movimento.Mover("b", "c");
            Assert.AreEqual(0, movimento.Soltos("b"), "o que chegou de a não anda de novo");
            Assert.IsFalse(movimento.Pode("b", "c"));
        }
    }
}
