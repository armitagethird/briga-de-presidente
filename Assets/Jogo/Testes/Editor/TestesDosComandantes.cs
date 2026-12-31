using System.Collections.Generic;
using System.Linq;
using Jogo.Apresentacao;
using Jogo.Mapa;
using Jogo.Regras;
using NUnit.Framework;
using UnityEngine;

namespace Jogo.Testes
{
    public sealed class TestesDosComandantes
    {
        const int Atacante = 1, Defensor = 0, Outro = 2;

        sealed class SorteioCombinado : ISorteio
        {
            readonly Queue<int> valores;
            public SorteioCombinado(params int[] valores) => this.valores = new Queue<int>(valores);
            public int Dado() => valores.Dequeue();
        }

        [Test]
        public void MalhasInteirasEDentroDoLimiteDoIndiceDe16Bits([Values] Personagem personagem)
        {
            var comandante = Comandantes.Criar(personagem);
            foreach (var malha in comandante.Malhas)
            {
                Assert.That(malha.vertexCount, Is.InRange(1, 65535), malha.name);
                Assert.IsTrue(malha.normals.All(n => Mathf.Abs(n.magnitude - 1f) < 0.01f), malha.name + " tem normal zerada");
                Object.DestroyImmediate(malha);
            }
        }

        // Os dados do ataque vêm antes dos da defesa.
        [TestCase(1, new[] { 6, 1 }, Humor.Triunfante, Humor.Triste)]
        [TestCase(3, new[] { 6, 5, 4, 3, 2, 1 }, Humor.Triunfante, Humor.Triste)]
        [TestCase(5, new[] { 6, 5, 1, 2, 2, 2 }, Humor.Feliz, Humor.Bravo)]
        [TestCase(5, new[] { 1, 1, 1, 6, 6, 6 }, Humor.Bravo, Humor.Feliz)]
        public void CadaLadoReageDoSeuJeito(int defesa, int[] dados, Humor doAtacante, Humor doDefensor)
        {
            var tabuleiro = new Tabuleiro(new[] { ("a", "b") });
            tabuleiro.Colocar("a", Atacante, 8);
            tabuleiro.Colocar("b", Defensor, defesa);
            var ataque = tabuleiro.Atacar("a", "b", dados.Length - Mathf.Min(defesa, 3), new SorteioCombinado(dados));
            Assert.AreEqual(doAtacante, ComandanteVisual.Reacao(ataque, Atacante, Atacante, Defensor));
            Assert.AreEqual(doDefensor, ComandanteVisual.Reacao(ataque, Defensor, Atacante, Defensor));
            Assert.AreEqual(Humor.Neutro, ComandanteVisual.Reacao(ataque, Outro, Atacante, Defensor));
        }
    }
}
