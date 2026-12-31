using System;

namespace Jogo.Regras
{
    /// <summary>Tudo que é preciso para continuar uma partida de onde ela parou, em campos simples de gravar.</summary>
    [Serializable]
    public sealed class EstadoDaPartida
    {
        [Serializable]
        public sealed class Casa
        {
            public string territorio;
            public int dono, exercitos;
            /// <summary>Quantos conquistaram este país nesta vez.</summary>
            public int chegaram;
            /// <summary>Na etapa de movimento, quantos ainda podem andar.</summary>
            public int soltos;
        }

        [Serializable]
        public sealed class CartaGuardada
        {
            public Simbolo simbolo;
            /// <summary>Vazio no coringa.</summary>
            public string territorio;
        }

        [Serializable]
        public sealed class Jogador
        {
            public int cor;
            public Objetivo objetivo;
            public CartaGuardada[] mao;
            /// <summary>Quem o tirou da partida, ou -1.</summary>
            public int eliminadoPor;
        }

        [Serializable]
        public sealed class BonusPreso
        {
            public string continente;
            public int exercitos;
        }

        /// <summary>Na ordem da mesa.</summary>
        public Jogador[] jogadores;
        public Casa[] casas;
        public CartaGuardada[] monte, descarte;
        public int trocas;
        public int vez, rodada;
        public Etapa etapa;
        public bool conquistou;
        public int reforcoLivre;
        public BonusPreso[] reforcoPreso;
        /// <summary>A conquista que ainda deixa mudar quantos ficam. Sem ela, o máximo é zero.</summary>
        public string avancoOrigem, avancoAlvo;
        public int avancoMaximo;
    }
}
