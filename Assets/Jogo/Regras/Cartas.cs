using System;
using System.Collections.Generic;
using System.Linq;

namespace Jogo.Regras
{
    /// <summary>A virada é a carta de outra pessoa: existe, mas daqui não se vê.</summary>
    public enum Simbolo { Triangulo, Quadrado, Circulo, Coringa, Virada }

    /// <summary>O coringa não tem território.</summary>
    public readonly struct Carta
    {
        public readonly Simbolo Simbolo;
        public readonly string Territorio;

        public Carta(Simbolo simbolo, string territorio) => (Simbolo, Territorio) = (simbolo, territorio);
    }

    [Serializable]
    public struct Troca
    {
        public int Exercitos;
        /// <summary>Países do jogador que estavam nas cartas. Já receberam o extra.</summary>
        public string[] Reforcados;

        public Troca(int exercitos, string[] reforcados) => (Exercitos, Reforcados) = (exercitos, reforcados);
    }

    /// <summary>O baralho da mesa: o monte, o descarte, a mão de cada um e o valor da próxima troca, que é o mesmo para todos.</summary>
    public sealed class Cartas
    {
        const int PorTroca = 3, LimiteDaMao = 5, Coringas = 2, ExtraPorPais = 2;
        static readonly int[] Valores = { 4, 6, 8, 10, 12, 15, 20 };
        const int AumentoDepois = 5;

        readonly List<Carta>[] maos;
        readonly List<Carta> monte, descarte = new();
        /// <summary>Recebe quantas cartas há e devolve a posição de uma delas.</summary>
        readonly Func<int, int> sortear;
        int trocas;

        public Cartas(IEnumerable<Carta> baralho, int jogadores, Func<int, int> sortear)
        {
            (monte, this.sortear) = (baralho.ToList(), sortear);
            maos = Enumerable.Range(0, jogadores).Select(_ => new List<Carta>()).ToArray();
        }

        internal Cartas(EstadoDaPartida estado, int jogadores, Func<int, int> sortear) : this(estado.monte.Select(Abrir), jogadores, sortear)
        {
            descarte.AddRange(estado.descarte.Select(Abrir));
            trocas = estado.trocas;
            foreach (var jogador in estado.jogadores) maos[jogador.cor].AddRange(jogador.mao.Select(Abrir));
        }

        internal void Guardar(EstadoDaPartida estado)
        {
            (estado.monte, estado.descarte, estado.trocas) = (monte.Select(Fechar).ToArray(), descarte.Select(Fechar).ToArray(), trocas);
            foreach (var jogador in estado.jogadores) jogador.mao = maos[jogador.cor].Select(Fechar).ToArray();
        }

        static Carta Abrir(EstadoDaPartida.CartaGuardada carta) => new(carta.simbolo, string.IsNullOrEmpty(carta.territorio) ? null : carta.territorio);

        static EstadoDaPartida.CartaGuardada Fechar(Carta carta) => new() { simbolo = carta.Simbolo, territorio = carta.Territorio };

        public static IEnumerable<Carta> Baralho(IEnumerable<string> territorios) =>
            territorios.Select((id, i) => new Carta((Simbolo)(i % 3), id)).Concat(Enumerable.Repeat(new Carta(Simbolo.Coringa, null), Coringas));

        public int ValorDaTroca => trocas < Valores.Length ? Valores[trocas] : Valores[^1] + AumentoDepois * (trocas - Valores.Length + 1);

        public IReadOnlyList<Carta> Mao(int jogador) => maos[jogador];

        public bool TrocaObrigatoria(int jogador) => maos[jogador].Count >= LimiteDaMao;

        public static bool Combinam(IReadOnlyCollection<Carta> cartas)
        {
            var simbolos = cartas.Where(c => c.Simbolo != Simbolo.Coringa).Select(c => c.Simbolo).ToArray();
            var diferentes = simbolos.Distinct().Count();
            return cartas.Count == PorTroca && (diferentes <= 1 || diferentes == simbolos.Length);
        }

        /// <summary>As posições das três cartas que rendem mais, ou nada se nenhuma trinca vale. Entre iguais, guarda o coringa.</summary>
        public int[] Sugerir(int jogador, Tabuleiro tabuleiro)
        {
            var mao = maos[jogador];
            var lugares = Enumerable.Range(0, mao.Count).ToArray();
            return (from a in lugares from b in lugares.Skip(a + 1) from c in lugares.Skip(b + 1)
                    let trinca = new[] { a, b, c }
                    where Combinam(trinca.Select(i => mao[i]).ToArray())
                    orderby trinca.Count(i => EhDe(mao[i], jogador, tabuleiro)) descending, trinca.Count(i => mao[i].Simbolo == Simbolo.Coringa)
                    select trinca).FirstOrDefault() ?? Array.Empty<int>();
        }

        public Troca Trocar(int jogador, IReadOnlyCollection<int> escolhidas, Tabuleiro tabuleiro)
        {
            var mao = maos[jogador];
            if (escolhidas == null || escolhidas.Count != PorTroca || escolhidas.Distinct().Count() != PorTroca || escolhidas.Any(i => i < 0 || i >= mao.Count))
                throw new JogadaInvalida("A troca é de 3 cartas da própria mão.");
            var cartas = escolhidas.Select(i => mao[i]).ToArray();
            if (!Combinam(cartas)) throw new JogadaInvalida("A troca precisa de 3 símbolos iguais ou 3 diferentes.");
            foreach (var lugar in escolhidas.OrderByDescending(i => i)) mao.RemoveAt(lugar);
            descarte.AddRange(cartas);
            var reforcados = cartas.Where(c => EhDe(c, jogador, tabuleiro)).Select(c => c.Territorio).ToArray();
            foreach (var id in reforcados)
                for (var i = 0; i < ExtraPorPais; i++) tabuleiro.Reforcar(id);
            var troca = new Troca(ValorDaTroca, reforcados);
            trocas++;
            return troca;
        }

        public void Comprar(int jogador)
        {
            if (monte.Count == 0)
            {
                monte.AddRange(descarte);
                descarte.Clear();
            }
            if (monte.Count > 0) maos[jogador].Add(Tirar(monte, sortear(monte.Count)));
        }

        /// <summary>Dá uma carta certa do monte, para montar uma mesa já em andamento. Sem território é um coringa.</summary>
        public void Entregar(int jogador, string territorio) =>
            maos[jogador].Add(Tirar(monte, monte.FindIndex(c => c.Territorio == territorio)));

        /// <summary>Quem elimina um jogador fica com as cartas dele.</summary>
        public void Herdar(int eliminado, int herdeiro)
        {
            maos[herdeiro].AddRange(maos[eliminado]);
            maos[eliminado].Clear();
        }

        /// <summary>No fim da vez ninguém guarda mais do que o limite.</summary>
        public void DescartarSobra(int jogador)
        {
            while (maos[jogador].Count > LimiteDaMao) descarte.Add(Tirar(maos[jogador], sortear(maos[jogador].Count)));
        }

        static Carta Tirar(List<Carta> pilha, int lugar)
        {
            var carta = pilha[lugar];
            pilha.RemoveAt(lugar);
            return carta;
        }

        static bool EhDe(Carta carta, int jogador, Tabuleiro tabuleiro) => carta.Territorio is { } id && tabuleiro.Dono(id) == jogador;
    }
}
