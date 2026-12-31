using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Jogo.Apresentacao;
using Jogo.Dados;
using Jogo.Regras;
using UnityEngine;

namespace Jogo.Rede
{
    public enum Situacao { Fora, Conectando, Dentro, Voltando }

    /// <summary>
    /// A participação deste computador numa sala: abre ou entra, volta sozinho quando a ligação cai, e entrega o que chega.
    /// Só anda quando alguém chama <see cref="Andar"/>, então tudo acontece no quadro do jogo.
    /// </summary>
    public sealed class Online : IDisposable
    {
        /// <summary>Quem fecha o jogo e abre de novo leva menos de dois minutos. Depois disso é melhor pedir o código.</summary>
        const float PrazoParaVoltar = 120f, EntreTentativas = 3f, EntreGravacoes = 0.4f;
        const int MaximoDoAviso = 200, MaximoDeDados = 3;

        readonly IRede rede;
        readonly Regulamento regulamento;
        readonly string versao, chave;
        /// <summary>O jogo do anfitrião recebe as próprias mensagens no quadro seguinte, como todo mundo.</summary>
        readonly Queue<byte[]> daqui = new();
        Linha linha;
        Anfitriao anfitriao;
        Escalacao.Lugar preferido;
        /// <summary>Muda a cada saída ou nova tentativa: resposta de uma tentativa velha é jogada fora.</summary>
        int tentativa;
        int visto;
        /// <summary>Acompanha o que chega só para conferir: o que não faz sentido para aqui, antes de aparecer na tela.</summary>
        Partida conferida;
        bool porGravar, tentando;
        float desistir, proxima, proximaGravacao;

        public event Action<Sala> MudouSala;
        public event Action<Comeco> Comecou;
        public event Action<Lance> Andou;
        public event Action<PedidoDeArremesso> Soltou;
        /// <summary>A jogada pedida não valeu, e a tela pode aceitar outra.</summary>
        public event Action<string> Enganou;
        public event Action<int[]> MudouPresenca;
        /// <summary>Mudou a situação ou o código.</summary>
        public event Action Mudou;
        /// <summary>Não está mais na sala, e por quê.</summary>
        public event Action<string> Saiu;

        public Situacao Situacao { get; private set; }
        public string Codigo { get; private set; }
        public bool Anfitriao => anfitriao != null;
        /// <summary>O fim já chegou, e a pessoa ainda não voltou à sala: a tela não depende mais do anfitrião.</summary>
        public bool Acabou { get; private set; }
        /// <summary>O fim já chegou e a ligação com o anfitrião acabou: nada mais vem dele.</summary>
        public bool Abandonada => Acabou && !Anfitriao && linha == null;
        /// <summary>O anfitrião está procurando outro código, porque o serviço esqueceu da sala.</summary>
        public bool SemCodigo => Anfitriao && linha == null;
        /// <summary>O código que os amigos têm não vale mais.</summary>
        public bool TrocouDeCodigo { get; private set; }

        public Online(IRede rede, Regulamento regulamento, string versao, string chave) =>
            (this.rede, this.regulamento, this.versao, this.chave) = (rede, regulamento, versao, chave);

        // ---- entrar e sair

        /// <param name="guardada">Para reabrir uma sala com a partida parada.</param>
        public async Task Criar(Escalacao.Lugar preferido, (Arquivos.Guardada guardada, Partida partida)? guardada)
        {
            var minha = Tentar(preferido);
            if (await Abrir(minha) is not { } nova || minha != tentativa) return;
            linha = nova;
            anfitriao = guardada is var (arquivo, partida) ? Rede.Anfitriao.Retomar(regulamento, versao, new SorteioCriptografico(), arquivo, partida) : new Anfitriao(regulamento, versao, new SorteioCriptografico());
            anfitriao.Enviou += (quem, pacote) =>
            {
                if (quem == Rede.Anfitriao.Daqui) daqui.Enqueue(pacote);
                else linha?.Enviar(quem, pacote);
            };
            anfitriao.Derrubou += quem => linha?.Derrubar(quem);
            anfitriao.Andou += jaJa =>
            {
                porGravar = true;
                if (jaJa) Gravar();
            };
            Escutar(linha);
            anfitriao.Chegou(Rede.Anfitriao.Daqui, Time.realtimeSinceStartup);
            Mudou?.Invoke();
        }

        /// <summary>Nulo se não deu, e aí quem chamou já soube pelo <see cref="Saiu"/>.</summary>
        async Task<Linha> Abrir(int minha)
        {
            try
            {
                var (nova, codigo) = await rede.Abrir();
                if (minha == tentativa) Codigo = codigo;
                else nova.Dispose();
                return nova;
            }
            catch (ErroDeRede erro)
            {
                if (minha == tentativa) Largar(erro.Message);
                return null;
            }
        }

        public async Task Entrar(string codigo, Escalacao.Lugar preferido)
        {
            var minha = Tentar(preferido);
            Codigo = codigo;
            await Ligar(minha);
        }

        async Task Ligar(int minha)
        {
            tentando = true;
            try
            {
                var nova = await rede.Entrar(Codigo);
                if (minha != tentativa) nova.Dispose();
                else Escutar(linha = nova);
            }
            catch (ErroDeRede erro)
            {
                if (minha != tentativa) return;
                if (Situacao == Situacao.Conectando) Largar(erro.Message);
                else if (erro.SalaSumiu) Largar("A sala fechou. Quando ela abrir de novo, entre com o código novo.");
                else proxima = Time.realtimeSinceStartup + EntreTentativas;
            }
            finally
            {
                if (minha == tentativa) tentando = false;
            }
        }

        int Tentar(Escalacao.Lugar preferido)
        {
            Soltar();
            (this.preferido, Situacao) = (preferido, Situacao.Conectando);
            Mudou?.Invoke();
            return tentativa;
        }

        /// <summary>Sai por vontade própria. Se for o anfitrião, a sala fecha para todos, e a partida fica guardada.</summary>
        public void Sair() => Soltar();

        public void Dispose() => Soltar();

        void Largar(string motivo)
        {
            Soltar();
            Saiu?.Invoke(motivo);
        }

        void Soltar()
        {
            tentativa++;
            if (porGravar) Gravar();
            anfitriao?.Fechar();
            linha?.Dispose();
            daqui.Clear();
            (linha, anfitriao, Codigo, Situacao, Acabou, TrocouDeCodigo, porGravar, tentando) = (null, null, null, Situacao.Fora, false, false, false, false);
            conferida = null;
        }

        // ---- a cada quadro

        public void Andar()
        {
            linha?.Andar();
            while (daqui.Count > 0) Receber(daqui.Dequeue());
            var agora = Time.realtimeSinceStartup;
            if (Anfitriao)
            {
                anfitriao.Andar(agora);
                if (porGravar && agora > proximaGravacao) Gravar();
                if (linha is { Perdida: true }) TrocarDeCodigo();
                else if (SemCodigo && !tentando && agora > proxima) _ = Reabrir();
            }
            else if (Situacao == Situacao.Voltando && linha == null && !tentando)
            {
                if (agora > desistir) Largar("Não deu para voltar à sala. Entre de novo com o código.");
                else if (agora > proxima) _ = Ligar(tentativa);
            }
        }

        void Escutar(Linha nova)
        {
            nova.Chegou += (quem, pacote) =>
            {
                if (Anfitriao) anfitriao.Recebeu(quem, pacote, Time.realtimeSinceStartup);
                else ReceberDeFora(pacote);
            };
            nova.Entrou += quem => anfitriao?.Chegou(quem, Time.realtimeSinceStartup);
            nova.Caiu += quem =>
            {
                if (Anfitriao) anfitriao.Caiu(quem);
                else Cair();
            };
        }

        /// <summary>O serviço esqueceu da sala: a internet do anfitrião parou por muito tempo. A partida continua, com outro código.</summary>
        void TrocarDeCodigo()
        {
            foreach (var quem in linha.Ligados) anfitriao.Caiu(quem);
            linha.Dispose();
            (linha, Codigo, TrocouDeCodigo, proxima) = (null, null, true, 0f);
            Mudou?.Invoke();
        }

        async Task Reabrir()
        {
            var minha = tentativa;
            tentando = true;
            try
            {
                var (nova, codigo) = await rede.Abrir();
                if (minha != tentativa)
                {
                    nova.Dispose();
                    return;
                }
                (linha, Codigo) = (nova, codigo);
                Escutar(nova);
                Mudou?.Invoke();
            }
            catch (ErroDeRede)
            {
                proxima = Time.realtimeSinceStartup + EntreTentativas;
            }
            finally
            {
                if (minha == tentativa) tentando = false;
            }
        }

        void Cair()
        {
            linha.Dispose();
            linha = null;
            // Quem já recebeu o fim não precisa mais do anfitrião.
            if (Acabou)
            {
                Mudou?.Invoke();
                return;
            }
            if (Situacao == Situacao.Conectando)
            {
                Largar("A sala não respondeu. Confira se quem abriu ainda está com o jogo aberto.");
                return;
            }
            proxima = Time.realtimeSinceStartup + EntreTentativas;
            if (Situacao == Situacao.Voltando) return;
            (Situacao, desistir, proxima) = (Situacao.Voltando, Time.realtimeSinceStartup + PrazoParaVoltar, 0f);
            Mudou?.Invoke();
        }

        void Gravar()
        {
            porGravar = !Arquivos.GravarSala(anfitriao.Guardar());
            proximaGravacao = Time.realtimeSinceStartup + EntreGravacoes;
        }

        // ---- o que chega

        void ReceberDeFora(byte[] pacote)
        {
            try
            {
                Receber(pacote);
            }
            // Um anfitrião com outro jogo, com defeito ou de má vontade não pode travar este.
            catch (Exception erro)
            {
                Debug.LogWarning($"Mensagem estranha do anfitrião: {erro}");
                Largar("O jogo do anfitrião mandou algo que este não entendeu. Confiram se a versão é a mesma.");
            }
        }

        void Receber(byte[] pacote)
        {
            switch (Pacote.De(pacote))
            {
                case Assunto.Ola:
                    var ola = Pacote.Abrir<Ola>(pacote);
                    Mandar(Assunto.Entrar, new Entrada { versao = versao, passe = Rede.Anfitriao.Resumir(chave + ola.mesa), nome = preferido.nome, cor = preferido.cor, personagem = preferido.personagem });
                    break;
                case Assunto.Recusa:
                    Largar(Texto(pacote));
                    break;
                case Assunto.Fechou:
                    // Quem ainda está vendo o fim continua vendo.
                    if (!Acabou) Largar(Texto(pacote));
                    break;
                case Assunto.Sala:
                    var sala = Pacote.Abrir<Sala>(pacote);
                    if (sala.escalacao?.Confere(1, regulamento.MaximoDeJogadores) != true || sala.meu < 0 || sala.meu >= sala.escalacao.lugares.Length) throw new FormatException("Sala que não confere.");
                    LimparNomes(sala.escalacao);
                    Chegar();
                    (preferido, conferida) = (sala.escalacao.lugares[sala.meu], null);
                    MudouSala?.Invoke(sala);
                    break;
                case Assunto.Comeco:
                    var comeco = Pacote.Abrir<Comeco>(pacote);
                    if (comeco.escalacao?.Confere(regulamento.MinimoDeJogadores, regulamento.MaximoDeJogadores) != true || comeco.escalacao.lugares.All(l => l.cor != comeco.cor)
                        || !comeco.escalacao.lugares.Select(l => l.cor).OrderBy(cor => cor).SequenceEqual(comeco.estado.jogadores.Select(j => j.cor).OrderBy(cor => cor))) throw new FormatException("Partida que não confere.");
                    LimparNomes(comeco.escalacao);
                    conferida = Partida.Retomar(regulamento, comeco.estado, null);
                    (visto, Acabou) = (comeco.numero, conferida.Vencedor != null);
                    Chegar();
                    Comecou?.Invoke(comeco);
                    break;
                case Assunto.Lance:
                    var lance = Pacote.Abrir<Lance>(pacote);
                    if (conferida == null || !Existe(lance)) throw new FormatException("Lance que não existe.");
                    conferida.Assumir(lance.depois);
                    (visto, Acabou) = (lance.numero, conferida.Vencedor != null);
                    Andou?.Invoke(lance);
                    break;
                case Assunto.Arremesso:
                    // A entrega é em ordem, então ele é sempre do último lance que chegou.
                    Soltou?.Invoke(Pacote.Abrir<Solta>(pacote).pedido);
                    break;
                case Assunto.Engano:
                    Enganou?.Invoke(Texto(pacote));
                    break;
                case Assunto.Presenca:
                    MudouPresenca?.Invoke(Pacote.Abrir<Presenca>(pacote).ausentes ?? Array.Empty<int>());
                    break;
            }
        }

        void Chegar()
        {
            if (Situacao == Situacao.Dentro) return;
            Situacao = Situacao.Dentro;
            Mudou?.Invoke();
        }

        static string Texto(byte[] pacote)
        {
            var texto = Pacote.Abrir<Aviso>(pacote).texto;
            return texto[..Math.Min(texto.Length, MaximoDoAviso)];
        }

        static void LimparNomes(Escalacao escalacao)
        {
            foreach (var lugar in escalacao.lugares) lugar.nome = Escalacao.Limpar(lugar.nome);
        }

        /// <summary>Se tudo que a tela vai procurar por causa deste lance está mesmo no mapa e na mesa.</summary>
        bool Existe(Lance lance)
        {
            var (jogada, ataque) = (lance.jogada, lance.ataque);
            var paises = jogada.tipo switch
            {
                TipoDeJogada.Atacar => new[] { ataque.Origem, ataque.Alvo },
                TipoDeJogada.Reforcar => new[] { jogada.origem },
                TipoDeJogada.Mover => new[] { jogada.origem, jogada.destino },
                TipoDeJogada.Trocar => lance.troca.Reforcados,
                _ => Array.Empty<string>(),
            };
            return conferida.Ordem.Contains(lance.autor) && paises.All(regulamento.Territorios.Contains)
                && (jogada.tipo != TipoDeJogada.Atacar || ataque.Defensor != lance.autor && conferida.Ordem.Contains(ataque.Defensor) && ataque.Movidos is >= 0 and <= MaximoDeDados
                    && new[] { ataque.Ataque, ataque.Defesa }.All(dados => dados.Length is > 0 and <= MaximoDeDados && dados.All(d => d is >= 1 and <= 6)));
        }

        // ---- o que sai

        public void Escolher(Escolha escolha)
        {
            // Se este aviso se perder numa queda, o nome vai junto na volta.
            if (escolha.mudaNome) preferido.nome = escolha.nome;
            Mandar(Assunto.Escolha, escolha);
        }

        public void Pedir(Jogada jogada) => Mandar(Assunto.Jogada, new Pedido { visto = visto, jogada = jogada });

        public void Arremessar(PedidoDeArremesso pedido) => Mandar(Assunto.Arremesso, new Solta { lance = visto, pedido = pedido });

        public bool Comecar() => anfitriao.Comecar();

        /// <summary>A pessoa já viu o fim: a partir daqui, se a sala fechar, ela sai junto.</summary>
        public void DeixarOFim() => Acabou = false;

        public void VoltarASala()
        {
            Arquivos.ApagarSala();
            porGravar = false;
            anfitriao.VoltarASala();
        }

        public void PassarAVez(int quem) => anfitriao.PassarAVez(quem);

        /// <summary>Todos viram o fim: a partida guardada não serve mais.</summary>
        public void EsquecerPartida()
        {
            porGravar = false;
            Arquivos.ApagarSala();
        }

        void Mandar(Assunto assunto, object conteudo)
        {
            var pacote = Pacote.Fechar(assunto, conteudo);
            if (Anfitriao) anfitriao.Recebeu(Rede.Anfitriao.Daqui, pacote, Time.realtimeSinceStartup);
            else linha?.Enviar(Linha.DoAnfitriao, pacote);
        }
    }
}
