using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>
    /// Textura usada pelos materiais. Vermelho: distância de cada ponto da terra até a fronteira do seu território.
    /// Verde: distância de cada ponto do mar até a costa. As duas são divididas pelo alcance.
    /// </summary>
    public static class MapaDeDistancias
    {
        public const float Alcance = 2f;

        public static Texture2D Gerar(IReadOnlyList<IReadOnlyList<Vector2>[]> territorios, Rect area, int largura)
        {
            var altura = Altura(area, largura);
            var ponto = area.width / largura;
            var donos = Rasterizar(territorios, area, largura, altura);

            var fronteira = new Vector2Int[largura * altura];
            var costa = new Vector2Int[largura * altura];
            var longe = new Vector2Int(9999, 9999);
            for (var y = 0; y < altura; y++)
                for (var x = 0; x < largura; x++)
                {
                    var i = y * largura + x;
                    var dono = donos[i];
                    var naBorda = x + 1 < largura && donos[i + 1] != dono || x > 0 && donos[i - 1] != dono
                        || y + 1 < altura && donos[i + largura] != dono || y > 0 && donos[i - largura] != dono;
                    fronteira[i] = naBorda && dono >= 0 ? Vector2Int.zero : longe;
                    costa[i] = dono >= 0 ? Vector2Int.zero : longe;
                }
            Parallel.Invoke(() => Propagar(fronteira, largura, altura), () => Propagar(costa, largura, altura));

            var cores = new Color[largura * altura];
            for (var i = 0; i < cores.Length; i++)
                cores[i] = new Color(fronteira[i].magnitude * ponto / Alcance, costa[i].magnitude * ponto / Alcance, 0f);
            var textura = new Texture2D(largura, altura, TextureFormat.RGHalf, true, true)
            {
                name = "Distancias", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8,
            };
            textura.SetPixels(cores);
            textura.Apply(true);
            return textura;
        }

        /// <summary>Linhas da textura, em múltiplo de 4 porque a compressão trabalha em blocos de 4x4.</summary>
        public static int Altura(Rect area, int largura) => Mathf.RoundToInt(largura * area.height / area.width / 4f) * 4;

        /// <summary>Índice do território de cada ponto, ou -1 no mar.</summary>
        public static int[] Rasterizar(IReadOnlyList<IReadOnlyList<Vector2>[]> territorios, Rect area, int largura, int altura)
        {
            var donos = new int[largura * altura];
            System.Array.Fill(donos, -1);
            var cruzamentos = new List<float>();
            for (var dono = 0; dono < territorios.Count; dono++)
                foreach (var contorno in territorios[dono])
                    for (var y = 0; y < altura; y++)
                    {
                        var z = area.yMin + (y + 0.5f) * area.height / altura;
                        cruzamentos.Clear();
                        for (int i = 0, j = contorno.Count - 1; i < contorno.Count; j = i++)
                        {
                            Vector2 a = contorno[i], b = contorno[j];
                            if (a.y > z != b.y > z) cruzamentos.Add((b.x - a.x) * (z - a.y) / (b.y - a.y) + a.x);
                        }
                        cruzamentos.Sort();
                        for (var k = 0; k + 1 < cruzamentos.Count; k += 2)
                        {
                            var inicio = Mathf.Max(0, Mathf.CeilToInt((cruzamentos[k] - area.xMin) / area.width * largura - 0.5f));
                            var fim = Mathf.Min(largura - 1, Mathf.FloorToInt((cruzamentos[k + 1] - area.xMin) / area.width * largura - 0.5f));
                            for (var x = inicio; x <= fim; x++) donos[y * largura + x] = dono;
                        }
                    }
            return donos;
        }

        /// <summary>Distância euclidiana em duas varreduras (8SSEDT).</summary>
        static void Propagar(Vector2Int[] campo, int largura, int altura)
        {
            for (var y = 0; y < altura; y++)
            {
                for (var x = 0; x < largura; x++)
                {
                    Comparar(x, y, -1, 0);
                    Comparar(x, y, 0, -1);
                    Comparar(x, y, -1, -1);
                    Comparar(x, y, 1, -1);
                }
                for (var x = largura - 1; x >= 0; x--) Comparar(x, y, 1, 0);
            }
            for (var y = altura - 1; y >= 0; y--)
            {
                for (var x = largura - 1; x >= 0; x--)
                {
                    Comparar(x, y, 1, 0);
                    Comparar(x, y, 0, 1);
                    Comparar(x, y, -1, 1);
                    Comparar(x, y, 1, 1);
                }
                for (var x = 0; x < largura; x++) Comparar(x, y, -1, 0);
            }

            void Comparar(int x, int y, int dx, int dy)
            {
                int vx = x + dx, vy = y + dy;
                if (vx < 0 || vy < 0 || vx >= largura || vy >= altura) return;
                var candidato = campo[vy * largura + vx] + new Vector2Int(System.Math.Abs(dx), System.Math.Abs(dy));
                if (candidato.sqrMagnitude < campo[y * largura + x].sqrMagnitude) campo[y * largura + x] = candidato;
            }
        }
    }
}
