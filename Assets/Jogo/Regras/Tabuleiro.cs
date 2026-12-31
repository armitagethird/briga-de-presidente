using System;
using System.Collections.Generic;

namespace Jogo.Regras
{
    public sealed class JogadaInvalida : Exception
    {
        public JogadaInvalida(string motivo) : base(motivo) { }
    }

    [Serializable]
    public sealed class AtaqueResolvido
    {
        public string Origem, Alvo;
        /// <summary>De quem era o alvo antes do ataque.</summary>
        public int Defensor;
        public int[] Ataque, Defesa;
        public bool Conquistou;
        public int Movidos;
        /// <summary>O defensor perdeu o último país, e as cartas dele mudaram de mão.</summary>
        public bool Eliminou;
        public int CartasTomadas;

        public ResultadoDoCombate Baixas => Combate.Comparar(Ataque, Defesa);
    }

    public sealed class Tabuleiro
    {
        sealed class Casa
        {
            public int Dono;
            public int Exercitos;
        }

        readonly Dictionary<string, Casa> casas = new();
        readonly HashSet<(string, string)> fronteiras = new();

        public Tabuleiro(IEnumerable<(string a, string b)> vizinhos)
        {
            foreach (var (a, b) in vizinhos)
            {
                fronteiras.Add((a, b));
                fronteiras.Add((b, a));
            }
        }

        public IReadOnlyCollection<string> Territorios => casas.Keys;

        public int Dono(string territorio) => casas[territorio].Dono;

        public int Exercitos(string territorio) => casas[territorio].Exercitos;

        public void Colocar(string territorio, int dono, int exercitos)
        {
            if (exercitos < 1) throw new JogadaInvalida($"{territorio} precisa de pelo menos 1 exército, recebeu {exercitos}.");
            casas[territorio] = new Casa { Dono = dono, Exercitos = exercitos };
        }

        public bool SaoVizinhos(string a, string b) => fronteiras.Contains((a, b));

        internal void Reforcar(string territorio) => casas[territorio].Exercitos++;

        internal void Mover(string origem, string destino)
        {
            casas[origem].Exercitos--;
            casas[destino].Exercitos++;
        }

        public bool PodeAtacar(string origem, string alvo) =>
            SaoVizinhos(origem, alvo)
            && casas[origem].Dono != casas[alvo].Dono
            && Combate.MaximoDeDadosDeAtaque(casas[origem].Exercitos) > 0;

        public AtaqueResolvido Atacar(string origem, string alvo, int dados, ISorteio sorteio)
        {
            if (!PodeAtacar(origem, alvo)) throw new JogadaInvalida($"{origem} não pode atacar {alvo}.");
            Casa atacante = casas[origem], defensor = casas[alvo];
            var maximo = Combate.MaximoDeDadosDeAtaque(atacante.Exercitos);
            if (dados < 1 || dados > maximo) throw new JogadaInvalida($"{origem} pode usar de 1 a {maximo} dados, pediu {dados}.");

            var ataque = Rolar(dados, sorteio);
            var defesa = Rolar(Combate.MaximoDeDadosDeDefesa(defensor.Exercitos), sorteio);
            var baixas = Combate.Comparar(ataque, defesa);
            atacante.Exercitos -= baixas.BaixasAtaque;
            defensor.Exercitos -= baixas.BaixasDefesa;

            var (dono, conquistou) = (defensor.Dono, defensor.Exercitos == 0);
            var movidos = conquistou ? Math.Min(dados, atacante.Exercitos - 1) : 0;
            if (conquistou)
            {
                atacante.Exercitos -= movidos;
                defensor.Exercitos = movidos;
                defensor.Dono = atacante.Dono;
            }

            return new AtaqueResolvido
            {
                Origem = origem, Alvo = alvo, Defensor = dono, Ataque = ataque, Defesa = defesa, Conquistou = conquistou, Movidos = movidos,
            };
        }

        static int[] Rolar(int quantidade, ISorteio sorteio)
        {
            var valores = new int[quantidade];
            for (var i = 0; i < quantidade; i++) valores[i] = sorteio.Dado();
            return valores;
        }
    }
}
