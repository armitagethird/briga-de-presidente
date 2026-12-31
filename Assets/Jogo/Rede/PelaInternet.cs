using System;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace Jogo.Rede
{
    /// <summary>Não deu para abrir ou achar a sala. A mensagem é para quem está jogando.</summary>
    public sealed class ErroDeRede : Exception
    {
        /// <summary>A sala não existe mais, então não adianta insistir no mesmo código.</summary>
        public readonly bool SalaSumiu;

        public ErroDeRede(string mensagem, bool salaSumiu, Exception causa = null) : base(mensagem, causa) => SalaSumiu = salaSumiu;
    }

    /// <summary>Como se abre uma sala e como se chega a ela. Só quem implementa isto sabe que serviço está no meio.</summary>
    public interface IRede
    {
        Task<(Linha linha, string codigo)> Abrir();
        Task<Linha> Entrar(string codigo);
    }

    /// <summary>O Relay da Unity: ninguém mexe no roteador nem cria conta. O login é anônimo e automático.</summary>
    public sealed class PelaInternet : IRede
    {
        /// <summary>Mais do que os lugares da mesa: quem caiu e volta chega antes de a ligação velha sumir, e quem decide se a sala está cheia é o anfitrião.</summary>
        const int Ligacoes = 8;
        const float PrazoParaAbrir = 12f;
        const string Cifrado = "dtls";

        public Task<(Linha linha, string codigo)> Abrir() => Tentar(async () =>
        {
            await Identificar();
            var vaga = await RelayService.Instance.CreateAllocationAsync(Ligacoes);
            var codigo = await RelayService.Instance.GetJoinCodeAsync(vaga.AllocationId);
            var linha = Linha.Escutar(vaga.ToRelayServerData(Cifrado));
            for (var prazo = Time.realtimeSinceStartup + PrazoParaAbrir; !linha.Pronta; await Task.Yield())
            {
                linha.Andar();
                if (Time.realtimeSinceStartup < prazo && !linha.Perdida && Application.isPlaying) continue;
                linha.Dispose();
                throw new ErroDeRede("O serviço de salas não respondeu. Tente de novo.", false);
            }
            return (linha, codigo);
        });

        public Task<Linha> Entrar(string codigo) => Tentar(async () =>
        {
            await Identificar();
            try
            {
                var vaga = await RelayService.Instance.JoinAllocationAsync(codigo);
                return Linha.Ligar(vaga.ToRelayServerData(Cifrado));
            }
            catch (RelayServiceException erro) when (erro.Reason is RelayExceptionReason.JoinCodeNotFound or RelayExceptionReason.InvalidRequest or RelayExceptionReason.EntityNotFound)
            {
                Debug.LogWarning($"O serviço de salas não achou {codigo}: {erro.Message}");
                throw new ErroDeRede("Não existe sala com esse código. Confira as letras, ou peça um código novo.", true, erro);
            }
        });

        static async Task Identificar()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            // Depois de o computador dormir, a identificação vencida ainda conta como "dentro", mas o serviço já não a aceita.
            if (!AuthenticationService.Instance.IsAuthorized) await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        static async Task<T> Tentar<T>(Func<Task<T>> fazer)
        {
            try
            {
                return await fazer();
            }
            // O serviço falha de muitos jeitos, e para quem joga todos dão no mesmo: a causa vai para o registro.
            catch (Exception erro) when (erro is not ErroDeRede)
            {
                Debug.LogWarning($"O serviço de salas falhou: {erro}");
                throw new ErroDeRede(Application.internetReachability == NetworkReachability.NotReachable ? "Este computador está sem internet." : "O serviço de salas não respondeu. Tente de novo.", false, erro);
            }
        }
    }
}
