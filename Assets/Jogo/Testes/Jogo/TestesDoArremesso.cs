using System.Diagnostics;
using System.Linq;
using Jogo.Dados;
using NUnit.Framework;
using UnityEngine;

namespace Jogo.Testes
{
    public sealed class TestesDoArremesso
    {
        const float Lado = MaoDeDados.Lado;
        /// <summary>Do tamanho do que a câmera mostra na batalha, com a água livre fora do meio.</summary>
        static readonly Rect Area = Rect.MinMaxRect(-3.5f, -2.5f, 7.5f, 4f);
        static readonly Vector2[] Pecas = { new(3f, 0.5f), new(4.5f, 2.2f), new(-2.6f, 2.8f), new(5.8f, 0.9f), new(2.6f, -1.9f) };
        /// <summary>O canto do comandante rival.</summary>
        static readonly Rect[] Tapados = { Rect.MinMaxRect(5.4f, -2.5f, 7.5f, -0.6f) };

        /// <summary>A mão em qualquer lugar da área, parada ou lançando com até 26 lados por segundo.</summary>
        static PedidoDeArremesso Pedir(int dados, int semente)
        {
            var sorte = new System.Random(semente);
            float Entre(float a, float b) => Mathf.Lerp(a, b, (float)sorte.NextDouble());
            var mao = new Vector3(Entre(Area.xMin + 1f, Area.xMax - 1f), 2.6f, Entre(Area.yMin + 1f, Area.yMax - 1f));
            if (mao.x > Tapados[0].xMin - 1.4f) mao.z = Mathf.Max(mao.z, Tapados[0].yMax + 1f);
            var embalo = Quaternion.Euler(0f, Entre(0f, 360f), 0f) * Vector3.forward * (semente % 5 == 0 ? 0f : Entre(0f, 26f) * Lado);
            return new PedidoDeArremesso(Enumerable.Range(0, dados).Select(i => new Largada(
                new Pose(mao + new Vector3((i % 3 - 1f) * 0.74f, i / 3 * 0.74f, 0f), Quaternion.Euler(Entre(0f, 360f), Entre(0f, 360f), Entre(0f, 360f))),
                embalo + new Vector3(Entre(-1f, 1f), Entre(-1f, 1f), Entre(-1f, 1f)), Vector3.Cross(Vector3.up, embalo / Lado) + new Vector3(Entre(-7f, 7f), Entre(-7f, 7f), Entre(-7f, 7f)))).ToArray(), Area, Pecas, Tapados, Lado, semente);
        }

        [Test]
        public void TrezentosArremessosParamPlanosSeparadosEDentroDaArea()
        {
            var relogio = Stopwatch.StartNew();
            int naMarra = 0, tentativas = 0;
            double maisLento = 0;
            for (var i = 0; i < 300; i++)
            {
                var antes = relogio.Elapsed.TotalMilliseconds;
                var arremesso = SimuladorDeArremesso.Simular(Pedir(1 + i % 6, i));
                maisLento = System.Math.Max(maisLento, relogio.Elapsed.TotalMilliseconds - antes);
                Conferir(arremesso, 1 + i % 6, $"arremesso {i}");
                tentativas += arremesso.Tentativas;
                if (arremesso.Arrumado) naMarra++;
            }
            TestContext.WriteLine($"média {relogio.Elapsed.TotalMilliseconds / 300:0.0} ms, pior {maisLento:0.0} ms, tentativas {tentativas / 300f:0.00}, arrumados {naMarra}");
            Assert.LessOrEqual(naMarra, 3, "o plano B deve ser raro");
            Assert.Less(relogio.Elapsed.TotalMilliseconds / 300, 60);
        }

        [Test]
        public void MesmoPedidoDaOMesmoArremesso()
        {
            var pedido = Pedir(6, 7);
            Assert.AreEqual(SimuladorDeArremesso.Simular(pedido).Faces, SimuladorDeArremesso.Simular(pedido).Faces);
        }

        /// <summary>Quem joga manda: para onde a mão vai é para onde os dados vão, e força a mais leva mais longe.</summary>
        [Test]
        public void DadosObedecemAoGesto()
        {
            var fraco = Alcance(6f);
            var forte = Alcance(14f);
            Assert.Greater(fraco, 0.6f);
            Assert.Greater(forte, fraco * 1.3f);

            static float Alcance(float forca)
            {
                var embalo = Vector3.right * (forca * Lado);
                var soma = 0f;
                for (var semente = 0; semente < 20; semente++)
                {
                    var largada = new Largada(new Pose(new Vector3(-6f, 2.6f, 0f), Quaternion.Euler(semente * 40f, semente * 70f, 0f)), embalo, Vector3.back * forca);
                    var arremesso = SimuladorDeArremesso.Simular(new PedidoDeArremesso(new[] { largada }, new Rect(-8f, -4f, 30f, 8f), new Vector2[0], new Rect[0], Lado, semente));
                    soma += arremesso.Em(0, arremesso.Duracao).position.x + 6f;
                }
                return soma / 20f;
            }
        }

        [Test]
        public void PlanoBTambemParaPlanoESeparado()
        {
            var arremesso = SimuladorDeArremesso.Simular(Pedir(6, 3), tentativas: 0);
            Assert.IsTrue(arremesso.Arrumado);
            Conferir(arremesso, 6, "plano B");
        }

        static void Conferir(Arremesso arremesso, int dados, string nome)
        {
            Assert.AreEqual(dados, arremesso.Faces.Length, nome);
            Assert.Greater(arremesso.Duracao, 0.3f, nome);
            var fim = Enumerable.Range(0, dados).Select(dado => arremesso.Em(dado, arremesso.Duracao)).ToArray();
            for (var i = 0; i < dados; i++)
            {
                Assert.Greater((fim[i].rotation * OrientacaoDoDado.Normal(arremesso.Faces[i])).y, 0.999f, nome + ": torto");
                Assert.AreEqual(Lado / 2f, fim[i].position.y, 0.02f, nome + ": altura");
                Assert.IsTrue(Area.Contains(new Vector2(fim[i].position.x, fim[i].position.z)), nome + ": fora da área");
                Assert.IsFalse(Tapados[0].Contains(new Vector2(fim[i].position.x, fim[i].position.z)), nome + ": atrás do comandante");
                for (var j = 0; j < i; j++) Assert.Greater(Vector3.Distance(fim[i].position, fim[j].position), Lado * 0.95f, nome + ": encavalado");
            }
        }
    }
}
