using System.Collections.Generic;
using System.Linq;
using Jogo.Regras;
using NUnit.Framework;

namespace Jogo.Testes
{
    public class TestesDeCombate
    {
        sealed class SorteioFixo : ISorteio
        {
            readonly Queue<int> valores;
            public SorteioFixo(params int[] valores) => this.valores = new Queue<int>(valores);
            public int Dado() => valores.Dequeue();
        }

        static Tabuleiro Novo(int exercitosA, int exercitosB)
        {
            var tabuleiro = new Tabuleiro(new[] { ("a", "b"), ("b", "c"), ("a", "d") });
            tabuleiro.Colocar("a", 0, exercitosA);
            tabuleiro.Colocar("b", 1, exercitosB);
            tabuleiro.Colocar("c", 1, 3);
            tabuleiro.Colocar("d", 0, 3);
            return tabuleiro;
        }

        [TestCase(new[] { 6, 3, 1 }, new[] { 5, 4, 2 }, 2, 1)]
        [TestCase(new[] { 1, 6, 3 }, new[] { 2, 4, 5 }, 2, 1)]
        [TestCase(new[] { 6, 6, 6 }, new[] { 6, 6, 6 }, 3, 0)]
        [TestCase(new[] { 1, 1, 6 }, new[] { 5 }, 0, 1)]
        [TestCase(new[] { 4 }, new[] { 4, 1, 1 }, 1, 0)]
        public void CompararMaiorComMaiorEEmpateDaDefesa(int[] ataque, int[] defesa, int baixasAtaque, int baixasDefesa)
        {
            var resultado = Combate.Comparar(ataque, defesa);
            Assert.AreEqual(baixasAtaque, resultado.BaixasAtaque);
            Assert.AreEqual(baixasDefesa, resultado.BaixasDefesa);
        }

        [TestCase(1, 0, 1)]
        [TestCase(2, 1, 2)]
        [TestCase(3, 2, 3)]
        [TestCase(9, 3, 3)]
        public void LimiteDeDados(int exercitos, int ataque, int defesa)
        {
            Assert.AreEqual(ataque, Combate.MaximoDeDadosDeAtaque(exercitos));
            Assert.AreEqual(defesa, Combate.MaximoDeDadosDeDefesa(exercitos));
        }

        [Test]
        public void AtaqueComBaixasNosDoisLados()
        {
            var tabuleiro = Novo(5, 4);
            var ataque = tabuleiro.Atacar("a", "b", 3, new SorteioFixo(6, 3, 1, 5, 4, 2));
            CollectionAssert.AreEqual(new[] { 6, 3, 1 }, ataque.Ataque);
            CollectionAssert.AreEqual(new[] { 5, 4, 2 }, ataque.Defesa);
            Assert.IsFalse(ataque.Conquistou);
            Assert.AreEqual(0, ataque.Movidos);
            Assert.AreEqual(3, tabuleiro.Exercitos("a"));
            Assert.AreEqual(3, tabuleiro.Exercitos("b"));
            Assert.AreEqual(1, tabuleiro.Dono("b"));
        }

        [TestCase(4, 3, 3)]
        [TestCase(10, 3, 3)]
        [TestCase(10, 2, 2)]
        [TestCase(2, 1, 1)]
        public void ConquistaMoveQuemParticipouEDeixaUm(int exercitos, int dados, int movidos)
        {
            var tabuleiro = Novo(exercitos, 1);
            var valores = Enumerable.Repeat(6, dados).Append(1).ToArray();
            var ataque = tabuleiro.Atacar("a", "b", dados, new SorteioFixo(valores));
            Assert.IsTrue(ataque.Conquistou);
            Assert.AreEqual(movidos, ataque.Movidos);
            Assert.AreEqual(0, tabuleiro.Dono("b"));
            Assert.AreEqual(movidos, tabuleiro.Exercitos("b"));
            Assert.AreEqual(exercitos - movidos, tabuleiro.Exercitos("a"));
            Assert.GreaterOrEqual(tabuleiro.Exercitos("a"), 1);
        }

        [Test]
        public void AtaquesInvalidosSaoRecusadosSemMudarNada()
        {
            var tabuleiro = Novo(3, 2);
            var sorteio = new SorteioFixo();
            Assert.Throws<JogadaInvalida>(() => tabuleiro.Atacar("a", "c", 1, sorteio), "não é vizinho");
            Assert.Throws<JogadaInvalida>(() => tabuleiro.Atacar("a", "d", 1, sorteio), "é do mesmo dono");
            Assert.Throws<JogadaInvalida>(() => tabuleiro.Atacar("a", "b", 3, sorteio), "dados demais");
            Assert.Throws<JogadaInvalida>(() => tabuleiro.Atacar("a", "b", 0, sorteio), "sem dados");
            Assert.Throws<JogadaInvalida>(() => Novo(1, 2).Atacar("a", "b", 1, sorteio), "só tem 1 exército");
            Assert.AreEqual(3, tabuleiro.Exercitos("a"));
            Assert.AreEqual(2, tabuleiro.Exercitos("b"));
        }

        [Test]
        public void SorteioCriptograficoCobreOsSeisValores()
        {
            var contagem = new int[7];
            var sorteio = new SorteioCriptografico();
            for (var i = 0; i < 6000; i++) contagem[sorteio.Dado()]++;
            Assert.AreEqual(0, contagem[0]);
            for (var valor = 1; valor <= 6; valor++) Assert.That(contagem[valor], Is.InRange(800, 1200));
        }
    }
}
