using System.Security.Cryptography;

namespace Jogo.Regras
{
    public interface ISorteio
    {
        int Dado();
    }

    public sealed class SorteioCriptografico : ISorteio
    {
        public int Dado() => RandomNumberGenerator.GetInt32(1, 7);
    }
}
