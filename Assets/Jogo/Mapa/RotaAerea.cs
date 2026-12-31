using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>Uma travessia do mapa de ponta a ponta, em curva aberta.</summary>
    public sealed class RotaAerea
    {
        const int Sorteios = 4000, Medidas = 40;
        const float Sobra = 12f;
        /// <summary>Distância mínima entre quem voa e uma tropa, na tela.</summary>
        public const float FolgaMinima = 0.62f;
        /// <summary>Quanto o meio de uma rota fica longe do meio das outras, para elas se espalharem pelo mapa.</summary>
        const float Espalhamento = 2.6f;

        readonly Vector2 saida, meio, chegada;
        public float Comprimento { get; }

        RotaAerea(Vector2 saida, Vector2 meio, Vector2 chegada)
        {
            (this.saida, this.meio, this.chegada) = (saida, meio, chegada);
            for (var i = 0; i < Medidas; i++) Comprimento += Vector2.Distance(Em(i / (float)Medidas), Em((i + 1) / (float)Medidas));
        }

        /// <summary>Lugar na rota, com t de 0 a 1.</summary>
        public Vector2 Em(float t) => Vector2.Lerp(Vector2.Lerp(saida, meio, t), Vector2.Lerp(meio, chegada, t), t);

        /// <summary>
        /// As rotas que passam mais longe das tropas, para quem voa nelas não tapar número nenhum. Quem está no alto aparece mais
        /// para cima na tela do que o chão embaixo dele, então a distância é medida onde a câmera o vê.
        /// </summary>
        public static RotaAerea[] Livres(DefinicaoDeMapa mapa, float altura, float inclinacaoDaCamera, int quantas)
        {
            var naTela = Vector2.up * (altura / Mathf.Tan(inclinacaoDaCamera * Mathf.Deg2Rad));
            var tropas = mapa.territorios.Select(mapa.LugarDaTropa).ToArray();
            var area = mapa.Area;
            var sorteio = new System.Random(11);
            float Entre(float menor, float maior) => Mathf.Lerp(menor, maior, (float)sorteio.NextDouble());
            // De um lado qualquer do mapa para outro: 0 é o oeste, 1 o norte, 2 o leste e 3 o sul.
            Vector2 Beira(int lado) => lado % 2 == 0
                ? new Vector2(lado == 0 ? area.xMin - Sobra : area.xMax + Sobra, Entre(area.yMin, area.yMax))
                : new Vector2(Entre(area.xMin, area.xMax), lado == 1 ? area.yMax + Sobra : area.yMin - Sobra);

            var candidatas = Enumerable.Range(0, Sorteios).Select(i =>
                {
                    var lado = i % 4;
                    return new RotaAerea(Beira(lado), new Vector2(Entre(area.xMin, area.xMax), Entre(area.yMin, area.yMax)), Beira((lado + sorteio.Next(1, 4)) % 4));
                })
                .Where(rota => rota.Folga(tropas, naTela) >= FolgaMinima).OrderByDescending(rota => rota.DentroDe(area));
            var livres = new List<RotaAerea>();
            foreach (var rota in candidatas)
            {
                if (livres.Count == quantas) break;
                if (livres.All(outra => Vector2.Distance(outra.Em(0.5f), rota.Em(0.5f)) >= Espalhamento)) livres.Add(rota);
            }
            return livres.ToArray();
        }

        public float Folga(Vector2[] tropas, Vector2 naTela)
        {
            var menor = float.MaxValue;
            for (var i = 0; i <= Medidas; i++)
            {
                var lugar = Em(i / (float)Medidas) + naTela;
                foreach (var tropa in tropas) menor = Mathf.Min(menor, (lugar - tropa).sqrMagnitude);
            }
            return Mathf.Sqrt(menor);
        }

        /// <summary>Quanto da travessia é por cima do mapa, e não rente à beirada.</summary>
        int DentroDe(Rect area) => Enumerable.Range(0, Medidas + 1).Count(i => area.Contains(Em(i / (float)Medidas)));
    }
}
