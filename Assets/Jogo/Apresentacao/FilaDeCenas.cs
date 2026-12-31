using System.Collections.Generic;

namespace Jogo.Apresentacao
{
    /// <summary>O que merece uma cena dos comandantes, do menos para o mais importante.</summary>
    public enum Ocasiao { Vez, DefesaSegurou, Troca, Conquista, Continente, Eliminacao, Inicio, Vitoria }

    public enum ModoDasCenas { Completas, Curtas, Desligadas }

    /// <summary>Quem joga: a cor, o nome da pessoa e o comandante que ela escolheu.</summary>
    public readonly struct Ator
    {
        public readonly int Cor;
        public readonly string Nome;
        public readonly ComandanteVisual Comandante;

        public Ator(int cor, string nome, ComandanteVisual comandante) => (Cor, Nome, Comandante) = (cor, nome, comandante);
    }

    public readonly struct Cena
    {
        public const int Ninguem = -1;

        public readonly Ocasiao Ocasiao;
        public readonly int Autor, Alvo;
        public readonly string Titulo, Detalhe;
        /// <summary>Cartas que passam do alvo para o autor.</summary>
        public readonly int Cartas;

        public Cena(Ocasiao ocasiao, int autor, int alvo, string titulo, string detalhe, int cartas = 0) =>
            (Ocasiao, Autor, Alvo, Titulo, Detalhe, Cartas) = (ocasiao, autor, alvo, titulo, detalhe, cartas);
    }

    /// <summary>Escolhe a cena que passa e por quanto tempo. As regras já terminaram quando ela é pedida.</summary>
    public sealed class FilaDeCenas
    {
        static readonly Dictionary<Ocasiao, (float completa, float curta)> Duracoes = new()
        {
            [Ocasiao.Vez] = (1.2f, 1.2f), [Ocasiao.DefesaSegurou] = (1.2f, 1.2f), [Ocasiao.Troca] = (1.5f, 1.5f),
            [Ocasiao.Conquista] = (2f, 0.9f), [Ocasiao.Continente] = (2.5f, 1.4f), [Ocasiao.Eliminacao] = (3.5f, 2f),
            [Ocasiao.Inicio] = (5f, 3f), [Ocasiao.Vitoria] = (float.PositiveInfinity, float.PositiveInfinity),
        };

        Cena? pedida;
        bool conquistouNoTurno, repetida;

        public ModoDasCenas Modo;

        /// <summary>Do mesmo lance fica só a mais importante.</summary>
        public void Pedir(Cena cena)
        {
            if (Modo == ModoDasCenas.Desligadas && cena.Ocasiao != Ocasiao.Vitoria) return;
            if (cena.Ocasiao == Ocasiao.Conquista) (repetida, conquistouNoTurno) = (conquistouNoTurno, true);
            if (pedida is not { } outra || cena.Ocasiao >= outra.Ocasiao) pedida = cena;
        }

        public (Cena cena, float duracao)? Proxima()
        {
            if (pedida is not { } cena) return null;
            pedida = null;
            var (completa, curta) = Duracoes[cena.Ocasiao];
            return (cena, Modo == ModoDasCenas.Curtas || repetida && cena.Ocasiao == Ocasiao.Conquista ? curta : completa);
        }

        public bool Vazia => pedida == null;

        public void NovoTurno() => conquistouNoTurno = false;

        public void Limpar() => pedida = null;
    }
}
