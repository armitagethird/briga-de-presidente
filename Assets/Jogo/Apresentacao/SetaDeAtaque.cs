using System.Collections.Generic;
using Jogo.Mapa;
using UnityEngine;

namespace Jogo.Apresentacao
{
    /// <summary>Fita em arco da origem até o alvo: miolo escuro, beiradas acesas na cor de quem ataca.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SetaDeAtaque : MonoBehaviour
    {
        const int Partes = 28;
        public const float AlturaDasPontas = 0.32f;
        const float MeiaLargura = 0.11f, Beirada = 0.035f;
        const float Ponta = 0.42f, MeiaPonta = 0.27f;
        /// <summary>A seta para antes da peça do alvo, para não atravessá-la.</summary>
        const float Recuo = 0.34f;
        static readonly int Cor = Shader.PropertyToID("_Cor");
        static readonly Color Escuro = new(0f, 0f, 0f), Aceso = new(0f, 1f, 0f);

        readonly List<Vector3> vertices = new(), normais = new();
        readonly List<Color> cores = new();
        readonly List<int> triangulos = new();
        Mesh malha;
        (Vector3 inicio, Vector3 fim)[] trechos = { };

        void Awake()
        {
            GetComponent<MeshFilter>().sharedMesh = malha = new Mesh { name = "Seta" };
            Esconder();
        }

        void OnDestroy() => Destroy(malha);

        public void Apontar(DefinicaoDeMapa mapa, string origem, string alvo, Color cor)
        {
            trechos = Trechos(mapa, origem, alvo);
            GetComponent<MeshRenderer>().material.SetColor(Cor, cor);
            gameObject.SetActive(true);
            Crescer(0f);
        }

        public void Esconder() => gameObject.SetActive(false);

        /// <summary>De um lado do mundo ao outro, a seta sai por uma beirada do mapa e entra pela outra.</summary>
        public static (Vector3 inicio, Vector3 fim)[] Trechos(DefinicaoDeMapa mapa, string origem, string alvo)
        {
            Vector2 de = mapa.LugarDaTropa(mapa.Territorio(origem)), ate = mapa.LugarDaTropa(mapa.Territorio(alvo));
            if (Mathf.Abs(ate.x - de.x) < mapa.Area.width / 2f) return new[] { Trecho(de, ate) };
            return new[] { (NoAr(de), NoAr(RotasMaritimas.AteABeirada(mapa, origem).beirada)), Trecho(RotasMaritimas.AteABeirada(mapa, alvo).beirada, ate) };

            (Vector3, Vector3) Trecho(Vector2 de, Vector2 ate) => (NoAr(de), NoAr(Vector2.MoveTowards(ate, de, Recuo)));

            Vector3 NoAr(Vector2 p) => mapa.Curvatura.Apoiar(p, AlturaDasPontas).position;
        }

        public static Vector3 Ponto(Vector3 inicio, Vector3 fim, float t) =>
            Vector3.Lerp(inicio, fim, t) + Vector3.up * ((0.35f + 0.16f * Vector3.Distance(inicio, fim)) * 4f * t * (1f - t));

        /// <summary>Onde está quem percorre a seta inteira, de 0 a 1.</summary>
        public Vector3 Caminho(float t)
        {
            var posicao = Mathf.Clamp01(t) * trechos.Length;
            var trecho = Mathf.Min((int)posicao, trechos.Length - 1);
            return Ponto(trechos[trecho].inicio, trechos[trecho].fim, posicao - trecho);
        }

        public void Crescer(float parte)
        {
            vertices.Clear();
            normais.Clear();
            cores.Clear();
            triangulos.Clear();
            for (var i = 0; i < trechos.Length; i++)
            {
                var ate = Mathf.Clamp01(parte * trechos.Length - i);
                if (ate > 0.02f) Fita(trechos[i].inicio, trechos[i].fim, ate);
            }
            malha.Clear();
            malha.SetVertices(vertices);
            malha.SetNormals(normais);
            malha.SetColors(cores);
            malha.SetTriangles(triangulos, 0);
        }

        void Fita(Vector3 inicio, Vector3 fim, float ate)
        {
            var comprimento = Vector3.Distance(inicio, fim);
            var pescoco = Mathf.Max(ate - Ponta / comprimento, 0f);
            var lado = Vector3.Cross(Vector3.up, fim - inicio).normalized;
            for (var i = 0; i <= Partes; i++)
            {
                var t = Mathf.Lerp(0f, pescoco, i / (float)Partes);
                var centro = Ponto(inicio, fim, t);
                // Nasce fina, para a peça da origem continuar à vista.
                var meia = MeiaLargura * Mathf.Lerp(0.45f, 1f, t * 3f);
                var normal = Normal(t);
                foreach (var (x, cor) in new[] { (-meia, Aceso), (-meia + Beirada, Aceso), (-meia + Beirada, Escuro), (meia - Beirada, Escuro), (meia - Beirada, Aceso), (meia, Aceso) })
                    Vertice(centro + lado * x, normal, cor);
                if (i == Partes) continue;
                for (var coluna = 0; coluna < 6; coluna += 2)
                {
                    var v = vertices.Count - 6 + coluna;
                    triangulos.AddRange(new[] { v, v + 6, v + 1, v + 1, v + 6, v + 7 });
                }
            }
            Vector3 bico = Ponto(inicio, fim, ate), raiz = Ponto(inicio, fim, pescoco), cima = Normal(ate);
            Triangulo(bico, raiz, MeiaPonta, Aceso, 0f);
            var meio = Vector3.Lerp(raiz, bico, 0.38f);
            Triangulo(Vector3.LerpUnclamped(meio, bico, 0.7f), Vector3.LerpUnclamped(meio, raiz, 0.72f), MeiaPonta * 0.68f, Escuro, 0.012f);

            Vector3 Normal(float t) => Vector3.Cross(Ponto(inicio, fim, t + 0.01f) - Ponto(inicio, fim, t - 0.01f), lado).normalized;

            void Triangulo(Vector3 frente, Vector3 tras, float meia, Color cor, float acima)
            {
                var v = vertices.Count;
                Vertice(tras - lado * meia + cima * acima, cima, cor);
                Vertice(frente + cima * acima, cima, cor);
                Vertice(tras + lado * meia + cima * acima, cima, cor);
                triangulos.AddRange(new[] { v, v + 1, v + 2 });
            }

            void Vertice(Vector3 ponto, Vector3 normal, Color cor)
            {
                vertices.Add(ponto);
                normais.Add(normal);
                cores.Add(cor);
            }
        }
    }
}
