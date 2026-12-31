using Jogo.Regras;
using NUnit.Framework;

namespace Jogo.Testes
{
    public sealed class TestesDoPlacar
    {
        static readonly Continente[] Continentes = { new("norte", "Norte", 5, new[] { "a", "b", "c" }), new("sul", "Sul", 2, new[] { "d", "e" }) };

        static Tabuleiro Tabuleiro(params (string territorio, int dono, int exercitos)[] casas)
        {
            var tabuleiro = new Tabuleiro(new (string, string)[0]);
            foreach (var (territorio, dono, exercitos) in casas) tabuleiro.Colocar(territorio, dono, exercitos);
            return tabuleiro;
        }

        [Test]
        public void SomaTerritoriosExercitosEContinenteCompleto()
        {
            var placar = Placar.Contar(Tabuleiro(("a", 0, 3), ("b", 1, 9), ("c", 0, 1), ("d", 0, 2), ("e", 0, 4)), Continentes, 0);
            Assert.AreEqual(4, placar.Territorios);
            Assert.AreEqual(10, placar.Exercitos);
            Assert.AreEqual(3, placar.ReforcoPorTerritorios);
            Assert.AreEqual(2, placar.ReforcoPorContinentes);
            Assert.AreEqual(5, placar.Reforco);
            Assert.AreEqual(new[] { 2, 2 }, placar.PorContinente);
        }

        [Test]
        public void MetadeDosTerritoriosArredondaParaBaixo()
        {
            var tabuleiro = Tabuleiro();
            for (var i = 0; i < 11; i++) tabuleiro.Colocar($"t{i}", 0, 1);
            Assert.AreEqual(5, Placar.Contar(tabuleiro, new Continente[0], 0).Reforco);
        }

        [Test]
        public void QuemFoiEliminadoNaoRecebeReforco() =>
            Assert.AreEqual(0, Placar.Contar(Tabuleiro(("a", 1, 1)), Continentes, 0).Reforco);
    }
}
