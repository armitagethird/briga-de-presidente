using System.Collections;
using System.Linq;
using Jogo.Apresentacao;
using Jogo.Interface;
using Jogo.Mapa;
using Jogo.Regras;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Jogo.Testes
{
    public sealed class TestesDasCenasNaMesa
    {
        const string Alvo = "colombia_venezuela", ChaveDoModo = "Animações";

        Mesa mesa;
        Batalha batalha;
        PainelDasCenas cenas;
        VisualElement tela, palco;
        int modoDeQuemJoga;

        /// <summary>Os três dados do ataque vêm antes e ganham.</summary>
        sealed class AtaqueCerteiro : ISorteio
        {
            int rolados;
            public int Dado() => ++rolados <= 3 ? 6 : 1;
        }

        sealed class DefesaCerteira : ISorteio
        {
            int rolados;
            public int Dado() => ++rolados <= 3 ? 1 : 6;
        }

        [UnitySetUp]
        public IEnumerator Abrir()
        {
            modoDeQuemJoga = PlayerPrefs.GetInt(ChaveDoModo);
            PlayerPrefs.SetInt(ChaveDoModo, (int)ModoDasCenas.Completas);
            yield return MesaDeExemplo.AbrirOJogo();
            mesa = MesaDeExemplo.NaTela;
            batalha = Object.FindAnyObjectByType<Batalha>();
            cenas = Object.FindAnyObjectByType<Painel>().Cenas;
            tela = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            palco = tela.Q("palco");
        }

        [TearDown]
        public void DevolverOModo() => PlayerPrefs.SetInt(ChaveDoModo, modoDeQuemJoga);

        [UnityTest]
        public IEnumerator APartidaAbreComOsJogadores()
        {
            MesaDeExemplo.Clicar("menuNova");
            MesaDeExemplo.Clicar("menuComecar");
            yield return new WaitUntil(() => cenas.Aberto);
            Assert.IsTrue(Escrito("Que comece a guerra!"));
            var colunas = palco.Query(className: "cena-coluna").ToList();
            Assert.AreEqual(4, colunas.Count);
            Assert.IsTrue(colunas.All(c => float.IsFinite(c.style.translate.value.y.value)), "a cena abriu antes de a tela ter tamanho");
            Assert.AreEqual(Tela.Nenhuma, MesaDeExemplo.Comando.Tela, "a passagem espera a cena");
            yield return new WaitForSeconds(0.4f);
            Clicar();
            yield return new WaitUntil(() => MesaDeExemplo.Comando.Tela == Tela.Passagem);
            Assert.IsFalse(cenas.Aberto);
        }

        [UnityTest]
        public IEnumerator CliquePulaAConquistaSemMexerNoMapa()
        {
            yield return Conquistar();
            Assert.IsTrue(Escrito("Conquistou!"));
            Assert.AreEqual(1, mesa.Tabuleiro.Dono(Alvo), "a regra não espera a cena");
            foreach (var nome in new[] { "Capitão Bolsonabo", "Vladimir Rasputin", "Colômbia / Venezuela" }) Assert.IsTrue(Escrito(nome), nome);
            Assert.IsTrue(SeguraOClique, "o clique da cena chegaria ao mapa");
            yield return new WaitForSeconds(0.4f);
            Clicar();
            yield return new WaitForSecondsRealtime(0.35f);
            Assert.AreEqual(0, palco.childCount, "a cena já saiu");
            Assert.IsTrue(SeguraOClique, "o segundo clique de um clique duplo chegaria ao mapa");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(cenas.Aberto);
            Assert.IsFalse(SeguraOClique);
        }

        [UnityTest]
        public IEnumerator EstaloNaoParaOJogo()
        {
            MesaDeExemplo.Comecar();
            yield return new WaitUntil(() => cenas.Aberto);
            Assert.IsNotNull(tela.Q(className: "cena-estalo"));
            Assert.IsFalse(SeguraOClique);
            yield return new WaitUntil(() => !cenas.Aberto);
            Assert.IsNull(tela.Q(className: "cena-estalo"));
        }

        [UnityTest]
        public IEnumerator QuemDefendeVeOProprioComandanteSegurar()
        {
            var lance = VerDeFora(quem: 3, Etapa.Ataque, partida => partida.Jogar(Jogada.Atacar("mexico", Alvo, 3), new DefesaCerteira()), estado =>
            {
                (estado.casas.First(c => c.territorio == "mexico").dono, estado.casas.First(c => c.territorio == Alvo).dono) = (1, 3);
                estado.casas.First(c => c.territorio == "mexico").exercitos = 9;
            });
            yield return new WaitUntil(() => batalha.EsperandoArremesso);
            batalha.JogarSozinho();
            yield return new WaitUntil(() => tela.Q(className: "cena-estalo") is { } estalo && estalo.Query<Label>().ToList().Any(l => l.text == "Segurou!"));
            Assert.AreEqual(0, lance.ataque.Baixas.BaixasDefesa);
            Assert.IsTrue(tela.Q(className: "cena-estalo").parent.ClassListContains("heroi"), "quem segurou fui eu, e não quem me atacou");
        }

        [UnityTest]
        public IEnumerator ATrocaDosOutrosNaoSaiDaMinhaMao()
        {
            VerDeFora(quem: 1, Etapa.Reforco, partida => partida.Jogar(Jogada.Trocar(partida.Cartas.Sugerir(3, partida.Tabuleiro)), null), vez: 3);
            for (var prazo = Time.time + 6f; Time.time < prazo && !tela.Q<Label>("aviso").text.Contains("Otto trocou cartas");) yield return null;
            StringAssert.Contains("+4", tela.Q<Label>("aviso").text);
            Assert.IsNull(palco.Q(className: "cena-carta"));
        }

        /// <summary>A partida roda em outro lugar, e esta tela é a de uma pessoa só.</summary>
        Lance VerDeFora(int quem, Etapa etapa, System.Func<Partida, Lance> jogar, System.Action<EstadoDaPartida> mexer = null, int vez = 1)
        {
            var partida = MesaDeExemplo.Comecar(etapa, vez, mexer).Partida;
            var escalacao = new Escalacao { lugares = mesa.Elenco.Select(a => new Escalacao.Lugar { cor = a.Cor, nome = a.Nome, personagem = (Personagem)a.Cor }).ToArray() };
            MesaDeExemplo.Comando.Jogar(escalacao, Partida.Retomar(partida.Regulamento, partida.EstadoPara(quem), null), false, quem);
            var lance = jogar(partida);
            lance.depois = partida.EstadoPara(quem);
            mesa.Receber(lance);
            return lance;
        }

        [UnityTest]
        public IEnumerator FecharContinenteValeMaisQueConquistar()
        {
            yield return Conquistar(estado =>
            {
                foreach (var casa in estado.casas.Where(c => c.territorio is "brasil" or "argentina_uruguai" or "peru_bolivia_chile")) (casa.dono, casa.exercitos) = (1, 2);
            });
            Assert.IsTrue(Escrito("América do Sul"));
            Assert.IsTrue(Escrito("+2 por turno"));
        }

        [UnityTest]
        public IEnumerator EliminarValeMaisQueConquistar()
        {
            yield return Conquistar(estado => MesaDeExemplo.Dar(estado, 0, 3, Alvo));
            Assert.IsTrue(Escrito("Iara está fora da guerra"));
            Assert.IsTrue(Escrito("2 cartas passam para Teo."));
        }

        [UnityTest]
        public IEnumerator VitoriaFicaNaTelaAteOClique()
        {
            yield return Conquistar(estado =>
            {
                foreach (var jogador in new[] { 0, 2, 3 }) MesaDeExemplo.Dar(estado, jogador, 1, Alvo);
                foreach (var jogador in new[] { 2, 3 }) estado.jogadores[jogador].eliminadoPor = 1;
                estado.jogadores[1].objetivo = new Objetivo { eliminar = true, cor = 0 };
            });
            Assert.IsTrue(Escrito("Teo venceu!"));
            yield return new WaitForSeconds(4f);
            Assert.IsTrue(cenas.Aberto);
            Assert.IsTrue(Escrito("Objetivo secreto: Eliminar Iara do mapa."));
            Clicar();
            yield return new WaitForSecondsRealtime(0.7f);
            Assert.IsFalse(cenas.Aberto, "a partida ficaria presa na vitória");
        }

        [UnityTest]
        public IEnumerator SairNoMeioDaCenaNaoDeixaNadaNaTela()
        {
            yield return Conquistar();
            mesa.Encerrar();
            Assert.IsFalse(cenas.Aberto);
            Assert.AreEqual(0, palco.childCount);
        }

        bool SeguraOClique => Object.FindAnyObjectByType<Painel>().Batalha.Cobre(new Vector2(Screen.width, Screen.height) / 2f);

        void Clicar()
        {
            using var clique = PointerDownEvent.GetPooled();
            clique.target = palco;
            palco.SendEvent(clique);
        }

        IEnumerator Conquistar(System.Action<EstadoDaPartida> mexer = null)
        {
            MesaDeExemplo.Comecar(Etapa.Ataque, MesaDeExemplo.Teo, mexer);
            // A saudação da vez passa antes, e o véu do menu também.
            yield return new WaitUntil(() => cenas.Aberto);
            yield return new WaitUntil(() => !cenas.Aberto);
            batalha.Sorteio = new AtaqueCerteiro();
            batalha.Escolher("mexico");
            batalha.Escolher(Alvo);
            batalha.Atacar();
            batalha.Jogar(Vector2.one);
            yield return new WaitUntil(() => cenas.Aberto);
        }

        bool Escrito(string texto) => palco.Query<Label>().ToList().Any(l => l.text == texto);
    }
}
