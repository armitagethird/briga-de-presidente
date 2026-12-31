using System.Collections.Generic;
using Jogo.Dados;
using UnityEngine;

namespace Jogo.Mapa
{
    /// <summary>
    /// A família de peças do mapa: uma base com placa de número e três miniaturas que cabem na mesma caixa.
    /// A cor do vértice diz o acabamento: vermelho para a pintura do dono, verde para o que fica aceso e azul para metal.
    /// Alfa zero é a informação em marfim, como os pontos do dado.
    /// Todas já saem viradas para a câmera, que fica em -Z.
    /// </summary>
    public static class Miniaturas
    {
        /// <summary>Tamanho no mapa. As medidas abaixo são da peça em escala 1.</summary>
        public const float Escala = 1.15f;
        public const float DiametroDaBase = 0.62f * Escala;
        public const float AlturaDaBase = 0.045f;
        /// <summary>Onde a miniatura pisa, medido do centro da base.</summary>
        public static readonly Vector3 LugarDaPeca = new(0f, AlturaDaBase, 0.1f);
        /// <summary>A placa fica de frente para a câmera, inclinada 62 graus.</summary>
        public static readonly Quaternion GiroDaPlaca = Quaternion.Euler(-28f, 0f, 0f);
        public static readonly Vector3 LugarDoNumero = new Vector3(0f, 0.105f, -0.255f) + GiroDaPlaca * Vector3.up * 0.031f;

        internal static readonly Color Escuro = new(0f, 0f, 0f), Pintura = new(1f, 0f, 0f), Aceso = new(0f, 1f, 0f), Metal = new(0f, 0f, 1f), Marfim = new(0f, 0f, 0f, 0f);

        public static Mesh Base()
        {
            var partes = new List<CombineInstance>();
            Juntar(partes, Escuro, Torno(48, 0f, 0f, 0.3f, 0f, 0.31f, 0.012f, 0.31f, 0.04f, 0.255f, 0.045f, 0f, 0.045f), Vector3.zero);
            Juntar(partes, Aceso, Torno(48, 0.31f, 0.036f, 0.302f, 0.06f, 0.258f, 0.06f, 0.25f, 0.04f), Vector3.zero);
            var placa = new Vector3(0f, 0.105f, -0.255f);
            Juntar(partes, Escuro, Caixa(0.52f, 0.05f, 0.31f, 0.02f), placa, GiroDaPlaca);
            Juntar(partes, Aceso, Caixa(0.57f, 0.04f, 0.36f, 0.018f), placa - GiroDaPlaca * Vector3.up * 0.014f, GiroDaPlaca);
            return Fechar("Base", partes, Quaternion.identity);
        }

        public static Mesh Soldado()
        {
            var partes = new List<CombineInstance>();
            foreach (var lado in new[] { -1f, 1f })
            {
                Juntar(partes, Metal, Caixa(0.085f, 0.1f, 0.115f, 0.03f), new Vector3(lado * 0.055f, 0.05f, 0f));
                Juntar(partes, Pintura, Caixa(0.07f, 0.16f, 0.07f, 0.03f), new Vector3(lado * 0.12f, 0.175f, 0.045f), Quaternion.Euler(-48f, lado * -18f, 0f));
            }
            Juntar(partes, Pintura, Caixa(0.21f, 0.17f, 0.15f, 0.055f), new Vector3(0f, 0.165f, 0f));
            Juntar(partes, Metal, Caixa(0.15f, 0.13f, 0.07f, 0.025f), new Vector3(0f, 0.18f, -0.1f));
            Juntar(partes, Pintura, Torno(18, 0f, -0.075f, 0.05f, -0.056f, 0.075f, 0f, 0.05f, 0.056f, 0f, 0.075f), new Vector3(0f, 0.27f, 0.012f));
            Juntar(partes, Pintura, Torno(28, 0f, 0f, 0.135f, 0f, 0.14f, 0.015f, 0.122f, 0.03f, 0.112f, 0.075f, 0.075f, 0.115f, 0f, 0.13f), new Vector3(0f, 0.28f, 0f));
            Juntar(partes, Metal, Caixa(0.045f, 0.055f, 0.32f, 0.012f), new Vector3(0f, 0.185f, 0.125f), Quaternion.Euler(0f, 62f, 0f) * Quaternion.Euler(-14f, 0f, 0f));
            // A câmera olha de cima: inclinar para trás mostra o corpo, e não só o capacete.
            return Fechar("Soldado", partes, Quaternion.Euler(20f, 0f, 0f) * Quaternion.Euler(0f, 160f, 0f));
        }

        public static Mesh Tanque()
        {
            var partes = new List<CombineInstance>();
            foreach (var lado in new[] { -1f, 1f })
            {
                Juntar(partes, Metal, Caixa(0.1f, 0.13f, 0.4f, 0.05f), new Vector3(lado * 0.125f, 0.065f, 0f));
                for (var i = -1; i <= 1; i++)
                    Juntar(partes, Pintura, Torno(16, 0f, 0f, 0.04f, 0f, 0.036f, 0.012f, 0f, 0.014f), new Vector3(lado * 0.172f, 0.06f, i * 0.11f), Quaternion.Euler(0f, 0f, lado * -90f));
                Juntar(partes, Pintura, Caixa(0.115f, 0.025f, 0.38f, 0.01f), new Vector3(lado * 0.125f, 0.14f, 0f));
            }
            Juntar(partes, Pintura, Caixa(0.2f, 0.1f, 0.35f, 0.035f), new Vector3(0f, 0.13f, 0f));
            Juntar(partes, Pintura, Caixa(0.215f, 0.115f, 0.21f, 0.05f), new Vector3(0f, 0.225f, -0.03f));
            Juntar(partes, Metal, Torno(18, 0f, 0f, 0.028f, 0f, 0.028f, 0.155f, 0.038f, 0.16f, 0.038f, 0.205f, 0f, 0.205f), new Vector3(0f, 0.225f, 0.065f), Quaternion.Euler(84f, 0f, 0f));
            Juntar(partes, Metal, Torno(20, 0f, 0f, 0.052f, 0f, 0.048f, 0.022f, 0f, 0.026f), new Vector3(0.035f, 0.28f, -0.05f));
            return Fechar("Tanque", partes, Quaternion.Euler(8f, 0f, 0f) * Quaternion.Euler(0f, 122f, 0f));
        }

        public static Mesh Aviao()
        {
            var partes = new List<CombineInstance>();
            var deitado = Quaternion.Euler(90f, 0f, 0f);
            const float altura = 0.3f;
            Juntar(partes, Metal, Torno(12, 0f, 0f, 0.022f, 0f, 0.016f, 0.03f, 0.016f, altura, 0f, altura), Vector3.zero);
            Juntar(partes, Pintura, Torno(20, 0f, -0.21f, 0.025f, -0.2f, 0.055f, -0.02f, 0.064f, 0.1f, 0.052f, 0.17f, 0f, 0.185f), new Vector3(0f, altura, 0f), deitado);
            Juntar(partes, Pintura, Chapa(0.032f, new(-0.05f, 0.12f), new(-0.2f, 0.085f), new(-0.235f, 0.05f), new(-0.215f, 0.01f), new(-0.05f, -0.03f), new(0.05f, -0.03f), new(0.215f, 0.01f), new(0.235f, 0.05f), new(0.2f, 0.085f), new(0.05f, 0.12f)), new Vector3(0f, altura - 0.03f, 0f));
            Juntar(partes, Pintura, Chapa(0.024f, new(-0.03f, -0.135f), new(-0.1f, -0.16f), new(-0.1f, -0.2f), new(0.1f, -0.2f), new(0.1f, -0.16f), new(0.03f, -0.135f)), new Vector3(0f, altura - 0.005f, 0f));
            Juntar(partes, Pintura, Caixa(0.024f, 0.11f, 0.08f, 0.01f), new Vector3(0f, altura + 0.055f, -0.17f), Quaternion.Euler(-16f, 0f, 0f));
            Juntar(partes, Metal, Torno(14, 0f, -0.065f, 0.026f, -0.045f, 0.036f, 0f, 0.026f, 0.045f, 0f, 0.065f), new Vector3(0f, altura + 0.042f, 0.02f), deitado);
            Juntar(partes, Metal, Caixa(0.25f, 0.032f, 0.014f, 0.006f), new Vector3(0f, altura, 0.192f), Quaternion.Euler(0f, 0f, 24f));
            Juntar(partes, Metal, Torno(14, 0f, 0f, 0.03f, 0f, 0.018f, 0.025f, 0f, 0.035f), new Vector3(0f, altura, 0.18f), deitado);
            return Fechar("Avião", partes, Quaternion.Euler(-5f, 0f, 0f) * Quaternion.Euler(0f, 150f, 0f), 1.3f);
        }

        /// <summary>Dado de lado 1: faces escuras, arestas acesas e pontos em marfim.</summary>
        public static Mesh Dado()
        {
            var partes = new List<CombineInstance>();
            Juntar(partes, Aceso, Caixa(1f, 1f, 1f, 0.12f), Vector3.zero);
            for (var valor = 1; valor <= 6; valor++)
            {
                var normal = OrientacaoDoDado.Normal(OrientacaoDoDado.FaceDo(valor));
                var giro = Quaternion.FromToRotation(Vector3.up, normal);
                Juntar(partes, Escuro, Caixa(0.86f, 0.06f, 0.86f, 0.03f), normal * 0.474f, giro);
                foreach (var ponto in OrientacaoDoDado.Pontos(valor))
                    Juntar(partes, Marfim, Torno(20, 0.1f, 0f, 0.092f, 0.012f, 0f, 0.016f), ponto, giro);
            }
            return Fechar("Dado", partes, Quaternion.identity);
        }

        /// <summary>Faixa acesa que liga ao país a base que não coube nele e ficou no mar.</summary>
        public static Mesh Ponte(float comprimento)
        {
            var partes = new List<CombineInstance>();
            Juntar(partes, Aceso, Caixa(0.045f, 0.02f, comprimento, 0.008f), new Vector3(0f, 0f, comprimento / 2f));
            return Fechar("Ponte", partes, Quaternion.identity);
        }

        /// <summary>Perfil em pares (raio, altura).</summary>
        internal static Mesh Torno(int lados, params float[] pares)
        {
            var perfil = new Vector2[pares.Length / 2];
            for (var i = 0; i < perfil.Length; i++) perfil[i] = new Vector2(pares[i * 2], pares[i * 2 + 1]);
            return Formas.Tornear(perfil, lados);
        }

        internal static Mesh Chapa(float espessura, params Vector2[] contorno) =>
            GeradorDePeca.Gerar(new List<Vector2>(contorno), new ParametrosDaPeca(espessura, espessura * 0.3f, 0f));

        internal static Mesh Caixa(float x, float y, float z, float raio) => Formas.CaixaArredondada(new Vector3(x, y, z), raio, 6);

        internal static void Juntar(List<CombineInstance> partes, Color acabamento, Mesh malha, Vector3 posicao, Quaternion? giro = null)
        {
            var cores = new Color[malha.vertexCount];
            System.Array.Fill(cores, acabamento);
            malha.SetColors(cores);
            partes.Add(new CombineInstance { mesh = malha, transform = Matrix4x4.TRS(posicao, giro ?? Quaternion.identity, Vector3.one) });
        }

        internal static Mesh Fechar(string nome, List<CombineInstance> partes, Quaternion giro, float tamanho = 1f)
        {
            for (var i = 0; i < partes.Count; i++)
                partes[i] = new CombineInstance { mesh = partes[i].mesh, transform = Matrix4x4.TRS(Vector3.zero, giro, Vector3.one * tamanho) * partes[i].transform };
            var malha = new Mesh { name = nome };
            malha.CombineMeshes(partes.ToArray(), true, true);
            foreach (var parte in partes) Object.DestroyImmediate(parte.mesh);
            return malha;
        }
    }
}
