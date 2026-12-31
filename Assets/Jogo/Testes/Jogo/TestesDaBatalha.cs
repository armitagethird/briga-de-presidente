using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Jogo.Apresentacao;
using Jogo.Regras;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Jogo.Testes
{
    /// <summary>Joga na cena de verdade, com os números dos dados combinados antes.</summary>
    public sealed class TestesDaBatalha
    {
        sealed class SorteioCombinado : ISorteio
        {
            readonly Queue<int> valores;
            public SorteioCombinado(params int[] valores) => this.valores = new Queue<int>(valores);
            public int Dado() => valores.Dequeue();
        }

        Batalha batalha;
        Mesa mesa;
        Tabuleiro tabuleiro;

        [UnitySetUp]
        public IEnumerator Abrir()
        {
            yield return MesaDeExemplo.AbrirOJogo();
            batalha = Object.FindFirstObjectByType<Batalha>();
            mesa = MesaDeExemplo.Comecar(Etapa.Ataque);
            tabuleiro = mesa.Tabuleiro;
            Time.timeScale = 8f;
        }

        [TearDown]
        public void Fechar() => Time.timeScale = 1f;

        [UnityTest]
        public IEnumerator BaixasAparecemNoMapa()
        {
            var (origem, alvo) = Preparar(5, 4);
            batalha.Sorteio = new SorteioCombinado(6, 3, 2, 5, 3, 1);
            batalha.Atacar();
            batalha.Jogar(new Vector2(3f, 6f));
            yield return Terminar();
            Assert.AreEqual((4, 2), (tabuleiro.Exercitos(origem), tabuleiro.Exercitos(alvo)));
            Assert.AreEqual(("4", "2"), (Numero(origem), Numero(alvo)));
            Assert.AreEqual(0, tabuleiro.Dono(alvo));
            Assert.AreEqual((origem, alvo), (batalha.Origem, batalha.Alvo), "continua apontado para insistir");
            batalha.Escolher(null);
            SemSobras();
        }

        [UnityTest]
        public IEnumerator ConquistaTrocaODonoEMoveAsTropas([Values(1, 2, 3)] int dados)
        {
            var (origem, alvo) = Preparar(4, 1);
            batalha.EscolherDados(dados);
            batalha.Sorteio = new SorteioCombinado(Enumerable.Repeat(6, dados).Append(1).ToArray());
            batalha.Atacar();
            batalha.Jogar(Vector2.zero);
            yield return Terminar();
            Assert.AreEqual(1, tabuleiro.Dono(alvo));
            Assert.AreEqual((4 - dados).ToString(), Numero(origem));
            Assert.AreEqual(dados.ToString(), Numero(alvo));
            SemSobras();
        }

        [UnityTest]
        public IEnumerator AtaqueEmendadoMantemORivalEFimDevolveOPainel()
        {
            var tela = Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
            Preparar(5, 4);
            batalha.Sorteio = new SorteioCombinado(6, 3, 2, 5, 3, 1, 6, 3, 2, 5, 3);
            batalha.Atacar();
            Assert.IsFalse(tela.Q("avancar").enabledSelf);
            batalha.Jogar(Vector2.one);
            yield return Terminar();
            Assert.IsTrue(tela.Q("avancar").enabledSelf && tela.Q("retrato").enabledSelf, "painel continuou travado");

            batalha.Atacar();
            yield return new WaitForSeconds(3f);
            Assert.IsFalse(tela.Q("rival").ClassListContains("retrato-fechado"), "o fim do ataque anterior escondeu o rival deste");
            Assert.IsNull(GameObject.Find("Nuvem"), "nuvem em cima dos dados");
            batalha.Jogar(Vector2.one);
            yield return Terminar();
            yield return new WaitForSeconds(3f);
            Assert.IsTrue(tela.Q("rival").ClassListContains("retrato-fechado"));
            Assert.IsNotNull(GameObject.Find("Nuvem"));
        }

        [UnityTest]
        public IEnumerator CliqueDuranteAAnimacaoNaoIniciaOutroAtaque()
        {
            var (origem, alvo) = Preparar(5, 4);
            batalha.Sorteio = new SorteioCombinado(6, 3, 2, 5, 3, 1);
            batalha.Atacar();
            batalha.Jogar(Vector2.one);
            yield return null;
            batalha.Atacar();
            batalha.Jogar(Vector2.one);
            batalha.Escolher(origem);
            yield return Terminar();
            Assert.AreEqual((4, 2), (tabuleiro.Exercitos(origem), tabuleiro.Exercitos(alvo)));
        }

        [UnityTest]
        public IEnumerator SemJogarOsDadosSaemSozinhos()
        {
            var (origem, _) = Preparar(2, 3);
            batalha.Sorteio = new SorteioCombinado(1, 6, 6, 6);
            batalha.Atacar();
            yield return Terminar();
            Assert.AreEqual(1, tabuleiro.Exercitos(origem));
            batalha.Escolher(origem);
            Assert.IsNull(batalha.Origem, "com 1 exército não dá para atacar");
        }

        [UnityTest]
        public IEnumerator ReiniciarNoMeioLimpaTudo([Values(0f, 0.6f, 3f, 6f)] float espera)
        {
            var antes = mesa.Tabuleiro.Territorios.ToDictionary(t => t, t => Numero(t));
            var (_, _) = Preparar(4, 1);
            batalha.Sorteio = new SorteioCombinado(6, 6, 6, 1);
            batalha.Atacar();
            batalha.Jogar(Vector2.one);
            yield return new WaitForSeconds(espera);
            MesaDeExemplo.Comecar(Etapa.Ataque);
            yield return null;
            foreach (var (territorio, numero) in antes) Assert.AreEqual(numero, Numero(territorio), territorio);
            Assert.IsNull(batalha.Origem);
            Assert.IsFalse(batalha.Ocupada);
            SemSobras();
        }

        /// <summary>Um país azul (o jogador) ao lado de um vermelho, com os exércitos pedidos, já escolhidos para o ataque.</summary>
        (string, string) Preparar(int meus, int deles)
        {
            const string origem = "mexico", alvo = "colombia_venezuela";
            tabuleiro.Colocar(origem, 1, meus);
            tabuleiro.Colocar(alvo, 0, deles);
            batalha.Escolher(origem);
            batalha.Escolher(alvo);
            Assert.AreEqual((origem, alvo), (batalha.Origem, batalha.Alvo));
            return (origem, alvo);
        }

        IEnumerator Terminar()
        {
            for (var limite = Time.time + 60f; batalha.Ocupada; )
            {
                Assert.Less(Time.time, limite, "o ataque não terminou");
                yield return null;
            }
            yield return null;
        }

        static TerritorioVisual Visual(string id) => Object.FindObjectsByType<TerritorioVisual>(FindObjectsSortMode.None).Single(t => t.Id == id);

        static string Numero(string id) => Visual(id).GetComponentInChildren<TMP_Text>().text;

        static void SemSobras()
        {
            Assert.IsNull(GameObject.Find("Dado"), "sobrou dado na mesa");
            Assert.IsNull(GameObject.Find("Soldado em marcha"), "sobrou soldado na mesa");
            foreach (var territorio in Object.FindObjectsByType<TerritorioVisual>(FindObjectsSortMode.None))
                Assert.AreEqual(0f, territorio.transform.localPosition.y, 0.001f, territorio.Id + " ficou erguido");
        }
    }
}
