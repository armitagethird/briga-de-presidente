using System.Collections.Generic;
using System.Linq;

namespace Jogo.Regras
{
    /// <summary>O que muda de um mapa para outro.</summary>
    public sealed class Regulamento
    {
        public readonly IReadOnlyList<string> Territorios;
        public readonly IReadOnlyList<(string a, string b)> Fronteiras;
        public readonly IReadOnlyList<Continente> Continentes;
        /// <summary>Sem os de eliminar, que dependem de quem está na mesa.</summary>
        public readonly IReadOnlyList<Objetivo> Objetivos;
        public readonly int MinimoDeJogadores, MaximoDeJogadores;

        public Regulamento(IReadOnlyList<string> territorios, IReadOnlyList<(string a, string b)> fronteiras, IReadOnlyList<Continente> continentes,
            IReadOnlyList<Objetivo> objetivos, int minimoDeJogadores, int maximoDeJogadores) =>
            (Territorios, Fronteiras, Continentes, Objetivos, MinimoDeJogadores, MaximoDeJogadores) = (territorios, fronteiras, continentes, objetivos, minimoDeJogadores, maximoDeJogadores);

        /// <summary>O objetivo de quem recebeu a própria cor, ou uma cor que outro eliminou.</summary>
        public Objetivo Reserva => Objetivos.First(o => o.continentes.Length == 0 && o.exercitos == 1);
    }
}
