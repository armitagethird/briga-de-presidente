using System;

namespace Jogo.Regras
{
    public enum TipoDeJogada { Reforcar, Trocar, Atacar, Avancar, Mover, PassarEtapa }

    /// <summary>O que alguém quer fazer. Pode ter vindo de outro computador, então só vale depois que a <see cref="Partida"/> confere.</summary>
    [Serializable]
    public sealed class Jogada
    {
        public TipoDeJogada tipo;
        /// <summary>No reforço, o país que recebe é a origem.</summary>
        public string origem, destino;
        /// <summary>Dados do ataque, ou exércitos que ficam no país conquistado.</summary>
        public int quantos;
        /// <summary>Lugares na mão das cartas da troca.</summary>
        public int[] cartas;

        public static readonly Jogada Passar = new() { tipo = TipoDeJogada.PassarEtapa };

        public static Jogada Reforcar(string territorio) => new() { tipo = TipoDeJogada.Reforcar, origem = territorio };
        public static Jogada Trocar(int[] cartas) => new() { tipo = TipoDeJogada.Trocar, cartas = cartas };
        public static Jogada Atacar(string origem, string alvo, int dados) => new() { tipo = TipoDeJogada.Atacar, origem = origem, destino = alvo, quantos = dados };
        public static Jogada Avancar(int exercitos) => new() { tipo = TipoDeJogada.Avancar, quantos = exercitos };
        public static Jogada Mover(string origem, string destino) => new() { tipo = TipoDeJogada.Mover, origem = origem, destino = destino };

        public override string ToString() => $"{tipo} {origem} {destino} {quantos}";
    }

    /// <summary>Uma jogada aceita e o que saiu dela.</summary>
    [Serializable]
    public sealed class Lance
    {
        /// <summary>A ordem dele na partida pela rede.</summary>
        public int numero;
        public int autor;
        public Jogada jogada;
        /// <summary>Só vale no ataque.</summary>
        public AtaqueResolvido ataque;
        /// <summary>Só vale na troca.</summary>
        public Troca troca;
        /// <summary>Como a partida ficou, para quem não a tem inteira.</summary>
        public EstadoDaPartida depois;
    }
}
