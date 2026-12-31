using System.Collections;
using System.IO;
using System.Linq;
using Jogo.Apresentacao;
using Jogo.Interface;
using Jogo.Regras;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using static Jogo.Testes.MesaDeExemplo;

namespace Jogo.Testes
{
    /// <summary>Do menu ao fim da partida, só com o que quem joga pode clicar.</summary>
    public sealed class TestesDosMenus
    {
        const string ChaveDasCenas = "Animações";
        int modoDeQuemJoga;

        sealed class AtaqueCerteiro : ISorteio
        {
            int rolados;
            public int Dado() => ++rolados <= 3 ? 6 : 1;
        }

        [UnitySetUp]
        public IEnumerator Abrir()
        {
            modoDeQuemJoga = PlayerPrefs.GetInt(ChaveDasCenas);
            PlayerPrefs.SetInt(ChaveDasCenas, (int)ModoDasCenas.Desligadas);
            yield return AbrirOJogo();
        }

        [TearDown]
        public void Fechar()
        {
            PlayerPrefs.SetInt(ChaveDasCenas, modoDeQuemJoga);
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        static bool Visivel(string nome) => !Hud.Q(nome).ClassListContains("sumido");
        static bool Coberto => Object.FindAnyObjectByType<Painel>().Batalha.Cobre(new Vector2(Screen.width, Screen.height) / 2f);

        /// <summary>Do botão Nova partida até alguém poder jogar, com três pessoas em cores salteadas.</summary>
        static IEnumerator ComecarPeloMenu()
        {
            Clicar("menuNova");
            Clicar("menosGente");
            var colunas = Hud.Query(className: "lugar").ToList();
            foreach (var (lugar, cor) in new[] { (0, 5), (1, 1), (2, 3) }) ClicarEm(colunas[lugar].Query<Button>(className: "tinta").ToList()[cor]);
            Clicar("menuComecar");
            yield return Esperar(Tela.Passagem);
        }

        static IEnumerator Esperar(Tela tela)
        {
            for (var limite = Time.realtimeSinceStartup + 8f; Comando.Tela != tela;)
            {
                Assert.Less(Time.realtimeSinceStartup, limite, $"não chegou em {tela}, parou em {Comando.Tela}");
                yield return null;
            }
            yield return null;
        }

        static void ClicarEm(Button botao)
        {
            using var clique = NavigationSubmitEvent.GetPooled();
            clique.target = botao;
            botao.SendEvent(clique);
        }

        [UnityTest]
        public IEnumerator DoMenuAteAPrimeiraVez()
        {
            Assert.IsTrue(Visivel("menuAbertura"));
            Assert.IsFalse(Visivel("menuContinuar"), "não há partida guardada");
            Assert.IsTrue(Coberto, "o clique no menu chegaria ao mapa");
            yield return ComecarPeloMenu();

            CollectionAssert.AreEquivalent(new[] { 1, 3, 5 }, NaTela.Partida.Ordem);
            Assert.AreEqual(3, Hud.Q("jogadores").childCount);
            Assert.IsTrue(Coberto);
            StringAssert.Contains(NaTela.Elenco[0].Nome, Texto("passagemNome"));
            Clicar("passagemPronto");
            yield return new WaitForSeconds(0.8f);
            Assert.IsFalse(Coberto, "sobrou menu por cima do mapa");
            Assert.IsFalse(Visivel("menuEspaco"));

            // Primeira rodada: coloca o reforço e já passa a vez.
            var manobra = Object.FindAnyObjectByType<Manobra>();
            var primeiro = NaTela.Partida.Vez;
            while (NaTela.Partida.Reforco.Restam > 0) Assert.IsTrue(manobra.Clicar(NaTela.Tabuleiro.Territorios.First(NaTela.Partida.Reforco.Pode)));
            Assert.AreEqual("Passar a vez", Texto("avancarTexto"));
            Clicar("avancar");
            yield return Esperar(Tela.Passagem);
            Assert.AreNotEqual(primeiro, NaTela.Partida.Vez);
        }

        [UnityTest]
        public IEnumerator NadaSecretoApareceAntesDeAPessoaDizerQueEEla()
        {
            Comecar(Etapa.Movimento);
            Clicar("objetivo");
            StringAssert.Contains("Oceania", Texto("objetivoTexto"));
            NaTela.PassarEtapa();
            NaTela.PassarEtapa();
            yield return Esperar(Tela.Passagem);
            SemSegredos();
            Clicar("objetivo");
            SemSegredos();
            // Pausar, sair e continuar também não mostra.
            Comando.Voltar();
            Clicar("pausaSair");
            SemSegredos();
            Clicar("menuContinuar");
            yield return Esperar(Tela.Passagem);
            SemSegredos();
            Clicar("passagemPronto");
            Clicar("objetivo");
            StringAssert.Contains("24 territórios", Texto("objetivoTexto"));

            static void SemSegredos()
            {
                foreach (var texto in Hud.Q("mao").Query<Label>().ToList().Select(l => l.text))
                    foreach (var segredo in new[] { "Conquistar", "Egito", "Japão", "Coringa" }) StringAssert.DoesNotContain(segredo, texto);
            }
        }

        [UnityTest]
        public IEnumerator ForaDoReforcoAsCartasFicamViradasAteOClique()
        {
            Comecar(Etapa.Ataque);
            var cartas = Hud.Q("cartas");
            Assert.AreEqual(3, cartas.childCount);
            Assert.IsTrue(cartas.Children().All(c => c.ClassListContains("carta-virada")));
            using (var clique = ClickEvent.GetPooled())
            {
                clique.target = cartas[0];
                cartas[0].SendEvent(clique);
            }
            Assert.IsFalse(cartas.Children().Any(c => c.ClassListContains("carta-virada")));
            NaTela.PassarEtapa();
            Assert.IsTrue(cartas.Children().All(c => c.ClassListContains("carta-virada")), "mudou de etapa e continuou aberta");
            yield return null;
        }

        [UnityTest]
        public IEnumerator PausaParaTudoEVoltaDeOndeEstava()
        {
            Comecar(Etapa.Ataque);
            yield return new WaitForSeconds(0.8f);
            var batalha = Object.FindAnyObjectByType<Batalha>();
            batalha.Escolher("mexico");
            batalha.Escolher("colombia_venezuela");
            batalha.Atacar();
            Comando.Voltar();
            yield return null;
            Assert.AreEqual((Tela.Pausa, 0f), (Comando.Tela, Time.timeScale));
            Assert.IsTrue(Coberto);
            Assert.IsTrue(Hud.Q("pausaPassar").ClassListContains("sumido"), "aqui todos jogam neste computador");
            Clicar("pausaAjustar");
            Comando.Voltar();
            Assert.AreEqual(Tela.Pausa, Comando.Tela, "Esc nas opções volta para a pausa");
            yield return new WaitForSecondsRealtime(0.3f);
            Clicar("pausaContinuar");
            Assert.AreEqual((Tela.Nenhuma, 1f), (Comando.Tela, Time.timeScale));
            Assert.IsTrue(batalha.Ocupada, "os dados saíram da mão sozinhos");
            Assert.IsTrue(batalha.enabled);
        }

        [UnityTest]
        public IEnumerator ComecarDeNovoPelaPausaPedeCertezaENaoTrava()
        {
            Comecar(Etapa.Ataque);
            var antes = NaTela.Partida;
            Comando.Voltar();
            Clicar("pausaRecomecar");
            Clicar("pausaRecomecar");
            Assert.AreSame(antes, NaTela.Partida, "um clique duplo já apagou a partida");
            yield return new WaitForSecondsRealtime(0.6f);
            Clicar("pausaRecomecar");
            Assert.AreNotSame(antes, NaTela.Partida);
            yield return Esperar(Tela.Passagem);
            Assert.AreEqual((1f, 1), (Time.timeScale, NaTela.Partida.Rodada));
            CollectionAssert.AreEquivalent(new[] { "Iara", "Teo", "Dandara", "Otto" }, NaTela.Elenco.Select(a => a.Nome));
        }

        [UnityTest]
        public IEnumerator FecharComOsDadosNaMaoNaoDesfazORolado()
        {
            Comecar(Etapa.Ataque);
            var batalha = Object.FindAnyObjectByType<Batalha>();
            batalha.Sorteio = new AtaqueCerteiro();
            batalha.Escolher("mexico");
            batalha.Escolher("colombia_venezuela");
            batalha.Atacar();
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Recarregar();
            Assert.IsTrue(Visivel("menuContinuar"));
            Assert.AreEqual("Rodada 4, vez de Teo", Texto("menuGuardada"));
            Clicar("menuContinuar");
            yield return Esperar(Tela.Passagem);
            Assert.AreEqual(Teo, NaTela.Tabuleiro.Dono("colombia_venezuela"));
            CollectionAssert.AreEqual(new[] { "Iara", "Teo", "Dandara", "Otto" }, NaTela.Elenco.Select(a => a.Nome));
            Clicar("passagemPronto");
            batalha = Object.FindAnyObjectByType<Batalha>();
            batalha.Escolher("colombia_venezuela");
            Assert.AreEqual("colombia_venezuela", batalha.Origem, "continua na etapa de ataque");
        }

        [UnityTest]
        public IEnumerator AsCoresDaSelecaoContinuamCertasDepoisDeUmaPartida([Values(Iara, Teo, Dandara, Otto)] int daVez)
        {
            Comecar(Etapa.Reforco, daVez);
            yield return null;
            Comando.Voltar();
            Clicar("pausaSair");
            Clicar("menuNova");
            yield return null;
            yield return null;
            foreach (var coluna in Hud.Query(className: "lugar").ToList())
            {
                var cores = coluna.Query<Button>(className: "tinta").ToList().Select(t => t.customStyle.TryGetValue(new CustomStyleProperty<Color>("--chapa"), out var cor) ? cor : Color.clear).ToArray();
                Assert.AreEqual(6, cores.Distinct().Count(), $"há cores repetidas: {string.Join(" ", cores)}");
            }
        }

        [UnityTest]
        public IEnumerator NovaPartidaNaoApagaAGuardadaSemPerguntar()
        {
            Comecar(Etapa.Movimento);
            NaTela.PassarEtapa();
            yield return Esperar(Tela.Passagem);
            Comando.Voltar();
            Clicar("pausaSair");
            Clicar("menuNova");
            Clicar("menuComecar");
            Assert.AreEqual((Tela.Selecao, "Apagar a partida guardada?"), (Comando.Tela, Texto("menuComecarTexto")));
            // Mexer na mesa tira a pergunta da tela, e o próximo clique tem de perguntar de novo.
            Hud.Q("menuColunas").Q<TextField>().value = "Bia";
            Assert.AreEqual("Começar", Texto("menuComecarTexto"));
            yield return new WaitForSecondsRealtime(0.6f);
            Clicar("menuComecar");
            Assert.AreEqual((Tela.Selecao, "Apagar a partida guardada?"), (Comando.Tela, Texto("menuComecarTexto")));
            Comando.Voltar();
            Assert.IsTrue(Visivel("menuContinuar"));
        }

        [UnityTest]
        public IEnumerator QuemVenceVaiParaOFimEOArquivoSoSaiLa()
        {
            Comecar(Etapa.Ataque, Teo, estado => estado.jogadores[Teo].objetivo = new Objetivo { territorios = estado.casas.Count(c => c.dono == Teo) + 1 });
            Assert.IsNull(NaTela.Partida.Vencedor);
            var batalha = Object.FindAnyObjectByType<Batalha>();
            var arquivo = Path.Combine(Arquivos.Pasta, "partida.json");
            batalha.Sorteio = new AtaqueCerteiro();
            batalha.Escolher("mexico");
            batalha.Escolher("colombia_venezuela");
            batalha.Atacar();
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual("Encerrar ataque", Texto("avancarTexto"), "contou quem venceu antes de os dados rolarem");
            Comando.Voltar();
            Assert.AreEqual(Tela.Pausa, Comando.Tela, "a pausa não abrir também contava");
            Comando.Voltar();
            Assert.IsTrue(File.Exists(arquivo), "venceu com os dados na mão e a partida sumiu");
            batalha.Jogar(Vector2.one);
            Clicar("pular");
            var cenas = Object.FindAnyObjectByType<Painel>().Cenas;
            yield return new WaitUntil(() => cenas.Aberto);
            Assert.IsTrue(Hud.Q("palco").Query<Label>().ToList().Any(l => l.text == "Teo venceu!"));
            Comando.Voltar();
            Assert.AreEqual(Tela.Nenhuma, Comando.Tela, "não há o que pausar depois da vitória");
            yield return new WaitForSeconds(0.4f);
            using (var clique = PointerDownEvent.GetPooled())
            {
                clique.target = Hud.Q("palco");
                Hud.Q("palco").SendEvent(clique);
            }
            yield return Esperar(Tela.Fim);
            Assert.IsFalse(File.Exists(arquivo));
            Assert.AreEqual("Teo venceu", Texto("fimTitulo"));
            Assert.AreEqual(4, Hud.Q("fimLista").childCount);
            Assert.IsTrue(Hud.Q("fimLista").Query<Label>().ToList().Any(l => l.text == "Conquistar a Ásia e a África."), "o objetivo dos outros é revelado");
            Clicar("fimDeNovo");
            yield return Esperar(Tela.Passagem);
            Assert.AreEqual((4, 1), (NaTela.Partida.Ordem.Count, NaTela.Partida.Rodada));
            Assert.IsNull(NaTela.Partida.Vencedor);
        }

        [UnityTest]
        public IEnumerator PartidaVencidaEFechadaMostraAVitoriaAoContinuar()
        {
            Comecar(Etapa.Ataque, Teo, estado => estado.jogadores[Teo].objetivo = new Objetivo { territorios = 1 });
            Assert.AreEqual(Teo, NaTela.Partida.Vencedor);
            var cenas = Object.FindAnyObjectByType<Painel>().Cenas;
            yield return new WaitUntil(() => cenas.Aberto);
            Assert.IsTrue(Hud.Q("palco").Query<Label>().ToList().Any(l => l.text == "Teo venceu!"));
        }

        [UnityTest]
        public IEnumerator ArquivoEstragadoNaoImpedeOJogoDeAbrir()
        {
            Directory.CreateDirectory(Arquivos.Pasta);
            foreach (var conteudo in new[] { "{}", "isto não é json", "{\"versao\":1}", "{\"versao\":99}" })
            {
                File.WriteAllText(Path.Combine(Arquivos.Pasta, "partida.json"), conteudo);
                File.WriteAllText(Path.Combine(Arquivos.Pasta, "mesa.json"), conteudo);
                yield return Recarregar();
                Assert.IsFalse(Visivel("menuContinuar"), conteudo);
                StringAssert.Contains("não consegue abrir", Texto("menuGuardada"), conteudo);
                Assert.IsTrue(File.Exists(Path.Combine(Arquivos.Pasta, "partida-que-nao-abriu.json")), "o arquivo ruim é posto de lado, não apagado");
            }
        }

        [UnityTest]
        public IEnumerator SairDaSelecaoNaoPerdeOQueFoiEscolhido()
        {
            Clicar("menuNova");
            Hud.Q("menuColunas").Q<TextField>().value = "Bia";
            Comando.Voltar();
            Assert.AreEqual(Tela.Abertura, Comando.Tela);
            Clicar("menuNova");
            Assert.AreEqual("Bia", Hud.Q("menuColunas").Q<TextField>().value);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ArquivoPresoPorOutroProgramaNaoPerdeAPartida()
        {
            Comecar(Etapa.Movimento);
            Mesa mesa = NaTela;
            mesa.PassarEtapa();
            yield return Esperar(Tela.Passagem);
            yield return new WaitForSecondsRealtime(0.6f);
            var arquivo = Path.Combine(Arquivos.Pasta, "partida.json");
            using (new FileStream(arquivo, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Clicar("passagemPronto");
                Object.FindAnyObjectByType<Manobra>().Clicar(mesa.Tabuleiro.Territorios.First(mesa.Partida.Reforco.Pode));
                Comando.Voltar();
                StringAssert.Contains("Não estou conseguindo guardar", Texto("pausaNota"));
                Clicar("pausaSair");
                Assert.IsNotNull(mesa.Partida, "saiu e jogou fora o que não conseguiu guardar");
                yield return new WaitForSecondsRealtime(0.6f);
                Clicar("pausaSair");
                Assert.AreEqual(Tela.Abertura, Comando.Tela, "o segundo clique sai assim mesmo");
                StringAssert.Contains("em uso", Texto("menuGuardada"));
                yield return new WaitForSecondsRealtime(0.6f);
                Clicar("menuNova");
                Clicar("menuComecar");
                Assert.AreEqual("Apagar a partida guardada?", Texto("menuComecarTexto"));
            }
            Assert.IsTrue(File.Exists(arquivo), "um arquivo só ocupado não é um arquivo estragado");
            Comando.Voltar();
            Assert.IsTrue(Visivel("menuContinuar"));
        }

        [UnityTest]
        public IEnumerator QuantosAvancamMudaAteAProximaEscolha()
        {
            Comecar(Etapa.Ataque);
            var batalha = Object.FindAnyObjectByType<Batalha>();
            batalha.Sorteio = new AtaqueCerteiro();
            batalha.Escolher("mexico");
            batalha.Escolher("colombia_venezuela");
            Assert.IsFalse(Visivel("avanco"));
            NaTela.Tabuleiro.Colocar("colombia_venezuela", Iara, 1);
            batalha.Atacar();
            batalha.Jogar(Vector2.one);
            Clicar("pular");
            yield return new WaitUntil(() => !batalha.Ocupada);
            Assert.IsTrue(Visivel("avanco"));
            var antes = NaTela.Tabuleiro.Exercitos("mexico");
            batalha.Avancar(1);
            Assert.AreEqual(3, NaTela.Tabuleiro.Exercitos("colombia_venezuela"), "um clique colado no fim do ataque não vale");
            yield return new WaitForSecondsRealtime(0.6f);
            batalha.Avancar(1);
            Assert.AreEqual((1, antes + 2), (NaTela.Tabuleiro.Exercitos("colombia_venezuela"), NaTela.Tabuleiro.Exercitos("mexico")));
            batalha.Avancar(2);
            batalha.Escolher("colombia_venezuela");
            Assert.AreEqual("colombia_venezuela", batalha.Origem);
            Assert.IsFalse(Visivel("avanco"), "com outra origem escolhida o avanço não pode mudar por baixo dela");
        }
    }
}
