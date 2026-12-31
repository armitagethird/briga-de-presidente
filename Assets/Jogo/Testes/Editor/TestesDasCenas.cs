using Jogo.Apresentacao;
using NUnit.Framework;

namespace Jogo.Testes
{
    public sealed class TestesDasCenas
    {
        static Cena Nova(Ocasiao ocasiao) => new(ocasiao, 1, 2, "", "");

        [Test]
        public void DoMesmoLancePassaSoAMaisImportante()
        {
            var fila = new FilaDeCenas();
            foreach (var ocasiao in new[] { Ocasiao.Conquista, Ocasiao.Eliminacao, Ocasiao.Continente }) fila.Pedir(Nova(ocasiao));
            Assert.AreEqual(Ocasiao.Eliminacao, fila.Proxima()?.cena.Ocasiao);
            Assert.IsNull(fila.Proxima());
        }

        [Test]
        public void ConquistasSeguidasNoTurnoSaoCurtas()
        {
            var fila = new FilaDeCenas();
            Assert.AreEqual(2f, Conquistar());
            Assert.AreEqual(0.9f, Conquistar());
            fila.NovoTurno();
            Assert.AreEqual(2f, Conquistar());

            float? Conquistar()
            {
                fila.Pedir(Nova(Ocasiao.Conquista));
                return fila.Proxima()?.duracao;
            }
        }

        [Test]
        public void ConquistaQueFechouContinenteTambemConta()
        {
            var fila = new FilaDeCenas();
            fila.Pedir(Nova(Ocasiao.Conquista));
            fila.Pedir(Nova(Ocasiao.Continente));
            Assert.AreEqual(2.5f, fila.Proxima()?.duracao);
            fila.Pedir(Nova(Ocasiao.Conquista));
            Assert.AreEqual(0.9f, fila.Proxima()?.duracao);
        }

        [Test]
        public void DesligadasSoDeixamAVitoria()
        {
            var fila = new FilaDeCenas { Modo = ModoDasCenas.Desligadas };
            fila.Pedir(Nova(Ocasiao.Eliminacao));
            Assert.IsNull(fila.Proxima());
            fila.Pedir(Nova(Ocasiao.Vitoria));
            Assert.AreEqual(float.PositiveInfinity, fila.Proxima()?.duracao, "a vitória espera o clique");
        }

        [Test]
        public void CurtasNuncaPassamDaDuracaoCompleta()
        {
            foreach (Ocasiao ocasiao in System.Enum.GetValues(typeof(Ocasiao)))
            {
                FilaDeCenas completas = new(), curtas = new() { Modo = ModoDasCenas.Curtas };
                completas.Pedir(Nova(ocasiao));
                curtas.Pedir(Nova(ocasiao));
                Assert.LessOrEqual(curtas.Proxima()?.duracao, completas.Proxima()?.duracao, ocasiao.ToString());
            }
        }

        [Test]
        public void LimparEsqueceOQueFoiPedido()
        {
            var fila = new FilaDeCenas();
            fila.Pedir(Nova(Ocasiao.Conquista));
            fila.Limpar();
            Assert.IsNull(fila.Proxima());
        }
    }
}
