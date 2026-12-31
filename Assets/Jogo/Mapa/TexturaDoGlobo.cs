using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>
    /// Enrola o mapa aberto em volta da Terra: uma textura de cor e outra que diz a que território cada ponto pertence.
    /// </summary>
    public static class TexturaDoGlobo
    {
        const int Largura = 1024, Altura = 512;
        static readonly Color Mar = new(0.012f, 0.060f, 0.150f), Gelo = new(0.60f, 0.66f, 0.74f);

        /// <summary>Em <c>donos</c>, 0 é mar e o território i vale i + 1.</summary>
        public static (Texture2D cor, Texture2D donos) Gerar(DefinicaoDeMapa mapa, IReadOnlyList<IReadOnlyList<Vector2>[]> contornos, Texture2D satelite)
        {
            var area = mapa.Area;
            var pontos = new Vector2Int(satelite.width, satelite.height);
            var territorios = MapaDeDistancias.Rasterizar(contornos, area, pontos.x, pontos.y);
            var terra = satelite.GetPixels32();
            var cores = new Color32[Largura * Altura];
            var donos = new byte[Largura * Altura];
            Parallel.For(0, Altura, y =>
            {
                var latitude = (y + 0.5f) / Altura * 180f - 90f;
                for (var x = 0; x < Largura; x++)
                {
                    var longitude = (x + 0.5f) / Largura * 360f - 180f;
                    if (longitude < mapa.meridianos[0]) longitude += 360f;
                    var lugar = mapa.Projetar(longitude, latitude);
                    int px = Mathf.FloorToInt((lugar.x - area.xMin) / area.width * pontos.x), py = Mathf.FloorToInt((lugar.y - area.yMin) / area.height * pontos.y);
                    var dentro = px >= 0 && py >= 0 && px < pontos.x && py < pontos.y;
                    var territorio = dentro ? territorios[py * pontos.x + px] : -1;
                    var i = y * Largura + x;
                    donos[i] = (byte)(territorio + 1);
                    cores[i] = territorio >= 0 ? terra[py * pontos.x + px] : (Color32)Color.Lerp(Mar, Gelo, Mathf.InverseLerp(68f, 74f, -latitude)).gamma;
                }
            });
            var cor = new Texture2D(Largura, Altura, TextureFormat.RGBA32, true) { name = "GloboCor", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp };
            cor.SetPixels32(cores);
            cor.Apply(true);
            var dono = new Texture2D(Largura, Altura, TextureFormat.R8, false, true) { name = "GloboDonos", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
            dono.SetPixelData(donos, 0);
            dono.Apply(false);
            return (cor, dono);
        }
    }
}
