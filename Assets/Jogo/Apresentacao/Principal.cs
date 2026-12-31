using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Jogo.Interface;
using Jogo.Mapa;
using Jogo.Rede;
using Jogo.Regras;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Jogo.Apresentacao
{
    /// <summary>O jogo em volta da partida: menus, pausa, opções, a sala online e o arquivo salvo. Só ele para o tempo.</summary>
    public sealed class Principal : MonoBehaviour
    {
        const string ChaveDasCenas = "Animações", ChaveDoVolume = "Volume", ChaveDeQuemSou = "Quem sou";
        const int VolumeMaximo = 10, VolumeInicial = 7;
        /// <summary>Segurar o clique no reforço muda a partida várias vezes por segundo.</summary>
        const float EntreGravacoes = 0.4f;

        [SerializeField] TextAsset arquivoDoMapa;
        [SerializeField] Color[] cores;
        [SerializeField] Painel painel;
        [SerializeField] Mesa mesa;

        Regulamento regulamento;
        PainelDoMenu menu;
        /// <summary>A da partida em andamento, ou a que está sendo montada na seleção.</summary>
        Escalacao escalacao;
        (Escalacao escalacao, Partida partida)? guardada;
        /// <summary>Só existe depois que alguém abre a tela de jogar online.</summary>
        Online online;
        /// <summary>A última sala que o anfitrião mostrou, ou nulo durante a partida.</summary>
        Sala sala;
        (Arquivos.Guardada guardada, Partida partida)? salaGuardada;
        /// <summary>As cores de quem perdeu a conexão.</summary>
        int[] ausentes = { };
        /// <summary>Por que a pessoa voltou à tela de jogar online.</summary>
        string recado = "";
        Tela tela, antesDaPausa;
        bool porGravar;
        float proximaGravacao;

        public Tela Tela => tela;
        /// <summary>Nos testes, a rede é a deste computador.</summary>
        public IRede Rede { get; set; } = new PelaInternet();
        bool EmPartida => mesa.Partida != null;
        bool EmRede => online is { Situacao: not Situacao.Fora };
        bool SouAnfitriao => EmRede && online.Anfitriao;
        bool PossoPassarAVez => SouAnfitriao && EmPartida && mesa.Partida.Vencedor == null && mesa.Partida.Vez != mesa.Eu;

        public void Configurar(TextAsset arquivoDoMapa, Color[] cores, Painel painel, Mesa mesa) =>
            (this.arquivoDoMapa, this.cores, this.painel, this.mesa) = (arquivoDoMapa, cores, painel, mesa);

        void Start()
        {
            var mapa = DefinicaoDeMapa.Ler(arquivoDoMapa.text);
            regulamento = mapa.Regulamento();
            painel.Abrir(mapa, cores);
            mesa.Abrir(mapa, cores);
            mesa.Modo = (ModoDasCenas)PlayerPrefs.GetInt(ChaveDasCenas);
            AudioListener.volume = Volume / (float)VolumeMaximo;
            mesa.Mudou += () =>
            {
                // Pela rede quem grava é o anfitrião, com a partida inteira.
                if (EmRede) MostrarRede();
                else porGravar = true;
            };
            mesa.Pediu += jogada => online.Pedir(jogada);
            mesa.Arremessou += pedido =>
            {
                if (EmRede) online.Arremessar(pedido);
            };
            mesa.PediuPassagem += Passar;
            mesa.Acabou += Terminar;
            Ligar();
            Abertura();
        }

        void Ligar()
        {
            menu = painel.Menu;
            menu.Escrever("menuNome", Application.productName);
            menu.Ao("menuContinuar", () => Jogar(guardada.Value.escalacao, guardada.Value.partida, false));
            menu.Ao("menuNova", Selecionar);
            foreach (var (botao, qual) in new[] { ("menuComo", Tela.Ajuda), ("menuAjustar", Tela.Opcoes), ("pausaComo", Tela.Ajuda), ("pausaAjustar", Tela.Opcoes) }) menu.Ao(botao, () => Ir(qual));
            menu.Ao("menuSair", Application.Quit);

            LigarRede();
            menu.Confirmar("menuComecar", () => EmRede ? Arquivos.HaSala ? "Apagar a sala guardada?" : null : Arquivos.HaPartida ? "Apagar a partida guardada?" : null, () =>
            {
                if (EmRede) online.Comecar();
                else Sortear(escalacao);
            });
            menu.Confirmar("selecaoVoltar", () => !EmRede || escalacao.lugares.Length == 1 ? null : SouAnfitriao ? "Fechar a sala?" : "Sair da sala?", () =>
            {
                if (EmRede) SairDaRede();
                else Voltar();
            });
            foreach (var botao in new[] { "opcoesVoltar", "ajudaVoltar" }) menu.Ao(botao, Voltar);
            menu.Ao("menosGente", () => MudarQuantos(regulamento.MinimoDeJogadores));
            menu.Ao("maisGente", () => MudarQuantos(regulamento.MaximoDeJogadores));
            menu.Escrever("menosGenteTexto", $"{regulamento.MinimoDeJogadores} jogadores");
            menu.Escrever("maisGenteTexto", $"{regulamento.MaximoDeJogadores} jogadores");
            menu.MudouNome += (lugar, nome) =>
            {
                if (EmRede)
                {
                    Lembrar(QuemSou(), nome);
                    online.Escolher(new Escolha { mudaNome = true, nome = nome });
                    return;
                }
                escalacao.lugares[lugar].nome = nome;
                MostrarComeco();
            };
            menu.TrocouPersonagem += (lugar, passo) =>
            {
                if (EmRede)
                {
                    online.Escolher(new Escolha { passo = passo });
                    return;
                }
                escalacao.TrocarPersonagem(lugar, passo);
                MostrarEscalacao();
                mesa.Comandante(escalacao.lugares[lugar].cor).Sentir(Humor.Feliz);
            };
            menu.EscolheuCor += (lugar, cor) =>
            {
                if (EmRede)
                {
                    online.Escolher(new Escolha { cor = cor });
                    return;
                }
                escalacao.EscolherCor(lugar, cor);
                MostrarEscalacao();
            };

            menu.Ao("passagemPronto", () =>
            {
                Ir(Tela.Nenhuma);
                mesa.Revelar();
            });
            painel.PediuMenu += Pausar;
            menu.Ao("pausaContinuar", Voltar);
            menu.Confirmar("pausaRecomecar", () => "Apagar esta partida?", () => Sortear(escalacao));
            menu.Confirmar("pausaPassar", () => "Tem certeza?", PassarAVez);
            menu.Confirmar("pausaSair", () => EmRede ? SouAnfitriao ? "Fechar a sala para todos?" : "Sair da partida?" : Guardou() ? null : "Sair sem guardar?", () =>
            {
                if (EmRede) SairDaRede();
                else Abertura();
            });
            menu.Ao("fimDeNovo", () =>
            {
                if (!EmRede) Sortear(escalacao);
                else if (SouAnfitriao) online.VoltarASala();
                else if (online.Abandonada)
                {
                    online.Sair();
                    AbrirOnline("A ligação com a sala acabou. Se ela ainda estiver aberta, é só entrar de novo.");
                }
                else EntrarNaSala();
            });
            menu.Ao("fimMenu", () =>
            {
                online?.Sair();
                Abertura();
            });

            menu.Ao("volumeMenos", () => MudarVolume(-1));
            menu.Ao("volumeMais", () => MudarVolume(1));
            menu.Ao("trocarTela", () =>
            {
                var cheia = Screen.fullScreenMode == FullScreenMode.Windowed;
                var monitor = Screen.currentResolution;
                if (cheia) Screen.SetResolution(monitor.width, monitor.height, FullScreenMode.FullScreenWindow);
                else Screen.SetResolution(monitor.width * 3 / 4, monitor.height * 3 / 4, FullScreenMode.Windowed);
                MostrarOpcoes(cheia);
            });
            menu.Ao("trocarCenas", () =>
            {
                mesa.Modo = (ModoDasCenas)(((int)mesa.Modo + 1) % Enum.GetValues(typeof(ModoDasCenas)).Length);
                PlayerPrefs.SetInt(ChaveDasCenas, (int)mesa.Modo);
                MostrarOpcoes(Screen.fullScreenMode != FullScreenMode.Windowed);
            });
            MostrarOpcoes(Screen.fullScreenMode != FullScreenMode.Windowed);
        }

        void Update()
        {
            online?.Andar();
            if (Keyboard.current is { } teclado && teclado.escapeKey.wasPressedThisFrame) Voltar();
        }

        void LateUpdate()
        {
            if (porGravar && Time.unscaledTime >= proximaGravacao) Gravar();
        }

        void OnApplicationQuit()
        {
            if (porGravar) Gravar();
        }

        /// <summary>Quem fecha o jogo avisa a sala na hora, em vez de deixar os outros esperando.</summary>
        void OnDestroy() => online?.Dispose();

        /// <summary>A tecla Esc e os botões de voltar.</summary>
        public void Voltar()
        {
            switch (tela)
            {
                case Tela.Nenhuma or Tela.Passagem: Pausar(); break;
                case Tela.Pausa: Ir(antesDaPausa); break;
                case Tela.Online when EmRede:
                    online.Sair();
                    MostrarOnline();
                    break;
                case Tela.Online: Abertura(); break;
                case Tela.Selecao when !EmRede:
                    Arquivos.GravarMesa(escalacao);
                    Abertura();
                    break;
                case Tela.Opcoes or Tela.Ajuda: Ir(EmPartida ? Tela.Pausa : Tela.Abertura); break;
            }
        }

        /// <summary>Todo caminho entre telas passa por aqui, e por isso o tempo nunca fica parado sem querer.</summary>
        void Ir(Tela nova)
        {
            tela = nova;
            // Pela rede o jogo dos outros continua, e o daqui também.
            var parado = EmPartida && !EmRede && nova is Tela.Pausa or Tela.Opcoes or Tela.Ajuda;
            menu.Mostrar(nova, !EmPartida);
            mesa.Pausar(parado);
            if (nova != Tela.Nenhuma) mesa.LargarMouse();
            AudioListener.pause = parado;
            Time.timeScale = parado ? 0f : 1f;
        }

        void Pausar()
        {
            // Depois que alguém vence só resta ver o fim.
            if (!EmPartida || mesa.Acabando) return;
            menu.Aparecer("pausaRecomecar", !EmRede);
            menu.Aparecer("pausaPassar", PossoPassarAVez);
            MostrarRede();
            menu.Escrever("pausaNota", EmRede ? $"O jogo continua com este menu aberto. Código da sala: {online.Codigo ?? "abrindo outro"}. " + (SouAnfitriao ? "Se você sair, a sala fecha e a partida fica guardada aqui." : "Se você sair, ele traz você de volta ao seu lugar.")
                : Guardou() ? "Ao sair para o menu, a partida fica guardada." : "Não estou conseguindo guardar a partida. Veja se há espaço no disco.");
            antesDaPausa = tela;
            Ir(Tela.Pausa);
        }

        void Abertura()
        {
            mesa.Encerrar();
            porGravar = false;
            guardada = Arquivos.LerPartida(regulamento, RandomNumberGenerator.GetInt32, out var problema);
            escalacao = Arquivos.LerMesa(regulamento.MinimoDeJogadores, regulamento.MaximoDeJogadores) ?? Escalacao.Nova(regulamento.MaximoDeJogadores);
            mesa.Vestir(escalacao);
            menu.MostrarElenco(escalacao.lugares.Select(l => mesa.Comandante(l.cor).Retrato));
            menu.Aparecer("menuContinuar", guardada != null);
            menu.Aparecer("menuGuardada", guardada != null || problema != null);
            menu.Escrever("menuGuardada", guardada is { } g
                ? g.partida.Vencedor is { } quem ? $"{g.escalacao.Nome(quem)} venceu na rodada {g.partida.Rodada}" : $"Rodada {g.partida.Rodada}, vez de {g.escalacao.Nome(g.partida.Vez)}"
                : problema ?? "");
            Ir(Tela.Abertura);
        }

        void Selecionar()
        {
            MostrarEscalacao();
            Ir(Tela.Selecao);
        }

        void MudarQuantos(int quantos)
        {
            escalacao.Mudar(quantos);
            MostrarEscalacao();
        }

        void MostrarEscalacao()
        {
            mesa.Vestir(escalacao);
            menu.MostrarEscalacao(escalacao, EmRede ? regulamento.MaximoDeJogadores : escalacao.lugares.Length, mesa.Comandante, EmRede ? sala.meu : null);
            menu.Escrever("selecaoTitulo", EmRede ? "Código da sala" : "Quem vai jogar?");
            foreach (var botao in new[] { "menosGente", "maisGente" }) menu.Aparecer(botao, !EmRede);
            foreach (var peca in new[] { "salaPlaca", "salaCopiar" }) menu.Aparecer(peca, EmRede);
            menu.Escrever("salaCopiarTexto", "Copiar");
            MostrarAvisoDaSelecao();
            menu.Acender("menosGente", escalacao.lugares.Length == regulamento.MinimoDeJogadores);
            menu.Acender("maisGente", escalacao.lugares.Length == regulamento.MaximoDeJogadores);
            MostrarComeco();
        }

        void MostrarAvisoDaSelecao()
        {
            menu.Habilitar("menuColunas", online is not { Situacao: Situacao.Voltando });
            menu.Escrever("selecaoAviso", Queda ?? (!SouAnfitriao ? "O comandante escolhido fica com você até o fim da partida."
                : online.TrocouDeCodigo ? "O código mudou. Mande este para os amigos." : "Mande o código para os amigos. Com 3 já dá para começar."));
        }

        void MostrarComeco() => menu.MostrarComeco(!EmRede ? escalacao.Falta() : !SouAnfitriao ? $"Esperando {escalacao.lugares[0].nome}"
            : escalacao.lugares.Length < regulamento.MinimoDeJogadores ? "Esperando os amigos" : null, "Começar");

        void Sortear(Escalacao mesaEscolhida)
        {
            foreach (var lugar in mesaEscolhida.lugares) lugar.nome = lugar.nome.Trim();
            Arquivos.GravarMesa(mesaEscolhida);
            Jogar(mesaEscolhida, Partida.Comecar(regulamento, mesaEscolhida.lugares.Select(l => l.cor).ToArray(), RandomNumberGenerator.GetInt32), true);
        }

        /// <param name="daqui">A cor de quem está neste computador, ou nulo se todos jogam nele.</param>
        public void Jogar(Escalacao mesaEscolhida, Partida partida, bool nova, int? daqui = null)
        {
            escalacao = mesaEscolhida;
            mesa.Comecar(escalacao, partida, nova, daqui);
            porGravar = nova && daqui == null;
            painel.MostrarRede("", "");
            Ir(Tela.Nenhuma);
        }

        void Passar()
        {
            var ator = mesa.Elenco.First(a => a.Cor == mesa.Partida.Vez);
            menu.MostrarPassagem(ator, mesa.Partida.SoReforco
                ? "Primeira rodada: só reforço, sem ataque. Seu objetivo secreto está no envelope, embaixo à direita."
                : $"As cartas de {ator.Nome} vão aparecer. Os outros olham para o lado.");
            Ir(Tela.Passagem);
        }

        void Terminar()
        {
            var partida = mesa.Partida;
            menu.MostrarFim(mesa.Elenco.OrderBy(a => a.Cor != partida.Vencedor).ThenByDescending(a => Paises(a.Cor).Length).Select(a => new PainelDoMenu.Resultado(a,
                a.Cor == partida.Vencedor ? $"Venceu na rodada {partida.Rodada}" : partida.EliminadoPor(a.Cor) is { } algoz ? $"Caiu para {escalacao.Nome(algoz)}" : "Ficou no mapa",
                mesa.Objetivo(a.Cor),
                partida.Eliminado(a.Cor) ? "" : $"{(Paises(a.Cor).Length == 1 ? "1 território" : $"{Paises(a.Cor).Length} territórios")}\n{Manobra.Contar(Paises(a.Cor).Sum(partida.Tabuleiro.Exercitos))}")).ToArray());
            // Só agora: até aqui, fechar o jogo e voltar ainda mostrava quem venceu.
            if (!EmRede)
            {
                porGravar = false;
                Arquivos.ApagarPartida();
            }
            else if (SouAnfitriao) online.EsquecerPartida();
            MostrarDeNovo();
            Ir(Tela.Fim);

            string[] Paises(int cor) => partida.Tabuleiro.Territorios.Where(t => partida.Tabuleiro.Dono(t) == cor).ToArray();
        }

        // ---- cada um no seu computador

        void LigarRede()
        {
            menu.Ao("menuJogarOnline", () =>
            {
                online ??= NovaRede();
                AbrirOnline("");
            });
            menu.Digitou += () =>
            {
                recado = "";
                MostrarOnline();
            };
            Conectar("onlineCriar", () => online.Criar(QuemSou(), null));
            Conectar("onlineContinuar", () => online.Criar(QuemSou(), salaGuardada));
            Conectar("onlineEntrar", () => online.Entrar(menu.Ler("onlineCodigo"), QuemSou()));
            menu.Ao("onlineVoltar", Voltar);
            menu.Ao("salaCopiar", () =>
            {
                GUIUtility.systemCopyBuffer = online.Codigo;
                menu.Escrever("salaCopiarTexto", "Copiado");
            });
            painel.ResolveuQueda += () =>
            {
                if (online.Situacao == Situacao.Voltando) SairDaRede();
                else PassarAVez();
            };

            // O recado é da tentativa anterior: se esta for cancelada, ele não pode voltar.
            void Conectar(string botao, Func<Task> tentar) => menu.Ao(botao, () =>
            {
                recado = "";
                _ = tentar();
            });
        }

        void PassarAVez()
        {
            if (PossoPassarAVez) online.PassarAVez(mesa.Partida.Vez);
        }

        Online NovaRede()
        {
            var nova = new Online(Rede, regulamento, Application.buildGUID, Arquivos.Chave());
            nova.MudouSala += chegou =>
            {
                // Quem ainda está vendo o fim escolhe a hora de voltar.
                var vendoOFim = EmPartida && !SouAnfitriao && online.Acabou;
                sala = chegou;
                if (vendoOFim) MostrarDeNovo();
                else EntrarNaSala();
            };
            nova.Comecou += comeco =>
            {
                var partida = Partida.Retomar(regulamento, comeco.estado, null);
                (sala, ausentes) = (null, Array.Empty<int>());
                // O nome fica o que a pessoa escreveu: o da mesa pode ter ganhado um número.
                var aqui = comeco.escalacao.lugares.First(l => l.cor == comeco.cor);
                Lembrar(new Escalacao.Lugar { cor = aqui.cor, personagem = aqui.personagem }, QuemSou().nome);
                Jogar(comeco.escalacao, partida, comeco.nova, comeco.cor);
            };
            nova.Andou += mesa.Receber;
            nova.Soltou += mesa.Receber;
            nova.Enganou += mesa.Recusar;
            nova.MudouPresenca += fora =>
            {
                ausentes = fora;
                if (EmPartida) mesa.MarcarAusentes(fora);
                MostrarRede();
            };
            nova.Mudou += () =>
            {
                mesa.SemRede = nova.Abandonada;
                MostrarOnline();
                MostrarRede();
            };
            nova.Saiu += AbrirOnline;
            return nova;
        }

        /// <summary>Quem a pessoa foi da última vez, com o nome que está na tela.</summary>
        Escalacao.Lugar QuemSou()
        {
            var lugar = JsonUtility.FromJson<Escalacao.Lugar>(PlayerPrefs.GetString(ChaveDeQuemSou)) ?? new Escalacao.Lugar { nome = "" };
            if (tela == Tela.Online) Lembrar(lugar, menu.Ler("onlineNome").Trim());
            return lugar;
        }

        static void Lembrar(Escalacao.Lugar lugar, string nome)
        {
            lugar.nome = nome;
            PlayerPrefs.SetString(ChaveDeQuemSou, JsonUtility.ToJson(lugar));
        }

        void AbrirOnline(string motivo)
        {
            mesa.Encerrar();
            porGravar = false;
            sala = null;
            if (tela != Tela.Online) menu.Preencher("onlineNome", QuemSou().nome);
            salaGuardada = Arquivos.LerSala(regulamento, RandomNumberGenerator.GetInt32, out var problema);
            recado = motivo != "" ? motivo : problema ?? "";
            menu.Aparecer("onlineContinuar", salaGuardada != null);
            menu.Escrever("onlineGuardada", salaGuardada is var (guardada, partida) ? $"Rodada {partida.Rodada}, vez de {guardada.escalacao.Nome(partida.Vez)}" : "");
            Ir(Tela.Online);
            MostrarOnline();
        }

        void MostrarOnline()
        {
            var (livre, temNome) = (!EmRede, !string.IsNullOrWhiteSpace(menu.Ler("onlineNome")));
            foreach (var peca in new[] { "onlineNome", "onlineCodigo" }) menu.Habilitar(peca, livre);
            foreach (var botao in new[] { "onlineCriar", "onlineContinuar" }) menu.Habilitar(botao, livre && temNome);
            menu.Habilitar("onlineEntrar", livre && temNome && menu.Ler("onlineCodigo") != "");
            menu.Escrever("onlineVoltarTexto", livre ? "Voltar" : "Cancelar");
            menu.Escrever("onlineRecado", !livre ? "Conectando…" : recado != "" ? recado : temNome ? "" : "Escreva seu nome para começar.");
        }

        void SairDaRede()
        {
            online.Sair();
            AbrirOnline("");
        }

        void EntrarNaSala()
        {
            mesa.Encerrar();
            online.DeixarOFim();
            escalacao = sala.escalacao;
            MostrarEscalacao();
            MostrarRede();
            if (tela != Tela.Selecao) Ir(Tela.Selecao);
        }

        /// <summary>O botão do fim: numa sala, quem chama para outra partida é o anfitrião.</summary>
        void MostrarDeNovo()
        {
            var espera = EmRede && !SouAnfitriao && sala == null && !online.Abandonada;
            menu.Habilitar("fimDeNovo", !espera);
            menu.Escrever("fimDeNovoTexto", espera ? "Esperando o anfitrião" : EmRede && !SouAnfitriao ? "Voltar à sala" : "Jogar de novo");
        }

        /// <summary>O que aconteceu com a ligação deste computador, ou nulo se ela está boa.</summary>
        string Queda => online is { Situacao: Situacao.Voltando } ? "A conexão caiu. Tentando voltar à sala…" : online is { SemCodigo: true } ? "A sala caiu. Abrindo outra com um código novo…" : null;

        /// <summary>O que a conexão muda na tela: o código, quem caiu e de quem dá para passar a vez.</summary>
        void MostrarRede()
        {
            if (!EmRede) return;
            menu.Escrever("salaCodigo", online.Codigo ?? "Abrindo…");
            menu.Habilitar("salaCopiar", online.Codigo != null);
            if (tela == Tela.Fim) MostrarDeNovo();
            if (tela == Tela.Selecao) MostrarAvisoDaSelecao();
            if (!EmPartida) return;
            var fora = ausentes.Where(cor => !mesa.Partida.Eliminado(cor)).ToArray();
            var daVez = PossoPassarAVez ? $"Passar a vez de {escalacao.Nome(mesa.Partida.Vez)}" : "";
            menu.Aparecer("pausaPassar", daVez != "");
            menu.Escrever("pausaPassarTexto", daVez);
            painel.MostrarRede(
                mesa.Partida.Vencedor != null || online.Acabou ? ""
                : Queda != null ? Queda
                // Quando todos somem juntos, o mais provável é que a internet ruim seja a daqui.
                : fora.Length > 0 && ausentes.Length == mesa.Elenco.Count - 1 ? $"Só você está na sala. O código é {online.Codigo}. Se todos caíram juntos, confira a sua internet."
                : fora.Length > 0 ? $"{string.Join(" e ", fora.Select(escalacao.Nome))} {(fora.Length == 1 ? "caiu" : "caíram")}. Para voltar, o código é {online.Codigo}." : "",
                // Se quem caiu foi o anfitrião, ele reabre a sala com outro código.
                online.Situacao == Situacao.Voltando ? "Usar outro código" : fora.Contains(mesa.Partida.Vez) ? daVez : "");
        }

        void Gravar()
        {
            // Se não deu, tenta de novo na próxima folga: um antivírus segurando o arquivo não pode custar a partida.
            porGravar = !Arquivos.GravarPartida(escalacao, mesa.Partida);
            proximaGravacao = Time.unscaledTime + EntreGravacoes;
        }

        bool Guardou()
        {
            if (porGravar) Gravar();
            return !porGravar;
        }

        static int Volume => PlayerPrefs.GetInt(ChaveDoVolume, VolumeInicial);

        void MudarVolume(int passo)
        {
            PlayerPrefs.SetInt(ChaveDoVolume, Mathf.Clamp(Volume + passo, 0, VolumeMaximo));
            AudioListener.volume = Volume / (float)VolumeMaximo;
            MostrarOpcoes(Screen.fullScreenMode != FullScreenMode.Windowed);
        }

        void MostrarOpcoes(bool telaCheia)
        {
            menu.Escrever("volumeTexto", Volume == 0 ? "Mudo" : Volume.ToString());
            menu.Escrever("trocarTelaTexto", telaCheia ? "Tela cheia" : "Em janela");
            menu.Escrever("trocarCenasTexto", mesa.Modo.ToString());
        }
    }
}
