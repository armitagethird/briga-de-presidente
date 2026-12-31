using Jogo.Dados;
using NUnit.Framework;
using UnityEngine;

namespace Jogo.Testes
{
    public sealed class TestesDaOrientacao
    {
        [Test]
        public void QualquerValorPodeFicarNaFaceQueCaiuParaCima([NUnit.Framework.Range(0, 5)] int face, [NUnit.Framework.Range(1, 6)] int valor)
        {
            var giro = OrientacaoDoDado.Girar(face, valor);
            Assert.Less(Vector3.Distance(giro * OrientacaoDoDado.Normal(OrientacaoDoDado.FaceDo(valor)), OrientacaoDoDado.Normal(face)), 0.001f);
            foreach (var eixo in new[] { giro * Vector3.right, giro * Vector3.up })
                Assert.AreEqual(1f, Mathf.Max(Mathf.Abs(eixo.x), Mathf.Abs(eixo.y), Mathf.Abs(eixo.z)), 0.001f, "o cubo girado precisa coincidir com o cubo da física");
        }

        [Test]
        public void FacesOpostasSomamSete([NUnit.Framework.Range(1, 6)] int valor) =>
            Assert.AreEqual(Vector3.zero, OrientacaoDoDado.Normal(OrientacaoDoDado.FaceDo(valor)) + OrientacaoDoDado.Normal(OrientacaoDoDado.FaceDo(7 - valor)));
    }
}
