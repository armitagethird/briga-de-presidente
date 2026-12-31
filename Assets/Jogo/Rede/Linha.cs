using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

namespace Jogo.Rede
{
    /// <summary>A ligação entre os computadores: entrega bytes inteiros, em ordem, e diz quem entrou e quem caiu. Só anda quando alguém chama <see cref="Andar"/>.</summary>
    public sealed class Linha : IDisposable
    {
        /// <summary>O computador de quem abriu a sala, visto por quem entrou nela.</summary>
        public const int DoAnfitriao = 0;
        const int Janela = 64, EsperaPorSinal = 12000, EntreTentativas = 1000, Tentativas = 12;
        /// <summary>O motivo de uma recusa precisa chegar antes de a ligação ser cortada.</summary>
        const float FolgaDaDespedida = 2f;

        sealed class Ligacao
        {
            public NetworkConnection Conexao;
            public readonly Queue<byte[]> PorEnviar = new();
            public float Cortar = float.PositiveInfinity;
        }

        readonly bool pelaInternet;
        readonly NetworkPipeline caminho;
        readonly Dictionary<int, Ligacao> ligacoes = new();
        NetworkDriver rede;
        int proxima = DoAnfitriao + 1;

        public event Action<int> Entrou, Caiu;
        public event Action<int, byte[]> Chegou;

        /// <summary>O outro lado, ou o serviço no meio do caminho, já responde.</summary>
        public bool Pronta => rede.Bound && (!pelaInternet || rede.GetRelayConnectionStatus() == RelayConnectionStatus.Established);
        /// <summary>O serviço no meio do caminho esqueceu desta sala. Só abrindo outra.</summary>
        public bool Perdida => pelaInternet && rede.GetRelayConnectionStatus() == RelayConnectionStatus.AllocationInvalid;

        public int[] Ligados => ligacoes.Keys.ToArray();

        /// <summary>A porta neste computador. Só serve sem a internet no meio.</summary>
        public ushort Porta => rede.GetLocalEndpoint().Port;

        Linha(NetworkSettings ajustes, bool pelaInternet)
        {
            this.pelaInternet = pelaInternet;
            ajustes.WithNetworkConfigParameters(connectTimeoutMS: EntreTentativas, maxConnectAttempts: Tentativas, disconnectTimeoutMS: EsperaPorSinal)
                .WithFragmentationStageParameters(Pacote.Maximo)
                .WithReliableStageParameters(Janela);
            rede = NetworkDriver.Create(new UDPNetworkInterface(), ajustes);
            caminho = rede.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage));
        }

        /// <summary>Abre a sala. Sem dados do serviço, só atende este computador.</summary>
        public static Linha Escutar(RelayServerData? servico)
        {
            var linha = Criar(servico);
            linha.rede.Bind(servico == null ? NetworkEndpoint.LoopbackIpv4 : NetworkEndpoint.AnyIpv4);
            return linha;
        }

        /// <summary>Vai até a sala, pelo serviço ou por uma porta deste computador.</summary>
        public static Linha Ligar(RelayServerData? servico, ushort porta = 0)
        {
            var linha = Criar(servico);
            var conexao = servico == null ? linha.rede.Connect(NetworkEndpoint.LoopbackIpv4.WithPort(porta)) : linha.rede.Connect();
            linha.ligacoes[DoAnfitriao] = new Ligacao { Conexao = conexao };
            return linha;
        }

        static Linha Criar(RelayServerData? servico)
        {
            var ajustes = new NetworkSettings();
            if (servico is { } dados) ajustes.WithRelayParameters(ref dados);
            return new Linha(ajustes, servico != null);
        }

        /// <summary>Nada se perde se a janela de envio estiver cheia: o que sobra sai nos próximos passos.</summary>
        public void Enviar(int quem, byte[] pacote)
        {
            if (ligacoes.TryGetValue(quem, out var ligacao)) ligacao.PorEnviar.Enqueue(pacote);
        }

        public void Derrubar(int quem)
        {
            if (ligacoes.TryGetValue(quem, out var ligacao) && float.IsPositiveInfinity(ligacao.Cortar)) ligacao.Cortar = Time.realtimeSinceStartup + FolgaDaDespedida;
        }

        public void Andar()
        {
            if (!rede.IsCreated) return;
            rede.ScheduleUpdate().Complete();
            if (rede.Bound && !rede.Listening && !ligacoes.ContainsKey(DoAnfitriao)) rede.Listen();
            for (NetworkConnection nova; (nova = rede.Accept()).IsCreated;)
            {
                ligacoes[proxima] = new Ligacao { Conexao = nova };
                Entrou?.Invoke(proxima++);
            }
            // Quem recebe pode fechar a linha no meio da conversa.
            while (rede.IsCreated)
            {
                var tipo = rede.PopEvent(out var conexao, out var leitor);
                if (tipo == NetworkEvent.Type.Empty) break;
                var quem = ligacoes.Where(l => l.Value.Conexao == conexao).Select(l => (int?)l.Key).FirstOrDefault();
                if (quem is not { } id) continue;
                if (tipo == NetworkEvent.Type.Connect) Entrou?.Invoke(id);
                else if (tipo == NetworkEvent.Type.Disconnect)
                {
                    ligacoes.Remove(id);
                    Caiu?.Invoke(id);
                }
                else if (tipo == NetworkEvent.Type.Data && float.IsPositiveInfinity(ligacoes[id].Cortar))
                {
                    var pacote = new byte[leitor.Length];
                    leitor.ReadBytes(pacote);
                    Chegou?.Invoke(id, pacote);
                }
            }
            if (!rede.IsCreated) return;
            foreach (var (id, ligacao) in ligacoes.ToArray())
            {
                Escoar(ligacao);
                if (Time.realtimeSinceStartup < ligacao.Cortar) continue;
                rede.Disconnect(ligacao.Conexao);
                ligacoes.Remove(id);
                Caiu?.Invoke(id);
            }
            if (rede.IsCreated) rede.ScheduleFlushSend().Complete();
        }

        void Escoar(Ligacao ligacao)
        {
            while (ligacao.PorEnviar.Count > 0 && rede.GetConnectionState(ligacao.Conexao) == NetworkConnection.State.Connected)
            {
                var pacote = ligacao.PorEnviar.Peek();
                if (rede.BeginSend(caminho, ligacao.Conexao, out var escritor, pacote.Length) < 0) return;
                escritor.WriteBytes(pacote);
                if (rede.EndSend(escritor) < 0) return;
                ligacao.PorEnviar.Dequeue();
            }
        }

        /// <summary>Manda o que falta, avisa os outros que saiu e solta tudo.</summary>
        public void Dispose()
        {
            if (!rede.IsCreated) return;
            foreach (var ligacao in ligacoes.Values)
            {
                Escoar(ligacao);
                rede.Disconnect(ligacao.Conexao);
            }
            ligacoes.Clear();
            rede.ScheduleUpdate().Complete();
            rede.Dispose();
        }
    }
}
