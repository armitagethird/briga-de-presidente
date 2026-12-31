using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Jogo.Interface
{
    /// <summary>
    /// A placa recortada, com contorno de tinta, que fica atrás de quase tudo na tela. O desenho sai do USS, por propriedades próprias,
    /// para cada estado ser só uma classe a mais:
    /// --chapa cor, --chapa-base cor da espessura, --chapa-filete linha acesa dentro do contorno, --chapa-inclinacao e --chapa-torto em pixels,
    /// --chapa-altura espessura de tecla, --chapa-viva contorno claro por fora, --chapa-listras e --chapa-raios ligados com 1.
    /// </summary>
    public sealed class Chapa
    {
        const float Contorno = 9f, Filete = 7f, Halo = 9f, PassoDasListras = 26f, Alcance = 3000f;
        const int Raios = 16;
        public static readonly Color Tinta = new Color32(15, 17, 38, 255), Papel = new Color32(255, 252, 240, 255);

        static readonly CustomStyleProperty<Color> PropCor = new("--chapa"), PropBase = new("--chapa-base"), PropFilete = new("--chapa-filete");
        static readonly CustomStyleProperty<float> PropInclinacao = new("--chapa-inclinacao"), PropTorto = new("--chapa-torto"), PropAltura = new("--chapa-altura"),
            PropViva = new("--chapa-viva"), PropListras = new("--chapa-listras"), PropRaios = new("--chapa-raios");

        readonly VisualElement elemento;
        readonly Func<Rect, Vector2[]> forma;
        Color cor, daBase, filete;
        float inclinacao, torto, altura, viva, listras, raios;

        /// <summary>Desenha a placa atrás dos filhos do elemento. Não serve para quem tem texto próprio: a placa sairia por cima dele.</summary>
        public static void Vestir(VisualElement elemento, Func<Rect, Vector2[]> forma = null)
        {
            var chapa = new Chapa(elemento, forma);
            elemento.RegisterCallback<CustomStyleResolvedEvent>(evento => chapa.Ler(evento.customStyle));
            elemento.generateVisualContent += chapa.Desenhar;
        }

        Chapa(VisualElement elemento, Func<Rect, Vector2[]> forma) => (this.elemento, this.forma) = (elemento, forma ?? Inclinada);

        void Ler(ICustomStyle estilo)
        {
            cor = estilo.TryGetValue(PropCor, out var c) ? c : Color.clear;
            daBase = estilo.TryGetValue(PropBase, out c) ? c : Color.Lerp(Tinta, cor, 0.58f);
            filete = estilo.TryGetValue(PropFilete, out c) ? c : Color.clear;
            inclinacao = Numero(PropInclinacao);
            torto = Numero(PropTorto);
            altura = Numero(PropAltura);
            viva = Numero(PropViva);
            listras = Numero(PropListras);
            raios = Numero(PropRaios);
            elemento.MarkDirtyRepaint();

            float Numero(CustomStyleProperty<float> propriedade) => estilo.TryGetValue(propriedade, out var n) ? n : 0f;
        }

        Vector2[] Inclinada(Rect r) =>
            new Vector2[] { new(inclinacao, torto), new(r.width + inclinacao, 0f), new(r.width - inclinacao, r.height), new(-inclinacao, r.height + torto / 2f) };

        void Desenhar(MeshGenerationContext contexto)
        {
            if (cor.a == 0f) return;
            var pincel = contexto.painter2D;
            var face = forma(new Rect(0f, 0f, elemento.layout.width, elemento.layout.height));
            var pe = face.Select(p => p + Vector2.up * altura).ToArray();
            if (viva > 0f)
            {
                Riscar(pincel, face, Papel, Contorno + Halo);
                if (altura > 0f) Riscar(pincel, pe, Papel, Contorno + Halo);
            }
            if (altura > 0f)
            {
                Riscar(pincel, pe, Tinta, Contorno);
                Lateral(pincel, face, pe, Tinta, Contorno);
                Pintar(pincel, pe, daBase);
                Lateral(pincel, face, pe, daBase, 0f);
            }
            if (filete.a > 0f)
            {
                Riscar(pincel, face, Tinta, Contorno + 2f);
                Riscar(pincel, face, filete, Filete);
                Riscar(pincel, face, Tinta, 1f);
            }
            else
            {
                Riscar(pincel, face, Tinta, Contorno);
            }
            Pintar(pincel, face, cor);
            if (raios > 0f) Irradiar(pincel, face);
            if (listras > 0f) Listrar(pincel, face);
        }

        static void Lateral(Painter2D pincel, Vector2[] face, Vector2[] pe, Color cor, float grossura)
        {
            for (var i = 0; i < face.Length; i++)
            {
                var j = (i + 1) % face.Length;
                var lado = new[] { face[i], face[j], pe[j], pe[i] };
                if (grossura > 0f) Riscar(pincel, lado, cor, grossura);
                Pintar(pincel, lado, cor);
            }
        }

        void Irradiar(Painter2D pincel, Vector2[] face)
        {
            var centro = face.Aggregate(Vector2.zero, (soma, p) => soma + p) / face.Length;
            for (var i = 0; i < Raios; i++)
            {
                float a = (i + 0.3f) * 2f * Mathf.PI / Raios, b = a + Mathf.PI / Raios;
                var raio = new[] { centro, centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Alcance, centro + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * Alcance };
                Pintar(pincel, Recortar(raio, face), Color.Lerp(cor, Color.white, 0.26f));
            }
        }

        void Listrar(Painter2D pincel, Vector2[] face)
        {
            float esquerda = face.Min(p => p.x), direita = face.Max(p => p.x), cima = face.Min(p => p.y), baixo = face.Max(p => p.y);
            for (var x = esquerda - 60f; x < direita + 60f; x += PassoDasListras)
            {
                var listra = new Vector2[] { new(x + 40f, cima), new(x + 40f + PassoDasListras / 2f, cima), new(x + PassoDasListras / 2f, baixo), new(x, baixo) };
                Pintar(pincel, Recortar(listra, face), Color.Lerp(cor, Color.white, 0.08f));
            }
        }

        /// <summary>A parte de um polígono que cai dentro de outro, convexo e no sentido dos ponteiros do relógio.</summary>
        static Vector2[] Recortar(IReadOnlyList<Vector2> poligono, Vector2[] janela)
        {
            var dentro = poligono;
            for (var i = 0; i < janela.Length && dentro.Count > 0; i++)
            {
                Vector2 a = janela[i], b = janela[(i + 1) % janela.Length];
                var cortado = new List<Vector2>();
                for (var k = 0; k < dentro.Count; k++)
                {
                    Vector2 p = dentro[k], q = dentro[(k + 1) % dentro.Count];
                    float dp = Lado(a, b, p), dq = Lado(a, b, q);
                    if (dp >= 0f) cortado.Add(p);
                    if (dp >= 0f != dq >= 0f) cortado.Add(Vector2.Lerp(p, q, dp / (dp - dq)));
                }
                dentro = cortado;
            }
            return dentro.ToArray();

            static float Lado(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
        }

        internal static void Pintar(Painter2D pincel, Vector2[] pontos, Color cor)
        {
            if (pontos.Length < 3) return;
            Contornar(pincel, pontos);
            pincel.fillColor = cor;
            pincel.Fill();
        }

        internal static void Riscar(Painter2D pincel, Vector2[] pontos, Color cor, float grossura)
        {
            Contornar(pincel, pontos);
            (pincel.strokeColor, pincel.lineWidth, pincel.lineJoin) = (cor, grossura, LineJoin.Round);
            pincel.Stroke();
        }

        static void Contornar(Painter2D pincel, Vector2[] pontos)
        {
            pincel.BeginPath();
            pincel.MoveTo(pontos[0]);
            for (var i = 1; i < pontos.Length; i++) pincel.LineTo(pontos[i]);
            pincel.ClosePath();
        }

        /// <summary>Fita com a ponta em rabo de andorinha.</summary>
        public static Vector2[] Fita(Rect r) => new Vector2[] { new(0f, 8f), new(r.width, 0f), new(r.width - 20f, r.height * 0.5f), new(r.width, r.height), new(0f, r.height) };

        /// <summary>Balão de fala, com o bico para o comandante.</summary>
        public static Vector2[] Balao(Rect r) =>
            new Vector2[] { new(0f, 7f), new(r.width + 6f, 0f), new(r.width - 6f, r.height), new(-4f, r.height), new(-3f, r.height * 0.62f), new(-34f, r.height * 0.26f), new(-1f, r.height * 0.36f) };

        /// <summary>A placa do comandante sobe para o lado do mapa.</summary>
        public static Vector2[] Laje(Rect r) => new Vector2[] { new(-40f, r.height * 0.42f), new(r.width, 0f), new(r.width - 38f, r.height), new(-40f, r.height) };

        public static Vector2[] LajeDoRival(Rect r) => new Vector2[] { new(0f, 0f), new(r.width + 40f, r.height * 0.42f), new(r.width + 40f, r.height), new(36f, r.height) };

        public static Vector2[] Aba(Rect r) => new Vector2[] { new(0f, 0f), new(r.width, 0f), new(r.width / 2f, r.height) };

        public static Vector2[] Estouro(Rect r)
        {
            const int pontas = 12;
            return Enumerable.Range(0, pontas * 2).Select(i =>
            {
                var raio = i % 2 == 1 ? 0.70f : i % 4 == 0 ? 1f : 0.90f;
                var angulo = 0.1f + i * Mathf.PI / pontas;
                return r.center + Vector2.Scale(r.size / 2f, new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo))) * raio;
            }).ToArray();
        }
    }
}
