using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Jogo.Dados;
using Jogo.Interface;
using Jogo.Mapa;
using Jogo.Regras;
using UnityEngine;

namespace Jogo.Apresentacao
{
    /// <summary>
    /// Uma partida na tela, do sorteio ao vencedor. Ela pede jogadas e mostra os lances que voltam.
    /// Com todos no mesmo computador, a tela vira a de quem joga, e cartas e objetivo só aparecem depois que a pessoa diz que é ela.
    /// Com cada um no seu, a tela é sempre a de quem está nele, e as jogadas dos outros chegam pela rede.
    /// </summary>
    public sealed class Mesa : MonoBehaviour
    {
        const float RivalDepoisDaBatalha = 2.5f;
        /// <summary>Com esta fila, quem assiste deixa de esperar as cenas e pula o que falta da animação.</summary>
        const int LancesDeAtraso = 3;

        [SerializeField] TerritorioVisual[] territorios;
        [SerializeField] Painel painel;
        [SerializeField] Batalha batalha;
        [SerializeField] Manobra manobra;
        /// <summary>Um para cada cor.</summary>
        [SerializeField] ComandanteVisual[] comandantes;
        [SerializeField] MundoVivo mundo;

        DefinicaoDeMapa mapa;
        Color[] cores;
        Diretor diretor;
        IReadOnlyList<Ator> elenco;
        /// <summary>A cor de quem está neste computador, ou nulo quando todos jogam nele.</summary>
        int? daqui;
        /// <summary>O que chegou pela rede e ainda não apareceu.</summary>
        readonly List<(Lance lance, PedidoDeArremesso? arremesso)> fila = new();
        int[] ausentes = { };
        bool passagemPendente, fimPendente, pausada;

        /// <summary>Uma jogada para o anfitrião conferir. Só quando cada um está no seu computador.</summary>
        public event Action<Jogada> Pediu;
        /// <summary>Quem está aqui arremessou os dados.</summary>
        public event Action<PedidoDeArremesso> Arremessou;
        /// <summary>Alguma regra mudou: é hora de gravar.</summary>
        public event Action Mudou;
        /// <summary>A vez é de outra pessoa, e as cenas já passaram.</summary>
        public event Action PediuPassagem;
        /// <summary>Alguém venceu, e a cena da vitória já passou.</summary>
        public event Action Acabou;

        public Partida Partida { get; private set; }
        public Tabuleiro Tabuleiro => Partida.Tabuleiro;
        /// <summary>De quem é esta tela.</summary>
        public int Eu => daqui ?? Partida.Vez;
        bool MinhaVez => Eu == Partida.Vez;
        /// <summary>Esperando a pessoa da vez dizer que é ela.</summary>
        public bool Escondida { get; private set; }
        /// <summary>A vitória já está na tela. Antes disso a partida pode ter vencedor, com os dados ainda na mão.</summary>
        public bool Acabando => fimPendente;
        public IReadOnlyList<Ator> Elenco => elenco;
        /// <summary>A ligação com o anfitrião acabou depois do fim: o que ainda não chegou não vem mais.</summary>
        public bool SemRede { get; set; }
        public ModoDasCenas Modo { get => diretor.Modo; set => diretor.Modo = value; }

        public void Configurar(TerritorioVisual[] territorios, Painel painel, Batalha batalha, Manobra manobra, ComandanteVisual[] comandantes, MundoVivo mundo) =>
            (this.territorios, this.painel, this.batalha, this.manobra, this.comandantes, this.mundo) = (territorios, painel, batalha, manobra, comandantes, mundo);

        public void Abrir(DefinicaoDeMapa mapa, Color[] cores)
        {
            (this.mapa, this.cores) = (mapa, cores);
            diretor = new Diretor(painel.Cenas, batalha.GetComponentInChildren<Sons>());
            manobra.Abrir(mapa, cores, territorios, painel.Batalha);
            manobra.Pediu += Pedir;
            batalha.Abrir(mapa, cores, territorios, painel.Batalha);
            batalha.Pediu += Pedir;
            batalha.Arremessou += pedido => Arremessou?.Invoke(pedido);
            painel.Avancou += PassarEtapa;
            painel.TrocouCartas += TrocarCartas;
            batalha.Comecou += () =>
            {
                painel.Travar(true);
                mundo.Afastar(batalha.AreaDosDados);
                CancelInvoke(nameof(EsconderRival));
                var quem = Eu == batalha.Defensor ? Partida.Vez : batalha.Defensor;
                var rival = Comandante(quem);
                painel.MostrarRival(rival.Retrato, rival.Nome, quem);
                Sentir(cor => ComandanteVisual.Expectativa(cor, Partida.Vez, batalha.Defensor));
                // O resultado já vale: fechar o jogo com os dados na mão não desfaz uma rolagem ruim.
                Mudou?.Invoke();
            };
            batalha.Revelou += ataque => Sentir(cor => ComandanteVisual.Reacao(ataque, cor, Partida.Vez, batalha.Defensor));
            batalha.Terminou += ataque =>
            {
                mundo.Voltar();
                painel.Batalha.Registrar(mapa.Territorio(ataque.Origem).nome, mapa.Territorio(ataque.Alvo).nome, Partida.Vez, ataque);
                painel.Travar(false);
                Invoke(nameof(EsconderRival), RivalDepoisDaBatalha);
                if (Partida.Vencedor != null) Vencer();
                else
                {
                    PedirCena(ataque);
                    MostrarPainel();
                }
            };
            mundo.Abrir(mapa, territorios);
        }

        /// <summary>Abre os comandantes escolhidos, cada um na cor de quem o escolheu, e guarda os outros.</summary>
        public void Vestir(Escalacao escalacao)
        {
            for (var cor = 0; cor < comandantes.Length; cor++)
            {
                var lugar = escalacao.lugares.FirstOrDefault(l => l.cor == cor);
                comandantes[cor].gameObject.SetActive(lugar != null);
                if (lugar != null) comandantes[cor].Abrir(lugar.personagem, cores[cor]);
            }
        }

        public ComandanteVisual Comandante(int cor) => comandantes[cor];

        /// <summary>Uma partida nova tem a cena do começo. Uma retomada vai direto para quem está na vez.</summary>
        /// <param name="daqui">A cor de quem está neste computador, ou nulo se todos jogam nele.</param>
        public void Comecar(Escalacao escalacao, Partida partida, bool nova, int? daqui = null)
        {
            Encerrar();
            Vestir(escalacao);
            (Partida, this.daqui) = (partida, daqui);
            elenco = diretor.Elenco = partida.Ordem.Select(cor => new Ator(cor, escalacao.Nome(cor), comandantes[cor])).ToArray();
            foreach (var territorio in territorios) territorio.Mostrar(cores[Tabuleiro.Dono(territorio.Id)], Tabuleiro.Exercitos(territorio.Id));
            painel.Batalha.LimparHistorico();
            painel.Travar(false);
            Virar();
            Atualizar();
            if (partida.Vencedor != null) Vencer();
            else if (nova) diretor.Pedir(new Cena(Ocasiao.Inicio, Cena.Ninguem, Cena.Ninguem, "Que comece a guerra!", ""));
            if (daqui != null) AnunciarVez();
        }

        /// <summary>Tira a partida da tela, no meio do que for.</summary>
        public void Encerrar()
        {
            if (Partida == null) return;
            StopAllCoroutines();
            CancelInvoke(nameof(EsconderRival));
            diretor.Parar();
            manobra.Parar();
            batalha.Preparar(Partida, false);
            mundo.Voltar();
            painel.EsconderRival();
            painel.Esquecer();
            fila.Clear();
            Travar(false);
            (Partida, Escondida, passagemPendente, fimPendente, SemRede, ausentes) = (null, false, false, false, false, Array.Empty<int>());
        }

        /// <summary>A pessoa da vez disse que é ela.</summary>
        public void Revelar()
        {
            Escondida = passagemPendente = false;
            Atualizar();
            AnunciarVez();
        }

        void AnunciarVez()
        {
            if (Partida.Vencedor == null) diretor.Pedir(new Cena(Ocasiao.Vez, Partida.Vez, Cena.Ninguem, MinhaVez ? "Sua vez!" : $"Vez de {Nome(Partida.Vez)}", ""));
        }

        public void Pausar(bool pausar) => pausada = !(batalha.enabled = manobra.enabled = !pausar);

        /// <summary>Com um menu na frente, soltar o mouse não pode jogar.</summary>
        public void LargarMouse() => batalha.AbrirMao();

        void Update()
        {
            if (Partida == null || pausada) return;
            MostrarFila();
            diretor.Andar(Time.deltaTime, painel.Batalha.Dobrado ? 2f : 1f);
            if (diretor.Ocupado) return;
            if (fimPendente)
            {
                fimPendente = false;
                Acabou?.Invoke();
            }
            else if (passagemPendente)
            {
                passagemPendente = false;
                PediuPassagem?.Invoke();
            }
        }

        // ---- pedir e mostrar

        public void PassarEtapa() => Pedir(Jogada.Passar);

        public void TrocarCartas(int[] escolhidas) => Pedir(Jogada.Trocar(escolhidas));

        /// <summary>Tudo que alguém faz neste computador passa por aqui. Uma jogada de cada vez: a próxima espera a resposta desta.</summary>
        void Pedir(Jogada jogada)
        {
            if (Escondida || !MinhaVez || batalha.Travada || fila.Count > 0 || Partida.Vencedor != null) return;
            if (daqui == null) Mostrar(Partida.Jogar(jogada, batalha.Sorteio));
            else
            {
                Travar(true);
                Pediu?.Invoke(jogada);
            }
        }

        void Travar(bool travar) => batalha.Travada = manobra.Travada = travar;

        /// <summary>Um lance do anfitrião. Aparece quando o anterior terminar.</summary>
        public void Receber(Lance lance) => fila.Add((lance, null));

        /// <summary>Como saíram os dados do último ataque recebido.</summary>
        public void Receber(PedidoDeArremesso arremesso)
        {
            if (fila.Count > 0) fila[^1] = (fila[^1].lance, arremesso);
            else if (Partida != null) batalha.Receber(arremesso);
        }

        /// <summary>O anfitrião não aceitou a jogada. Sem motivo, foi só um pedido que chegou tarde.</summary>
        public void Recusar(string motivo)
        {
            Travar(false);
            if (motivo != "") painel.Batalha.MostrarAviso(motivo);
        }

        /// <summary>As cores de quem perdeu a conexão.</summary>
        public void MarcarAusentes(int[] cores)
        {
            ausentes = cores;
            // Com os dados no ar, os números novos contariam o resultado. O painel se refaz no fim da batalha.
            if (!batalha.Ocupada) MostrarPainel();
        }

        void MostrarFila()
        {
            // Se quem ataca caiu, ou já fez outra coisa, os dados não vêm mais.
            if (batalha.EsperandoArremesso && (fila.Count > 0 || SemRede || ausentes.Contains(Partida.Vez))) batalha.JogarSozinho();
            if (fila.Count >= LancesDeAtraso) batalha.Pular();
            while (fila.Count > 0 && !batalha.Ocupada)
            {
                var (lance, arremesso) = fila[0];
                var esperaACena = lance.autor != Eu && lance.jogada.tipo is TipoDeJogada.Atacar or TipoDeJogada.PassarEtapa;
                if (esperaACena && diretor.Ocupado && fila.Count < LancesDeAtraso) return;
                fila.RemoveAt(0);
                Partida.Assumir(lance.depois);
                Travar(false);
                Mostrar(lance);
                if (arremesso is { } pedido) batalha.Receber(pedido);
            }
        }

        /// <summary>A partida já está como ficou depois do lance. Aqui a tela a alcança.</summary>
        void Mostrar(Lance lance)
        {
            var jogada = lance.jogada;
            switch (jogada.tipo)
            {
                case TipoDeJogada.Atacar:
                    batalha.Comecar(lance.ataque);
                    return;
                case TipoDeJogada.PassarEtapa:
                    var outraVez = Partida.Vez != lance.autor;
                    if (outraVez) Virar();
                    Atualizar();
                    if (outraVez && daqui != null) AnunciarVez();
                    break;
                case TipoDeJogada.Trocar when Partida.Vencedor == null:
                    Manobrar();
                    foreach (var id in lance.troca.Reforcados) manobra.Chegou(id);
                    Comandante(lance.autor).Sentir(Humor.Feliz);
                    // A cena sai da mão que está na tela, e a dos outros não está.
                    if (lance.autor == Eu) diretor.Pedir(new Cena(Ocasiao.Troca, lance.autor, Cena.Ninguem, $"+{lance.troca.Exercitos}", ""));
                    else painel.Batalha.MostrarAviso($"{Nome(lance.autor)} trocou cartas: +{lance.troca.Exercitos} exércitos.");
                    break;
                case TipoDeJogada.Trocar:
                    foreach (var territorio in territorios.Where(t => lance.troca.Reforcados.Contains(t.Id))) territorio.Mostrar(cores[lance.autor], Tabuleiro.Exercitos(territorio.Id));
                    break;
                case TipoDeJogada.Reforcar: manobra.Chegou(jogada.origem); break;
                case TipoDeJogada.Avancar: batalha.MostrarAvanco(); break;
                case TipoDeJogada.Mover: manobra.Moveu(jogada.origem, jogada.destino); break;
            }
            MostrarPainel();
            Mudou?.Invoke();
            if (Partida.Vencedor != null) Vencer();
        }

        /// <summary>O objetivo que está valendo e, se não for o do sorteio, por que mudou.</summary>
        public string Objetivo(int cor)
        {
            Objetivo vale = Partida.ObjetivoDe(cor), sorteado = Partida.ObjetivoSorteado(cor);
            var texto = vale.Descrever(Partida.Regulamento.Continentes, Nome);
            return vale == sorteado ? texto
                : sorteado.cor == cor ? $"{texto} (O sorteio deu a sua própria cor.)"
                : $"{texto} (Seu alvo era {Nome(sorteado.cor)}, que {Nome(Partida.EliminadoPor(sorteado.cor).Value)} eliminou.)";
        }

        /// <summary>A vez é de outra pessoa. No mesmo computador, a tela espera ela dizer que chegou.</summary>
        void Virar()
        {
            Escondida = passagemPendente = daqui == null;
            diretor.NovoTurno();
        }

        void Vencer()
        {
            var quem = Partida.Vencedor.Value;
            (Escondida, passagemPendente, fimPendente) = (false, false, true);
            manobra.Parar();
            batalha.Preparar(Partida, false);
            MostrarPainel();
            var cumpriu = Partida.ObjetivoDe(quem).Cumprido(Partida, quem);
            diretor.Pedir(new Cena(Ocasiao.Vitoria, quem, Cena.Ninguem, $"{Nome(quem)} venceu!", cumpriu ? $"Objetivo secreto: {Objetivo(quem)}" : "Não sobrou mais ninguém no mapa."));
        }

        void Atualizar()
        {
            diretor.Parar();
            CancelInvoke(nameof(EsconderRival));
            EsconderRival();
            Sentir(_ => Humor.Neutro);
            var meu = Comandante(Eu);
            painel.MostrarComandante(meu.Retrato, meu.Nome);
            MostrarPainel();
            manobra.Parar();
            mundo.Voltar();
            batalha.Preparar(Partida, !Escondida && Partida.Etapa == Etapa.Ataque, MinhaVez ? null : Nome(Partida.Vez));
            if (!Escondida && Partida.Etapa != Etapa.Ataque) Manobrar();
        }

        void Manobrar() => manobra.Comecar(Partida, $"Vez de {Nome(Partida.Vez)}",
            Partida.Cartas.TrocaObrigatoria(Partida.Vez) ? "Com 5 cartas, a troca é obrigatória antes do ataque."
            : Partida.SoReforco ? "Na primeira rodada é só reforço. Passe a vez."
            : "Tudo colocado. Vá para o ataque.", MinhaVez);

        /// <summary>O que o fim deste ataque merece na tela.</summary>
        void PedirCena(AtaqueResolvido ataque)
        {
            int eu = Partida.Vez, rival = batalha.Defensor;
            if (!ataque.Conquistou)
            {
                if (ataque.Baixas.BaixasDefesa == 0) diretor.Pedir(new Cena(Ocasiao.DefesaSegurou, rival, eu, "Segurou!", ""));
                return;
            }
            diretor.Pedir(new Cena(Ocasiao.Conquista, eu, rival, "Conquistou!", mapa.Territorio(ataque.Alvo).nome.Replace("/", " / ")));
            var continente = Partida.Regulamento.Continentes.First(c => c.Territorios.Contains(ataque.Alvo));
            if (continente.Territorios.All(t => Tabuleiro.Dono(t) == eu))
            {
                diretor.Pedir(new Cena(Ocasiao.Continente, eu, Cena.Ninguem, continente.Nome, $"+{continente.Bonus} por turno"));
                StartCoroutine(Ondear(continente, ataque.Alvo));
            }
            if (ataque.Eliminou)
            {
                var quantas = ataque.CartasTomadas;
                diretor.Pedir(new Cena(Ocasiao.Eliminacao, eu, rival, $"{Nome(rival)} está fora da guerra",
                    quantas == 0 ? "Saiu sem nenhuma carta na mão." : $"{(quantas == 1 ? "1 carta passa" : $"{quantas} cartas passam")} para {Nome(eu)}.", quantas));
            }
        }

        /// <summary>Três ondas de luz correm pelas bordas do continente, a partir do país que o fechou, enquanto a cena passa.</summary>
        IEnumerator Ondear(Continente continente, string centro)
        {
            const float duracao = 2.6f, velocidade = 9f, entreOndas = 0.8f;
            var meio = mapa.LugarDaTropa(mapa.Territorio(centro));
            var bordas = territorios.Where(t => continente.Territorios.Contains(t.Id)).Select(t => (visual: t, longe: Vector2.Distance(mapa.LugarDaTropa(mapa.Territorio(t.Id)), meio))).ToArray();
            // A cena pedida agora só abre no próximo quadro.
            yield return null;
            for (var tempo = 0f; diretor.Passando(Ocasiao.Continente); tempo += Time.deltaTime)
            {
                foreach (var (visual, longe) in bordas)
                {
                    var t = tempo - longe / velocidade;
                    visual.Destacar(t < 0f ? 0f : Mathf.Pow(Mathf.Max(0f, Mathf.Cos(t * Mathf.PI / entreOndas)), 2f) * Mathf.Clamp01(1f - tempo / duracao));
                }
                yield return null;
            }
            foreach (var (visual, _) in bordas) visual.Destacar(0f);
        }

        void EsconderRival() => painel.EsconderRival();

        void Sentir(Func<int, Humor> humor)
        {
            foreach (var ator in elenco) ator.Comandante.Sentir(humor(ator.Cor));
        }

        void MostrarPainel() => painel.Mostrar(new EstadoDoPainel(Partida, elenco, Eu, Objetivo(Eu), Escondida, daqui != null, ausentes));

        string Nome(int cor) => elenco.First(ator => ator.Cor == cor).Nome;
    }
}
