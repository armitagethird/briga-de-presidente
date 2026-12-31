using System.Threading.Tasks;
using Jogo.Rede;

namespace Jogo.Testes
{
    /// <summary>A mesma rede do jogo sem o serviço no meio: o código da sala é uma porta deste computador.</summary>
    public sealed class NesteComputador : IRede
    {
        public Task<(Linha linha, string codigo)> Abrir()
        {
            var linha = Linha.Escutar(null);
            return Task.FromResult((linha, linha.Porta.ToString()));
        }

        public Task<Linha> Entrar(string codigo) => ushort.TryParse(codigo, out var porta) ? Task.FromResult(Linha.Ligar(null, porta)) : throw new ErroDeRede("Não existe sala com esse código.", true);
    }
}
