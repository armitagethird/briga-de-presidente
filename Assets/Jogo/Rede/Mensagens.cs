using System;
using Jogo.Apresentacao;
using Jogo.Dados;
using Jogo.Mapa;
using Jogo.Regras;

namespace Jogo.Rede
{
    /// <summary>A primeira palavra é do anfitrião: com a mesa, quem chega calcula o passe que prova qual é o lugar dele.</summary>
    [Serializable]
    public sealed class Ola
    {
        public string versao, mesa;
    }

    [Serializable]
    public sealed class Entrada
    {
        public string versao, passe, nome;
        /// <summary>O que a pessoa prefere, se estiver livre.</summary>
        public int cor;
        public Personagem personagem;
    }

    [Serializable]
    public sealed class Aviso
    {
        public string texto;
    }

    [Serializable]
    public sealed class Sala
    {
        public Escalacao escalacao;
        /// <summary>Qual dos lugares é o de quem recebe.</summary>
        public int meu;
    }

    /// <summary>O que mudar no próprio lugar. O nome só vale com mudaNome. Passo zero e cor negativa ficam como estão.</summary>
    [Serializable]
    public sealed class Escolha
    {
        public bool mudaNome;
        public string nome;
        public int cor = -1, passo;
    }

    [Serializable]
    public sealed class Comeco
    {
        public Escalacao escalacao;
        public EstadoDaPartida estado;
        /// <summary>De quem recebe.</summary>
        public int cor;
        /// <summary>O último lance que já está no estado.</summary>
        public int numero;
        public bool nova;
    }

    [Serializable]
    public sealed class Pedido
    {
        /// <summary>O último lance que a pessoa viu. Uma jogada pensada para um mapa que já mudou não vale.</summary>
        public int visto;
        public Jogada jogada;
    }

    /// <summary>Como os dados de um ataque saíram da mão.</summary>
    [Serializable]
    public sealed class Solta
    {
        public int lance;
        public PedidoDeArremesso pedido;
    }

    /// <summary>As cores de quem está fora agora.</summary>
    [Serializable]
    public sealed class Presenca
    {
        public int[] ausentes;
    }
}
