using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>Procura no mar os lugares planos e vazios onde os dados podem cair.</summary>
    public static class AguaAberta
    {
        const float Passo = 0.5f;
        /// <summary>Quanto o mar em volta do mapa também serve: é o que dá água perto da Sibéria ou do Alasca.</summary>
        public const float Margem = 3f;

        public static Rect[] Areas(DefinicaoDeMapa mapa, Vector2 tamanho)
        {
            var terras = mapa.territorios.SelectMany(mapa.Contornos).ToArray();
            var lado = Vector2.one * Miniaturas.DiametroDaBase;
            // A placa e a peça passam um pouco da base, por isso o lugar da tropa conta como um quadrado inteiro.
            var bases = mapa.territorios.Select(t => new Rect(mapa.LugarDaTropa(t) - lado / 2f, lado)).ToArray();
            var livres = new List<Rect>();
            for (var y = mapa.Area.yMin - Margem; y + tamanho.y <= mapa.Area.yMax + Margem; y += Passo)
                for (var x = mapa.Area.xMin - Margem; x + tamanho.x <= mapa.Area.xMax + Margem; x += Passo)
                {
                    var area = new Rect(x, y, tamanho.x, tamanho.y);
                    if (!bases.Any(area.Overlaps) && !terras.Any(t => t.Any(area.Contains) || Poligono.Contem(t, area.center))) livres.Add(area);
                }
            return livres.ToArray();
        }
    }
}
