using System;
using System.Collections.Generic;
using System.Linq;

namespace Jogo.Regras
{
    public readonly struct ResultadoDoCombate
    {
        public readonly int BaixasAtaque;
        public readonly int BaixasDefesa;

        public ResultadoDoCombate(int baixasAtaque, int baixasDefesa)
        {
            BaixasAtaque = baixasAtaque;
            BaixasDefesa = baixasDefesa;
        }
    }

    public static class Combate
    {
        public const int MaximoDeDados = 3;

        public static int MaximoDeDadosDeAtaque(int exercitos) => Math.Clamp(exercitos - 1, 0, MaximoDeDados);

        public static int MaximoDeDadosDeDefesa(int exercitos) => Math.Clamp(exercitos, 0, MaximoDeDados);

        public static ResultadoDoCombate Comparar(IReadOnlyList<int> ataque, IReadOnlyList<int> defesa)
        {
            var baixasDefesa = ataque.OrderByDescending(v => v)
                .Zip(defesa.OrderByDescending(v => v), (a, d) => a > d)
                .Count(venceu => venceu);
            return new ResultadoDoCombate(Math.Min(ataque.Count, defesa.Count) - baixasDefesa, baixasDefesa);
        }
    }
}
