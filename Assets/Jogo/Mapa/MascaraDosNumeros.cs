using System.Linq;
using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>Preto em volta de cada tropa e branco no resto. As nuvens se desmancham no preto e nunca cobrem um número.</summary>
    public static class MascaraDosNumeros
    {
        const int PontosPorUnidade = 8;
        const float Limpo = 0.5f, Cheio = 1f;

        public static Texture2D Gerar(DefinicaoDeMapa mapa)
        {
            var tropas = mapa.territorios.Select(mapa.LugarDaTropa).ToArray();
            int largura = Mathf.CeilToInt(mapa.Area.width * PontosPorUnidade), altura = Mathf.CeilToInt(mapa.Area.height * PontosPorUnidade);
            var pontos = new byte[largura * altura];
            for (var i = 0; i < pontos.Length; i++)
            {
                var ponto = mapa.Area.min + Vector2.Scale(mapa.Area.size, new Vector2((i % largura + 0.5f) / largura, (i / largura + 0.5f) / altura));
                var distancia = tropas.Min(t => Vector2.Distance(t, ponto));
                pontos[i] = (byte)(255f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Limpo, Cheio, distancia)));
            }
            var textura = new Texture2D(largura, altura, TextureFormat.R8, false, true) { name = "Numeros", wrapMode = TextureWrapMode.Clamp };
            textura.SetPixelData(pontos, 0);
            textura.Apply(false, true);
            return textura;
        }
    }
}
