using System.Collections.Generic;
using System.Linq;
using Jogo.Regras;
using UnityEngine;
using UnityEngine.UIElements;

namespace Jogo.Interface
{
    /// <summary>Fileira de casas, uma por território, na cor do dono. As de quem joga são mais altas.</summary>
    public sealed class Regua : VisualElement
    {
        const float Inclinacao = 5f, Destaque = 6f, Contorno = 5f, Vao = 2f;
        IReadOnlyList<(Color cor, int casas, bool eu)> partes = new (Color, int, bool)[0];

        public Regua()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("regua");
            generateVisualContent += Desenhar;
        }

        public void Mostrar(IReadOnlyList<(Color cor, int casas, bool eu)> partes)
        {
            this.partes = partes;
            MarkDirtyRepaint();
        }

        void Desenhar(MeshGenerationContext contexto)
        {
            var total = partes.Sum(p => p.casas);
            if (total == 0) return;
            var pincel = contexto.painter2D;
            var largura = (contentRect.width - Inclinacao) / total;
            var casa = 0;
            foreach (var (_, casas, eu) in partes)
            {
                if (casas > 0) Chapa.Riscar(pincel, Faixa(casa, casas, eu, 0f), Chapa.Tinta, Contorno);
                casa += casas;
            }
            casa = 0;
            foreach (var (cor, casas, eu) in partes)
            {
                if (casas > 0) Chapa.Pintar(pincel, Faixa(casa, casas, eu, 0f), Chapa.Tinta);
                for (var i = 0; i < casas; i++, casa++) Chapa.Pintar(pincel, Faixa(casa, 1, eu, Vao), cor);
            }

            Vector2[] Faixa(int de, int quantas, bool alta, float vao)
            {
                float x = de * largura, fim = (de + quantas) * largura - vao, topo = alta ? 0f : Destaque;
                return new Vector2[] { new(x + Inclinacao, topo), new(fim + Inclinacao, topo), new(fim, contentRect.height), new(x, contentRect.height) };
            }
        }
    }

    /// <summary>Papel picado caindo na tela inteira. Cada pedaço sai sempre do mesmo lugar, e o tempo diz onde ele está.</summary>
    public sealed class Confete : VisualElement
    {
        const int Pedacos = 150;
        readonly Color[] cores;
        float tempo;

        public Confete(Color[] cores)
        {
            this.cores = cores;
            pickingMode = PickingMode.Ignore;
            AddToClassList("confete");
            generateVisualContent += Desenhar;
        }

        public void Mostrar(float tempo)
        {
            this.tempo = tempo;
            MarkDirtyRepaint();
        }

        void Desenhar(MeshGenerationContext contexto)
        {
            var sorte = new System.Random(5);
            float Entre(float menor, float maior) => Mathf.Lerp(menor, maior, (float)sorte.NextDouble());
            for (var i = 0; i < Pedacos; i++)
            {
                float x = Entre(0f, 1f), atraso = Entre(0f, 3f), queda = Entre(190f, 340f), fase = Entre(0f, 6f), lado = Entre(9f, 17f);
                var andado = (tempo - atraso) * queda;
                if (andado < 0f) continue;
                var centro = new Vector2(x * contentRect.width + 40f * Mathf.Sin(tempo * 1.7f + fase), Mathf.Repeat(andado, contentRect.height + 60f) - 30f);
                // Vira de frente e de lado enquanto cai, como papel.
                float giro = tempo * 2.4f + fase, perfil = Mathf.Cos(tempo * 5f + fase);
                Vector2 a = new Vector2(Mathf.Cos(giro), Mathf.Sin(giro)) * lado, b = new Vector2(-a.y, a.x) * (0.55f * perfil);
                Chapa.Pintar(contexto.painter2D, new[] { centro - a - b, centro + a - b, centro + a + b, centro - a + b }, cores[i % cores.Length]);
            }
        }
    }

    /// <summary>O céu do menu: sempre as mesmas estrelas, espalhadas pela tela inteira.</summary>
    public sealed class Estrelas : VisualElement
    {
        const int Quantas = 170;

        public Estrelas()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("estrelas");
            generateVisualContent += contexto =>
            {
                var sorte = new System.Random(7);
                var pintor = contexto.painter2D;
                for (var i = 0; i < Quantas; i++)
                {
                    var lugar = new Vector2((float)sorte.NextDouble() * contentRect.width, (float)sorte.NextDouble() * contentRect.height);
                    var brilho = (float)sorte.NextDouble();
                    pintor.fillColor = new Color(1f, 0.97f, 0.88f, 0.25f + 0.6f * brilho);
                    pintor.BeginPath();
                    pintor.Arc(lugar, 0.9f + 1.9f * brilho * brilho, 0f, 360f);
                    pintor.Fill();
                }
            };
        }
    }

    /// <summary>Contorno de um território, preenchido com a cor do texto.</summary>
    public sealed class Silhueta : VisualElement
    {
        readonly IReadOnlyList<Vector2>[] contornos;

        public Silhueta(IReadOnlyList<Vector2>[] contornos)
        {
            this.contornos = contornos;
            pickingMode = PickingMode.Ignore;
            AddToClassList("silhueta");
            generateVisualContent += Desenhar;
        }

        void Desenhar(MeshGenerationContext contexto)
        {
            var pontos = contornos.SelectMany(c => c).ToArray();
            Vector2 menor = pontos.Aggregate(Vector2.Min), maior = pontos.Aggregate(Vector2.Max);
            var escala = Mathf.Min(contentRect.width / (maior.x - menor.x), contentRect.height / (maior.y - menor.y));
            var pincel = contexto.painter2D;
            pincel.fillColor = resolvedStyle.color;
            pincel.BeginPath();
            foreach (var contorno in contornos)
            {
                pincel.MoveTo(NaTela(contorno[0]));
                foreach (var ponto in contorno.Skip(1)) pincel.LineTo(NaTela(ponto));
                pincel.ClosePath();
            }
            pincel.Fill();

            Vector2 NaTela(Vector2 ponto)
            {
                var d = (ponto - (menor + maior) / 2f) * escala;
                return contentRect.center + new Vector2(d.x, -d.y);
            }
        }
    }

    /// <summary>Símbolo da carta, no traço grosso do resto da interface.</summary>
    public sealed class DesenhoDoSimbolo : VisualElement
    {
        readonly Simbolo simbolo;

        public DesenhoDoSimbolo(Simbolo simbolo)
        {
            this.simbolo = simbolo;
            pickingMode = PickingMode.Ignore;
            AddToClassList("simbolo");
            generateVisualContent += Desenhar;
        }

        void Desenhar(MeshGenerationContext contexto)
        {
            var pincel = contexto.painter2D;
            pincel.strokeColor = resolvedStyle.color;
            pincel.lineWidth = 3f;
            var raio = contentRect.width / 2f - 3f;
            var centro = contentRect.center;
            if (simbolo is Simbolo.Circulo or Simbolo.Coringa) Circulo();
            if (simbolo is Simbolo.Triangulo or Simbolo.Coringa) Poligono(3, simbolo == Simbolo.Coringa ? raio * 0.62f : raio, -90f);
            if (simbolo == Simbolo.Quadrado) Poligono(4, raio * 1.12f, -45f);

            void Circulo()
            {
                pincel.BeginPath();
                pincel.Arc(centro, raio, 0f, 360f);
                pincel.Stroke();
            }

            void Poligono(int lados, float tamanho, float inicio)
            {
                pincel.BeginPath();
                for (var i = 0; i < lados; i++)
                {
                    var angulo = (inicio + 360f * i / lados) * Mathf.Deg2Rad;
                    var ponto = centro + new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * tamanho;
                    if (i == 0) pincel.MoveTo(ponto);
                    else pincel.LineTo(ponto);
                }
                pincel.ClosePath();
                pincel.Stroke();
            }
        }
    }
}
