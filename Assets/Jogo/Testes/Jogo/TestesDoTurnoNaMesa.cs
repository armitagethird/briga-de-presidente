using System.Collections;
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
    /// <summary>Uma volta inteira na mesa, só com o que quem joga pode clicar.</summary>
    public sealed class TestesDoTurnoNaMesa
    {
        Mesa mesa;
        Manobra manobra;
        Batalha batalha;
        VisualElement tela;

        /// <summary>Os dados do ataque vêm antes, e só o último, da defesa, perde.</summary>
        sealed class AtaqueCerteiro : ISorteio
        {
            int rolados;
            public int Dado() => ++rolados <= 3 ? 6 : 1;
        }

        [UnitySetUp]
        public IEnumerator Abrir()
        {
            yield return MesaDeExemplo.AbrirOJogo();
            mesa = MesaDeExemplo.Comecar();
            manobra = Object.FindFirstObjectByType<Manobra>();
            batalha = Object.FindFirstObjectByType<Batalha>();
            tela = Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
        }

        [UnityTest]
        public IEnumerator AVezTemReforcoAtaqueEMovimento()
        {
            Assert.IsFalse(Avancar.enabledSelf, "não dá para atacar sem colocar o reforço");
            batalha.Escolher("mexico");
            Assert.IsNull(batalha.Origem);
            for (var i = 0; i < 6; i++) manobra.Clicar("mexico");
            manobra.Clicar("mexico");
            Assert.AreEqual(24, mesa.Tabuleiro.Exercitos("mexico"));
            Assert.AreEqual("24", Numero("mexico"));
            Assert.IsTrue(Avancar.enabledSelf);

            mesa.PassarEtapa();
            batalha.Escolher("mexico");
            Assert.AreEqual("mexico", batalha.Origem);

            mesa.PassarEtapa();
            Assert.IsNull(batalha.Origem);
            manobra.Clicar("mexico");
            manobra.Clicar("california");
            Assert.AreEqual((23, 5), (mesa.Tabuleiro.Exercitos("mexico"), mesa.Tabuleiro.Exercitos("california")));
            Assert.AreEqual(("23", "5"), (Numero("mexico"), Numero("california")));

            mesa.PassarEtapa();
            Assert.IsFalse(Avancar.enabledSelf);
            mesa.Revelar();
            StringAssert.Contains("Dandara", tela.Q<Label>("confronto").text);
            Assert.IsFalse(Avancar.enabledSelf);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CliqueQueNaoValeExplicaPorQue()
        {
            MesaDeExemplo.Comecar(Etapa.Ataque);
            foreach (var id in new[] { "brasil", mesa.Tabuleiro.Territorios.First(t => mesa.Tabuleiro.Dono(t) == 1 && mesa.Tabuleiro.Exercitos(t) == 1) })
            {
                var antes = tela.Q<Label>("aviso").text;
                batalha.Escolher(id);
                Assert.AreNotEqual(antes, tela.Q<Label>("aviso").text, id);
                batalha.Escolher(null);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator OComandanteFicaAteOFimDaPartida()
        {
            Assert.AreEqual(4, mesa.Elenco.Select(a => a.Comandante.Personagem).Distinct().Count(), "comandante repetido");
            Assert.AreEqual("Capitão Bolsonabo", tela.Q<Label>("retratoNome").text);
            Assert.IsFalse(tela.Q("retrato") is Button, "o retrato ainda troca o comandante");
            yield return null;
        }

        [UnityTest]
        public IEnumerator CliqueDuploNaoPulaEtapa()
        {
            MesaDeExemplo.Comecar(Etapa.Ataque);
            var antes = tela.Q<Label>("avancarTexto").text;
            Clicar("avancar");
            var depois = tela.Q<Label>("avancarTexto").text;
            Assert.AreNotEqual(antes, depois);
            Clicar("avancar");
            Assert.AreEqual(depois, tela.Q<Label>("avancarTexto").text, "o segundo clique pulou outra etapa");
            yield return new WaitForSecondsRealtime(0.6f);
            Clicar("avancar");
            Assert.AreNotEqual(depois, tela.Q<Label>("avancarTexto").text);
        }

        [UnityTest]
        public IEnumerator TrocaDeCartasEntraNoReforco()
        {
            Assert.AreEqual("Trocar por 4 exércitos", tela.Q<Label>("trocarTexto").text, "a trinca já vem escolhida");
            var moscou = mesa.Tabuleiro.Exercitos("moscou");
            Clicar("trocar");
            Assert.AreEqual("Coloque 10", tela.Q<Label>("avancarTexto").text);
            Assert.AreEqual((moscou + 2, (moscou + 2).ToString()), (mesa.Tabuleiro.Exercitos("moscou"), Numero("moscou")), "o país da carta ganha 2");
            Assert.IsTrue(tela.Q("trocar").ClassListContains("sumido"), "acabaram as cartas");
            Assert.AreEqual("+6", tela.Q<Label>("valorDaTroca").text);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CartaClicadaSaiDaTroca()
        {
            var carta = tela.Q("cartas")[0];
            ClicarNaCarta(0);
            Assert.IsFalse(carta.ClassListContains("carta-escolhida"));
            Assert.IsFalse(tela.Q("trocar").enabledSelf);
            ClicarNaCarta(0);
            Assert.IsTrue(tela.Q("trocar").enabledSelf);
            MesaDeExemplo.Comecar(Etapa.Ataque);
            Assert.IsNull(tela.Q(className: "carta-escolhida"), "no ataque não se troca");
            ClicarNaCarta(0);
            Assert.IsNull(tela.Q(className: "carta-escolhida"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ComCincoCartasSoAtacaDepoisDeTrocar()
        {
            MesaDeExemplo.Comecar(Etapa.Reforco, MesaDeExemplo.Otto);
            Assert.AreEqual(5, tela.Q("cartas").childCount);
            for (var i = 0; i < 20 && tela.Q<Label>("avancarTexto").text.StartsWith("Coloque"); i++) manobra.Clicar("china");
            Assert.AreEqual("Troque cartas", tela.Q<Label>("avancarTexto").text);
            Assert.IsFalse(Avancar.enabledSelf);
            Clicar("trocar");
            for (var i = 0; i < 4; i++) manobra.Clicar("china");
            Assert.IsTrue(Avancar.enabledSelf);
            yield return null;
        }

        [UnityTest]
        public IEnumerator QuemConquistaGanhaCartaNoFimDaVez([Values(true, false)] bool eliminou)
        {
            MesaDeExemplo.Comecar(Etapa.Ataque, MesaDeExemplo.Teo, estado =>
            {
                if (eliminou) MesaDeExemplo.Dar(estado, 0, 3, "colombia_venezuela");
            });
            batalha.Sorteio = new AtaqueCerteiro();
            batalha.Escolher("mexico");
            batalha.Escolher("colombia_venezuela");
            batalha.Atacar();
            batalha.Jogar(Vector2.one);
            Clicar("pular");
            yield return new WaitUntil(() => !batalha.Ocupada);
            var naBatalha = eliminou ? 5 : 3;
            Assert.AreEqual(naBatalha, tela.Q("cartas").childCount, "as cartas do eliminado passam para quem o eliminou");
            mesa.PassarEtapa();
            mesa.PassarEtapa();
            StringAssert.Contains(eliminou ? "5 cartas" : "4 cartas", tela.Q("jogadores").Q(className: "jogador-1").Query<Label>().ToList().Last().text);
        }

        void ClicarNaCarta(int lugar)
        {
            using var clique = ClickEvent.GetPooled();
            clique.target = tela.Q("cartas")[lugar];
            tela.Q("cartas")[lugar].SendEvent(clique);
        }

        void Clicar(string botao)
        {
            using var clique = NavigationSubmitEvent.GetPooled();
            clique.target = tela.Q<Button>(botao);
            tela.Q<Button>(botao).SendEvent(clique);
        }

        [UnityTest]
        public IEnumerator RivalSoApareceNaBatalha()
        {
            MesaDeExemplo.Comecar(Etapa.Ataque);
            Assert.IsTrue(tela.Q("rival").ClassListContains("retrato-fechado"));
            batalha.Escolher("mexico");
            batalha.Escolher("colombia_venezuela");
            batalha.Atacar();
            Assert.IsFalse(tela.Q("rival").ClassListContains("retrato-fechado"));
            Assert.AreNotEqual(tela.Q<Label>("retratoNome").text, tela.Q<Label>("rivalNome").text);
            MesaDeExemplo.Comecar();
            Assert.IsTrue(tela.Q("rival").ClassListContains("retrato-fechado"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator QuemFoiEliminadoPerdeAVez()
        {
            MesaDeExemplo.Comecar(Etapa.Movimento, MesaDeExemplo.Teo, estado =>
            {
                MesaDeExemplo.Dar(estado, 2, 3, null);
                estado.jogadores[2].eliminadoPor = 3;
            });
            mesa.PassarEtapa();
            mesa.Revelar();
            StringAssert.Contains("Otto", tela.Q<Label>("confronto").text);
            yield return null;
        }

        Button Avancar => tela.Q<Button>("avancar");

        static string Numero(string id) =>
            Object.FindObjectsByType<TerritorioVisual>(FindObjectsSortMode.None).Single(t => t.Id == id).GetComponentInChildren<TMP_Text>().text;
    }
}
