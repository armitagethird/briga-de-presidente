using System;
using System.Collections.Generic;
using System.Linq;

namespace Jogo.Regras
{
    /// <summary>A última etapa da vez: cada exército pode andar uma vez para um vizinho do mesmo dono, e 1 fica em cada território.</summary>
    public sealed class Movimento
    {
        readonly Tabuleiro tabuleiro;
        /// <summary>Quem ainda pode andar. Quem chega não entra na conta, por isso não anda de novo.</summary>
        readonly Dictionary<string, int> soltos;

        /// <param name="chegaram">Quantos conquistaram cada país nesta vez: já andaram. Pode passar dos que restam, se atacaram dali em seguida.</param>
        public Movimento(Tabuleiro tabuleiro, int jogador, IReadOnlyDictionary<string, int> chegaram)
            : this(tabuleiro, tabuleiro.Territorios.Where(t => tabuleiro.Dono(t) == jogador).ToDictionary(t => t, t => Math.Max(0, tabuleiro.Exercitos(t) - Math.Max(1, chegaram.GetValueOrDefault(t))))) { }

        internal Movimento(Tabuleiro tabuleiro, Dictionary<string, int> soltos) => (this.tabuleiro, this.soltos) = (tabuleiro, soltos);

        public int Soltos(string territorio) => soltos.GetValueOrDefault(territorio);

        public bool PodeSair(string origem) => soltos.Keys.Any(destino => Pode(origem, destino));

        public bool Pode(string origem, string destino) => Soltos(origem) > 0 && soltos.ContainsKey(destino) && tabuleiro.SaoVizinhos(origem, destino);

        public void Mover(string origem, string destino)
        {
            if (!Pode(origem, destino)) throw new JogadaInvalida($"Nenhum exército pode andar de {origem} para {destino}.");
            soltos[origem]--;
            tabuleiro.Mover(origem, destino);
        }
    }
}
