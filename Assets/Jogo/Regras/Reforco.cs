using System.Collections.Generic;
using System.Linq;

namespace Jogo.Regras
{
    /// <summary>Os exércitos que um jogador recebe no começo da vez, até ele colocar todos.</summary>
    public sealed class Reforco
    {
        readonly Tabuleiro tabuleiro;
        readonly int jogador;
        readonly Dictionary<Continente, int> doContinente;

        public Reforco(Tabuleiro tabuleiro, IReadOnlyList<Continente> continentes, int jogador)
        {
            (this.tabuleiro, this.jogador) = (tabuleiro, jogador);
            Livres = Placar.Contar(tabuleiro, continentes, jogador).ReforcoPorTerritorios;
            doContinente = continentes.Where(c => c.Territorios.All(t => tabuleiro.Dono(t) == jogador)).ToDictionary(c => c, c => c.Bonus);
        }

        /// <summary>Continua um reforço que já tinha começado.</summary>
        internal Reforco(Tabuleiro tabuleiro, IReadOnlyList<Continente> continentes, int jogador, int livres, IReadOnlyDictionary<string, int> presos)
        {
            (this.tabuleiro, this.jogador, Livres) = (tabuleiro, jogador, livres);
            doContinente = continentes.Where(c => presos.ContainsKey(c.Id)).ToDictionary(c => c, c => presos[c.Id]);
        }

        internal EstadoDaPartida.BonusPreso[] Guardar() => doContinente.Select(c => new EstadoDaPartida.BonusPreso { continente = c.Key.Id, exercitos = c.Value }).ToArray();

        /// <summary>Os que podem ir para qualquer país.</summary>
        internal int Livres { get; private set; }

        public int Restam => Livres + doContinente.Values.Sum();

        /// <summary>Os exércitos de uma troca de cartas, que podem ir para qualquer país.</summary>
        public void Somar(int exercitos) => Livres += exercitos;

        /// <summary>O que só pode ser colocado dentro de um continente.</summary>
        public IEnumerable<(string continente, int exercitos)> Presos => doContinente.Where(c => c.Value > 0).Select(c => (c.Key.Nome, c.Value));

        public bool Pode(string territorio) => tabuleiro.Dono(territorio) == jogador && (Livres > 0 || Bonus(territorio) != null);

        public void Por(string territorio)
        {
            if (!Pode(territorio)) throw new JogadaInvalida($"{territorio} não pode receber reforço agora.");
            // O bônus sai primeiro: ele só serve ali, e os livres servem em qualquer lugar.
            if (Bonus(territorio) is { } continente) doContinente[continente]--;
            else Livres--;
            tabuleiro.Reforcar(territorio);
        }

        Continente Bonus(string territorio) => doContinente.FirstOrDefault(c => c.Value > 0 && c.Key.Territorios.Contains(territorio)).Key;
    }
}
