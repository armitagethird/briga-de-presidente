using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Jogo.Apresentacao;
using Jogo.Regras;
using UnityEngine;

namespace Jogo.Rede
{
    /// <summary>
    /// Quem abriu a sala. Guarda a partida inteira, confere tudo que chega e conta a cada um só o que ele pode saber.
    /// Não conhece a rede: recebe e devolve pacotes. O jogo do próprio anfitrião é a ligação <see cref="Daqui"/>, igual às outras.
    /// </summary>
    public sealed class Anfitriao
    {
        public const int Daqui = -1;
        const float PrazoParaSeApresentar = 10f, JanelaDaConta = 5f, EntreSalas = 0.1f;
        const int MensagensPorJanela = 1000, TamanhoDoPasse = 64;

        sealed class Cadeira
        {
            public Escalacao.Lugar Lugar;
            /// <summary>O hash do passe. O passe em si não fica guardado.</summary>
            public string Resumo;
            public int? Ligacao;
        }

        readonly Regulamento regulamento;
        readonly string versao;
        readonly ISorteio dados;
        /// <summary>A primeira é a do anfitrião.</summary>
        readonly List<Cadeira> cadeiras = new();
        /// <summary>Quem ligou e ainda não disse quem é, e desde quando.</summary>
        readonly Dictionary<int, float> porSeApresentar = new();
        readonly Dictionary<int, (float desde, int quantas)> contas = new();
        Partida partida;
        Lance ultimo;
        int numero;
        bool soltou, salaMudou;
        float proximaSala;

        public string Mesa { get; }

        /// <summary>Para quem e o quê.</summary>
        public event Action<int, byte[]> Enviou;
        public event Action<int> Derrubou;
        /// <summary>A partida andou. Verdadeiro se não pode esperar para gravar: um ataque mostrado não se desfaz.</summary>
        public event Action<bool> Andou;

        public Anfitriao(Regulamento regulamento, string versao, ISorteio dados, string mesa = null) =>
            (this.regulamento, this.versao, this.dados, Mesa) = (regulamento, versao, dados, mesa ?? Guid.NewGuid().ToString("N"));

        /// <summary>Reabre a sala com a partida parada. Cada um volta ao seu lugar pelo passe.</summary>
        public static Anfitriao Retomar(Regulamento regulamento, string versao, ISorteio dados, Arquivos.Guardada guardada, Partida partida)
        {
            var anfitriao = new Anfitriao(regulamento, versao, dados, guardada.mesa) { partida = partida };
            anfitriao.cadeiras.AddRange(guardada.escalacao.lugares.Zip(guardada.donos, (lugar, resumo) => new Cadeira { Lugar = lugar, Resumo = resumo }));
            return anfitriao;
        }

        public bool Jogando => partida != null && partida.Vencedor == null;

        Escalacao Escalacao => new() { lugares = cadeiras.Select(c => c.Lugar).ToArray() };

        public Arquivos.Guardada Guardar() => new() { mesa = Mesa, donos = cadeiras.Select(c => c.Resumo).ToArray(), escalacao = Escalacao, partida = partida.Estado() };

        public static string Resumir(string texto)
        {
            using var sha = SHA256.Create();
            return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(texto)).Select(b => b.ToString("x2")));
        }

        // ---- o que chega

        public void Chegou(int ligacao, float agora)
        {
            if (ligacao != Daqui) porSeApresentar[ligacao] = agora;
            Mandar(ligacao, Assunto.Ola, new Ola { versao = versao, mesa = Mesa });
        }

        public void Recebeu(int ligacao, byte[] pacote, float agora)
        {
            if (ligacao != Daqui && !Cabe(ligacao, agora))
            {
                Recusar(ligacao, "Mensagens demais.");
                return;
            }
            try
            {
                Atender(ligacao, pacote);
            }
            // O que vem de fora pode ter qualquer coisa dentro, e não pode derrubar a partida dos outros.
            catch (Exception erro) when (ligacao != Daqui)
            {
                Debug.LogWarning($"Mensagem estranha da ligação {ligacao}: {erro}");
                Recusar(ligacao, "O jogo recebeu uma mensagem que não entendeu.");
            }
        }

        void Atender(int ligacao, byte[] pacote)
        {
            var assunto = Pacote.De(pacote);
            if (assunto == Assunto.Entrar)
            {
                Sentar(ligacao, Pacote.Abrir<Entrada>(pacote, Pacote.MaximoDoConvidado));
                return;
            }
            // Uma mensagem atrasada de quem já foi recusado não tem lugar.
            if (cadeiras.FirstOrDefault(c => c.Ligacao == ligacao) is not { } cadeira) return;
            switch (assunto)
            {
                case Assunto.Escolha when partida == null: Escolher(cadeira, Pacote.Abrir<Escolha>(pacote, Pacote.MaximoDoConvidado)); break;
                case Assunto.Jogada when partida != null: Jogar(cadeira, Pacote.Abrir<Pedido>(pacote, Pacote.MaximoDoConvidado)); break;
                case Assunto.Arremesso when partida != null: Soltar(cadeira, Pacote.Abrir<Solta>(pacote, Pacote.MaximoDoConvidado)); break;
            }
        }

        public void Caiu(int ligacao)
        {
            porSeApresentar.Remove(ligacao);
            contas.Remove(ligacao);
            if (cadeiras.FirstOrDefault(c => c.Ligacao == ligacao) is not { } cadeira) return;
            cadeira.Ligacao = null;
            // O lugar só fica guardado enquanto há partida.
            if (partida != null) MandarPresenca();
            else
            {
                cadeiras.Remove(cadeira);
                salaMudou = true;
            }
        }

        public void Andar(float agora)
        {
            // Várias mudanças seguidas viram um aviso só: cada um deles refaz comandantes na tela de todos.
            if (salaMudou && partida == null && agora >= proximaSala)
            {
                (salaMudou, proximaSala) = (false, agora + EntreSalas);
                foreach (var cadeira in Presentes) Mandar(cadeira.Ligacao.Value, Assunto.Sala, new Sala { escalacao = Escalacao, meu = cadeiras.IndexOf(cadeira) });
            }
            // Quem liga e não se apresenta não pode ocupar a porta para sempre.
            foreach (var (ligacao, desde) in porSeApresentar.ToArray())
                if (agora > desde + PrazoParaSeApresentar) Recusar(ligacao, "O jogo demorou demais para responder.");
        }

        bool Cabe(int ligacao, float agora)
        {
            var (desde, quantas) = contas.TryGetValue(ligacao, out var conta) && agora < conta.desde + JanelaDaConta ? conta : (agora, 0);
            contas[ligacao] = (desde, quantas + 1);
            return quantas < MensagensPorJanela;
        }

        // ---- a sala

        void Sentar(int ligacao, Entrada entrada)
        {
            if (cadeiras.Any(c => c.Ligacao == ligacao)) return;
            // No editor não há identificador de versão.
            if (versao != "" && !string.IsNullOrEmpty(entrada.versao) && versao != entrada.versao)
            {
                Recusar(ligacao, "As versões do jogo são diferentes. Baixem todos a mais nova.");
                return;
            }
            if (entrada.passe is not { Length: TamanhoDoPasse }) throw new FormatException("Passe fora do formato.");
            var resumo = Resumir(entrada.passe);
            var cadeira = ligacao == Daqui ? cadeiras.FirstOrDefault() : cadeiras.FirstOrDefault(c => c.Resumo == resumo);
            var recusa = ligacao != Daqui && cadeira != null && cadeira == cadeiras[0] ? "Este computador já está na sala, como anfitrião."
                : cadeira != null ? null
                : partida != null ? "A partida já começou, e você não está nela."
                : cadeiras.Count == regulamento.MaximoDeJogadores ? "A sala está cheia." : null;
            if (recusa != null)
            {
                Recusar(ligacao, recusa);
                return;
            }
            if (cadeira == null) cadeiras.Add(cadeira = new Cadeira { Lugar = Escalacao.Vaga(entrada.nome, entrada.cor, entrada.personagem), Resumo = resumo });
            else if (cadeira.Ligacao is { } velha)
            {
                cadeira.Ligacao = null;
                Recusar(velha, "Você entrou nesta sala por outra janela.");
            }
            cadeira.Ligacao = ligacao;
            porSeApresentar.Remove(ligacao);
            if (partida == null) salaMudou = true;
            else
            {
                Mandar(ligacao, Assunto.Comeco, ComecoPara(cadeira, false));
                MandarPresenca();
            }
        }

        void Escolher(Cadeira cadeira, Escolha escolha)
        {
            var (escalacao, lugar) = (Escalacao, cadeiras.IndexOf(cadeira));
            if (escolha.mudaNome) cadeira.Lugar.nome = Escalacao.Limpar(escolha.nome);
            if (escolha.passo != 0) escalacao.TrocarPersonagem(lugar, Math.Sign(escolha.passo));
            // A cor de quem já está na sala não se toma.
            if (escolha.cor is >= 0 and < Escalacao.Cores && cadeiras.All(c => c.Lugar.cor != escolha.cor)) cadeira.Lugar.cor = escolha.cor;
            salaMudou = true;
        }

        /// <summary>Devolve falso se falta gente.</summary>
        public bool Comecar()
        {
            if (partida != null || cadeiras.Count < regulamento.MinimoDeJogadores) return false;
            Escalacao.CompletarNomes();
            partida = Partida.Comecar(regulamento, cadeiras.Select(c => c.Lugar.cor).ToArray(), RandomNumberGenerator.GetInt32);
            (numero, ultimo, soltou) = (0, null, false);
            Andou?.Invoke(true);
            foreach (var cadeira in Presentes) Mandar(cadeira.Ligacao.Value, Assunto.Comeco, ComecoPara(cadeira, true));
            return true;
        }

        /// <summary>Depois do fim, os que ainda estão aqui voltam a escolher. Quem saiu perde o lugar.</summary>
        public void VoltarASala()
        {
            partida = null;
            cadeiras.RemoveAll(c => c.Ligacao == null);
            salaMudou = true;
        }

        /// <summary>Avisa que a sala fechou, para ninguém ficar tentando voltar.</summary>
        public void Fechar()
        {
            foreach (var cadeira in Presentes.Where(c => c.Ligacao != Daqui)) Mandar(cadeira.Ligacao.Value, Assunto.Fechou, new Aviso { texto = $"{cadeiras[0].Lugar.nome} fechou a sala." });
        }

        // ---- a partida

        void Jogar(Cadeira cadeira, Pedido pedido)
        {
            if (pedido.visto != numero || partida.Vez != cadeira.Lugar.cor) Mandar(cadeira.Ligacao.Value, Assunto.Engano, new Aviso { texto = "" });
            else
                try
                {
                    Fazer(pedido.jogada);
                }
                catch (JogadaInvalida erro)
                {
                    Mandar(cadeira.Ligacao.Value, Assunto.Engano, new Aviso { texto = erro.Message });
                }
        }

        void Fazer(Jogada jogada)
        {
            ultimo = partida.Jogar(jogada, dados);
            (ultimo.numero, soltou) = (++numero, false);
            Andou?.Invoke(jogada.tipo == TipoDeJogada.Atacar);
            foreach (var cadeira in Presentes)
            {
                ultimo.depois = partida.EstadoPara(cadeira.Lugar.cor);
                Mandar(cadeira.Ligacao.Value, Assunto.Lance, ultimo);
            }
        }

        void Soltar(Cadeira cadeira, Solta solta)
        {
            if (soltou || ultimo is not { jogada: { tipo: TipoDeJogada.Atacar } } || solta.lance != numero || ultimo.autor != cadeira.Lugar.cor) return;
            if (!solta.pedido.Serve(ultimo.ataque.Ataque.Length + ultimo.ataque.Defesa.Length)) throw new FormatException("Arremesso que não existe.");
            soltou = true;
            foreach (var outra in Presentes.Where(c => c != cadeira)) Mandar(outra.Ligacao.Value, Assunto.Arremesso, solta);
        }

        /// <summary>Encerra a vez de quem não está jogando. Se a vez já for de outra pessoa, não faz nada.</summary>
        public void PassarAVez(int quem)
        {
            while (Jogando && partida.Vez == quem) Fazer(partida.JogadaAutomatica(RandomNumberGenerator.GetInt32));
        }

        // ---- o que sai

        Cadeira[] Presentes => cadeiras.Where(c => c.Ligacao != null).ToArray();

        Comeco ComecoPara(Cadeira cadeira, bool nova) =>
            new() { escalacao = Escalacao, estado = partida.EstadoPara(cadeira.Lugar.cor), cor = cadeira.Lugar.cor, numero = numero, nova = nova };

        void MandarPresenca()
        {
            var ausentes = cadeiras.Where(c => c.Ligacao == null).Select(c => c.Lugar.cor).ToArray();
            foreach (var cadeira in Presentes) Mandar(cadeira.Ligacao.Value, Assunto.Presenca, new Presenca { ausentes = ausentes });
        }

        /// <summary>Quem é recusado não tenta voltar sozinho.</summary>
        void Recusar(int ligacao, string motivo)
        {
            Mandar(ligacao, Assunto.Recusa, new Aviso { texto = motivo });
            Derrubou?.Invoke(ligacao);
            Caiu(ligacao);
        }

        void Mandar(int ligacao, Assunto assunto, object conteudo) => Enviou?.Invoke(ligacao, Pacote.Fechar(assunto, conteudo));
    }
}
