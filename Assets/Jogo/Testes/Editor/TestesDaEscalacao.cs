using System.Linq;
using Jogo.Apresentacao;
using NUnit.Framework;

namespace Jogo.Testes
{
    public sealed class TestesDaEscalacao
    {
        static void SemRepetir(Escalacao escalacao)
        {
            Assert.AreEqual(escalacao.lugares.Length, escalacao.lugares.Select(l => l.cor).Distinct().Count(), "cor repetida");
            Assert.AreEqual(escalacao.lugares.Length, escalacao.lugares.Select(l => l.personagem).Distinct().Count(), "comandante repetido");
        }

        [Test]
        public void MudarOTamanhoNaoMexeEmQuemFica([Values(3, 4, 6)] int quantos)
        {
            var escalacao = Escalacao.Nova(3);
            escalacao.EscolherCor(0, 5);
            escalacao.lugares[0].nome = "Ana";
            escalacao.Mudar(quantos);
            Assert.AreEqual((quantos, "Ana", 5), (escalacao.lugares.Length, escalacao.lugares[0].nome, escalacao.lugares[0].cor));
            SemRepetir(escalacao);
            Assert.IsTrue(escalacao.Confere(3, 6));
            Assert.IsNull(escalacao.Falta());
        }

        [Test]
        public void QuemSaiEVoltaTrazOQueEscolheu()
        {
            var escalacao = Escalacao.Nova(4);
            escalacao.lugares[3].nome = "Duda";
            escalacao.EscolherCor(3, 5);
            escalacao.TrocarPersonagem(3, 1);
            var antes = escalacao.lugares[3].personagem;
            escalacao.Mudar(3);
            escalacao.Mudar(4);
            Assert.AreEqual(("Duda", 5, antes), (escalacao.lugares[3].nome, escalacao.lugares[3].cor, escalacao.lugares[3].personagem));
            escalacao.Mudar(3);
            escalacao.EscolherCor(0, 5);
            escalacao.Mudar(4);
            Assert.AreEqual("Duda", escalacao.lugares[3].nome);
            SemRepetir(escalacao);
        }

        [Test]
        public void ComandantePulaOsJaEscolhidosEDaAVolta([Values(-1, 1)] int passo)
        {
            var escalacao = Escalacao.Nova(4);
            var primeiro = escalacao.lugares[2].personagem;
            for (var i = 0; i < 4; i++)
            {
                escalacao.TrocarPersonagem(2, passo);
                SemRepetir(escalacao);
            }
            Assert.AreEqual(primeiro, escalacao.lugares[2].personagem, "são 7 comandantes e 3 ocupados: na quarta troca volta ao primeiro");
        }

        [Test]
        public void CorOcupadaTrocaOsDois()
        {
            var escalacao = Escalacao.Nova(4);
            var (de, para) = (escalacao.lugares[0].cor, escalacao.lugares[3].cor);
            escalacao.EscolherCor(0, para);
            Assert.AreEqual((para, de), (escalacao.lugares[0].cor, escalacao.lugares[3].cor));
            escalacao.EscolherCor(0, para);
            SemRepetir(escalacao);
        }

        [Test]
        public void SemNomeOuComNomeIgualNaoComeca()
        {
            var escalacao = Escalacao.Nova(3);
            escalacao.lugares[1].nome = "  ";
            Assert.AreEqual("Falta um nome", escalacao.Falta());
            escalacao.lugares[1].nome = " jogador 1";
            Assert.AreEqual("Nomes iguais", escalacao.Falta());
        }
    }
}
