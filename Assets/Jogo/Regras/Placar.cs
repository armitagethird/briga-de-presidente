using System;
using System.Collections.Generic;
using System.Linq;

namespace Jogo.Regras
{
    public sealed class Continente
    {
        public readonly string Id;
        public readonly string Nome;
        public readonly int Bonus;
        public readonly IReadOnlyCollection<string> Territorios;

        public Continente(string id, string nome, int bonus, IReadOnlyCollection<string> territorios) =>
            (Id, Nome, Bonus, Territorios) = (id, nome, bonus, territorios);
    }

    /// <summary>O que um jogador tem na mesa e quanto vai receber no próximo reforço.</summary>
    public sealed class Placar
    {
        const int ReforcoMinimo = 3;

        public int Territorios { get; private set; }
        public int Exercitos { get; private set; }
        public int ReforcoPorTerritorios { get; private set; }
        public int ReforcoPorContinentes { get; private set; }
        public int Reforco => ReforcoPorTerritorios + ReforcoPorContinentes;
        /// <summary>Quantos territórios o jogador tem em cada continente, na ordem recebida.</summary>
        public int[] PorContinente { get; private set; }

        public static Placar Contar(Tabuleiro tabuleiro, IReadOnlyList<Continente> continentes, int jogador)
        {
            var meus = tabuleiro.Territorios.Where(t => tabuleiro.Dono(t) == jogador).ToHashSet();
            var porContinente = continentes.Select(c => c.Territorios.Count(meus.Contains)).ToArray();
            return new Placar
            {
                Territorios = meus.Count,
                Exercitos = meus.Sum(tabuleiro.Exercitos),
                ReforcoPorTerritorios = meus.Count == 0 ? 0 : Math.Max(ReforcoMinimo, meus.Count / 2),
                ReforcoPorContinentes = continentes.Where((c, i) => porContinente[i] == c.Territorios.Count).Sum(c => c.Bonus),
                PorContinente = porContinente,
            };
        }
    }
}
