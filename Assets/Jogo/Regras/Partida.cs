using System;
using System.Collections.Generic;
using System.Linq;

namespace Jogo.Regras
{
    public enum Etapa { Reforco, Ataque, Movimento }

    /// <summary>
    /// Uma partida inteira, do sorteio ao vencedor. Cada jogador é a cor dele, um número. Toda ação confere se é a hora dela
    /// e, no fim, se quem está na vez venceu.
    /// </summary>
    public sealed class Partida
    {
        const int Ninguem = -1;

        readonly int[] ordem;
        readonly Func<int, int> sortear;
        Dictionary<int, Objetivo> objetivos;
        readonly Dictionary<int, int> eliminadoPor = new();
        /// <summary>Quem conquistou cada país nesta vez não anda de novo no movimento.</summary>
        readonly Dictionary<string, int> chegaram = new();
        bool conquistou;
        (string origem, string alvo, int maximo)? avanco;

        public readonly Regulamento Regulamento;
        public readonly Tabuleiro Tabuleiro;
        public Cartas Cartas { get; private set; }

        public IReadOnlyList<int> Ordem => ordem;
        public int Vez { get; private set; }
        public int Rodada { get; private set; } = 1;
        public Etapa Etapa { get; private set; }
        /// <summary>Só existe na etapa de reforço.</summary>
        public Reforco Reforco { get; private set; }
        /// <summary>Só existe na etapa de movimento.</summary>
        public Movimento Movimento { get; private set; }
        public int? Vencedor { get; private set; }
        /// <summary>Na primeira rodada todos se instalam antes de alguém atacar.</summary>
        public bool SoReforco => Rodada == 1;
        /// <summary>Até quantos exércitos podem avançar para o país que acabou de ser conquistado. Zero depois de outra ação.</summary>
        public int MaximoDoAvanco => avanco?.maximo ?? 0;
        public string AlvoDoAvanco => avanco?.alvo;

        Partida(Regulamento regulamento, int[] ordem, Func<int, int> sortear)
        {
            (Regulamento, this.ordem, this.sortear) = (regulamento, ordem, sortear);
            Tabuleiro = new Tabuleiro(regulamento.Fronteiras);
        }

        /// <param name="sortear">Recebe quantas opções há e devolve uma delas.</param>
        public static Partida Comecar(Regulamento regulamento, IReadOnlyCollection<int> cores, Func<int, int> sortear)
        {
            if (cores.Count < regulamento.MinimoDeJogadores || cores.Count > regulamento.MaximoDeJogadores || cores.Distinct().Count() != cores.Count)
                throw new JogadaInvalida($"A partida pede de {regulamento.MinimoDeJogadores} a {regulamento.MaximoDeJogadores} jogadores, cada um com a sua cor.");
            var mesa = Embaralhar(cores, sortear);
            var territorios = Embaralhar(regulamento.Territorios, sortear);
            // Começa quem está sentado depois de quem recebeu o último território.
            var primeiro = territorios.Length % mesa.Length;
            var ordem = mesa.Skip(primeiro).Concat(mesa.Take(primeiro)).ToArray();
            var sacola = Embaralhar(regulamento.Objetivos.Concat(cores.Select(cor => new Objetivo { eliminar = true, cor = cor })), sortear);
            var partida = new Partida(regulamento, ordem, sortear)
            {
                Cartas = new Cartas(Cartas.Baralho(regulamento.Territorios), cores.Max() + 1, sortear),
                objetivos = ordem.Select((cor, i) => (cor, objetivo: sacola[i])).ToDictionary(o => o.cor, o => o.objetivo),
            };
            for (var i = 0; i < territorios.Length; i++) partida.Tabuleiro.Colocar(territorios[i], mesa[i % mesa.Length], 1);
            partida.ComecarVez(ordem[0]);
            return partida;
        }

        /// <param name="sortear">Nulo para quem só acompanha: aí a partida anda por <see cref="Assumir"/>.</param>
        public static Partida Retomar(Regulamento regulamento, EstadoDaPartida estado, Func<int, int> sortear)
        {
            if (estado.jogadores == null) throw new JogadaInvalida("A partida guardada não tem jogadores.");
            var partida = new Partida(regulamento, estado.jogadores.Select(j => j.cor).ToArray(), sortear);
            partida.Assumir(estado);
            return partida;
        }

        /// <summary>Fica igual ao estado recebido. Quem está sentado à mesa não muda.</summary>
        public void Assumir(EstadoDaPartida estado)
        {
            if (estado.casas == null || estado.jogadores == null || !estado.casas.Select(c => c.territorio).OrderBy(t => t).SequenceEqual(Regulamento.Territorios.OrderBy(t => t)))
                throw new JogadaInvalida("A partida guardada não é deste mapa.");
            if (!ordem.SequenceEqual(estado.jogadores.Select(j => j.cor))) throw new JogadaInvalida("Os jogadores não são os desta mesa.");
            if (estado.casas.Any(c => !ordem.Contains(c.dono) || c.exercitos < 1)) throw new JogadaInvalida("Há um território sem dono ou sem exército.");
            if (estado.monte.Length + estado.descarte.Length + estado.jogadores.Sum(j => j.mao.Length) > Cartas.Baralho(Regulamento.Territorios).Count()) throw new JogadaInvalida("Há mais cartas do que no baralho.");
            if (sortear != null && estado.jogadores.Any(j => j.objetivo.secreto)) throw new JogadaInvalida("Este estado é o que um jogador vê, e não a partida inteira.");
            Cartas = new Cartas(estado, ordem.Max() + 1, sortear);
            objetivos = estado.jogadores.ToDictionary(j => j.cor, j => j.objetivo);
            chegaram.Clear();
            eliminadoPor.Clear();
            foreach (var casa in estado.casas)
            {
                Tabuleiro.Colocar(casa.territorio, casa.dono, casa.exercitos);
                if (casa.chegaram > 0) chegaram[casa.territorio] = casa.chegaram;
            }
            foreach (var jogador in estado.jogadores.Where(j => j.eliminadoPor != Ninguem)) eliminadoPor[jogador.cor] = jogador.eliminadoPor;
            (Vez, Rodada, Etapa, conquistou, Vencedor) = (estado.vez, estado.rodada, estado.etapa, estado.conquistou, null);
            avanco = estado.avancoMaximo > 0 ? (estado.avancoOrigem, estado.avancoAlvo, estado.avancoMaximo) : null;
            if (!ordem.Contains(Vez) || Eliminado(Vez)) throw new JogadaInvalida("A partida guardada não diz de quem é a vez.");
            Reforco = Etapa == Etapa.Reforco ? new Reforco(Tabuleiro, Regulamento.Continentes, Vez, estado.reforcoLivre, estado.reforcoPreso.ToDictionary(b => b.continente, b => b.exercitos)) : null;
            Movimento = Etapa == Etapa.Movimento ? new Movimento(Tabuleiro, estado.casas.Where(c => c.dono == Vez).ToDictionary(c => c.territorio, c => c.soltos)) : null;
            Conferir();
        }

        public EstadoDaPartida Estado()
        {
            var estado = new EstadoDaPartida
            {
                jogadores = ordem.Select(cor => new EstadoDaPartida.Jogador { cor = cor, objetivo = objetivos[cor], eliminadoPor = EliminadoPor(cor) ?? Ninguem }).ToArray(),
                casas = Tabuleiro.Territorios.Select(t => new EstadoDaPartida.Casa
                {
                    territorio = t, dono = Tabuleiro.Dono(t), exercitos = Tabuleiro.Exercitos(t), chegaram = chegaram.GetValueOrDefault(t), soltos = Movimento?.Soltos(t) ?? 0,
                }).ToArray(),
                vez = Vez, rodada = Rodada, etapa = Etapa, conquistou = conquistou, reforcoLivre = Reforco?.Livres ?? 0,
                reforcoPreso = Reforco?.Guardar() ?? Array.Empty<EstadoDaPartida.BonusPreso>(),
                avancoOrigem = avanco?.origem, avancoAlvo = avanco?.alvo, avancoMaximo = MaximoDoAvanco,
            };
            Cartas.Guardar(estado);
            return estado;
        }

        /// <summary>O que um jogador pode saber. Quando alguém vence, não há mais segredo.</summary>
        public EstadoDaPartida EstadoPara(int jogador)
        {
            var estado = Estado();
            if (Vencedor != null) return estado;
            estado.monte = estado.descarte = Array.Empty<EstadoDaPartida.CartaGuardada>();
            foreach (var outro in estado.jogadores.Where(j => j.cor != jogador))
                (outro.objetivo, outro.mao) = (new Objetivo { secreto = true }, outro.mao.Select(_ => new EstadoDaPartida.CartaGuardada { simbolo = Simbolo.Virada }).ToArray());
            return estado;
        }

        public bool Eliminado(int jogador) => eliminadoPor.ContainsKey(jogador);

        public int? EliminadoPor(int jogador) => eliminadoPor.TryGetValue(jogador, out var quem) ? quem : null;

        /// <summary>O que saiu no sorteio, mesmo que já não valha.</summary>
        public Objetivo ObjetivoSorteado(int jogador) => objetivos[jogador];

        /// <summary>O objetivo que está valendo.</summary>
        public Objetivo ObjetivoDe(int jogador)
        {
            var objetivo = objetivos[jogador];
            var perdido = objetivo.eliminar && (objetivo.cor == jogador || Eliminado(objetivo.cor) && EliminadoPor(objetivo.cor) != jogador);
            return perdido ? Regulamento.Reserva : objetivo;
        }

        /// <summary>Confere e faz a jogada de quem está na vez. A que não vale é recusada sem mudar nada.</summary>
        public Lance Jogar(Jogada jogada, ISorteio sorteio)
        {
            var lance = new Lance { autor = Vez, jogada = jogada };
            switch (jogada.tipo)
            {
                case TipoDeJogada.Reforcar: Reforcar(DoMapa(jogada.origem)); break;
                case TipoDeJogada.Trocar: lance.troca = TrocarCartas(jogada.cartas); break;
                case TipoDeJogada.Atacar: lance.ataque = Atacar(DoMapa(jogada.origem), DoMapa(jogada.destino), jogada.quantos, sorteio); break;
                case TipoDeJogada.Avancar: Avancar(jogada.quantos); break;
                case TipoDeJogada.Mover: Mover(DoMapa(jogada.origem), DoMapa(jogada.destino)); break;
                case TipoDeJogada.PassarEtapa: PassarEtapa(); break;
                default: throw new JogadaInvalida($"Jogada desconhecida: {jogada}.");
            }
            return lance;
        }

        string DoMapa(string territorio) => Regulamento.Territorios.Contains(territorio) ? territorio : throw new JogadaInvalida($"Não existe o território '{territorio}'.");

        /// <summary>O próximo passo para encerrar a vez de quem não está: não ataca nem anda, e o reforço cai ao acaso.</summary>
        public Jogada JogadaAutomatica(Func<int, int> sortear)
        {
            if (Etapa != Etapa.Reforco) return Jogada.Passar;
            if (Cartas.TrocaObrigatoria(Vez)) return Jogada.Trocar(Cartas.Sugerir(Vez, Tabuleiro));
            if (Reforco.Restam == 0) return Jogada.Passar;
            var lugares = Tabuleiro.Territorios.Where(Reforco.Pode).ToArray();
            return Jogada.Reforcar(lugares[sortear(lugares.Length)]);
        }

        public Troca TrocarCartas(IReadOnlyCollection<int> escolhidas)
        {
            Exigir(Etapa.Reforco);
            var troca = Cartas.Trocar(Vez, escolhidas, Tabuleiro);
            Reforco.Somar(troca.Exercitos);
            Conferir();
            return troca;
        }

        public void Reforcar(string territorio)
        {
            Exigir(Etapa.Reforco);
            Reforco.Por(territorio);
            Conferir();
        }

        public AtaqueResolvido Atacar(string origem, string alvo, int dados, ISorteio sorteio)
        {
            Exigir(Etapa.Ataque);
            if (Tabuleiro.Dono(origem) != Vez) throw new JogadaInvalida($"{origem} não é de quem está na vez.");
            var defensor = Tabuleiro.Dono(alvo);
            var ataque = Tabuleiro.Atacar(origem, alvo, dados, sorteio);
            avanco = null;
            if (ataque.Conquistou)
            {
                conquistou = true;
                chegaram[alvo] = ataque.Movidos;
                avanco = (origem, alvo, ataque.Movidos);
                if (Tabuleiro.Territorios.All(t => Tabuleiro.Dono(t) != defensor))
                {
                    eliminadoPor[defensor] = Vez;
                    (ataque.Eliminou, ataque.CartasTomadas) = (true, Cartas.Mao(defensor).Count);
                    Cartas.Herdar(defensor, Vez);
                }
            }
            Conferir();
            return ataque;
        }

        /// <summary>Muda quantos exércitos ficam no país recém-conquistado. O ataque já leva todos os que podem ir.</summary>
        public void Avancar(int exercitos)
        {
            Exigir(Etapa.Ataque);
            if (avanco is not { } atual || exercitos < 1 || exercitos > atual.maximo) throw new JogadaInvalida($"Não dá para avançar {exercitos} agora.");
            while (Tabuleiro.Exercitos(atual.alvo) > exercitos) Tabuleiro.Mover(atual.alvo, atual.origem);
            while (Tabuleiro.Exercitos(atual.alvo) < exercitos) Tabuleiro.Mover(atual.origem, atual.alvo);
            chegaram[atual.alvo] = exercitos;
            Conferir();
        }

        public void Mover(string origem, string destino)
        {
            Exigir(Etapa.Movimento);
            Movimento.Mover(origem, destino);
            Conferir();
        }

        public void PassarEtapa()
        {
            Exigir(Etapa);
            avanco = null;
            switch (Etapa)
            {
                case Etapa.Reforco:
                    if (Reforco.Restam > 0) throw new JogadaInvalida($"Ainda falta colocar {Reforco.Restam}.");
                    if (Cartas.TrocaObrigatoria(Vez)) throw new JogadaInvalida("Com 5 cartas ou mais, a troca é obrigatória.");
                    Reforco = null;
                    if (SoReforco) PassarVez();
                    else Etapa = Etapa.Ataque;
                    break;
                case Etapa.Ataque:
                    Etapa = Etapa.Movimento;
                    Movimento = new Movimento(Tabuleiro, Vez, chegaram);
                    break;
                default:
                    Movimento = null;
                    if (conquistou) Cartas.Comprar(Vez);
                    Cartas.DescartarSobra(Vez);
                    PassarVez();
                    break;
            }
        }

        void PassarVez()
        {
            var lugar = Array.IndexOf(ordem, Vez);
            do
            {
                lugar = (lugar + 1) % ordem.Length;
                if (lugar == 0) Rodada++;
            }
            while (Eliminado(ordem[lugar]));
            ComecarVez(ordem[lugar]);
        }

        void ComecarVez(int jogador)
        {
            (Vez, Etapa, conquistou) = (jogador, Etapa.Reforco, false);
            chegaram.Clear();
            Reforco = new Reforco(Tabuleiro, Regulamento.Continentes, jogador);
            Conferir();
        }

        void Conferir()
        {
            if (ordem.Count(j => !Eliminado(j)) == 1 || ObjetivoDe(Vez).Cumprido(this, Vez)) Vencedor = Vez;
        }

        void Exigir(Etapa etapa)
        {
            if (Vencedor != null) throw new JogadaInvalida("A partida já acabou.");
            if (Etapa != etapa) throw new JogadaInvalida($"Isto é da etapa {etapa}, e a vez está em {Etapa}.");
        }

        static T[] Embaralhar<T>(IEnumerable<T> itens, Func<int, int> sortear)
        {
            var lista = itens.ToArray();
            for (var i = lista.Length - 1; i > 0; i--)
            {
                var j = sortear(i + 1);
                (lista[i], lista[j]) = (lista[j], lista[i]);
            }
            return lista;
        }
    }
}
