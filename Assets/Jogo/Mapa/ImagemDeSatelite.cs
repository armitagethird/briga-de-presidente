using System.Threading.Tasks;
using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>
    /// Pinta a Terra vista de cima a partir de longitude e latitude: desertos, florestas, gelo e cordilheiras.
    /// Devolve a cor e, em outra textura, a inclinação do relevo para a luz (de -6 a 6, guardada de 0 a 1).
    /// </summary>
    public static class ImagemDeSatelite
    {
        const float InclinacaoMaxima = 6f;

        readonly struct Mancha
        {
            public readonly float Longitude, Latitude, RaioLongitude, RaioLatitude, Forca;

            public Mancha(float longitude, float latitude, float raioLongitude, float raioLatitude, float forca)
            {
                (Longitude, Latitude, RaioLongitude, RaioLatitude, Forca) = (longitude, latitude, raioLongitude, raioLatitude, forca);
            }
        }

        readonly struct Cordilheira
        {
            public readonly float Altura, Largura;
            public readonly float[] Linha;

            public Cordilheira(float altura, float largura, params float[] linha) => (Altura, Largura, Linha) = (altura, largura, linha);
        }

        static readonly Mancha[] Desertos =
        {
            new(5, 23, 24, 8, 1.3f), new(27, 23, 12, 8, 1.3f), new(47, 24, 11, 9, 1.2f), new(57, 33, 9, 5, 0.9f), new(63, 43, 13, 5, 0.75f),
            new(70, 27, 5, 5, 0.8f), new(84, 39, 9, 4, 1.1f), new(105, 42, 11, 4, 0.95f), new(132, -25, 15, 8, 1.15f), new(20, -24, 7, 6, 0.85f),
            new(-112, 33, 8, 6, 0.95f), new(-70, -24, 3, 7, 1.1f), new(-68, -44, 5, 8, 0.65f), new(47, 6, 6, 6, 0.6f), new(-41, -9, 4, 4, 0.35f),
        };

        static readonly Mancha[] Florestas =
        {
            new(-62, -4, 14, 9, 1.2f), new(-50, -24, 6, 7, 0.5f), new(20, 0, 13, 6, 1.2f), new(105, 14, 11, 10, 0.9f), new(115, 0, 14, 8, 1.2f),
            new(142, -5, 9, 5, 1.2f), new(-82, 38, 10, 9, 0.7f), new(-122, 50, 7, 9, 0.8f), new(10, 50, 18, 6, 0.6f), new(-88, 14, 8, 6, 0.8f),
            new(138, 38, 6, 7, 0.8f), new(113, 27, 9, 6, 0.6f), new(49, -18, 3, 6, 0.7f), new(148, -34, 4, 8, 0.6f), new(172, -42, 5, 6, 0.8f),
        };

        static readonly Cordilheira[] Cordilheiras =
        {
            new(1f, 2.3f, -74, 8, -77, 1, -79, -5, -75, -12, -69, -17, -67, -23, -70, -32, -71, -40, -73, -50),
            new(0.85f, 3.8f, -150, 63, -138, 60, -126, 55, -117, 50, -112, 44, -107, 38, -105, 32, -103, 24, -98, 18),
            new(0.45f, 1.8f, -84, 35, -78, 40, -72, 44), new(1.15f, 3.2f, 71, 36, 78, 33, 85, 29, 93, 28, 98, 27), new(0.8f, 4f, 75, 40, 84, 42, 90, 46, 97, 50, 106, 52),
            new(0.8f, 3f, 80, 35, 90, 35, 100, 33), new(0.75f, 1.4f, 6, 45, 10, 46.6f, 14, 47), new(0.45f, 1.3f, 20, 49, 25, 47, 23, 44, 20, 42),
            new(0.7f, 1.3f, 38, 43.5f, 47, 42), new(0.6f, 2f, 32, 38, 42, 38, 48, 34, 54, 30, 58, 29), new(0.45f, 1.6f, 60, 52, 59, 58, 61, 65, 66, 68),
            new(0.55f, 1.8f, 7, 60, 12, 64, 18, 68), new(0.55f, 1.4f, -7, 31, 0, 34, 8, 35.5f), new(0.65f, 2.6f, 38, 12, 37, 6, 36, 0, 35, -8),
            new(0.45f, 1.8f, 30, -29, 28, -32), new(0.6f, 3.4f, 125, 58, 135, 60, 145, 63, 155, 66, 170, 67), new(0.5f, 1.5f, 158, 53, 160, 57),
            new(0.45f, 1.6f, 147, -37, 151, -31, 146, -20), new(0.6f, 1.3f, 137, -4, 143, -6), new(0.5f, 1.2f, 137, 35, 140, 39), new(0.55f, 1.2f, 168, -45, 172, -42),
            new(0.4f, 1.4f, 99, 24, 99, 18), new(0.4f, 1.3f, -2, 42.8f, 2, 42.4f), new(0.35f, 2.5f, -44, -20, -48, -26), new(0.35f, 1.8f, 75, 12, 74, 19), new(0.4f, 2.6f, 98, 66, 106, 68),
        };

        static readonly Color
            Mata = new(0.040f, 0.105f, 0.030f), Campo = new(0.150f, 0.190f, 0.060f), Savana = new(0.300f, 0.260f, 0.110f), Areia = new(0.480f, 0.365f, 0.215f),
            Taiga = new(0.060f, 0.110f, 0.060f), Tundra = new(0.270f, 0.250f, 0.180f), Rocha = new(0.250f, 0.200f, 0.150f), Neve = new(0.600f, 0.650f, 0.720f);

        public static (Texture2D cor, Texture2D relevo) Gerar(DefinicaoDeMapa mapa, Rect area, int largura)
        {
            var altura = MapaDeDistancias.Altura(area, largura);
            var ponto = area.width / largura;
            var lugares = new Vector2[largura + altura];
            for (var x = 0; x < largura; x++) lugares[x] = mapa.Localizar(new Vector2(area.xMin + (x + 0.5f) * ponto, 0f));
            for (var y = 0; y < altura; y++) lugares[largura + y] = mapa.Localizar(new Vector2(0f, area.yMin + (y + 0.5f) * ponto));

            var elevacao = new float[largura * altura];
            var cores = new Color[largura * altura];
            Parallel.For(0, altura, y =>
            {
                for (var x = 0; x < largura; x++)
                {
                    float longitude = lugares[x].x, latitude = lugares[largura + y].y;
                    var p = new Vector2(x, y) * ponto;
                    var h = Elevacao(longitude, latitude, p);
                    elevacao[y * largura + x] = h;
                    cores[y * largura + x] = Pintar(longitude, latitude, p, h);
                }
            });

            var inclinacoes = new Color[largura * altura];
            Parallel.For(0, altura, y =>
            {
                for (var x = 0; x < largura; x++)
                {
                    int e = Mathf.Max(x - 1, 0), d = Mathf.Min(x + 1, largura - 1), b = Mathf.Max(y - 1, 0), c = Mathf.Min(y + 1, altura - 1);
                    inclinacoes[y * largura + x] = new Color(
                        (elevacao[y * largura + d] - elevacao[y * largura + e]) / (2f * ponto * InclinacaoMaxima * 2f) + 0.5f,
                        (elevacao[c * largura + x] - elevacao[b * largura + x]) / (2f * ponto * InclinacaoMaxima * 2f) + 0.5f, 0f);
                }
            });
            return (Textura("Satelite", largura, altura, TextureFormat.RGBA32, false, cores), Textura("Relevo", largura, altura, TextureFormat.RGBA32, true, inclinacoes));
        }

        static float Elevacao(float longitude, float latitude, Vector2 p)
        {
            var serra = 0f;
            var torto = new Vector2(longitude + (Nuvem(p * 2.1f) - 0.5f) * 5f, latitude + (Nuvem(p * 2.1f + Vector2.one * 40f) - 0.5f) * 5f);
            foreach (var cordilheira in Cordilheiras)
            {
                var distancia = float.MaxValue;
                for (var i = 0; i + 3 < cordilheira.Linha.Length; i += 2)
                    distancia = Mathf.Min(distancia, AoSegmento(torto, new Vector2(cordilheira.Linha[i], cordilheira.Linha[i + 1]), new Vector2(cordilheira.Linha[i + 2], cordilheira.Linha[i + 3])));
                var perto = distancia / cordilheira.Largura;
                if (perto < 2.5f) serra = Mathf.Max(serra, cordilheira.Altura * Mathf.Exp(-perto * perto));
            }
            var crista = 1f - Mathf.Abs(Nuvem(p * 5.2f) * 2f - 1f);
            return serra * (0.35f + 0.65f * crista * crista) + Nuvem(p * 3.4f) * 0.10f + Nuvem(p * 14f) * 0.035f;
        }

        static Color Pintar(float longitude, float latitude, Vector2 p, float elevacao)
        {
            float ruido = Nuvem(p * 1.7f), detalhe = Nuvem(p * 9f);
            var seco = Mathf.Clamp01(Somar(Desertos, longitude, latitude) + (ruido - 0.5f) * 0.55f);
            var umido = Mathf.Clamp01(Somar(Florestas, longitude, latitude) + (ruido - 0.5f) * 0.5f);
            var frio = Mathf.Abs(latitude) + (ruido - 0.5f) * 9f;

            var cor = Color.Lerp(Savana, Campo, Mathf.Clamp01(Mathf.InverseLerp(12f, 42f, frio) + umido * 0.5f));
            cor = Color.Lerp(cor, Mata, Passo(0.25f, 0.75f, umido));
            cor = Color.Lerp(cor, Taiga, Passo(48f, 56f, frio));
            cor = Color.Lerp(cor, Tundra, Passo(63f, 69f, frio));
            cor = Color.Lerp(cor, Areia * (0.8f + 0.4f * detalhe), Passo(0.3f, 0.75f, seco - umido * 0.4f));
            cor *= 0.72f + 0.56f * detalhe;
            cor = Color.Lerp(cor, Rocha, Passo(0.28f, 0.6f, elevacao) * 0.8f);
            var gelo = Passo(73f, 78f, frio) + (longitude > -57f && longitude < -14f && latitude > 59f ? Passo(59f, 64f, frio) : 0f);
            var linhaDaNeve = Mathf.Lerp(0.88f, 0.46f, Mathf.InverseLerp(5f, 62f, Mathf.Abs(latitude)));
            cor = Color.Lerp(cor, Neve, Mathf.Clamp01(gelo + Passo(linhaDaNeve, linhaDaNeve + 0.16f, elevacao)));
            cor.a = 1f;
            return cor;
        }

        static float Somar(Mancha[] manchas, float longitude, float latitude)
        {
            var soma = 0f;
            foreach (var mancha in manchas)
            {
                float dx = (longitude - mancha.Longitude) / mancha.RaioLongitude, dy = (latitude - mancha.Latitude) / mancha.RaioLatitude;
                soma += mancha.Forca * Mathf.Exp(-(dx * dx + dy * dy));
            }
            return soma;
        }

        static float AoSegmento(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            return Vector2.Distance(p, a + ab * Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude));
        }

        static float Passo(float de, float ate, float valor)
        {
            var t = Mathf.Clamp01((valor - de) / (ate - de));
            return t * t * (3f - 2f * t);
        }

        static float Nuvem(Vector2 p)
        {
            float soma = 0f, peso = 0.5f;
            for (var i = 0; i < 5; i++)
            {
                soma += Ruido(p.x, p.y) * peso;
                p = new Vector2(1.6f * p.x + 1.2f * p.y + 3.1f, -1.2f * p.x + 1.6f * p.y + 7.3f);
                peso *= 0.5f;
            }
            return soma / 0.97f;
        }

        static float Ruido(float x, float y)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(Sorte(ix, iy), Sorte(ix + 1, iy), fx), Mathf.Lerp(Sorte(ix, iy + 1), Sorte(ix + 1, iy + 1), fx), fy);
        }

        static float Sorte(int x, int y)
        {
            unchecked
            {
                var n = (uint)(x * 374761393 + y * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }

        static Texture2D Textura(string nome, int largura, int altura, TextureFormat formato, bool linear, Color[] cores)
        {
            if (!linear) for (var i = 0; i < cores.Length; i++) cores[i] = cores[i].gamma;
            var textura = new Texture2D(largura, altura, formato, true, linear)
            {
                name = nome, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8,
            };
            textura.SetPixels(cores);
            textura.Apply(true);
            return textura;
        }
    }
}
