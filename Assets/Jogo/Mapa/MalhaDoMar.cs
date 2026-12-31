using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>O mar em grade, só até onde a câmera chega em monitores de 4:3 a 21:9.</summary>
    public static class MalhaDoMar
    {
        const float Celula = 0.25f;
        /// <summary>Alcance da câmera a partir do centro do mapa, em larguras do mapa: lados, frente e fundo.</summary>
        const float Lados = 1.45f, Perto = 0.68f, Longe = 0.9f;

        public static Rect Alcance(Rect area) => Rect.MinMaxRect(
            area.center.x - area.width * Lados, area.center.y - area.width * Perto, area.center.x + area.width * Lados, area.center.y + area.width * Longe);

        public static Mesh Gerar(DefinicaoDeMapa mapa, float altura)
        {
            var alcance = Alcance(mapa.Area);
            int colunas = Mathf.CeilToInt(alcance.width / Celula), linhas = Mathf.CeilToInt(alcance.height / Celula);
            var vertices = new Vector3[(colunas + 1) * (linhas + 1)];
            var triangulos = new int[colunas * linhas * 6];
            for (int y = 0, v = 0, t = 0; y <= linhas; y++)
                for (var x = 0; x <= colunas; x++, v++)
                {
                    vertices[v] = new Vector3(alcance.xMin + x * Celula, altura, alcance.yMin + y * Celula);
                    if (x == colunas || y == linhas) continue;
                    foreach (var canto in new[] { v, v + colunas + 1, v + 1, v + 1, v + colunas + 1, v + colunas + 2 }) triangulos[t++] = canto;
                }
            var normais = new Vector3[vertices.Length];
            System.Array.Fill(normais, Vector3.up);
            var malha = new Mesh { name = "Mar", vertices = vertices, normals = normais, uv = new Vector2[vertices.Length], triangles = triangulos };
            mapa.Curvatura.Dobrar(malha);
            return malha;
        }
    }
}
